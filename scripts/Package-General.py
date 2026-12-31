"""Package pinned binaries; unaccepted playtests require an explicit opt-in."""
import argparse
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version']
SPEC = ROOT / f'docs/releases/v{VERSION}-playtest.json'


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--spec', type=Path, default=SPEC)
    parser.add_argument('--allow-unaccepted', action='store_true')
    args = parser.parse_args()
    spec_path = args.spec.resolve()
    if spec_path.parent != SPEC.parent:
        raise ValueError('Release spec must be inside docs/releases')
    spec = json.loads(spec_path.read_text('utf8'))
    accepted = spec.get('acceptedTag') is not None
    tag = None
    release_tag = spec.get('releaseTag')
    if release_tag:
        if accepted or release_tag != 'v' + spec['version'] or spec['status'] != 'maintenance-tested':
            raise ValueError('Invalid maintenance tag')
        tag = subprocess.check_output(['git', 'rev-parse', release_tag+'^{}'], cwd=ROOT).decode().strip()
        pinned = json.loads(subprocess.check_output(['git', 'show', release_tag +
            ':docs/reference/maintenance-' + release_tag + '.json'], cwd=ROOT))
        if tag != spec['releaseCommit'] or not pinned['fullSmokePassed'] or pinned['runtimeFiles'] != spec['runtimeFiles']:
            raise ValueError('Maintenance release differs from tested build')
    elif accepted:
        tag = subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
                                       'rev-list', '-n', '1', spec['acceptedTag']], cwd=ROOT).decode().strip()
        if tag != spec['acceptedCommit']:
            raise ValueError('Accepted tag changed; refuse to package a different baseline')
    elif not args.allow_unaccepted or spec.get('status') != 'awaiting-user-test':
        raise ValueError('Unaccepted build requires --allow-unaccepted and awaiting-user-test status')
    source = ROOT / 'artifacts/KingdomGeneral'
    if sorted(p.name for p in source.iterdir()) != ['KingdomGeneral.dll', 'KingdomGeneral.json']:
        raise ValueError('Runtime package must contain exactly the two pinned files')
    payload = {}
    for entry in spec['runtimeFiles']:
        raw = (source / entry['file']).read_bytes()
        if sha(raw) != entry['sha256'] or len(raw) != entry['bytes']:
            raise ValueError('Runtime file differs from pinned bytes: ' + entry['file'])
        payload['KingdomGeneral/' + entry['file']] = raw
    manifest = json.loads(payload['KingdomGeneral/KingdomGeneral.json'].decode('utf-8-sig'))
    expected_manifest = json.loads(subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
        'show', (release_tag or spec['acceptedTag']) + ':src/KingdomGeneral/KingdomGeneral.json'], cwd=ROOT).decode('utf-8-sig')) if accepted or release_tag else json.loads(
            (ROOT / 'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8-sig'))
    if manifest != expected_manifest or manifest['version'] != spec['version'] or manifest['has_pck']:
        raise ValueError('Manifest does not match pinned version')
    readme_path = ROOT / spec.get('readme', 'docs/releases/PLAYTEST_README_ZH.txt')
    if readme_path.resolve().parent != SPEC.parent:
        raise ValueError('Playtest readme must be inside docs/releases')
    readme = readme_path.read_text('utf-8-sig').replace('\r\n', '\n')
    if not accepted and '待游戏验收' not in readme:
        raise ValueError('Unaccepted package must clearly identify its pending game-test status')
    payload['安装与试玩说明.txt'] = b'\xef\xbb\xbf' + readme.replace('\n', '\r\n').encode('utf8')
    if spec.get('includeLicenseAndNotice', False):
        if not (accepted or release_tag):
            raise ValueError('License and notice must be taken from an accepted tag')
        for name in ('LICENSE', 'NOTICE.md'):
            payload[name] = subprocess.check_output(
                ['git', 'show', (release_tag or spec['acceptedTag']) + ':' + name], cwd=ROOT)
    payload['SHA256SUMS.txt'] = ''.join(sha(raw) + '  ' + name + '\r\n'
        for name, raw in sorted(payload.items())).encode('utf8')
    buffer = io.BytesIO()
    with zipfile.ZipFile(buffer, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for name, raw in sorted(payload.items()):
            info = zipfile.ZipInfo(name, tuple(spec['zipTimestamp']))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            archive.writestr(info, raw, compresslevel=9)
    raw_zip = buffer.getvalue()
    # Reopen the archive and read every entry, checking CRC, exact names and bytes.
    with zipfile.ZipFile(io.BytesIO(raw_zip)) as archive:
        if archive.testzip() is not None or sorted(archive.namelist()) != sorted(payload):
            raise ValueError('Archive failed CRC/file-list verification')
        for name, raw in payload.items():
            path = PurePosixPath(name)
            if path.is_absolute() or '..' in path.parts or archive.read(name) != raw:
                raise ValueError('Unsafe path or changed payload: ' + name)
    out = ROOT / 'artifacts/releases'
    out.mkdir(parents=True, exist_ok=True)
    target = out / spec['archive']
    if target.exists() and target.read_bytes() != raw_zip:
        raise FileExistsError('Refusing to overwrite a different release archive: ' + str(target))
    target.write_bytes(raw_zip)
    checksum = sha(raw_zip)
    (out / (target.name + '.sha256')).write_text(checksum + '  ' + target.name + '\n', encoding='utf8')
    result = dict(version=spec['version'], acceptedTag=spec.get('acceptedTag'), acceptedCommit=tag if accepted else None,
        archive=target.name, bytes=len(raw_zip), sha256=checksum, files=[dict(file=name, bytes=len(raw),
        sha256=sha(raw)) for name, raw in sorted(payload.items())], crcVerified=True,
        runtimeMatchesAcceptedBytes=accepted, runtimeMatchesPinnedBytes=True,
        awaitingUserTest=not accepted, rebuilt=False, deployed=False, dependencyBundled=False)
    if release_tag:
        result.update(releaseTag=release_tag, releaseCommit=tag)
    (out / f"KingdomGeneral-v{spec['version']}-package-check.json").write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({k: result[k] for k in ['version', 'archive', 'bytes', 'sha256',
        'crcVerified', 'runtimeMatchesAcceptedBytes', 'rebuilt', 'deployed']}))


if __name__ == '__main__':
    main()
