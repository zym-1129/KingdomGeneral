"""Installed Godot engine isolated frame playback; never runs the game project or modifies it."""
import json
import subprocess
from pathlib import Path
from PIL import Image, ImageChops
from test_portrait_backdrop_render import pack

ROOT = Path(__file__).resolve().parents[1]


def main():
    assets = ROOT / 'src/KingdomGeneral/Assets/CharacterAnimations'
    config = json.loads((assets/'sources.json').read_text(encoding='utf-8'))
    output = ROOT/'.work/general-character-animation-native'
    output.mkdir(parents=True, exist_ok=True)
    config['output'] = output.as_posix()
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="General animation isolated probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
             '.godot/global_script_class_cache.cfg': b'list=[]\n',
             'probe.gd': (ROOT/'tests/native/general_character_animation_probe.gd').read_bytes(),
             'config.json': json.dumps(config).encode()}
    files.update({c['file']: (assets/c['file']).read_bytes() for c in config['entries']})
    target = output/'probe.pck'
    target.write_bytes(pack(files))
    log = output/'probe.log'
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow = 0
    result = subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe',
                             '--main-pack', str(target), '--script', 'res://probe.gd', '--rendering-method',
                             'gl_compatibility', '--resolution', '1920x1080', '--position', '-2400,-2000',
                             '--audio-driver', 'Dummy', '--disable-crash-handler', '--log-file', str(log)],
                            startupinfo=startup, timeout=30, capture_output=True)
    text = log.read_text(encoding='utf-8')
    errors = [l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in
              ["Can't create shader cache folder", 'Failed to read the root certificate store'])]
    assert result.returncode == 0 and 'SCRIPT ERROR' not in text and not errors, text
    line = next(l for l in text.splitlines() if l.startswith('GENERAL_CHARACTER_ANIMATION_PROBE '))
    assert ImageChops.difference(Image.open(output/'impact.png').convert('RGB'), Image.open(output/'finished.png').convert('RGB')).getbbox()
    (output/'result.json').write_text(line.split(' ', 1)[1]+'\n', encoding='utf-8')
    print(line)


if __name__ == '__main__':
    main()
