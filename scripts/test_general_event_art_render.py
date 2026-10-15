"""Installed engine isolated texture/render check, not a full game event UI test."""
import hashlib,json,re,subprocess
from pathlib import Path
from test_portrait_backdrop_render import pack,read_pck
ROOT=Path(__file__).resolve().parents[1];assets=ROOT/'src/KingdomGeneral/Assets/EventArt';out=ROOT/'.work/general-event-art-native';out.mkdir(parents=True,exist_ok=True)
scene=read_pck(Path('D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck'),'scenes/events/default_event_layout.tscn')
portrait=scene.decode().split('[node name="Portrait"',1)[1].split('\n[node ',1)[0]
assert all(value in portrait for value in ['offset_left = -1280.0','offset_top = -556.0','offset_right = 1280.0','offset_bottom = 644.0','expand_mode = 1','stretch_mode = 5','scale = Vector2(1.04, 1.04)'])
cfg=json.loads((assets/'sources.json').read_text('utf8'));cfg['output']=out.as_posix()
files={'project.godot':b'config_version=5\n[application]\nconfig/name="General event art isolated rendering"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n','.godot/global_script_class_cache.cfg':b'list=[]\n','probe.gd':(ROOT/'tests/native/general_event_art_probe.gd').read_bytes(),'config.json':json.dumps(cfg).encode()}
files.update({p.name:p.read_bytes() for p in assets.glob('*.png')});target=out/'probe.pck';target.write_bytes(pack(files));log=out/'probe.log'
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
r=subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe','--main-pack',str(target),'--script','res://probe.gd','--rendering-method','gl_compatibility','--resolution','1280x1280','--position','-2400,-2000','--audio-driver','Dummy','--disable-crash-handler','--log-file',str(log)],startupinfo=startup,capture_output=True,timeout=25)
text=log.read_text('utf8');errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in ["Can't create shader cache folder",'Failed to read the root certificate store'])];assert r.returncode==0 and not errors and 'SCRIPT ERROR' not in text,text
line=next(l for l in text.splitlines() if l.startswith('GENERAL_EVENT_ART_PROBE '));result=json.loads(line.split(' ',1)[1]);result['nativeLayoutSha256']=hashlib.sha256(scene).hexdigest();result['scope']='Independent decode/cache/render; model routing is covered by compiled C# smoke tests; real event rooms pending user test';(out/'result.json').write_text(json.dumps(result,indent=2)+'\n','utf8');print(line)
