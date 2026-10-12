"""Native isolated playback probe; never loads the game project/saves/Mods."""
import argparse
import json
import subprocess
from pathlib import Path
from PIL import Image,ImageChops
from test_portrait_backdrop_render import pack

ROOT=Path(__file__).resolve().parents[1]

def main(game):
    art=ROOT/'src/KingdomGeneral/Assets/EventMonsterAnimations'
    data=json.loads((art/'sources.json').read_text(encoding='utf-8'))
    output=ROOT/'.work/event-monster-animation-native';output.mkdir(parents=True,exist_ok=True)
    files={'project.godot': b'config_version=5\n[application]\nconfig/name="Event enemy animation probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
        '.godot/global_script_class_cache.cfg': b'list=[]\n',
        'probe.gd':(ROOT/'tests/native/event_monster_animation_probe.gd').read_bytes(),
        'config.json':json.dumps(dict(entries=data['entries'],output=output.as_posix())).encode()}
    files.update({f['file']:(art/f['file']).read_bytes() for e in data['entries'] for f in e['files']})
    music=ROOT/'src/KingdomGeneral/Assets/OverseerMusic/kr5_bgmusic_t3_boss2_v1.ogg'
    files['overseer.ogg']=music.read_bytes()
    target=output/'probe.pck';target.write_bytes(pack(files));log=output/'probe.log'
    startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
    result=subprocess.run([str(game/'SlayTheSpire2.exe'),'--main-pack',str(target),'--script','res://probe.gd',
        '--rendering-method','gl_compatibility','--resolution','1140x720','--position','-2000,-2000',
        '--audio-driver','Dummy','--disable-crash-handler','--log-file',str(log)],startupinfo=startup,timeout=50,capture_output=True)
    text=log.read_text(encoding='utf-8')
    errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in
        ["Can't create shader cache folder",'Failed to read the root certificate store'])]
    assert result.returncode==0 and 'SCRIPT ERROR' not in text and not errors,text
    line=next(l for l in text.splitlines() if l.startswith('EVENT_MONSTER_ANIMATION_PROBE '))
    idle=Image.open(output/'idle.png').convert('RGB')
    for n in ['attack','slam','summon','sacrifice','raise','death']:
        assert ImageChops.difference(idle,Image.open(output/(n+'.png')).convert('RGB')).getbbox(),n
    (output/'result.json').write_text(line.split(' ',1)[1]+'\n',encoding='utf-8');print(line)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--game',type=Path,default=Path('D:/steam/steamapps/common/Slay the Spire 2'));main(p.parse_args().game)
