import json,subprocess
from pathlib import Path
from test_portrait_backdrop_render import pack
ROOT=Path(__file__).resolve().parents[1];out=ROOT/'.work/rest-site-resolution';out.mkdir(parents=True,exist_ok=True)
# Complementary C# smoke assertion checks the actual compiled initializer call.
prepare='GeneralNonCombatAnimations.PrepareScenes();' in (ROOT/'src/KingdomGeneral/Entry.cs').read_text(encoding='utf-8')
files={'project.godot':b'config_version=5\n[application]\nconfig/name="Rest scene native resolution regression"\n','.godot/global_script_class_cache.cfg':b'list=[]\n','probe.gd':(ROOT/'tests/native/rest_site_resource_resolution_probe.gd').read_bytes(),'config.json':json.dumps({'prepare':prepare}).encode()};target=out/'probe.pck';target.write_bytes(pack(files));log=out/('after.log' if prepare else 'before.log');startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
r=subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe','--main-pack',str(target),'--script','res://probe.gd','--headless','--audio-driver','Dummy','--log-file',str(log)],startupinfo=startup,capture_output=True,timeout=15)
text=log.read_text(encoding='utf-8');line=next(l for l in text.splitlines() if l.startswith('REST_SITE_RESOLUTION '));print(line);(out/('after.json' if prepare else 'before.json')).write_text(line.split(' ',1)[1]+'\n',encoding='utf-8')
assert r.returncode==0,'RED: custom rest scene rejected by direct native resolver; fallback to Ironclad'
