"""Native red/green anchor regression for Kaiser Crab turning General and pets.

Loads real atlases and the production factory's Position/Offset choice into an
isolated engine project. Validates the installed SurroundedPower flip operation;
does not load the game project, mods or saves. This is not a full boss playtest.
"""
import hashlib
import json
from pathlib import Path
import subprocess

from test_portrait_backdrop_render import pack

ROOT = Path(__file__).resolve().parents[1]
GAME = Path('D:/steam/steamapps/common/Slay the Spire 2')


def factory_uses_offset(source, old, new):
    text = source.read_text('utf8')
    if old in text and new not in text:
        return False
    if new in text and old not in text:
        return True
    raise AssertionError('Unrecognized production anchor construction: ' + str(source))


def main():
    output = ROOT / '.work/general-facing-native'
    output.mkdir(parents=True, exist_ok=True)
    dll = GAME / 'data_sts2_windows_x86_64/sts2.dll'
    dll_sha = hashlib.sha256(dll.read_bytes()).hexdigest()
    cached = output / 'surrounded-source.json'
    if cached.exists() and json.loads(cached.read_text('utf8'))['dllSha256'] == dll_sha:
        native = json.loads(cached.read_text('utf8'))['source']
    else:
        native = subprocess.check_output([
            str(Path.home()/'.dotnet/tools/ilspycmd.exe'), '-t',
            'MegaCrit.Sts2.Core.Models.Powers.SurroundedPower', str(dll)],
            env={**__import__('os').environ, 'DOTNET_ROLL_FORWARD': 'Major'}).decode('utf-8-sig')
        cached.write_text(json.dumps(dict(dllSha256=dll_sha, source=native)), 'utf8')
    assert native.count('body.Scale *= new Vector2(-1f, 1f);') == 2
    assert 'GetCreatureNode(c)?.Body' in native and 'await UpdateDirection(hittableEnemies[0])' in native
    general = factory_uses_offset(ROOT/'src/KingdomGeneral/Mechanics/GeneralCharacterAnimations.cs',
        'Position = -new Vector2(pivot[0], pivot[1]) * Assets.DisplayScale',
        'Offset = -new Vector2(pivot[0], pivot[1])')
    soldiers = factory_uses_offset(ROOT/'src/KingdomGeneral/Mechanics/GeneralSoldierAnimations.cs',
        'Position = new Vector2(-a.Canvas[0] * a.Anchor[0], -a.Canvas[1] * (1f - a.Anchor[1])) * a.DisplayScale',
        'Offset = new Vector2(-a.Canvas[0] * a.Anchor[0], -a.Canvas[1] * (1f - a.Anchor[1]))')
    art = ROOT/'src/KingdomGeneral/Assets'
    character = json.loads((art/'CharacterAnimations/sources.json').read_text('utf8'))
    clip = character['entries'][0]
    entries = [dict(id='General', file='General.png', rect=clip['rects'][0],
                    pivot=clip['pivot'], scale=character['displayScale'], drawOffsetAnchor=general)]
    images = {'General.png': (art/'CharacterAnimations'/clip['file']).read_bytes()}
    for item in json.loads((art/'SoldierAnimations/sources.json').read_text('utf8'))['entries']:
        if item['id'] == 'HolyStrike':
            continue
        entries.append(dict(id=item['id'], file=item['file'],
            rect=item['frames'][item['animations']['idle']['indices'][0]]['rect'],
            pivot=[item['canvas'][0]*item['anchor'][0], item['canvas'][1]*(1-item['anchor'][1])],
            scale=item['displayScale'], drawOffsetAnchor=soldiers))
        images[item['file']] = (art/'SoldierAnimations'/item['file']).read_bytes()
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="General facing regression"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
        '.godot/global_script_class_cache.cfg': b'list=[]\n',
        'probe.gd': (ROOT/'tests/native/general_facing_probe.gd').read_bytes(),
        'config.json': json.dumps(dict(entries=entries, output=output.as_posix())).encode(), **images}
    target = output/'probe.pck'
    target.write_bytes(pack(files))
    log = output/'probe.log'
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow = 0
    proc = subprocess.run([str(GAME/'SlayTheSpire2.exe'), '--main-pack', str(target),
        '--script', 'res://probe.gd', '--rendering-method', 'gl_compatibility',
        '--resolution', '1920x1080', '--position', '-2400,-2000', '--audio-driver', 'Dummy',
        '--disable-crash-handler', '--log-file', str(log)], startupinfo=startup, capture_output=True, timeout=25)
    text = log.read_text('utf8')
    if 'SCRIPT ERROR' in text:
        raise AssertionError(text)
    line = next(line for line in text.splitlines() if line.startswith('GENERAL_FACING_PROBE '))
    result = json.loads(line.split(' ', 1)[1])
    result['installedDllSha256'] = dll_sha
    (output/'result.json').write_text(json.dumps(result, indent=2)+'\n', 'utf8')
    print(json.dumps(dict(checks=result['checks'], failures=len(result['failures']),
        firstFailure=result['failures'][:1], originalFlipVerified=True)))
    assert proc.returncode == 0 and not result['failures'], 'General/soldier ground anchors moved after native facing change'


if __name__ == '__main__':
    main()
