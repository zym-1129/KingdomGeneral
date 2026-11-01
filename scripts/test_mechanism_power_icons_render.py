import json,subprocess
from pathlib import Path
from test_portrait_backdrop_render import pack
ROOT=Path(__file__).resolve().parents[1]
output=ROOT/'.work/mechanism-power-icons-native';output.mkdir(parents=True,exist_ok=True)
files={'project.godot':b'config_version=5\n[application]\nconfig/name="Mechanism Power icon isolated probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n','.godot/global_script_class_cache.cfg':b'list=[]\n','probe.gd':(ROOT/'tests/native/mechanism_power_icons_probe.gd').read_bytes(),'config.json':json.dumps({'output':output.as_posix()}).encode()}
files.update({p.name:p.read_bytes() for p in (ROOT/'src/KingdomGeneral/Assets/MechanismPowerIcons').glob('*.png')})
target=output/'probe.pck';target.write_bytes(pack(files));log=output/'probe.log'
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
result=subprocess.run(['D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.exe','--main-pack',str(target),'--script','res://probe.gd','--rendering-method','gl_compatibility','--resolution','480x520','--position','-2400,-2000','--audio-driver','Dummy','--disable-crash-handler','--log-file',str(log)],startupinfo=startup,timeout=25,capture_output=True)
text=log.read_text(encoding='utf-8');errors=[l for l in text.splitlines() if l.startswith('ERROR:') and not any(s in l for s in ["Can't create shader cache folder",'Failed to read the root certificate store'])]
assert result.returncode==0 and 'SCRIPT ERROR' not in text and not errors,text
line=next(l for l in text.splitlines() if l.startswith('MECHANISM_POWER_ICONS_PROBE '));(output/'result.json').write_text(line.split(' ',1)[1]+'\n',encoding='utf-8');print(line)
