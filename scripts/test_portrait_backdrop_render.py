"""Native, isolated red/green fixture for transparent art leaking card highlight.

Uses the installed engine with a project-local minimal PCK, never the game
project, game mods, or player saves. No source image is edited. --before-only
is a deliberately failing reproduction. This is not a full in-game NCard test.
"""
import argparse
import hashlib
import json
import re
import struct
import subprocess
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]


def read_pck(path, wanted):
    with path.open('rb') as stream:
        assert struct.unpack('<II', stream.read(8)) == (0x43504447, 3)
        stream.seek(24)
        base, directory = struct.unpack('<QQ', stream.read(16))
        stream.seek(directory)
        for _ in range(struct.unpack('<I', stream.read(4))[0]):
            length = struct.unpack('<I', stream.read(4))[0]
            name = stream.read(length).rstrip(b'\0').decode()
            offset, size = struct.unpack('<QQ', stream.read(16))
            digest, flags = stream.read(16), struct.unpack('<I', stream.read(4))[0]
            if name == wanted:
                assert flags == 0
                stream.seek(base+offset)
                raw = stream.read(size)
                assert hashlib.md5(raw).digest() == digest
                return raw
    raise ValueError(wanted)


def pack(files):
    header = struct.pack('<IIIIIIQ', 0x43504447, 2, 4, 5, 1, 0, 0)+bytes(64)+struct.pack('<I', len(files))
    names = {name: ('res://'+name).encode() for name in files}
    names = {name: raw+bytes((-len(raw)) % 4 or 4) for name, raw in names.items()}
    size = len(header)+sum(4+len(name)+36 for name in names.values())
    offset = (size+15)//16*16
    entries, payload = [], bytearray()
    for name, raw in files.items():
        key = names[name]
        entries.append(struct.pack('<I', len(key))+key+struct.pack('<QQ', offset, len(raw))
                       +hashlib.md5(raw).digest()+struct.pack('<I', 0))
        pad = (-len(raw)) % 16
        payload += raw+bytes(pad)
        offset += len(raw)+pad
    index = header+b''.join(entries)
    return index+bytes((-len(index)) % 16)+payload


def main(game, before_only):
    directory = ROOT/'.work/portrait-backdrop-render-check'
    directory.mkdir(parents=True, exist_ok=True)
    scene_raw = read_pck(game/'SlayTheSpire2.pck', 'scenes/cards/card.tscn')
    scene = scene_raw.decode()
    assert scene.index('[node name="Highlight"') < scene.index('[node name="PortraitCanvasGroup"') < scene.index('[node name="Portrait"')
    section = scene.split('[node name="Highlight"', 1)[1].split('[node ', 1)[0]
    rgba = re.search(r'modulate = Color\(([^)]+)\)', section)[1]
    channels = [float(s) for s in rgba.split(',')]
    highlight = ''.join(f'{round(c*255):02x}' for c in channels)
    code = (ROOT/'src/KingdomGeneral/Mechanics/GeneralTechnologyPortraits.cs').read_text(encoding='utf-8')
    config = {'highlight': highlight, 'backdrop_name': re.search(r'BackdropName = "([^"]+)"', code)[1],
              'backdrop': re.search(r'Color = new Color\("([^"]+)"\)', code)[1], 'output': directory.as_posix()}
    assert 'ShowBehindParent = true' in code and 'Control.LayoutPreset.FullRect' in code
    art = ROOT/'src/KingdomGeneral/Assets/TechnologyPortraits/GENERAL_FIELD_SUPPLIES.png'
    assert Image.open(art).convert('RGBA').getchannel('A').getextrema()[0] == 0
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="Portrait backdrop probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
             '.godot/global_script_class_cache.cfg': b'list=[]\n',
             'probe.gd': (ROOT/'tests/native/portrait_backdrop_probe.gd').read_bytes(),
             'config.json': json.dumps(config).encode(), 'art.png': art.read_bytes()}
    target = directory/'probe.pck'
    target.write_bytes(pack(files))
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow = 0  # Hidden; this fixture never requires user interaction.
    modes = ['before'] if before_only else ['before', 'after']
    for mode in modes:
        log = directory/(mode+'.log')
        args = [str(game/'SlayTheSpire2.exe'), '--main-pack', str(target), '--script', 'res://probe.gd',
                '--rendering-method', 'gl_compatibility', '--resolution', '270x210', '--position', '-2000,-2000',
                '--disable-crash-handler', '--log-file', str(log)]
        if mode == 'after': args += ['--', '--backdrop']
        completed = subprocess.run(args, startupinfo=startup, timeout=15, capture_output=True)
        text = log.read_text(encoding='utf-8')
        assert f'PORTRAIT_PROBE {mode}' in text and 'SCRIPT ERROR' not in text, text
        assert completed.returncode == (1 if mode == 'before' else 0), text
        print(next(line for line in text.splitlines() if line.startswith('PORTRAIT_PROBE')))
    if before_only: raise SystemExit(1)
    before, after = [Image.open(directory/(mode+'.png')).convert('RGBA') for mode in modes]
    assert before.getpixel((11, 11))[1] > 200 and after.getpixel((11, 11)) == (*bytes.fromhex(config['backdrop']), 255)
    assert before.getpixel((1, 1)) == after.getpixel((1, 1)), 'Exterior highlight changed'
    result = {'native_focused_repro': True, 'before_fails': True, 'after_passes': True,
              'exterior_highlight_unchanged': True, 'scene_sha256': hashlib.sha256(scene_raw).hexdigest(),
              'original_png_sha256': hashlib.sha256(art.read_bytes()).hexdigest(), 'full_game_ui_tested': False}
    (directory/'result.json').write_text(json.dumps(result, indent=2)+'\n')
    print(json.dumps(result))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--game', type=Path, default=Path('D:/steam/steamapps/common/Slay the Spire 2'))
    parser.add_argument('--before-only', action='store_true')
    args = parser.parse_args()
    main(args.game, args.before_only)
