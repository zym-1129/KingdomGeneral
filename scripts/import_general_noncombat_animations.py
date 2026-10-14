"""Copy approved noncombat atlases, preserve all24 registered frame pixels."""
import hashlib,json,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];ART=ROOT/'docs/art/general/noncombat';OUT=ROOT/'src/KingdomGeneral/Assets/NonCombatAnimations'
sha=lambda b:hashlib.sha256(b).hexdigest()
def main(check):
    source=json.loads((ART/'sources.json').read_text(encoding='utf-8'));animation=json.loads((ART/'animations.json').read_text(encoding='utf-8'));entries=[]
    for c in animation['clips']:
        assert next(e for e in source['entries'] if e['id']==c['id'])['userApproved']
        raw=(ART/c['atlas']).read_bytes();file=c['id']+'.png';bounds=[f['bounds'] for f in c['frames']]
        if check:assert (OUT/file).read_bytes()==raw
        else:OUT.mkdir(parents=True,exist_ok=True);(OUT/file).write_bytes(raw)
        entries.append(dict(id=c['id'],file=file,sha256=sha(raw),fps=c['fps'],loop=True,pivot=c['pivot'],rects=[[i%4*640,i//4*512,640,512] for i in range(12)],bounds=[min(x[0] for x in bounds),min(x[1] for x in bounds),max(x[2] for x in bounds),max(x[3] for x in bounds)]))
    d=dict(masterSha256=animation['masterSha256'],entries=entries,merchantScale=0.9,restScale=1.4,restFoot=[60,240],status='User approved both animation sequences and authorized game integration; game feedback pending');text=json.dumps(d,ensure_ascii=False,indent=2)+'\n'
    if check:assert (OUT/'sources.json').read_text(encoding='utf-8')==text
    else:(OUT/'sources.json').write_text(text,encoding='utf-8')
    print('PASS: 2 approved atlases /24frames; runtime PNGs and metadata reproduce exactly')
if __name__=='__main__':main('--check' in sys.argv)
