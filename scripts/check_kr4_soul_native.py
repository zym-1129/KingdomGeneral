"""Read-only, hash-locked evidence for KR4's native Soul Impact controllers.

No executable loading, injection, source-game mutation, or third-party modules.
RVA ranges were located using MSVC RTTI, .pdata and RIP-relative config xrefs.
"""
import hashlib,json,plistlib,struct
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
GAME=Path('D:/steam/steamapps/common/Kingdom Rush Vengeance')
EVIDENCE=ROOT/'docs/reference/kr4-soul-impact-native.json'

def native_ranges():
    raw=(GAME/'Kingdom Rush Vengeance.exe').read_bytes()
    pe=struct.unpack_from('<I',raw,0x3c)[0]
    count=struct.unpack_from('<H',raw,pe+6)[0]
    optional=struct.unpack_from('<H',raw,pe+20)[0]
    sections=[]
    for i in range(count):
        at=pe+24+optional+i*40
        size,rva,rawsize,offset=struct.unpack_from('<IIII',raw,at+8)
        sections.append((rva,max(size,rawsize),offset))
    def cut(start,end):
        rva,size,offset=next(s for s in sections if s[0]<=start and end<=s[0]+s[1])
        return raw[offset+start-rva:offset+end-rva]
    return raw,cut

def check():
    data=json.loads(EVIDENCE.read_text('utf8'));raw,cut=native_ranges()
    assert hashlib.sha256(raw).hexdigest()==data['executableSha256']
    for f in data['functions']:
        part=cut(int(f['startRva'],16),int(f['endRva'],16))
        assert hashlib.sha256(part).hexdigest()==f['sha256'],f['meaning']
    cfg=plistlib.loads((GAME/'KR4/Settings/power_settings.plist').read_bytes())['power_soul_impact']['object']
    assert cfg['extra_impacts']['max_effects']==4 and cfg['extra_spectres']['max_spectres']==4
    assert cfg['object']['delay']==.8 and cfg['soul_storm']==dict(extra_effects=2,delay=.4,init_delay=.8)
    p=cfg['call_damned']['proyectile']
    assert [p[k] for k in ['max_speed','max_force','force_multiplier','slowing_distance']]==[5,120,10,0]
    assert p['impulse']==dict(duration=.5,angle=45,angle_random_sign=True,always_up=True,x=200,y=300,z=0,impulse_random=100)
    assert p['particle']['cooldown']==.03
    assert p['particle']['object']['single_frame']=='power_soul_impact_bolt_particle.png'
    assert cfg['object']['effect']['explosion']['action_time']==.5659999999999999
    assert cfg['object']['effect']['explosion']['anchor']==dict(x=.5,y=.5)
    print(f"KR4 native Soul Impact: {len(data['functions'])} original code regions and max-level configuration verified")

if __name__=='__main__':check()
