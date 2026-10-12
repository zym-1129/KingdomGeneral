"""Read-only KR5 enemy extraction; closed literal decoding, no Lua execution.

Boss EXO layers are rasterized with the original LÖVE draw affine/part pivots.
This is an offline format conversion, not new/AI artwork. --check rerenders all.
"""
import argparse
import hashlib
import io
import json
import math
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from kr_literal_tables import literal_table,array
from kr_luajit_constants import prototypes
from extract_soldier_animations import prefix_assignments

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'src/KingdomGeneral/Assets/EventMonsterAnimations'
PREFIX='_assets/kr5-desktop/images/ipadhd_bc3/'

def sha(raw):return hashlib.sha256(raw).hexdigest()

def main(common,check):
    exe=common/'Kingdom Rush Alliance/Kingdom Rush Alliance.exe'
    originals={str(exe):sha(exe.read_bytes())};outputs={};entries=[]
    with zipfile.ZipFile(exe) as z:
        def read(path):
            raw=z.read(path);originals[path]=sha(raw);return raw
        templates=read('kr5/templates_game.lua')
        strings=[v for p in prototypes(templates) for v in p['gc'] if isinstance(v,str)]
        assert all(n in strings for n in ['enemy_acolyte','enemy_acolyte_tentacle','controller_stage_16_overseer','overseerDef','overseer_backDef'])
        prefixes=prefix_assignments(templates)
        assert all(any(p['value']==v for p in prefixes) for v in ['acolyte','acolyte_tentacle','overseerDef','overseer_backDef'])
        # Audit the original back-layer offset V(20,620), translated to screen-y.
        p=prototypes(templates)[-1];code=p['code'];gc=p['gc'];back=gc.index('overseer_backDef')
        start=next(i for i,(op,a,c,b) in enumerate(code) if op==37 and c+256*b==back)
        assert code[start+28][0]==code[start+29][0]==39
        assert [c+256*b for op,a,c,b in code[start+28:start+30]]==[20,620]
        assert any(v=={0:None,1:'hurt2',2:'hurt1'} for v in gc if isinstance(v,dict))
        constants=read('all/constants.lua')
        assert any(code[i-1]==(39,a,30,0) for p in prototypes(constants) for code in [p['code']]
            for i,(op,a,c,b) in enumerate(code) if op==53 and p['gc'][c+256*b]=='FPS')
        read('all/render_utils.lua');read('all/exoskeleton.lua');read('lib/klove/image_db.lua')
        images={}
        def atlas(path):
            a=read_atlas(read(path))
            aliases={alias:(name,v) for name,v in a.items() for alias in v.get('alias',{}).values() if isinstance(alias,str)}
            def cut(name):
                canonical,info=(name,a[name]) if name in a else aliases[name]
                image_path=PREFIX+info['a_name']
                if image_path not in images:images[image_path]=Image.open(io.BytesIO(read(image_path))).convert('RGBA')
                x,y,w,h=array(info['f_quad']);sw,sh=array(info['size']);trim=array(info['trim'])
                assert x>=0 and y>=0 and x+w<=images[image_path].width and y+h<=images[image_path].height
                assert trim[0]+w+trim[2]==sw and trim[1]+h+trim[3]==sh
                return images[image_path].crop((x,y,x+w,y+h)),info,dict(name=name,canonical=canonical,atlas=image_path,region=[x,y,w,h],trim=trim)
            return cut
        def save(key,frames,clips,origin,scale,source,hit):
            assert frames and len({im.size for im,meta in frames})==1
            w,h=frames[0][0].size;cols=min(8,4096//w);rows=max(1,4096//h);capacity=cols*rows
            frame_info=[];files=[]
            for first in range(0,len(frames),capacity):
                chunk=frames[first:first+capacity];sheet=Image.new('RGBA',(w*min(cols,len(chunk)),h*math.ceil(len(chunk)/cols)))
                file=f'{key}-{len(files)+1}.png'
                for i,(im,meta) in enumerate(chunk):
                    x=(i%cols)*w;y=(i//cols)*h;sheet.paste(im,(x,y));frame_info.append(dict(**meta,file=file,rect=[x,y,w,h]))
                stream=io.BytesIO();sheet.save(stream,format='PNG');raw=stream.getvalue();outputs[file]=raw
                files.append(dict(file=file,sha256=sha(raw),size=list(sheet.size)))
            entries.append(dict(id=key,game=5,files=files,canvas=[w,h],origin=origin,displayScale=scale,fps=30,
                hitFrame=hit,animations=clips,frames=frame_info,source=source))
        animation_path='kr5/data/animations/all/game_animations_new.lua'
        animations=literal_table(read(animation_path));enemy_cut=atlas(PREFIX+'go_enemies_terrain_2.lua')
        for key,entity,prefix,clip_names,anchor,height,hit in [
            ('Acolyte','enemy_acolyte','acolyte',['idle','attack','sacrifice','death'],0.15,125,8),
            ('AcolyteTentacle','enemy_acolyte_tentacle','acolyte_tentacle',['idle','raise','attack','attack2','death'],0.15,145,10)]:
            frames=[];clips={};lookup={}
            for name in clip_names:
                a=animations[prefix+'_'+name];indices=[]
                for n in range(a['from'],a['to']+1):
                    frame=a.get('prefix',prefix)+f'_{n:04d}'
                    if frame not in lookup:
                        im,info,meta=enemy_cut(frame);sw,sh=array(info['size']);l,t,_,_=array(info['trim']);full=Image.new('RGBA',(sw,sh));full.paste(im,(l,t))
                        lookup[frame]=len(frames);frames.append((full,meta))
                    indices.append(lookup[frame])
                clips[name]=dict(indices=indices,loop=name=='idle',original=prefix+'_'+name)
            w,h=frames[0][0].size;bbox=frames[0][0].getbbox();assert bbox
            save(key,frames,clips,[w*.5,bbox[3]-2],round(height/(bbox[3]-bbox[1]),6),
                dict(entity=entity,animationTable=animation_path,atlas=PREFIX+'go_enemies_terrain_2.lua',prefix=prefix),hit)
        boss_cut=atlas(PREFIX+'go_stage16.lua');part_cache={}
        main_path='kr5/data/exoskeletons/overseerDef.lua';back_path='kr5/data/exoskeletons/overseer_backDef.lua'
        main_data=literal_table(read(main_path));back_data=literal_table(read(back_path))
        assert main_data['fps']==back_data['fps']==30 and main_data['partScaleCompensation']==back_data['partScaleCompensation']==1
        main_clips={a['name']:array(a['frames']) for a in array(main_data['animations'])}
        back_frames=array(array(back_data['animations'])[0]['frames'])
        mapping={'idle':'idle2','attack':'marktower2','slam':'marktower3','summon':'swaptowers1','death':'death'}
        def parts(data,frame,offset):
            for part in array(frame['parts']):
                if part.get('alpha',1)==0:continue
                name=part['name']
                # The original controller hides alternate damaged faces. Use
                # its default hurt0 skin; those are alternatives, not overlays.
                if data is main_data and any(tag in name for tag in ['_hurt1_','_hurt2_']):continue
                if name not in part_cache:part_cache[name]=boss_cut(name)
                im,info,meta=part_cache[name];w,h=im.size;sw,sh=array(info['size']);l,t,_,_=array(info['trim']);pivot=data['parts'][name];f=part['xform']
                # render_utils.lua: ox=.5*size-trim-offset/ref_scale;
                # LÖVE transforms the quad by R*Scale*Shear, then x/y translation.
                ox=.5*sw-l-pivot['offsetX']/.5;oy=.5*sh-t-pivot['offsetY']/.5
                c,s=math.cos(f['r']),math.sin(f['r']);sx,sy=f['sx']*.5,f['sy']*.5
                A=c*sx-f['ky']*s*sy;B=f['kx']*c*sx-s*sy;D=s*sx+f['ky']*c*sy;E=f['kx']*s*sx+c*sy
                det=A*E-B*D
                if abs(det)<1e-9:continue
                tx=f['x']+offset[0]-A*ox-B*oy;ty=f['y']+offset[1]-D*ox-E*oy
                yield im,(A,B,D,E,tx,ty),part.get('alpha',1)
        # Shared stable canvas across all clips, including death debris. Bounds
        # are computed from original transforms, never independently recentered.
        bound=[math.inf,math.inf,-math.inf,-math.inf]
        for frame in [f for name in mapping.values() for f in main_clips[name]]:
            for im,(A,B,D,E,tx,ty),alpha in parts(main_data,frame,(0,0)):
                for x,y in [(0,0),(im.width,0),(0,im.height),im.size]:
                    px,py=A*x+B*y+tx,D*x+E*y+ty;bound=[min(bound[0],px),min(bound[1],py),max(bound[2],px),max(bound[3],py)]
        for frame in back_frames:
            for im,(A,B,D,E,tx,ty),alpha in parts(back_data,frame,(20,-620)):
                for x,y in [(0,0),(im.width,0),(0,im.height),im.size]:
                    px,py=A*x+B*y+tx,D*x+E*y+ty;bound=[min(bound[0],px),min(bound[1],py),max(bound[2],px),max(bound[3],py)]
        bound=[math.floor(bound[0])-2,math.floor(bound[1])-2,math.ceil(bound[2])+2,math.ceil(bound[3])+2]
        factor=min(1,384/(bound[2]-bound[0]),384/(bound[3]-bound[1]));size=[math.ceil((bound[2]-bound[0])*factor),math.ceil((bound[3]-bound[1])*factor)]
        def draw(out,data,frame,offset,fade=1):
            for im,(A,B,D,E,tx,ty),alpha in parts(data,frame,offset):
                A*=factor;B*=factor;D*=factor;E*=factor;tx=(tx-bound[0])*factor;ty=(ty-bound[1])*factor;det=A*E-B*D
                corners=[(A*x+B*y+tx,D*x+E*y+ty) for x,y in [(0,0),(im.width,0),(0,im.height),im.size]]
                left=max(0,math.floor(min(x for x,y in corners)));top=max(0,math.floor(min(y for x,y in corners)))
                right=min(size[0],math.ceil(max(x for x,y in corners)));bottom=min(size[1],math.ceil(max(y for x,y in corners)))
                if right<=left or bottom<=top:continue
                tx-=left;ty-=top
                inv=(E/det,-B/det,(B*ty-E*tx)/det,-D/det,A/det,(D*tx-A*ty)/det)
                patch=im.transform((right-left,bottom-top),Image.Transform.AFFINE,inv,Image.Resampling.BICUBIC)
                if alpha*fade!=1:patch.putalpha(patch.getchannel('A').point(lambda a:round(a*alpha*fade)))
                out.alpha_composite(patch,(left,top))
        frames=[];clips={}
        for name,original in mapping.items():
            indices=[];sequence=main_clips[original]
            for i,fr in enumerate(sequence):
                out=Image.new('RGBA',size)
                draw(out,back_data,back_frames[i%len(back_frames)],(20,-620),max(0,1-i/90) if name=='death' else 1)
                draw(out,main_data,fr,(0,0));indices.append(len(frames));frames.append((out,dict(originalClip=original,originalFrame=i+1,backFrame=i%len(back_frames)+1)))
            clips[name]=dict(indices=indices,loop=name=='idle',original=original)
        idle_box=frames[0][0].getbbox();assert idle_box
        save('Overseer',frames,clips,[(0-bound[0])*factor,idle_box[3]],round(392/(idle_box[3]-idle_box[1]),6),
            dict(entity='controller_stage_16_overseer',main=main_path,back=back_path,backOffset=[20,-620],sourceBounds=bound,rasterScale=factor,
                hiddenSkins=['hurt1','hurt2'],affineReference='https://github.com/love2d/love/blob/11.5/src/common/Matrix.cpp',
                adaptation='Original head and back layers; default hurt0 skin, alternate damage skins hidden as original controller. Original idle/mark/swap/death clips map to turn actions. Back fades during death. Full source FPS retained; no extra gameplay hits.'),40)
    manifest=dict(version=1,game=5,entries=entries,originalHashes=originals,
        notes='No Lua execution. All HD DDS frames restored from trim/aliases. EXO uses source part pivots and affine transforms, pre-rendered to bounded PNG pages; original game files unchanged.')
    outputs['sources.json']=(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n').encode('utf-8')
    if check:
        assert {p.name for p in OUT.iterdir() if p.is_file()}==set(outputs)
        for name,raw in outputs.items():assert (OUT/name).read_bytes()==raw,name
    else:
        OUT.mkdir(parents=True,exist_ok=True)
        for name,raw in outputs.items():(OUT/name).write_bytes(raw)
    print(json.dumps(dict(check=check,monsters=len(entries),pngs=len(outputs)-1,frames=sum(len(e['frames']) for e in entries),clips=sum(len(e['animations']) for e in entries),pngBytes=sum(len(raw) for name,raw in outputs.items() if name.endswith('.png')))))

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'));p.add_argument('--check',action='store_true');a=p.parse_args();main(a.common,a.check)
