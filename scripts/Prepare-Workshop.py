"""Prepare verified, already-tested Mod bytes for Mega Crit's official uploader.

Does not build, deploy, publish, accept agreements, or change an existing item ID.
"""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]


def sha(data):
    return hashlib.sha256(data).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=ROOT/'artifacts/steam-workshop/KingdomGeneral')
    args = parser.parse_args()
    destination = args.output.resolve()
    assert destination.is_relative_to((ROOT/'artifacts/steam-workshop').resolve())
    assert not destination.is_symlink()
    report = ROOT/'docs/reference/steam-workshop-v0.16.3.json'
    # Stop before touching staging files if an upload has already started.
    if report.exists():
        existing = json.loads(report.read_text(encoding='utf-8'))
        assert existing.get('status') == 'prepared-not-uploaded', 'Remote status already recorded; preserve it and use the existing item ID'
    spec = json.loads((ROOT/'docs/releases/v0.16.3.json').read_text(encoding='utf-8'))
    tag = subprocess.check_output(['git', 'rev-parse', spec['acceptedTag']+'^{}'], cwd=ROOT, text=True).strip()
    assert tag == spec['acceptedCommit']
    archive = ROOT/'artifacts/releases'/spec['archive']
    assert sha(archive.read_bytes()) == spec['packageVerification']['sha256']
    config = json.loads((ROOT/'docs/releases/workshop.json').read_text(encoding='utf-8'))
    description = (ROOT/'docs/releases/WORKSHOP_DESCRIPTION_ZH.txt').read_text(encoding='utf-8')
    assert config['description'] == description
    assert config['dependencies'] == [3737335127]
    assert config['visibility'] == 'public'
    assert '大部分内容由AI辅助生成和制作' in description and '不用于商业盈利' in description
    assert '修改版和二次创作也不得用于商业盈利' in description
    assert len(config['title'].encode('utf-8')) < 129
    preview = ROOT/'docs/art/general/avatars/general-small-avatar-v01.png'
    assert preview.stat().st_size < 1_000_000
    content = destination/'content'
    content.mkdir(parents=True, exist_ok=True)
    for path in [content, destination/'image.png', destination/'workshop.json']:
        assert not path.is_symlink()
    runtime = []
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        for item in spec['runtimeFiles']:
            data = z.read('KingdomGeneral/'+item['file'])
            assert len(data) == item['bytes'] and sha(data) == item['sha256']
            target = content/item['file']
            assert not target.is_symlink()
            if target.exists():
                assert target.read_bytes() == data, 'Refusing to replace changed runtime file'
            else:
                target.write_bytes(data)
            runtime.append(item)
    for src, dst in [(ROOT/'LICENSE', content/'LICENSE'),
                     (ROOT/'docs/releases/WORKSHOP_NOTICE.md', content/'NOTICE.md'),
                     (preview, destination/'image.png'),
                     (ROOT/'docs/releases/workshop.json', destination/'workshop.json')]:
        assert not dst.is_symlink()
        shutil.copyfile(src, dst)
    assert {p.name for p in content.iterdir()} == {'KingdomGeneral.dll', 'KingdomGeneral.json', 'LICENSE', 'NOTICE.md'}
    assert (content/'LICENSE').read_bytes() == (ROOT/'LICENSE').read_bytes()
    manifest = json.loads((content/'KingdomGeneral.json').read_text(encoding='utf-8'))
    assert manifest['id'] == 'KingdomGeneral' and manifest['version'] == '0.16.3'
    assert manifest['has_dll'] and not manifest['has_pck']
    result = dict(version='0.16.3', status='prepared-not-uploaded', workspace=destination.relative_to(ROOT).as_posix(),
                  uploader='megacrit/sts2-mod-uploader v0.2.0', title=config['title'], visibilityRequested=config['visibility'],
                  dependencyIds=config['dependencies'], tags=config['tags'], runtimeFiles=runtime,
                  previewSource=preview.relative_to(ROOT).as_posix(), previewBytes=preview.stat().st_size,
                  previewSha256=sha(preview.read_bytes()), descriptionSha256=sha(description.encode('utf-8')),
                  contentFiles=[dict(file=p.name, bytes=p.stat().st_size, sha256=sha(p.read_bytes()))
                                for p in sorted(content.iterdir())],
                  aiDisclosure=True, noncommercialDisclosure=True, published=False,
                  thirdPartyMediaAuthorizationResolved=False, rebuilt=False, redeployed=False,
                  sourceZipUnchanged=True, acceptedTagUnchanged=True)
    report.write_text(json.dumps(result, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    print(json.dumps(result, ensure_ascii=False))


if __name__ == '__main__':
    main()
