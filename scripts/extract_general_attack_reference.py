"""Read-only KR6 Gerald attack pose reference; not a runtime controller port."""
import hashlib,io,json,math,zipfile
from pathlib import Path
from PIL import Image,ImageDraw
from extract_hero_portraits import read_atlas
from kr_literal_tables import array
from kr_plain_literal import read_literal

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'docs/art/general/animations/Reference/OriginalAttacks'
EXE=Path('D:/steam/steamapps/common/Kingdom Rush Genesis/Kingdom Rush Genesis.exe')

def main():
    OUT.mkdir(exist_ok=True,parents=True);hashes={};pictures={};parts={}
    def read(z,path):
        raw=z.read(path);hashes[path]=hashlib.sha256(raw).hexdigest();return raw
    with zipfile.ZipFile(EXE) as z:
        path='kr6/data/exoskeletons/go_hero_gerald/hero_geraldDef.exo3'
        exo=read_literal(read(z,path))
        atlas_path='_assets/kr6-desktop/images/uhd_bc3/go_hero_gerald.lua'
        entries=read_atlas(read(z,atlas_path))
        aliases={alias:v for v in entries.values() if isinstance(v,dict)
            for alias in v.get('alias',{}).values() if isinstance(alias,str)}
        clips={a['name']:array(a['frames']) for a in array(exo['animations'])}
        def part(name):
            if name not in parts:
                v=entries.get(name,aliases.get(name));p=atlas_path.rsplit('/',1)[0]+'/'+v['a_name']
                if p not in pictures:pictures[p]=Image.open(io.BytesIO(read(z,p))).convert('RGBA')
                x,y,w,h=array(v['f_quad']);sw,sh=array(v['size']);l,t,_,_=array(v['trim'])
                parts[name]=(pictures[p].crop((x,y,x+w,y+h)),(sw,sh),(l,t))
            return parts[name]
        def frame(clip,index):
            result=Image.new('RGBA',(600,600));raster=3;scale=.5/exo['partScaleCompensation']
            for item in array(clips[clip][index]):
                kind,idx,alpha,x,y,sx,sy,rot,kx,ky=array(item)
                if kind!=1 or alpha<=0:continue
                name,px,py=array(exo['parts'][idx]);im,(sw,sh),(l,t)=part(name)
                ox=.5*sw-l-px/scale;oy=.5*sh-t-py/scale
                c,s=math.cos(rot),math.sin(rot);sx*=scale*raster;sy*=scale*raster
                a=c*sx-ky*s*sy;b=kx*c*sx-s*sy;d=s*sx+ky*c*sy;e=kx*s*sx+c*sy;det=a*e-b*d
                if abs(det)<1e-9:continue
                tx=x*raster+300-a*ox-b*oy;ty=y*raster+450-d*ox-e*oy
                transform=(e/det,-b/det,(b*ty-e*tx)/det,-d/det,a/det,(d*tx-a*ty)/det)
                layer=im.transform(result.size,Image.Transform.AFFINE,transform,resample=Image.Resampling.BICUBIC)
                if alpha<1:layer.putalpha(layer.getchannel('A').point(lambda v:round(v*alpha)))
                result.alpha_composite(layer)
            return result
        records=[]
        for clip in ['attack_1','attack_2']:
            rendered=[frame(clip,i) for i in range(len(clips[clip]))]
            boxes=[im.getbbox() for im in rendered]
            bounds=(min(b[0] for b in boxes)-5,min(b[1] for b in boxes)-5,max(b[2] for b in boxes)+5,max(b[3] for b in boxes)+5)
            rendered=[im.crop(bounds) for im in rendered]
            indices=[round(i*(len(rendered)-1)/11) for i in range(12)]
            board=Image.new('RGB',(1280,960),'#6c787d');draw=ImageDraw.Draw(board)
            for i,j in enumerate(indices):
                im=rendered[j].copy()
                factor=min(290/im.width,205/im.height,1.8)
                im=im.resize((round(im.width*factor),round(im.height*factor)),Image.Resampling.LANCZOS)
                x=i%4*320+(320-im.width)//2;y=i//4*320
                board.paste(im,(x,y+60),im);draw.text((i%4*320+12,y+12),f'KR6 Gerald {clip} / frame {j+1}',fill='white')
            output=OUT/(clip+'-poses.png');board.save(output)
            gif=[]
            for im in rendered:
                bg=Image.new('RGBA',im.size,'#6c787d');bg.alpha_composite(im);gif.append(bg.convert('RGB'))
            gif[0].save(OUT/(clip+'.gif'),save_all=True,append_images=gif[1:],duration=33,loop=0,disposal=2)
            records.append(dict(clip=clip,totalFrames=len(rendered),fps=exo['fps'],sampleIndicesOneBased=[j+1 for j in indices],file=output.name,sha256=hashlib.sha256(output.read_bytes()).hexdigest()))
    (OUT/'sources.json').write_text(json.dumps(dict(archive=str(EXE),originalHashes=hashes,clips=records,method='Original EXO3 part transforms/pivots and UHD atlas; pose/sequence reference only, not full native controller/shader certification; no Lua executed.'),ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print(json.dumps(records))

if __name__=='__main__':main()
