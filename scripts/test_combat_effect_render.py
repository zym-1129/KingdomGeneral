"""Isolated native PNG/animation/tween/cleanup probe, no game project or saves."""
import json,subprocess,sys
from pathlib import Path
from PIL import Image,ImageChops
from test_portrait_backdrop_render import pack
ROOT=Path(__file__).resolve().parents[1]
def main():
    art=ROOT/'src/KingdomGeneral/Assets/CombatEffects';data=json.loads((art/'sources.json').read_text('utf8'))
    timeline='--timeline' in sys.argv
    soul='--soul' in sys.argv
    timeline=timeline or soul
    output=ROOT/('.work/soul-controller-native' if soul else '.work/combat-effects-timeline' if timeline else '.work/combat-effects-native');output.mkdir(parents=True,exist_ok=True)
    files={'project.godot':b'config_version=5\n[application]\nconfig/name="Original combat effects probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
        '.godot/global_script_class_cache.cfg':b'list=[]\n','probe.gd':(ROOT/('tests/native/soul_impact_probe.gd' if soul else 'tests/native/combat_effect_sequence_probe.gd' if timeline else 'tests/native/combat_effect_probe.gd')).read_bytes(),
        'config.json':json.dumps(dict(entries=data['entries'],cards=data['cards'],output=output.as_posix())).encode()}
    files.update({p['file']:(art/p['file']).read_bytes() for a in data['entries'] for p in a['files']})
    target=output/'probe.pck';target.write_bytes(pack(files));log=output/'probe.log'
    startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
    result=subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe','--main-pack',str(target),'--script','res://probe.gd',
        '--rendering-method','gl_compatibility','--resolution','1500x1750','--position','-3000,-3000','--audio-driver','Dummy',
        '--disable-crash-handler','--log-file',str(log)],startupinfo=startup,timeout=35,capture_output=True)
    text=log.read_text('utf8');errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in ["Can't create shader cache folder",'Failed to read the root certificate store'])]
    assert result.returncode==0 and 'SCRIPT ERROR' not in text and not errors,text
    line=next(l for l in text.splitlines() if l.startswith('COMBAT_SEQUENCE_PROBE ' if timeline else 'COMBAT_EFFECT_PROBE '))
    assert ImageChops.difference(Image.open(output/('time-0.6.png' if soul else 'time-0.5.png' if timeline else 'start.png')).convert('RGB'),Image.open(output/('time-1.7.png' if soul else 'time-2.0.png' if timeline else 'impact.png')).convert('RGB')).getbbox()
    (output/'result.json').write_text(line.split(' ',1)[1]+'\n','utf8');print(line)
if __name__=='__main__':main()
