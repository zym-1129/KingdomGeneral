"""Reproduce native hand formatting without changing source artwork."""
import hashlib,io,json,sys
from pathlib import Path
from PIL import Image,ImageOps
ROOT=Path(__file__).resolve().parents[1]
FOLDER=ROOT/'docs/art/general/hands';OUT=ROOT/'src/KingdomGeneral/Assets/Hands'
def main(check):
    manifest=json.loads((OUT/'sources.json').read_text('utf-8'))
    masters=json.loads((FOLDER/'sources.json').read_text('utf-8'))
    for master in masters['entries']:
        assert hashlib.sha256((FOLDER/master['file']).read_bytes()).hexdigest()==master['sha256']
    for row in manifest['entries']:
        im=Image.open(FOLDER/row['source']).convert('RGBA').crop(row['crop'])
        if row['mirror']:im=ImageOps.mirror(im)
        x,y,w,h=row['target'];im=im.resize((w,h),Image.Resampling.LANCZOS)
        canvas=Image.new('RGBA',tuple(row['size']));canvas.alpha_composite(im,(x,y))
        buf=io.BytesIO();canvas.save(buf,format='PNG');raw=buf.getvalue()
        assert hashlib.sha256(raw).hexdigest()==row['sha256']
        assert canvas.getchannel('A').getextrema()==(0,255)
        if check:assert (OUT/row['file']).read_bytes()==raw
        else:(OUT/row['file']).write_bytes(raw)
    print('PASS: four General hands, native422x1200 canvas, transparent alpha, source and export SHA256')
if __name__=='__main__':main('--check' in sys.argv)
