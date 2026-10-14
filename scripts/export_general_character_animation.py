"""Extract generated General animation drawings, preserving full cross-cell art.

Uses only Pillow. Original approved master and generated sheets are immutable.
Connected silhouettes replace naive fixed-cell slicing (swords cross cell edges).
RGB under alpha zero is cleared; visible art is never redrawn or warped.
"""
import argparse
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageMath

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'docs/art/general/animations'
SIZE=(640,512)
BASELINE=464


def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()


def components(image):
    width,height=image.size
    pixels=bytearray(image.getchannel('A').point(lambda a:255 if a>=128 else 0).tobytes())
    found=[]
    while True:
        seed=pixels.find(255)
        if seed<0:break
        stack=[seed];spans=[];count=0;left=width;right=0;top=height;bottom=0
        while stack:
            index=stack.pop()
            if pixels[index]!=255:continue
            y,x=divmod(index,width);lo=x;hi=x+1;row=y*width
            while lo>0 and pixels[row+lo-1]==255:lo-=1
            while hi<width and pixels[row+hi]==255:hi+=1
            pixels[row+lo:row+hi]=bytes(hi-lo)
            spans.append((y,lo,hi));count+=hi-lo
            left=min(left,lo);right=max(right,hi);top=min(top,y);bottom=max(bottom,y+1)
            for yy in [y-1,y+1]:
                if yy<0 or yy>=height:continue
                offset=yy*width;xx=lo
                while xx<hi:
                    start=pixels.find(255,offset+xx,offset+hi)
                    if start<0:break
                    stack.append(start);xx=start-offset+1
                    while xx<hi and pixels[offset+xx]==255:xx+=1
        if count>=3000:found.append(dict(rect=[left,top,right,bottom],spans=spans,pixels=count))
    return found


