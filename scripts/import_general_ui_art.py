"""Native-size derivatives of approved masters. Never repaint or overwrite original artwork."""
import hashlib
import json
import sys
from pathlib import Path
from PIL import Image, ImageOps, ImageFilter

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/'src/KingdomGeneral/Assets/GeneralUI'
SHA=lambda b:hashlib.sha256(b).hexdigest()


def main(check):
    configs=[('Selection','avatars/general-selection-avatar-v01.png',(132,195)),
             ('Small','avatars/general-small-avatar-v01.png',(88,88)),
             ('Counter','energy/general-energy-counter-v01.png',(256,256)),
             ('Inline','energy/general-energy-icon-v01.png',(24,24)),
             ('Cost','energy/general-card-energy-cost-v01.png',(74,74))]
    frames={};records=[]
    for key,file,size in configs:
        source=ROOT/'docs/art/general'/file
        original=Image.open(source).convert('RGBA')
        frames[key]=original.resize(size,Image.Resampling.LANCZOS)
        records.append(dict(key=key,source='docs/art/general/'+file,sourceSha256=SHA(source.read_bytes()),
                            sourceSize=list(original.size),size=list(size),method='Whole master resized with Pillow premultiplied-alpha LANCZOS; no crop, repaint or edge erosion'))
    locked=ImageOps.grayscale(frames['Selection']).convert('RGBA');locked.putalpha(frames['Selection'].getchannel('A'));frames['SelectionLocked']=locked
    a=frames['Small'].getchannel('A');outline=Image.new('RGBA',(88,88),'white');outline.putalpha(a.filter(ImageFilter.MaxFilter(3)));frames['SmallOutline']=outline
    frames['Blank']=Image.new('RGBA',(256,256))
    for key in ['SelectionLocked','SmallOutline','Blank']:
        records.append(dict(key=key,size=list(frames[key].size),method={'SelectionLocked':'Grayscale derivative of approved selection image; alpha preserved','SmallOutline':'White alpha dilation1px from approved small icon, native hover outline','Blank':'Transparent technical layer; not new artwork'}[key]))
    if not check:DEST.mkdir(parents=True,exist_ok=True)
    import io
    for entry in records:
        key=entry['key'];b=io.BytesIO();frames[key].save(b,format='PNG');raw=b.getvalue()
        entry.update(file=key+'.png',sha256=SHA(raw),pixelSha256=SHA(frames[key].tobytes()))
        if check:assert (DEST/entry['file']).read_bytes()==raw,key
        else:(DEST/entry['file']).write_bytes(raw)
    text=json.dumps(dict(entries=records,masterCount=5,version='0.13.37',runtimePathPrefix='res://KingdomGeneral/ui/'),ensure_ascii=False,indent=2)+'\n'
    if check:assert (DEST/'sources.json').read_text(encoding='utf-8')==text
    else:(DEST/'sources.json').write_text(text,encoding='utf-8')
    print('PASS: 5 approved UI masters, 8 native PNG derivatives; original files unchanged')


if __name__=='__main__':main('--check' in sys.argv)
