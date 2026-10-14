"""Isolated installed Godot decode/cache/render test; never starts game project or saves."""
import json,subprocess
from pathlib import Path
from test_portrait_backdrop_render import pack
ROOT=Path(__file__).resolve().parents[1];assets=ROOT/'src/KingdomGeneral/Assets/ItemArt';out=ROOT/'.work/general-item-art-native';out.mkdir(parents=True,exist_ok=True)
cfg=json.loads((assets/'sources.json').read_text('utf8'));cfg['output']=out.as_posix()
files={'project.godot':b'config_version=5\n[application]\nconfig/name="General item art isolated rendering"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n','.godot/global_script_class_cache.cfg':b'list=[]\n','probe.gd':(ROOT/'tests/native/general_item_art_probe.gd').read_bytes(),'config.json':json.dumps(cfg).encode()}
files.update({p.name:p.read_bytes() for p in assets.glob('*.png')});target=out/'probe.pck';target.write_bytes(pack(files));log=out/'probe.log'
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
r=subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe','--main-pack',str(target),'--script','res://probe.gd','--rendering-method','gl_compatibility','--resolution','1200x780','--position','-2400,-2000','--audio-driver','Dummy','--disable-crash-handler','--log-file',str(log)],startupinfo=startup,capture_output=True,timeout=25)
text=log.read_text('utf8');errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in ["Can't create shader cache folder",'Failed to read the root certificate store'])];assert r.returncode==0 and not errors and 'SCRIPT ERROR' not in text,text
line=next(l for l in text.splitlines() if l.startswith('GENERAL_ITEM_ART_PROBE '));(out/'result.json').write_text(line.split(' ',1)[1]+'\n','utf8');print(line)
