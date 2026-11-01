"""Deterministic native Power textures from user-approved originals; never edit masters."""
import hashlib,io,json,sys
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'src/KingdomGeneral/Assets/MechanismPowerIcons'
sha=lambda b:hashlib.sha256(b).hexdigest()
def main(check):
    folder=ROOT/'docs/art/general/power-icons';manifest=json.loads((folder/'sources.json').read_text(encoding='utf-8'));entries=[]
    for key,ident in [('Cooldown','spell-cooldown'),('DualHero','dual-hero-v02'),('UnitedFront','united-front-v04'),('Curse','curse-v01')]:
        row=next(e for e in manifest['entries'] if e['id']==ident);source=folder/row['file'];raw=source.read_bytes()
        assert row['userApproved'] and sha(raw)==row['sha256']
        image=Image.open(source).convert('RGBA').resize((256,256),Image.Resampling.LANCZOS)
        output=io.BytesIO();image.save(output,format='PNG');blob=output.getvalue()
        entries.append(dict(key=key,file=key+'.png',source=str(source.relative_to(ROOT)).replace('\\','/'),sourceSha256=sha(raw),sha256=sha(blob),pixelSha256=sha(image.tobytes()),size=[256,256],alphaExtrema=list(image.getchannel('A').getextrema()),method='Whole approved master resized using Pillow premultiplied-alpha LANCZOS; no crop, repaint or background fill'))
        if check:assert (OUT/(key+'.png')).read_bytes()==blob
        else:OUT.mkdir(parents=True,exist_ok=True);(OUT/(key+'.png')).write_bytes(blob)
    text=json.dumps(dict(masterCount=4,entries=entries),ensure_ascii=False,indent=2)+'\n'
    if check:assert (OUT/'sources.json').read_text(encoding='utf-8')==text
    else:(OUT/'sources.json').write_text(text,encoding='utf-8')
    print('PASS: 4 approved mechanism Power masters, transparent256x256 native exports, hashes match')
if __name__=='__main__':main('--check' in sys.argv)
