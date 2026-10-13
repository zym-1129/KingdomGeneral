"""Lock original controller evidence; never load or execute source game code."""
import hashlib,json,plistlib,zipfile
from pathlib import Path
from extract_technology_portraits import GAMES
from check_kr4_soul_native import native_ranges
ROOT=Path(__file__).resolve().parents[1]
def main():
 d=json.loads((ROOT/'docs/reference/kr-effect-controllers.json').read_text('utf8'))
 sha=lambda b:hashlib.sha256(b).hexdigest()
 archives={}
 count=0
 for key,s in d['sources'].items():
  game,file=key.split(':',1);game=int(game)
  if game not in archives:archives[game]=zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[game]/(GAMES[game]+'.exe'))
  raw=archives[game].read(file)
  assert sha(raw)==s['sha256'],key
  for f in s['functions']:
   assert sha(raw[f['offset']:f['offset']+f['length']])==f['sha256'],(key,f['firstLine'])
   count+=1
 raw,cut=native_ranges();cloud=d['nativeCloud']
 assert sha(raw)==cloud['executableSha256']
 for f in cloud['functions']:assert sha(cut(int(f['startRva'],16),int(f['endRva'],16)))==f['sha256'],f['meaning']
 units=plistlib.loads(Path('D:/steam/steamapps/common/Kingdom Rush Vengeance/KR4/Settings/units_settings.plist').read_bytes())
 c=units['deep_devils']['deep_devils_shooter_lvl4']['skills'][0]['object']
 assert c['key']=='follow_target' and c['cooldown']==0 and c['action_time']==0
 assert {k:float(v) for k,v in c['position_travel_offset'].items()}==dict(x=0,y=65)
 assert c['proyectile']['duration']==.633 and c['proyectile']['hit_time']==.066
 assert len(d['cards'])==20
 print(json.dumps(dict(sourceFiles=len(d['sources']),luaFunctions=count,nativeCloudRegions=len(cloud['functions']),reviewedCards=len(d['cards']))))
if __name__=='__main__':main()
