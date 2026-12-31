"""Stage verified bytes for the existing official Steam Workshop item.

Never builds, deploys, publishes, changes credentials, or accepts agreements.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
ITEM = '3824434334'


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=ROOT/'artifacts/steam-workshop/KingdomGeneral')
    args = parser.parse_args()
    destination = args.output.resolve()
    assert destination.is_relative_to((ROOT/'artifacts/steam-workshop').resolve()) and not destination.is_symlink()
    manifest = json.loads((ROOT/'artifacts/KingdomGeneral/KingdomGeneral.json').read_text('utf-8-sig'))
    version = manifest['version']
    release_spec = ROOT/f'docs/releases/v{version}-playtest.json'
    spec = json.loads(release_spec.read_text('utf-8')) if release_spec.exists() else {}
    if spec.get('releaseTag'):
        tag = spec['releaseTag']
        assert tag == 'v'+version and spec['status'] == 'maintenance-tested'
        assert subprocess.check_output(['git','rev-parse',tag+'^{}'], cwd=ROOT).decode().strip() == spec['releaseCommit']
        accepted = json.loads(subprocess.check_output(['git','show',tag+':docs/reference/maintenance-'+tag+'.json'], cwd=ROOT))
        assert accepted['version'] == version and accepted['fullSmokePassed']
        assert accepted['runtimeFiles'] == spec['runtimeFiles'] and spec['packageVerification']['runtimeMatchesPinnedBytes']
        package = spec['packageVerification']
        assert package['releaseCommit'] == spec['releaseCommit'] and package['diskExtractionVerified']
        assert sha((ROOT/'artifacts/releases'/spec['archive']).read_bytes()) == package['sha256']
        commit, date = spec['releaseCommit'], accepted['date']
    else:
        accepted = json.loads((ROOT/f'docs/reference/acceptance-v{version}.json').read_text('utf-8'))
        assert accepted['version'] == version and accepted['gameAcceptance']['confirmed']
        commit, date = accepted['implementationCommit'], accepted['gameAcceptance']['date']
    pinned_manifest = json.loads(subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
        'show', commit+':src/KingdomGeneral/KingdomGeneral.json'], cwd=ROOT).decode('utf-8-sig'))
    assert manifest == pinned_manifest
    assert manifest['id'] == 'KingdomGeneral' and manifest['has_dll'] and not manifest['has_pck']
    config = json.loads((ROOT/'docs/releases/workshop.json').read_text('utf-8'))
    description = (ROOT/'docs/releases/WORKSHOP_DESCRIPTION_ZH.txt').read_text('utf-8')
    note = (ROOT/f'docs/releases/WORKSHOP_CHANGELOG_v{version}_ZH.txt').read_text('utf-8')
    assert config['description'] == description and config['changeNote'] == note
    assert config['dependencies'] == [3737335127] and config['visibility'] == 'public'
    assert '大部分内容由AI辅助生成和制作' in description and '不用于商业盈利' in description
    assert 'MIT' in description and 'PolyForm' not in description and ('v'+version) in note
    assert len(config['title'].encode('utf-8')) < 129
    preview = ROOT/'docs/art/general/avatars/general-small-avatar-v01.png'
    assert preview.stat().st_size < 1_000_000
    content = destination/'content'
    assert (destination/'mod_id.txt').read_text('utf-8-sig').strip() == ITEM, 'Existing item ID must be preserved'
    assert content.is_dir() and not content.is_symlink()
    allowed = {'KingdomGeneral.dll', 'KingdomGeneral.json', 'LICENSE', 'NOTICE.md'}
    assert {p.name for p in content.iterdir()} == allowed
    current_version = json.loads((content/'KingdomGeneral.json').read_text('utf-8-sig'))['version']
    previous = json.loads((ROOT/f'docs/reference/steam-workshop-v{current_version}.json').read_text('utf-8'))
    # Check ownership of every old file before changing any staging bytes.
    for item in previous['contentFiles']:
        assert sha((content/item['file']).read_bytes()) == item['sha256'], item['file']
    payload = {}
    for item in accepted['runtimeFiles']:
        raw = (ROOT/'artifacts/KingdomGeneral'/item['file']).read_bytes()
        assert len(raw) == item['bytes'] and sha(raw) == item['sha256']
        payload[item['file']] = raw
    payload.update({'LICENSE': (ROOT/'LICENSE').read_bytes(), 'NOTICE.md': (ROOT/'docs/releases/WORKSHOP_NOTICE.md').read_bytes()})
    assert set(payload) == allowed
    report = ROOT/f'docs/reference/steam-workshop-v{version}.json'
    assert not report.exists(), 'Preserve existing upload record; inspect it before retrying or restaging'
    for name, raw in payload.items():
        assert not (content/name).is_symlink()
        (content/name).write_bytes(raw)
    (destination/'image.png').write_bytes(preview.read_bytes())
    (destination/'workshop.json').write_bytes((ROOT/'docs/releases/workshop.json').read_bytes())
    result = dict(version=version, status='prepared-not-uploaded', workspace=destination.relative_to(ROOT).as_posix(),
        uploader='megacrit/sts2-mod-uploader v0.2.0', itemId=ITEM,
        itemUrl='https://steamcommunity.com/sharedfiles/filedetails/?id='+ITEM,
        title=config['title'], visibilityRequested=config['visibility'], dependencyIds=config['dependencies'], tags=config['tags'],
        runtimeFiles=accepted['runtimeFiles'], previewSource=preview.relative_to(ROOT).as_posix(), previewBytes=preview.stat().st_size,
        previewSha256=sha(preview.read_bytes()), descriptionSha256=sha(description.encode('utf-8')), changeNoteSha256=sha(note.encode('utf-8')),
        changeNoteFile=f'docs/releases/WORKSHOP_CHANGELOG_v{version}_ZH.txt',
        contentFiles=[dict(file=n, bytes=len(raw), sha256=sha(raw)) for n,raw in sorted(payload.items())],
        aiDisclosure=True, noncommercialDisclosure=True, published=False, date=date,
        thirdPartyMediaAuthorizationResolved=False, rebuilt=False, redeployed=False,
        previousVersion=current_version, existingItemIdPreserved=True, gameTestedAfterSubscription=False)
    report.write_text(json.dumps(result, ensure_ascii=False, indent=2)+'\n','utf-8')
    print(json.dumps(dict(version=version, files=len(payload), itemId=ITEM, status=result['status'])))


if __name__ == '__main__':
    main()