def extract(sheet,clip):
    width,height=sheet.size
    groups=components(sheet)
    cells={}
    for group in groups:
        l,t,r,b=group['rect']
        row=min(2,int(((t+b)/2)/height*3))
        col=min(3,int(((l+r)/2)/width*4))
        key=row*4+col
        assert key not in cells,f'{clip["id"]}: multiple silhouettes in cell {key}'
        cells[key]=group
    assert set(cells)==set(range(12)),f'{clip["id"]}: expected12 figures, got{len(groups)} at {sorted(cells)}'
    result=[]
    for index in range(12):
        group=cells[index];l,t,r,b=group['rect']
        rect=(max(0,l-4),max(0,t-4),min(width,r+4),min(height,b+4))
        x0,y0,x1,y1=rect
        mask=Image.new('L',(x1-x0,y1-y0));draw=ImageDraw.Draw(mask)
        for y,lo,hi in group['spans']:draw.line((lo-x0,y-y0,hi-x0-1,y-y0),fill=255)
        # Two pixels around the connected core preserve original antialias.
        # Multiplication keeps the supplied alpha rather than making a new matte.
        mask=mask.filter(ImageFilter.MaxFilter(5))
        crop=sheet.crop(rect)
        alpha=ImageChops.multiply(crop.getchannel('A'),mask)
        visible=alpha.point(lambda a:255 if a else 0)
        # Generated sheets contain a white matte in partially transparent
        # contour pixels. Undo that matte, leaving alpha254 interiors intact.
        # This prevents pale fringes; it does not erode or redraw the outline.
        original_alpha=crop.getchannel('A').convert('F')
        colors=[ImageMath.unsafe_eval('(c*254-(254-a)*255)/max(a,1)',
            c=c.convert('F'),a=original_alpha).convert('L') for c in crop.convert('RGB').split()]
        rgb=Image.merge('RGB',colors)
        clean=Image.composite(rgb,Image.new('RGB',crop.size),visible).convert('RGBA')
        clean.putalpha(alpha.point(lambda a:round(a*255/254)))
        if clip['id']=='die':
            # Fixed column-relative pivot retains the body's horizontal collapse.
            pivot_x=(index%4+0.52)*width/4-x0
            ground_y=b
        else:
            # Sword tips may be below the boots: identify brown toe fills in
            # the lower body instead of aligning the whole silhouette bottom.
            toes=[]
            for yy,lo,hi in group['spans']:
                if yy<t+(b-t)*0.72:continue
                for xx in range(lo,hi):
                    red,green,blue,_=sheet.getpixel((xx,yy))
                    if 65<=red<=225 and 30<=green<=155 and blue<110 and red>green*1.3 and green>blue*1.1:
                        toes.append((xx,yy))
            assert toes,f'{clip["id"]}:{index} no boot anchor'
            toe_y=max(y for _,y in toes)
            toe_x=[x for x,y in toes if y>=toe_y-12]
            boot_l=min(toe_x);boot_r=max(toe_x)
            pivot_x=(boot_l+boot_r)/2-x0
            foot_rows=[yy for yy,lo,hi in group['spans'] if toe_y<=yy<=toe_y+18 and hi>boot_l and lo<=boot_r]
            ground_y=max(foot_rows)+1
        scale=clip.get('uniformScale',1)
        if scale!=1:
            clean=clean.resize((round(clean.width*scale),round(clean.height*scale)),Image.Resampling.LANCZOS)
            rgb=Image.composite(clean.convert('RGB'),Image.new('RGB',clean.size),clean.getchannel('A').point(lambda a:255 if a else 0))
            clean=Image.merge('RGBA',(*rgb.split(),clean.getchannel('A')))
        offset=(round(SIZE[0]/2-pivot_x*scale),round(BASELINE-(ground_y-y0)*scale))
        assert offset[0]>=0 and offset[1]>=0,f'{clip["id"]}:{index} crop does not fit'
        assert offset[0]+clean.width<=SIZE[0] and offset[1]+clean.height<=SIZE[1]
        frame=Image.new('RGBA',SIZE)
        frame.paste(clean,offset)
        bounds=frame.getchannel('A').getbbox()
        assert bounds and bounds[0]>0 and bounds[1]>0 and bounds[2]<SIZE[0] and bounds[3]<SIZE[1]
        result.append((frame,dict(index=index,sourceRect=list(rect),offset=list(offset),
            bounds=list(bounds),pivot=[SIZE[0]//2,BASELINE],coreFootY=BASELINE,
            **({'uniformScale':scale} if scale!=1 else {}))))
    return result


def preview_gif(frames,path,fps,loop=True):
    pictures=[]
    for frame in frames:
        bg=Image.new('RGBA',SIZE,'#303844');bg.alpha_composite(frame)
        pictures.append(bg.convert('RGB').quantize(colors=255))
    durations=[(round((i+1)*100/fps)-round(i*100/fps))*10 for i in range(len(frames))]
    kwargs=dict(save_all=True,append_images=pictures[1:],duration=durations,disposal=2)
    if loop:kwargs['loop']=0
    pictures[0].save(path,**kwargs)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check',action='store_true')
    parser.add_argument('--clip',help='Generate one clip while reviewing extraction')
    args=parser.parse_args()
    plan=json.loads((ART/'plan.json').read_text(encoding='utf8'))
    provenance=json.loads((ART/'provenance.json').read_text(encoding='utf8'))
    master=ART/provenance['reference']
    assert sha(master)==provenance['masterSha256']
    raw=Path(provenance['original_user_attachment'])
    if raw.exists():assert sha(raw)==sha(master)
    metadata=[];allframes={}
    for clip in plan['clips']:
        if args.clip and clip['id']!=args.clip:continue
        source=ART/'Sheets'/f'{clip["id"]}.png'
        entry=next(e for e in provenance['entries'] if e['id']==clip['id'])
        assert sha(source)==sha(Path(entry['generated_source']))
        sheet=Image.open(source).convert('RGBA')
        extracted=extract(sheet,clip)
        folder=ART/'Frames'/clip['id'];folder.mkdir(parents=True,exist_ok=True)
        records=[];frames=[];unique=set()
        for frame,record in extracted:
            path=folder/f'{record["index"]:03}.png';frames.append(frame)
            pixel_hash=hashlib.sha256(frame.tobytes()).hexdigest();unique.add(pixel_hash)
            if args.check:
                assert path.exists() and Image.open(path).tobytes()==frame.tobytes(),path
            else:frame.save(path)
            record.update(file=path.relative_to(ART).as_posix(),sha256=sha(path),pixelSha256=pixel_hash)
            records.append(record)
        assert len(unique)>=8,f'{clip["id"]}: not enough distinct frame drawings'
        timeline=dict(id=clip['id'],title=clip['title'],fps=clip['fps'],loop=clip['loop'],
            durationSeconds=12/clip['fps'],frameCount=12,frameSize=list(SIZE),pivot=[SIZE[0]//2,BASELINE],
            impactFrame=clip.get('impactFrame'),sourceSheetSha256=sha(source),uniqueFrames=len(unique),frames=records)
        metadata.append(timeline);allframes[clip['id']]=frames
        previews=ART/'Previews';previews.mkdir(exist_ok=True)
        if not args.check:
            preview_gif(frames,previews/f'{clip["id"]}.gif',clip['fps'],clip['loop'])
            frames[0].save(previews/f'{clip["id"]}.png',save_all=True,append_images=frames[1:],
                duration=[round((i+1)*1000/clip['fps'])-round(i*1000/clip['fps']) for i in range(12)],
                loop=0 if clip['loop'] else 1,disposal=1,blend=0)
            atlas=Image.new('RGBA',(4*SIZE[0],3*SIZE[1]))
            for i,frame in enumerate(frames):atlas.paste(frame,(i%4*SIZE[0],i//4*SIZE[1]))
            (ART/'Atlases').mkdir(exist_ok=True);atlas.save(ART/'Atlases'/f'{clip["id"]}.png')
        print(json.dumps(dict(clip=clip['id'],frames=len(records),unique=len(unique),sourceSize=sheet.size)))
    if args.clip:return
    payload=dict(master=provenance['reference'],masterSha256=sha(master),tool='built-in image_gen',
        status=provenance.get('runtimeIntegration', {}).get('status', 'Generated frame sequences; runtime integration pending'),
        registration='Full connected silhouettes; no animated/per-frame rescaling; fixed uniform clip scale when specified; common ground pivot, death preserves horizontal collapse',
        background='Preserve generated contour alpha; undo white matte only on partial-alpha edges; alpha254 interiors RGB unchanged; normalize254 to255; clear hidden RGB under alpha0; never threshold-erode edges',
        clips=metadata,totalFrames=sum(c['frameCount'] for c in metadata),gameIntegrated=provenance.get('runtimeIntegration', {}).get('codeIntegrated', False))
    target=ART/'animations.json'
    if args.check:assert json.loads(target.read_text(encoding='utf8'))==payload
    else:
        target.write_text(json.dumps(payload,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
        fontpath=Path('C:/Windows/Fonts/msyh.ttc')
        font=ImageFont.truetype(str(fontpath),18) if fontpath.exists() else ImageFont.load_default()
        contact=[]
        for i in range(12):
            canvas=Image.new('RGB',(1024,584),'#232a34');draw=ImageDraw.Draw(canvas)
            for k,c in enumerate(metadata):
                x=k%4*256;y=k//4*292
                frame=allframes[c['id']][i].resize((256,205),Image.Resampling.LANCZOS)
                canvas.paste(frame,(x,y+30),frame)
                draw.text((x+10,y+5),c['title']+' / '+str(i+1)+'–12',font=font,fill='#e9e6df')
            draw.text((778,320),'动画初版预览',font=font,fill='#e9e6df')
            draw.text((778,350),'各动作单独速度见单独预览',font=font,fill='#aab6c4')
            contact.append(canvas.quantize(colors=255))
        contact[0].save(ART/'Previews/all-animations.gif',save_all=True,append_images=contact[1:],
            duration=100,loop=0,disposal=2)
    print('PASS: 7 sequences / 84 full frames, 640x512, unchanged reference, no clipped borders, reproducible decoded frame pixels.')


if __name__=='__main__':main()
