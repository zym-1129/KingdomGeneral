"""Package pinned, accepted binaries without rebuilding or installing anything."""
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
SPEC = ROOT / 'docs/releases/v0.13.43.json'


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def main():
    spec = json.loads(SPEC.read_text('utf8'))
    tag = subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
                                   'rev-list', '-n', '1', spec['acceptedTag']], cwd=ROOT).decode().strip()
    if tag != spec['acceptedCommit']:
        raise ValueError('Accepted tag changed; refuse to package a different baseline')
    source = ROOT / 'artifacts/KingdomGeneral'
    if sorted(p.name for p in source.iterdir()) != ['KingdomGeneral.dll', 'KingdomGeneral.json']:
        raise ValueError('Runtime package must contain exactly the two accepted files')
    payload = {}
    for entry in spec['runtimeFiles']:
        raw = (source / entry['file']).read_bytes()
        if sha(raw) != entry['sha256'] or len(raw) != entry['bytes']:
            raise ValueError('Runtime file differs from user-tested bytes: ' + entry['file'])
        payload['KingdomGeneral/' + entry['file']] = raw
    manifest = json.loads(payload['KingdomGeneral/KingdomGeneral.json'].decode('utf-8-sig'))
    accepted_manifest = json.loads(subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
        'show', spec['acceptedTag'] + ':src/KingdomGeneral/KingdomGeneral.json'], cwd=ROOT).decode('utf-8-sig'))
    if manifest != accepted_manifest or manifest['version'] != spec['version'] or manifest['has_pck']:
        raise ValueError('Manifest does not match accepted version')
    readme = (ROOT / 'docs/releases/PLAYTEST_README_ZH.txt').read_text('utf-8-sig').replace('\r\n', '\n')
    payload['安装与试玩说明.txt'] = b'\xef\xbb\xbf' + readme.replace('\n', '\r\n').encode('utf8')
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
    result = dict(version=spec['version'], acceptedTag=spec['acceptedTag'], acceptedCommit=tag,
        archive=target.name, bytes=len(raw_zip), sha256=checksum, files=[dict(file=name, bytes=len(raw),
        sha256=sha(raw)) for name, raw in sorted(payload.items())], crcVerified=True,
        runtimeMatchesAcceptedBytes=True, rebuilt=False, deployed=False, dependencyBundled=False)
    (out / 'KingdomGeneral-v0.13.43-package-check.json').write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({k: result[k] for k in ['version', 'archive', 'bytes', 'sha256',
        'crcVerified', 'runtimeMatchesAcceptedBytes', 'rebuilt', 'deployed']}))


if __name__ == '__main__':
    main()
