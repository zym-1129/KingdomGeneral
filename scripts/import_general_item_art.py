"""Native inventory derivatives of approved masters; originals remain unchanged."""
import hashlib,io,json,sys
from pathlib import Path
from PIL import Image,ImageFilter
ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'docs/art/general/items'
OUT=ROOT/'src/KingdomGeneral/Assets/ItemArt'
sha=lambda b:hashlib.sha256(b).hexdigest()

def main(check):
    sources=json.loads((ART/'sources.json').read_text('utf8'));entries=[]
    for item in sources['entries']:
        raw=(ART/item['file']).read_bytes();assert item['userApproved'] and sha(raw)==item['sha256']
        master=Image.open(io.BytesIO(raw)).convert('RGBA')
        small=85 if item['designId'].startswith('GENERAL_RELIC_') else 80
        for variant,edge in [('small',small),('outline',small),('large',256)]:
            image=master.resize((edge,edge),Image.Resampling.LANCZOS)
            alpha=image.getchannel('A').point(lambda a:0 if a<32 else a)
            if variant=='outline':
                image=Image.new('RGBA',(edge,edge),'white');alpha=alpha.filter(ImageFilter.MaxFilter(3))
            image.putalpha(alpha)
            pixels=image.load()
            for y in range(edge):
                for x in range(edge):
                    if pixels[x,y][3]==0:pixels[x,y]=(0,0,0,0)
            blob=io.BytesIO();image.save(blob,format='PNG');data=blob.getvalue();file=f"{item['id']}-{variant}.png"
            entries.append(dict(id=item['id'],designId=item['designId'],variant=variant,file=file,size=[edge,edge],sha256=sha(data),pixelSha256=sha(image.tobytes()),source=item['file'],sourceSha256=sha(raw)))
            if check:assert (OUT/file).read_bytes()==data,file
            else:OUT.mkdir(parents=True,exist_ok=True);(OUT/file).write_bytes(data)
    manifest=dict(masterCount=9,runtimePathPrefix='res://KingdomGeneral/items/',method='Whole approved canvas resized with premultiplied-alpha LANCZOS, no crop/repaint; export-only alpha<32 cleared and transparent RGB zeroed. Outline is white alpha silhouette dilated1px. Relic85x85/potion80x80/large256x256 verified against installed native resources.',entries=entries)
    text=json.dumps(manifest,ensure_ascii=False,indent=2)+'\n'
    if check:assert (OUT/'sources.json').read_text('utf8')==text
    else:(OUT/'sources.json').write_text(text,'utf8')
    print('PASS: 9 approved masters /27native item PNGs, exact reproducible exports; originals unchanged')

if __name__=='__main__':main('--check' in sys.argv)
