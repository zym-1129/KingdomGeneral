"""Read-only original unit frames for character design, not generated artwork.

The KR6 compact EXO3 is rendered as a static style/pose reference, not certified
as a complete reproduction of its native animation/shader controller.
"""
import hashlib, io, json, math, plistlib, re, sys, zipfile
from pathlib import Path
from PIL import Image, ImageDraw
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES
from kr_literal_tables import array, literal_table
from kr_plain_literal import read_literal

ROOT=Path(__file__).resolve().parents[1]
CORRECT='--legacy-reference' not in sys.argv
SMOOTH=CORRECT or '--smooth' in sys.argv
OUT=ROOT/('docs/art/general/game-unit/References-v03' if CORRECT else 'docs/art/general/game-unit/References-v02' if SMOOTH else 'docs/art/general/game-unit/References')
OUT.mkdir(parents=True,exist_ok=True)
records=[];originals={}
sha=lambda b:hashlib.sha256(b).hexdigest()
def record(path,raw):originals[path]=sha(raw);return raw
def board(game,hero,frames):
    canvas=Image.new('RGB',(1000,620),(93,107,98));draw=ImageDraw.Draw(canvas)
    for i,(label,im,source) in enumerate(frames):
        bbox=im.getbbox();assert bbox is not None
        im=im.crop(bbox);im.thumbnail((420,240),Image.Resampling.LANCZOS)
        if im.height<190:
            scale=min(220/im.height,420/im.width)
            im=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS if SMOOTH else Image.Resampling.NEAREST)
        x=i%2*500+(500-im.width)//2;y=i//2*310+45
        canvas.paste(im,(x,y),im);draw.text((i%2*500+15,i//2*310+12),f'KR{game} {hero} / {label}',fill='white')
        records.append(dict(game=game,hero=hero,pose=label,source=source,method='Original atlas trim restored; static reference, scaled for inspection.'))
    p=OUT/f'kr{game}-{hero}-unit-reference.png';canvas.save(p)
    return dict(file=p.relative_to(ROOT).as_posix(),sha256=sha(p.read_bytes()),width=1000,height=620)

base=Path('C:/Users/Lenovo/Desktop/王国保卫战反编译文件/王国保卫战4/原始解包/KR4')
p=base/'Sprites/HD/Gameplay/Heroes/kr4_hero_asra.plist';d=plistlib.loads(record(str(p),p.read_bytes()))
p=p.with_suffix('.png');sheet=Image.open(io.BytesIO(record(str(p),p.read_bytes()))).convert('RGBA')
ap=base/'Animations/Heroes/Asra/hero_asra_animations.plist';anims=plistlib.loads(record(str(ap),ap.read_bytes()))['animations']
def four_frame(n):
    name=f'hero_asra_{n:04d}.png';v=d['frames'][name];x,y,w,h=map(int,re.findall(r'-?\d+',v['textureRect']))
    crop=sheet.crop((x,y,x+(h if CORRECT and v['textureRotated'] else w),y+(w if CORRECT and v['textureRotated'] else h)))
    if v['textureRotated']:crop=crop.transpose(Image.Transpose.ROTATE_90)
    if CORRECT:assert crop.size==tuple(map(int,re.findall(r'-?\d+',v['spriteSize'])))
    sw,sh=map(int,re.findall(r'-?\d+',v['spriteSourceSize']));ox,oy=map(int,re.findall(r'-?\d+',v['spriteOffset']))
    full=Image.new('RGBA',(sw,sh));full.paste(crop,((sw-crop.width)//2+ox,(sh-crop.height)//2-oy));return full
refs=[board(4,'Asra',[(name,four_frame(n),f'hero_asra_{n:04d}.png') for name,n in [('idle',1),('shoot',47),('multishot',125),('idle-end',14)]])]

archives={}
for g in [5,6]:
    exe=Path('D:/steam/steamapps/common')/GAMES[g]/(GAMES[g]+'.exe');archives[g]=zipfile.ZipFile(exe)
def read(g,path):return record(f'{g}:{path}',archives[g].read(path))
def atlas(g,path):
    data=read_atlas(read(g,path));aliases={alias:v for v in data.values() if isinstance(v,dict) for alias in v.get('alias',{}).values() if isinstance(alias,str)};images={}
    def cut(name):
        v=data.get(name,aliases.get(name));assert v is not None,name
        image_path=path.rsplit('/',1)[0]+'/'+v['a_name']
        if image_path not in images:images[image_path]=Image.open(io.BytesIO(read(g,image_path))).convert('RGBA')
        x,y,w,h=array(v['f_quad']);sw,sh=array(v['size']);l,t,_,_=array(v['trim']);im=images[image_path].crop((x,y,x+w,y+h))
        return im,(sw,sh),(l,t)
    return cut
cut=atlas(5,'_assets/kr5-desktop/images/ipadhd_bc3/go_hero_raelyn.lua')
def five_frame(n):
    im,size,offset=cut(f'hero_raelyn_hero_{n:04d}');full=Image.new('RGBA',size);full.paste(im,offset);return full
refs.append(board(5,'Raelyn',[(name,five_frame(n),f'hero_raelyn_hero_{n:04d}') for name,n in [('idle',1),('melee-attack',65),('brutal-slash',115),('death',268)]]))

exo_path='kr6/data/exoskeletons/go_hero_gerald/hero_geraldDef.exo3';exo=read_literal(read(6,exo_path))
cut=atlas(6,'_assets/kr6-desktop/images/'+('uhd_bc3' if SMOOTH else 'fullhd_bc3')+'/go_hero_gerald.lua');cache={}
clips={a['name']:array(a['frames']) for a in array(exo['animations'])}
def six_frame(clip,index):
    raster=4 if SMOOTH else 1
    result=Image.new('RGBA',(400*raster,340*raster));ref_scale=(.5 if SMOOTH else 1)/exo['partScaleCompensation']
    for part in array(clips[clip][index]):
        kind,idx,alpha,x,y,sx,sy,rot,kx,ky=array(part)
        if kind!=1 or alpha<=0:continue
        name,pox,poy=array(exo['parts'][idx])
        if name not in cache:cache[name]=cut(name)
        image,(sw,sh),(l,t)=cache[name]
        ox=.5*sw-l-pox/ref_scale;oy=.5*sh-t-poy/ref_scale
        c,s=math.cos(rot),math.sin(rot);sx*=ref_scale*raster;sy*=ref_scale*raster
        a=c*sx-ky*s*sy;b=kx*c*sx-s*sy;d=s*sx+ky*c*sy;e=kx*s*sx+c*sy;det=a*e-b*d
        if abs(det)<1e-9:continue
        tx=(x+200)*raster-a*ox-b*oy;ty=(y+250)*raster-d*ox-e*oy
        transform=(e/det,-b/det,(b*ty-e*tx)/det,-d/det,a/det,(d*tx-a*ty)/det)
        layer=image.transform(result.size,Image.Transform.AFFINE,transform,resample=Image.Resampling.BICUBIC)
        if alpha<1:layer.putalpha(layer.getchannel('A').point(lambda v:round(v*alpha)))
        result.alpha_composite(layer)
    return result
refs.append(board(6,'Gerald',[(name,six_frame(name,i),f'{exo_path}:{name}[{i+1}]') for name,i in [('idle',0),('attack_1',18),('inspire_courage',24),('death',55)]]))
for name,im in [('kr4-asra-idle',four_frame(1)),('kr6-gerald-idle',six_frame('idle',0))]:
    im=im.crop(im.getbbox())
    scale=1 if SMOOTH and name.startswith('kr6') else 4
    im.resize((im.width*scale,im.height*scale),Image.Resampling.LANCZOS).save(OUT/(name+'.png'))
for z in archives.values():z.close()
(OUT/'sources.json').write_text(json.dumps(dict(references=refs,frames=records,originalHashes=originals,correctedPlistRotation=CORRECT,notes='Read-only original image extraction; no Lua executed. KR6 EXO3 static part/pivot conversion is a style reference; not native shader/controller playback certification. Legacy reference boards retained only for exact image-generation input provenance; KR4 rotated crop corrected in v03.'),ensure_ascii=False,indent=2)+'\n','utf8')
print(json.dumps(dict(referenceSheets=len(refs),poses=len(records),originals=len(originals))))
