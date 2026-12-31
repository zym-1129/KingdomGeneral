"""Audit reachable history and export a separate, asset-free public source candidate.

Never changes existing refs, original assets, game files or GitHub visibility.
Secret findings contain type/location only, never matched values. This is a scoped
pattern scan, not a guarantee that every possible secret has been identified.
"""
import argparse
from collections import Counter
import hashlib
import io
import json
from pathlib import Path
import re
import shutil
import subprocess
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
MEDIA = {'.png', '.jpg', '.jpeg', '.gif', '.dds', '.ogg', '.mp3', '.wav', '.webp'}
GENERATED_GROUPS = {'CharacterAnimations', 'CharacterArt', 'EventArt', 'GeneralUI',
                    'ItemArt', 'MechanismPowerIcons', 'NonCombatAnimations'}
RULES = {
    'github-token': rb'\b(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,})\b',
    'openai-token': rb'\bsk-(?:proj-|svcacct-)?[A-Za-z0-9_-]{32,}\b',
    'aws-access-key': rb'\b(?:AKIA|ASIA)[A-Z0-9]{16}\b',
    'private-key': rb'-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----',
    'credential-url': rb'https?://[^\s/:]{1,80}:[^\s/@]{8,}@[^\s/]+',
    'literal-bearer': rb'(?i)\bbearer\s+[A-Za-z0-9_.-]{32,}',
    'literal-secret': rb'''(?i)(?:api[_-]?key|access[_-]?token|password|client[_-]?secret)\s*[:=]\s*["']([A-Za-z0-9_./+\-=]{24,})["']''',
}

def git(*args, cwd=ROOT, data=None):
    return subprocess.check_output(['git', '-c', 'core.quotepath=false', *args], cwd=cwd, input=data)

def write_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

def sha(data):
    return hashlib.sha256(data).hexdigest()

def scan(data, location):
    if b'\0' in data:
        return []
    try:
        data.decode('utf-8-sig')
    except UnicodeDecodeError:
        return []
    findings = []
    for kind, expression in RULES.items():
        for match in re.finditer(expression, data):
            findings.append({'kind': kind, 'location': location,
                             'line': data.count(b'\n', 0, match.start()) + 1})
    return findings

