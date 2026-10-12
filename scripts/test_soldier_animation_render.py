"""Isolated native sprite playback probe, no game project/save/mod loading."""
import argparse
import json
import subprocess
from pathlib import Path
from PIL import Image, ImageChops
from test_portrait_backdrop_render import pack

ROOT=Path(__file__).resolve().parents[1]

def main(game):
    art=ROOT/'src/KingdomGeneral/Assets/SoldierAnimations'
    data=json.loads((art/'sources.json').read_text(encoding='utf-8'))
    output=ROOT/'.work/soldier-animation-native';output.mkdir(parents=True,exist_ok=True)
    config=dict(entries=data['entries'],output=output.as_posix())
    files={'project.godot': b'config_version=5\n[application]\nconfig/name="Soldier animation probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
        '.godot/global_script_class_cache.cfg': b'list=[]\n',
        'probe.gd':(ROOT/'tests/native/soldier_animation_probe.gd').read_bytes(),'config.json':json.dumps(config).encode()}
    files.update({e['file']:(art/e['file']).read_bytes() for e in data['entries']})
    target=output/'probe.pck';target.write_bytes(pack(files));log=output/'probe.log'
    startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
    result=subprocess.run([str(game/'SlayTheSpire2.exe'),'--main-pack',str(target),'--script','res://probe.gd',
        '--rendering-method','gl_compatibility','--resolution','1140x720','--position','-2000,-2000',
        '--disable-crash-handler','--log-file',str(log)],startupinfo=startup,timeout=20,capture_output=True)
    text=log.read_text(encoding='utf-8')
    # This sandbox has no engine user:// shader cache or Windows certificate
    # store access. Neither is needed for a local PNG/AnimatedSprite probe.
    errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in
        ["Can't create shader cache folder",'Failed to read the root certificate store'])]
    assert result.returncode==0 and 'SCRIPT ERROR' not in text and not errors,text
    line=next(l for l in text.splitlines() if l.startswith('SOLDIER_ANIMATION_PROBE '))
    idle,attack,holy=[Image.open(output/(n+'.png')).convert('RGB') for n in ['idle','attack','holystrike']]
    assert ImageChops.difference(idle,attack).getbbox() and ImageChops.difference(attack,holy).getbbox()
    (output/'result.json').write_text(line.split(' ',1)[1]+'\n',encoding='utf-8');print(line)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--game',type=Path,default=Path('D:/steam/steamapps/common/Slay the Spire 2'));main(p.parse_args().game)
