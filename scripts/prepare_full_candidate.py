"""Stage a fresh local full-source/media candidate for scope review; never publish or deploy.
Run audit_public_assets.py and prepare_public_source.py first.
"""
import argparse,importlib.util,json,re,subprocess,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('publicprep',ROOT/'scripts/prepare_public_source.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
report_path=ROOT/'docs/reference/public-preparation-2026-10-22.json'
r=json.loads(report_path.read_text(encoding='utf-8'))
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--output',type=Path,required=True,help='Fresh directory under artifacts/public-source; existing folders are never overwritten')
args=parser.parse_args()
destination=args.output.resolve()
files=[p for p in m.git('ls-files','-z').decode('utf-8').split('\0') if p]
m.export_candidate(destination,files,r['assets'])
def put(name,text):
 (destination/name).write_text(text,encoding='utf-8',newline='\n')
def run(args):
 p=subprocess.run(args,cwd=destination,capture_output=True,text=True,encoding='utf-8')
 assert p.returncode==0,(p.stdout,p.stderr)
run([sys.executable,'scripts/restore_private_assets.py','--from-project',str(ROOT)])
put('.gitignore',(destination/'.gitignore').read_text(encoding='utf-8').replace('/src/KingdomGeneral/Assets/\n',''))
put('README.md','''# KingdomGeneral · 王国保卫战：将军

《杀戮尖塔2》新增将军角色，灵感来自《王国保卫战》。机制包括英雄驻场、防御塔建设、士兵召集与冷却法术。

## 完整Mod本地候选：尚未公开

此副本包含当前C#代码、中文本地化、98牌正式数据、测试源码及461份构建运行素材输入。旧开发历史、参考漫画、废弃草稿、原始大型素材库、个人主目录路径和游戏/BaseLib程序集均不包含。原私有项目和v0.16.3验收历史继续保留。

用户希望公开完整Mod与素材；当前仍在核对发布范围。本副本尚未上传或公开，不宣称全部媒体已获再分发授权。与它对应的已测试玩包仍保存在私有仓库的草稿中。

## 本地构建

需要.NET SDK 9、Python 3、Windows Steam游戏v0.111.0 public-beta（Build24724944）及BaseLib 3.4.7。BaseLib为唯一正式前置，单独安装。

```powershell
pwsh -File scripts/Build-General.ps1 -GameDirectory "你的游戏目录" -BaseLibDirectory "你的BaseLib目录"
```

脚本先核对461份素材、98牌及21段对白，再编译。输出artifacts/KingdomGeneral中的DLL和清单，不自动部署、不复制游戏或依赖DLL。若资源被移动，可通过asset-manifest及恢复工具从已有私有项目核对恢复；不联网下载。测试源码部分依赖维护者环境与私有证据，构建/源码检查不能替代游戏验收。

## 内容与许可

本项目为非营利同人项目，不用于商业盈利。适用代码的修改版和二次创作同样不得用于商业盈利；具体条件以LICENSE为准。分发时保留条款及Required Notice，旧版已授出的MIT权利不追溯撤销。

98牌、18种英雄Power、四系塔及12种IV分支、8种士兵、6件遗物、3种药水与2个事件。见[设计总览](docs/将军角色设计总览.md)和[开发说明](docs/DEVELOPMENT.md)。

有权许可的原创代码使用[PolyForm Noncommercial License 1.0.0](LICENSE)；第三方媒体、角色、引用文本等不纳入代码许可，见[NOTICE](NOTICE.md)。卡图逐项来源见[ASSET_CREDITS](ASSET_CREDITS.md)，资源路径与SHA256见asset-manifest.json；未知来源与许可不作推定。
''')
put('AGENTS.md','''# 完整Mod候选工作规则

先读docs/DEVELOPMENT.md与docs/将军角色设计总览.md。每次改动须找到AGENTS、开发说明和设计总览对应原条目同步，保存后回读、查看diff并执行适用检查；不以追加修订章节代替原条目。

当前原创代码许可为PolyForm Noncommercial 1.0.0；项目及其适用修改版和二创不用于商业盈利。本目录含461份实际运行输入，目标为公开完整Mod，当前发布范围未确认、不连接远程。来源记录、用户提供文件和非商业代码许可不能代替第三方媒体的许可；公开前按用户选择和现有证据核对。不得擅自公开、强推或导入原私有历史，不把本次源码导入当成新的游戏验收标签。

保留运行素材并核对asset-manifest，不加入参考大图集、废弃稿、个人路径、玩家存档、凭据或游戏/依赖DLL。不修改游戏本体、其他Mod或现装版本，不自动部署。
''')
put('docs/DEVELOPMENT.md','''# 完整Mod公开候选开发说明

当前原创代码许可为PolyForm Noncommercial 1.0.0；项目及其适用修改版和二创不用于商业盈利。此为含461份运行输入的本地源码候选，目标为公开完整Mod，当前仍在核对媒体发布范围；旧私有历史、参考档案和废弃稿不包含。原v0.16.3验收标签、试玩包和部署另行保留。

构建脚本及项目目标先核对asset-manifest，然后核对98牌和21段对白目录，再引用本机游戏与BaseLib编译。素材缺失明确停止；恢复工具先验证全部输入，拒绝修改覆盖、符号链接和越界路径，不下载素材。输出不捆绑游戏或依赖DLL。

描述遵循原版：不写自身费用、升级说明或重复自动词条，多段次数用阿拉伯数字，治疗用“回复”，能量用原版图标格式，只有变化部分标绿。正式数据和完整牌表见总览。

测试源码部分依赖真实Godot、原作环境或私有验证证据，不能称所有测试在公开克隆可直接运行。候选构建和目录核对不替代游戏、联机、读档及长期平衡验收。来源见ASSET_CREDITS.md；原作提取、生成/编辑与网上图片分别记录，不统一套用代码许可。
''')
notice=(ROOT/'NOTICE.md').read_text(encoding='utf-8').split('## 当前发布准备范围')[0]
notice+='''## 当前完整候选范围

461份实际运行输入已装入本地候选，尚未公开；原作参考大图集、漫画及废弃稿不包含。ASSET_CREDITS.md逐项列98张卡图来源，asset-manifest列全部输入哈希。

大部分卡图来自原作；6元3士兵与王国防空战为原作画面拼接。天意宝石来自网上，图中有贴吧 @皇家守卫军吧水印，用户已确认不记得原帖；作者、原始URL及许可未知。其他用户提供图片的底图来源未确认者同样标记。来源或水印不构成授权证明。

本地候选及已测试玩包尚未由本记录认定为已获全部媒体发布授权；此文件不替第三方授予权利。生成/编辑的美术与原作提取媒体也不因同仓而自动适用代码许可。
'''
notice=notice.replace('(docs/reference/license-noncommercial-2026-10-22.json)','(license-selection.json)')
put('NOTICE.md',notice)
put('license-selection.json',(ROOT/'docs/reference/license-noncommercial-2026-10-22.json').read_text(encoding='utf-8'))
put('ASSET_CREDITS.md',(ROOT/'docs/PUBLIC_CARD_ART.md').read_text(encoding='utf-8').replace('(reference/public-card-art-sources-2026-10-22.json)','(card-art-sources.json)'))
put('card-art-sources.json',(ROOT/'docs/reference/public-card-art-sources-2026-10-22.json').read_text(encoding='utf-8'))
manifest=json.loads((destination/'asset-manifest.json').read_text(encoding='utf-8'))
manifest.update({'mediaIncluded':True,'publicationStatus':'local-candidate-scope-under-review','codeLicense':'PolyForm-Noncommercial-1.0.0; third-party content excluded'})
put('asset-manifest.json',json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
for script in ['generate_card_catalog.py','sync_dialogue_catalog.py']:
 run([sys.executable,'scripts/'+script,'--check'])
run([sys.executable,'scripts/check_private_assets.py'])
for p in destination.rglob('*'):
 if p.is_file() and p.suffix in {'.json','.md','.cs','.py','.ps1','.csproj'}:
  data=p.read_bytes()
  assert not m.scan(data,p.relative_to(destination).as_posix())
  assert not re.search(rb'[A-Za-z]:[/\\]+Users[/\\]+[^/\\\s"\x27]+',data)
r['status']='full-mod-and-media-scope-under-review'
r['userPublicationChoice']='Full playable Mod and media desired; continue scope verification before publishing. Asset-free candidate retained as fallback only.'
r['fullCandidate']={'directory':destination.relative_to(ROOT).as_posix(),'files':sum(p.is_file() for p in destination.rglob('*')),'bytes':sum(p.stat().st_size for p in destination.rglob('*') if p.is_file()),'runtimeAssetFiles':461,'sourceAndDialogueChecksPassed':True,'allRuntimeAssetHashesMatch':True,'permissionScopeConfirmed':False,'published':False}
r['remainingDecisions']=['Determine scope for original media, screenshot collages, generated character-reference art and externally supplied images.','Internet/user-image author, source and permission remain unknown where noted.','Plan history migration if publishing under the existing repository address.']
m.write_json(report_path,r)
print(json.dumps(r['fullCandidate'],ensure_ascii=False))