def audit_history():
    objects = git('rev-list', '--objects', '--all').decode('utf-8').splitlines()
    names = dict(line.split(' ', 1) if ' ' in line else (line, '') for line in objects)
    checked = git('cat-file', '--batch-check=%(objectname) %(objecttype) %(objectsize)',
                  data=('\n'.join(names) + '\n').encode()).decode().splitlines()
    blobs = [(oid, int(size)) for oid, kind, size in (line.split() for line in checked) if kind == 'blob']
    findings, archives, oversized = [], [], []
    text_count = 0
    proc = subprocess.Popen(['git', 'cat-file', '--batch'], cwd=ROOT,
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    try:
        for oid, size in blobs:
            proc.stdin.write((oid + '\n').encode())
            proc.stdin.flush()
            header = proc.stdout.readline().split()
            assert header[1] == b'blob' and int(header[2]) == size
            data = proc.stdout.read(size)
            assert len(data) == size and proc.stdout.read(1) == b'\n'
            location = names[oid]
            if size > 100 * 1024 * 1024:
                oversized.append({'path': location, 'bytes': size})
            if b'\0' not in data:
                try:
                    data.decode('utf-8-sig')
                    text_count += 1
                    findings += scan(data, {'blob': oid, 'path': location})
                except UnicodeDecodeError:
                    pass
            if data.startswith(b'PK\x03\x04'):
                with zipfile.ZipFile(io.BytesIO(data)) as archive:
                    members = archive.infolist()
                    archives.append({'path': location, 'blob': oid, 'bytes': size, 'members': len(members)})
                    for item in members:
                        if not item.is_dir() and item.file_size <= 2 * 1024 * 1024 and Path(item.filename).suffix.lower() not in MEDIA:
                            findings += scan(archive.read(item), {'blob': oid, 'path': location, 'member': item.filename})
    finally:
        proc.stdin.close()
        proc.wait(timeout=30)
    assert proc.returncode == 0
    metadata = git('log', '--all', '--format=%H%n%an%n%ae%n%cn%n%ce%n%B').decode('utf-8')
    findings += scan(metadata.encode(), 'commit-metadata')
    emails = set(git('log', '--all', '--format=%ae%n%ce').decode('utf-8').splitlines()) - {''}
    personal_count = sum(not email.endswith('@users.noreply.github.com') for email in emails)
    return {'commits': int(git('rev-list', '--all', '--count')), 'blobs': len(blobs),
            'uncompressedBlobBytes': sum(size for _, size in blobs), 'utf8TextBlobsScanned': text_count,
            'archives': archives, 'over100MiB': oversized, 'patternFindings': findings,
            'authorEmailCount': len(emails), 'nonGithubNoreplyEmailCount': personal_count,
            'scanLimits': 'UTF-8 text blobs and commit metadata; ZIP text members <=2MiB. No OCR, binary secret recovery, entropy scanner or third-party ownership proof.'}

def asset_inventory(files):
    result = []
    project = ET.parse(ROOT / 'src/KingdomGeneral/KingdomGeneral.csproj').getroot()
    embedded = set()
    for item in project.iter('EmbeddedResource'):
        pattern = item.attrib['Include'].replace('\\', '/')
        if pattern.startswith('Assets/'):
            embedded.update(p.relative_to(ROOT).as_posix() for p in (ROOT / 'src/KingdomGeneral').glob(pattern))
    for name in files:
        if not name.startswith(('src/KingdomGeneral/Assets/', 'docs/art/')):
            continue
        path = ROOT / name
        group = name.split('/')[3] if name.startswith('src/') else 'DevelopmentArtArchive'
        if path.suffix.lower() in MEDIA:
            if name.startswith('docs/art/'):
                category = ('game-extracted-development-reference-review'
                            if any(part.startswith('References') or part == 'OriginalAttacks' for part in path.parts)
                            else 'generated-or-edited-development-art-review')
            elif group in GENERATED_GROUPS or path.stem in {'GENERAL_STRIKE', 'GENERAL_DEFEND'}:
                category = 'generated-or-edited-art-review'
            elif group == 'SupplementalPortraits':
                category = 'mixed-collage-user-image-or-game-reference-review'
            else:
                category = 'game-extracted-or-development-reference-review'
        elif path.suffix.lower() == '.zip':
            category = 'private-development-draft-archive'
        else:
            category = 'provenance-or-animation-configuration'
        data = path.read_bytes()
        result.append({'path': name, 'group': group, 'category': category,
                       'bytes': len(data), 'sha256': sha(data), 'runtimeRequired': name in embedded,
                       'sourceOnlyCandidateIncluded': False, 'fullCandidateIncluded': False,
                       'redistributionEvidence': 'Not established by this audit; source records are not permission grants.'})
        confirmed = {
            'GENERAL_AIR_FIRST.png': 'Original game screenshot collage',
            'GENERAL_REBUILD_LINE.png': 'Original game screenshot collage',
            'GENERAL_STOP_CLICKING_SHEEP.png': 'User confirms collage of in-game screenshots',
            'GENERAL_HERO_ROTATION.png': 'User attributes FL modification to Tieba account 流辉一枪349; exact installed version, upstream contributions and media permission unverified',
            'GENERAL_EMERGENCY_BUILD.png': 'Third-party image found online; URL, author and permission unknown',
        }
        if path.name in confirmed:
            result[-1]['userConfirmedProvenance'] = confirmed[path.name]
    assert embedded <= {item['path'] for item in result}
    return result

MOD = json.loads((ROOT / 'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))
VERSION = MOD['version']
GAME = MOD['min_game_version']
BASELIB = next(d['min_version'] for d in MOD['dependencies'] if d['id'] == 'BaseLib')

PUBLIC_README = f'''# KingdomGeneral · 王国保卫战：将军

《杀戮尖塔2》的将军角色Mod，灵感来自《王国保卫战》：英雄驻场、防御塔建设、士兵召集与冷却法术。

模组版本 v{VERSION}，共98种卡牌、18种英雄Power、12种IV级塔、8种士兵、6件遗物、3种药水及2个事件。最低要求为 Windows Steam 游戏 v{GAME}、BaseLib {BASELIB}。

## 这个源码副本包含什么

包含当前C#代码、三语本地化、正式牌表、测试源码和构建工具；历史从一个新的源码快照开始。未包含图片、动画、音频、游戏或依赖DLL、旧开发历史、个人路径及原作参考档案。它不是可以直接安装的Mod包。可玩版本见原仓库的 GitHub Releases。

## 本地构建

需要.NET SDK 9、Python 3、已安装的游戏和BaseLib，以及单独准备、逐项哈希匹配的私有素材。**仅克隆此仓库不能生成完整可用的Mod。**

1. 在`asset-manifest.json`查看需要的素材路径、大小和SHA256；不包含媒体内容。
2. 若你已有维护者的私有项目副本，可运行`python scripts/restore_private_assets.py --from-project "你的私有项目目录"`。工具只复制清单中的文件并核对哈希，不下载资源、不运行原作代码。
3. 运行`pwsh -File scripts/Build-General.ps1 -GameDirectory "游戏安装目录" -BaseLibDirectory "BaseLib目录"`。缺少素材时会明确停止，避免生成缺图缺音效的安装包。

只核对牌表和对白可运行`python scripts/generate_card_catalog.py --check`及`python scripts/sync_dialogue_catalog.py --check`。测试源码依赖真实游戏环境；未把源码检查称为完整游戏验收。

## 许可与来源

本项目为非营利同人项目，不用于商业盈利。MIT 允许商业使用受许可代码，分发时保留版权声明和许可全文。

维护者有权许可的原创代码、脚本、测试及原创文档采用[MIT](LICENSE)。原作角色、名称、引用文本及其他第三方内容不因新许可获得授权，见[NOTICE](NOTICE.md)。素材准备说明见[开发文档](docs/DEVELOPMENT.md)，当前98牌见[设计总览](docs/将军角色设计总览.md)。
'''

PUBLIC_DEV = '''# 公开源码开发说明

当前原创代码许可为MIT，允许商业使用受许可代码，第三方内容另行处理。本副本是公开范围候选，不含私有开发历史及媒体。原项目、已验收标签和已测安装包均另行保留。不要把此副本的单次源码导入提交当成新的游戏验收版本。

`asset-manifest.json`只记录编译运行所需的素材路径、大小与SHA256；它不授权获取或再分发素材。准备本地素材后使用`restore_private_assets.py`恢复到原相对路径，恢复文件被.gitignore排除。修改素材时须更新维护者的私有记录，不能用此公开清单替代来源与许可核对。

恢复工具会先核对全部输入再复制，拒绝符号链接或目录越界；目标已存在且哈希不同时停止，不覆盖修改过的素材。`check_private_assets.py`由构建脚本及项目构建目标共同调用，缺失素材时在构建前停止。

牌表JSON为正式结构化来源；源码、本地化和总览中的基础/升级正文保持一致。卡牌描述不写自身费用、升级说明或重复自动词条，多段次数用阿拉伯数字，治疗用“回复”，能量用原生图标格式。

`tests`保留原专项测试源码供研究，部分检查仍依赖原维护环境、未公开证据或真实Godot环境。两项纯源码同步检查可以单独运行；本次导出不重新构建或部署游戏，也不声称所有检查可在公开克隆中直接运行。
'''

PUBLIC_AGENT = '''# 公开源码工作规则

本目录是经过筛选的源码副本，完整私有开发记录在维护者处保存。先读docs/DEVELOPMENT.md与docs/将军角色设计总览.md。

每次修改均须找到本文件、开发文档和设计总览的对应原条目同步；保存后回读、查看diff及运行适用检查，不以追加修订章节代替正文更新。不得把未运行的测试或未确认的游戏行为写成已验证。

不加入游戏/BaseLib DLL、原作媒体、参考漫画、玩家存档、凭据或私有旧历史。不自动下载素材；恢复私有素材后仍保持Git忽略。当前使用MIT，允许商业使用受许可代码。修改代码许可不能给第三方资源重新授权。

不要修改游戏本体或其他Mod；没有明确部署授权不操作游戏目录。公开快照不是新的游戏验收版本，不重新创建既有验收标签。
'''

ASSET_HELPER = '''"""Validate separately prepared assets before building; never downloads anything."""
import hashlib,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def expected():
    return json.loads((ROOT/'asset-manifest.json').read_text(encoding='utf-8'))['files']
def check():
    errors=[]
    for item in expected():
        path=ROOT/item['path']
        if not path.is_file() or path.is_symlink():
            errors.append(item['path']+' (missing or symlink)')
        elif path.stat().st_size!=item['bytes'] or hashlib.sha256(path.read_bytes()).hexdigest()!=item['sha256']:
            errors.append(item['path']+' (hash differs)')
    if errors:
        raise SystemExit('Private assets are required; no complete Mod can be built. See README.\\n'+'\\n'.join(errors[:8])+'\\nTotal: '+str(len(errors)))
    print('PASS: '+str(len(expected()))+' private asset files match the manifest.')
if __name__=='__main__':check()
'''

RESTORE_HELPER = '''"""Restore exact assets from an existing local private project, without overwriting changes."""
import argparse,hashlib,shutil
from pathlib import Path
from check_private_assets import ROOT,expected
parser=argparse.ArgumentParser()
parser.add_argument('--from-project',type=Path,required=True)
args=parser.parse_args()
source=args.from_project.resolve(strict=True)
plan=[]
for item in expected():
    relative=Path(item['path'])
    if relative.is_absolute() or '..' in relative.parts:
        raise SystemExit('Unsafe manifest path')
    rawsrc=source/relative
    rawdst=ROOT/relative
    for raw,base in [(rawsrc,source),(rawdst,ROOT)]:
        if any(part.is_symlink() for part in [raw,*raw.parents] if part.is_relative_to(base)):
            raise SystemExit('Refusing symbolic-link asset path')
    src=rawsrc.resolve(strict=True)
    dst=rawdst.resolve()
    if not src.is_relative_to(source) or not dst.is_relative_to(ROOT/'src/KingdomGeneral/Assets'):
        raise SystemExit('Asset path escapes the intended directories')
    data=src.read_bytes()
    if len(data)!=item['bytes'] or hashlib.sha256(data).hexdigest()!=item['sha256']:
        raise SystemExit('Source hash differs: '+item['path'])
    if dst.exists() and (not dst.is_file() or hashlib.sha256(dst.read_bytes()).hexdigest()!=item['sha256']):
        raise SystemExit('Refusing to overwrite changed asset: '+item['path'])
    plan.append((src,dst))
for src,dst in plan:
    dst.parent.mkdir(parents=True,exist_ok=True)
    if not dst.exists():shutil.copyfile(src,dst)
print('Restored '+str(len(plan))+' verified files; assets remain Git-ignored.')
'''

def export_candidate(destination, files, assets):
    destination = destination.resolve()
    assert destination.is_relative_to((ROOT / 'artifacts/public-source').resolve())
    assert not destination.exists(), 'Use a fresh candidate directory; never delete or overwrite an existing checkout'
    destination.mkdir(parents=True)
    copied = []
    for name in files:
        if (name.startswith('src/') and not name.startswith('src/KingdomGeneral/Assets/')) or name.startswith(('tests/', '.github/')) or name in {
            'LICENSE', '.gitattributes', 'scripts/generate_card_catalog.py', 'scripts/sync_dialogue_catalog.py',
            'docs/design/general-cards.json', 'docs/design/general-cards.csv', 'scripts/Build-General.ps1',
            'scripts/audit_localizations.py', 'docs/localization/english-name-sources.json'}:
            target = destination / name
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(ROOT / name, target)
            copied.append(name)
    def put(name, text):
        p = destination / name
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding='utf-8', newline='\n')
    put('README.md', PUBLIC_README)
    put('AGENTS.md', PUBLIC_AGENT)
    put('docs/DEVELOPMENT.md', PUBLIC_DEV)
    put('NOTICE.md', '# 来源与许可范围\n\nCopyright (c) 2026 KingdomGeneral contributors\n\n本项目为非营利同人项目，不用于商业盈利。MIT 允许商业使用受许可代码。\n\n原创代码、脚本、测试及原创文档使用MIT，保留LICENSE声明。王国保卫战与杀戮尖塔2的角色、名称、引用文本和其他第三方内容不纳入代码许可；本项目为非官方同人创作。\n\n本副本不提供图片、动画、音频、游戏或BaseLib程序集，不宣称已取得原作媒体公开再分发授权。`asset-manifest.json`用于维护者核对另外准备的素材，不含媒体内容，也不授予素材许可。生成或编辑的美术同样从此次候选副本排除。\n')
    overview = (ROOT / 'docs/将军角色设计总览.md').read_text(encoding='utf-8')
    dialogue = overview[overview.index('## 先古之民与建筑师专属对话'):overview.index('### 取材与已核对资料')]
    cards = overview[overview.index('## 完整卡牌'):overview.index('<!-- CARDS:END -->') + len('<!-- CARDS:END -->')]
    put('docs/将军角色设计总览.md', f'# 将军角色设计总览\n\n此为v{VERSION}公开源码候选的玩法与牌表摘录，不含私有素材档案或完整旧开发历史。原创代码采用MIT，第三方内容另行处理。角色起始75生命、99金币，4打击＋4防御＋建设阵地＋杰拉尔德。98种卡牌：87常规、4基础、5多人、2先古。\n\n' + dialogue + '\n### 本地化与触发\n\n对白目录由sync_dialogue_catalog.py核对，原作引用不因代码许可重新授权。\n\n' + cards + '\n')
    put('scripts/check_private_assets.py', ASSET_HELPER)
    put('scripts/restore_private_assets.py', RESTORE_HELPER)
    put('.gitignore', '.work/\nartifacts/\n**/bin/\n**/obj/\n__pycache__/\n*.py[cod]\n.env\n.env.*\n!.env.example\n*.key\n*.pem\n*.pfx\n*.p12\n*.dll\n*.pdb\n*.exe\n*.pck\n.vs/\n.idea/\n/src/KingdomGeneral/Assets/\n')
    required = [{key: item[key] for key in ('path', 'bytes', 'sha256')} for item in assets if item['runtimeRequired']]
    write_json(destination / 'asset-manifest.json', {'schemaVersion': 1, 'gameModVersion': VERSION,
        'mediaIncluded': False, 'files': required})
    project = destination / 'src/KingdomGeneral/KingdomGeneral.csproj'
    text = project.read_text(encoding='utf-8')
    text = text.replace('</Project>', '  <Target Name="ValidatePrivateAssets" BeforeTargets="PrepareForBuild">\n    <Exec Command="python &quot;$(MSBuildProjectDirectory)/../../scripts/check_private_assets.py&quot;" />\n  </Target>\n</Project>')
    project.write_text(text, encoding='utf-8')
    build = destination / 'scripts/Build-General.ps1'
    text = build.read_text(encoding='utf-8')
    text = text.replace('& python (Join-Path $PSScriptRoot \'generate_card_catalog.py\') --check',
        '& python (Join-Path $PSScriptRoot \'check_private_assets.py\')\nif ($LASTEXITCODE -ne 0) { throw \'Private assets are required; see README.\' }\n& python (Join-Path $PSScriptRoot \'generate_card_catalog.py\') --check')
    build.write_text(text, encoding='utf-8')
    # Existing templates contain private-workspace links; public templates are intentionally small.
    put('.github/PULL_REQUEST_TEMPLATE.md', '## 改动\n\n说明问题、行为变化、验证及三份文档同步位置。不要提交私有媒体或游戏程序集。\n')
    # Keep source code byte-identical; exported docs and manifests use no personal Windows home path.
    found = []
    for p in destination.rglob('*'):
        if p.is_file():
            content = p.read_bytes()
            found += scan(content, p.relative_to(destination).as_posix())
            if re.search(rb'[A-Za-z]:[/\\]+Users[/\\]+[^/\\\s"\x27]+', content):
                raise AssertionError('Personal home path in candidate: ' + p.relative_to(destination).as_posix())
            assert p.suffix.lower() not in MEDIA | {'.zip', '.dll', '.pck', '.exe', '.pdb'}
    assert not found, 'Candidate has credential-pattern matches; review redacted report before proceeding'
    return {'files': sum(p.is_file() for p in destination.rglob('*')), 'bytes': sum(p.stat().st_size for p in destination.rglob('*') if p.is_file()),
            'initiallyCopiedFiles': len(copied), 'requiredPrivateAssets': len(required), 'patternFindings': found,
            'mediaIncluded': False, 'oldHistoryIncluded': False, 'gameBuildTested': False}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    files = [name for name in git('ls-files', '-z').decode('utf-8').split('\0') if name]
    head = git('rev-parse', 'HEAD').decode().strip()
    history = audit_history()
    assets = asset_inventory(files)
    audit_path = ROOT / '.work/public-preparation/history-audit.json'
    write_json(audit_path, history)
    if history['patternFindings']:
        raise SystemExit('History scan has matches. Review redacted .work report; no candidate exported.')
    candidate = export_candidate(args.output, files, assets)
    report = {'modVersion': VERSION, 'baselineCommit': head, 'status': 'local-source-candidate-awaiting-review',
              'assetGroups': dict(Counter(item['group'] for item in assets)),
              'assetCategories': dict(Counter(item['category'] for item in assets)),
              'assetFiles': len(assets), 'assetBytes': sum(item['bytes'] for item in assets),
              'history': history, 'candidate': candidate, 'assets': assets,
              'existingRefsRewritten': False, 'visibilityChanged': False, 'gameRebuilt': False,
              'gameRedeployed': False, 'existingReleaseDraftPublished': False}
    report['userConfirmedAssetNotes'] = {
        'confirmedAt': '2026-10-22',
        'majorityCardPortraits': 'Extracted from original games; not original Mod artwork',
        '6元3士兵': 'Collage of original game screenshots',
        '王国防空战': 'Collage of original game screenshots',
        '天意宝石': 'Third-party image found online; user no longer remembers original post. Author, URL and redistribution permission unknown',
        '别再点羊了': 'User confirms collage of in-game screenshots',
        '双英雄模式': 'FL screenshot collage; user attributes source to Tieba account 流辉一枪349, corroborated by indexed creator video. Exact installed version, upstream contributors and media permission unverified',
        'otherFiveUserImages': 'User believes these are game images. Visual review sees 2 gameplay/UI screenshots and 3 comic captures; exact original bindings not independently matched.',
    }
    write_json(ROOT / '.work/public-preparation/source-report.json', report)
    print(json.dumps({key: report[key] for key in ('status', 'assetFiles', 'assetCategories', 'candidate')}, ensure_ascii=False))

if __name__ == '__main__':
    main()
