"""Isolated engine check of approved poster under installed Blitz/Dread background transforms.

This tests native image/layout, not full C# screen/lobby/rotation interaction.
The companion ModeSelectionChecks exercises the actual Harmony wrappers.
"""
import hashlib
import json
import re
import subprocess
from pathlib import Path
from test_portrait_backdrop_render import pack, read_pck

ROOT = Path(__file__).resolve().parents[1]
GAME = Path('D:/steam/steamapps/common/Slay the Spire 2')


def main():
    output = ROOT/'.work/mode-selection-20261116/native'
    output.mkdir(parents=True, exist_ok=True)
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="General mode poster isolated probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
             '.godot/global_script_class_cache.cfg': b'list=[]\n',
             'probe.gd': (ROOT/'tests/native/mode_selection_poster_probe.gd').read_bytes(),
             'config.json': json.dumps({'output': output.as_posix()}).encode(),
             'poster.png': (ROOT/'src/KingdomGeneral/Assets/CharacterArt/GeneralSelectionPoster.png').read_bytes()}
    assert hashlib.sha256(files['poster.png']).hexdigest() == 'd87a060bc2fbec74827d1749612f47a9d086bf50231495bb8f2b006036ff48ba'
    source = (ROOT/'src/KingdomGeneral/Mechanics/GeneralSelectionPoster.cs').read_text('utf-8')
    for token in ['KeepAspectCovered', 'IgnoreSize', 'MouseFilterEnum.Ignore', 'Control.LayoutPreset.FullRect']:
        assert token in source
    for mode in ['blitz', 'dread']:
        scene = read_pck(GAME/'SlayTheSpire2.pck', f'scenes/screens/{mode}/{mode}_screen.tscn').decode()
        properties = re.search(r'\[node name="AnimatedBg"[^\n]*\]\n(.*?)(?=\n\[)', scene, re.S)[1]
        properties = '\n'.join(row for row in properties.splitlines() if not row.startswith(('script =', 'unique_name_in_owner =')))
        files[mode+'-background.tscn'] = ('[gd_scene format=3]\n[node name="AnimatedBg" type="Control"]\n'+properties+'\n').encode()
    target = output/'probe.pck'
    target.write_bytes(pack(files))
    log = output/'probe.log'
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow = 0
    result = subprocess.run([str(GAME/'SlayTheSpire2.exe'), '--main-pack', str(target), '--script', 'res://probe.gd',
                             '--rendering-method', 'gl_compatibility', '--resolution', '1280x720', '--position', '-2400,-2000',
                             '--audio-driver', 'Dummy', '--disable-crash-handler', '--log-file', str(log)],
                            startupinfo=startup, timeout=30, capture_output=True)
    text = log.read_text('utf-8')
    errors = [row for row in text.splitlines() if row.startswith('ERROR:') and not any(x in row for x in ["Can't create shader cache folder", 'Failed to read the root certificate store'])]
    assert result.returncode == 0 and 'SCRIPT ERROR' not in text and not errors, text
    line = next(row for row in text.splitlines() if row.startswith('MODE_POSTER_PROBE '))
    (output/'result.json').write_text(line.split(' ', 1)[1]+'\n', encoding='utf-8')
    print(line)


if __name__ == '__main__':
    main()
