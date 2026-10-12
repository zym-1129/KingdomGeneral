"""Extract original soldier frames, restoring trim/aliases; never execute Lua.

Only literal animation tables are interpreted (a closed table opcode whitelist).
Game templates are inspected as constants/assignments, never evaluated.
"""
import argparse
import copy
import hashlib
import io
import json
import math
import plistlib
import re
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import GAMES, read_atlas
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'src/KingdomGeneral/Assets/SoldierAnimations'
SPECS = [
    ('Militia',1,'soldier_militia','soldiermilitia',0.17,5,['attack']),
    ('Footman',1,'soldier_footmen','soldierfootmen',0.17,5,['attack']),
    ('Knight',1,'soldier_knight','soldierknight',0.17,5,['attack']),
    ('Paladin',1,'soldier_paladin','soldier_paladin',0.17,5,['attack','attack2','holystrike']),
    ('Barbarian',1,'soldier_barbarian','soldier_barbarian',0.3,5,['attack','attack2']),
    ('BladeSinger',3,'soldier_blade','soldier_blade',0.2,6,['attack1','attack2','attack3']),
    ('DesertWarrior',2,'soldier_sand_warrior','soldier_sand_warrior',0.2,4,['attack']),
]

def sha(raw): return hashlib.sha256(raw).hexdigest()

def literal_animations(raw):
    p, = prototypes(raw)
    assert p['version']==1 and p['nnum']==0 and p['params']==p['uv']==0
    regs={}; result=None
    for op,a,c,b in p['code']:
        if op==51: regs[a]=copy.deepcopy(p['gc'][c+256*b])
        elif op==50: regs[a]={}
        elif op==37: regs[a]=p['gc'][c+256*b]
        elif op==58: regs[b][p['gc'][c]]=regs[a]
        elif op==57: regs[b][regs[c]]=regs[a]
        elif op==59: regs[b][c]=regs[a]
        elif op==72: result=regs[a]
        else: raise ValueError(('Non-literal animation opcode',op))
    return result['animations']

def numbers(text): return list(map(int,re.findall(r'-?\d+',text)))

def prefix_assignments(raw):
    result=[]
    for p in prototypes(raw):
        assert p['version']==1
        for i in range(len(p['code'])-1):
            v,s=p['code'][i:i+2]
            if v[0]==37 and s[0]==58 and s[1]==v[1] and p['gc'][s[2]]=='prefix':
                result.append(dict(value=p['gc'][v[2]+256*v[3]],instruction=i))
        for i in range(len(p['code'])-2):
            k,v,s=p['code'][i:i+3]
            if k[0]==v[0]==37 and s[0]==57 and s[1]==v[1] and s[2]==k[1] and p['gc'][k[2]+256*k[3]]=='prefix':
                result.append(dict(value=p['gc'][v[2]+256*v[3]],instruction=i))
    return result

def main(common,check):
    entries=[]; original_hashes={}; outputs={}
    def record(path,raw):
        original_hashes[path]=sha(raw)
        return raw
    def finish(key,game,entity,anchor,hit,animations,frames,source):
        # A common untrimmed canvas preserves the original pivot through every frame.
        assert len({im.size for im,info in frames})==1, key
        w,h=frames[0][0].size; cols=min(8,len(frames)); rows=math.ceil(len(frames)/cols)
        sheet=Image.new('RGBA',(w*cols,h*rows)); frame_info=[]
        for i,(im,info) in enumerate(frames):
            x,y=(i%cols)*w,(i//cols)*h;sheet.paste(im,(x,y))
            frame_info.append(dict(**info,rect=[x,y,w,h]))
        stream=io.BytesIO();sheet.save(stream,format='PNG');raw=stream.getvalue();file=key+'.png'
        outputs[file]=raw
        bbox=frames[0][0].getbbox(); assert bbox is not None
        display_scale=round(84/(bbox[3]-bbox[1]),6) if key!='HolyStrike' else 2.0
        entries.append(dict(id=key,game=game,entity=entity,file=file,sha256=sha(raw),
            size=list(sheet.size),canvas=[w,h],anchor=[0.5,anchor],displayScale=display_scale,
            fps=30,hitFrame=hit,animations=animations,frames=frame_info,source=source))

    for g in [1,2,3]:
        directory=common/GAMES[g];exe=directory/(GAMES[g]+'.exe')
        record(str(exe),exe.read_bytes())
        with zipfile.ZipFile(exe) as z:
            cr=record(f'{g}:all/constants.lua',z.read('all/constants.lua'))
            fps=[]
            for p in prototypes(cr):
                for i,(op,a,c,b) in enumerate(p['code']):
                    if op==53 and p['gc'][c+256*b]=='FPS':
                        prior=p['code'][i-1];assert prior==(39,a,30,0);fps.append(30)
            assert fps==[30]
            anim_path=f'kr{g}/data/game_animations.lua';ar=record(f'{g}:{anim_path}',z.read(anim_path));anims=literal_animations(ar)
            metadata=f'_assets/kr{g}-desktop/images/fullhd/'+('go_hero_alric.lua' if g==2 else 'go_towers.lua')
            mr=record(f'{g}:{metadata}',z.read(metadata)); atlas=read_atlas(mr)
            if g==1:
                common_template=z.read('all/templates.lua');template=z.read('kr1/game_templates.lua')
                record('1:all/templates.lua',common_template);record('1:kr1/game_templates.lua',template)
            else:
                template=z.read(f'kr{g}/game_templates.lua');record(f'{g}:kr{g}/game_templates.lua',template)
            constants=[v for p in prototypes(template) for v in p['gc'] if isinstance(v,str)]
            aliases={alias:(name,info) for name,info in atlas.items() for alias in info.get('alias',{}).values() if isinstance(alias,str)}
            image_cache={}
            def frame(name):
                canonical,info=(name,atlas[name]) if name in atlas else aliases[name]
                path=metadata.rsplit('/',1)[0]+'/'+info['a_name']
                if path not in image_cache:
                    raw=record(f'{g}:{path}',z.read(path));image_cache[path]=Image.open(io.BytesIO(raw)).convert('RGBA')
                x,y,w,h=[info['f_quad'][i] for i in range(1,5)]
                sw,sh=[info['size'][i] for i in (1,2)];l,t,r,b=[info['trim'][i] for i in range(1,5)]
                assert l+w+r==sw and t+h+b==sh and x+w<=image_cache[path].width and y+h<=image_cache[path].height
                im=Image.new('RGBA',(sw,sh));im.paste(image_cache[path].crop((x,y,x+w,y+h)),(l,t))
                return im,dict(name=name,canonical=canonical,atlas=path,region=[x,y,w,h],trim=[l,t,r,b])
            specs=[s for s in SPECS if s[1]==g]
            if g==1:specs.append(('HolyStrike',1,'decal_paladin_holystrike','decal_paladin_holystrike',0.5,0,[]))
            for key,game,entity,prefix,anchor,hit,attacks in specs:
                if key=='HolyStrike':
                    metadata='_assets/kr1-desktop/images/fullhd/go_decals.lua';record('1:'+metadata,z.read(metadata));atlas=read_atlas(z.read(metadata))
                    aliases={alias:(name,info) for name,info in atlas.items() for alias in info.get('alias',{}).values() if isinstance(alias,str)}
                    chosen={'effect':anims[prefix]}
                else:
                    assert entity in constants or (g==1 and entity.encode() in common_template)
                    bindings=[v for v in prefix_assignments(template)+(prefix_assignments(common_template) if g==1 else []) if v['value']==prefix]
                    assert bindings, ('Missing literal render prefix assignment',entity,prefix)
                    chosen={name:anims[prefix+'_'+name] for name in ['idle',*attacks,'death']}
                frames=[]; clips={}
                for name,a in chosen.items():
                    indices=[]
                    for i in range(a['from'],a['to']+1):
                        indices.append(len(frames));frames.append(frame(f"{a['prefix']}_{i:04}"))
                    clips[name]=dict(indices=indices,loop=name=='idle',originalKey=prefix if key=='HolyStrike' else prefix+'_'+name,
                        originalRange=[a['from'],a['to']],originalPrefix=a['prefix'])
                finish(key,g,entity,anchor,hit,clips,frames,dict(animationFile=anim_path,metadata=metadata,
                    template='all/templates.lua + kr1/game_templates.lua' if g==1 else f'kr{g}/game_templates.lua',
                    hitTiming='KR1 inherited melee fts(5), holystrike fts(15); KR2 fts(4); BladeSinger display marker 6 (adaptation, not claimed original timing)',
                    renderPrefixBindings=bindings if key!='HolyStrike' else [],fpsBinding='all/constants.lua FPS=30',
                    animationSha256=sha(ar),metadataSha256=sha(z.read(metadata))))

    directory=common/GAMES[4];unit_path='KR4/Settings/units_settings.plist';units=plistlib.loads(record('4:'+unit_path,(directory/unit_path).read_bytes()))
    unit=units['fallen_ones']['fallen_ones_gargoyle'];assert unit['animations']['animations_file']=='spirit_mausoleum_lvl4_gargoyle_animations.plist'
    anim_path='KR4/Animations/Races/FallenOnes/Towers/Mage/Extras/'+unit['animations']['animations_file'];ar=record('4:'+anim_path,(directory/anim_path).read_bytes())
    anims=plistlib.loads(ar)['animations'];metadata='KR4/Sprites/HD/Gameplay/Races/FallenOnes/kr4_fallen_ones_spirit_mausoleum.plist'
    mr=record('4:'+metadata,(directory/metadata).read_bytes());table=plistlib.loads(mr)
    path=str(Path(metadata).parent/table['metadata']['textureFileName']).replace('\\','/');raw=record('4:'+path,(directory/path).read_bytes());atlas=Image.open(io.BytesIO(raw)).convert('RGBA')
    frames=[];clips={}
    for name in ['idle','attack','death']:
        a=anims['spirit_mausoleum_lvl4_gargoyle_'+name];indices=[]
        for i in range(a['fromIndex'],a['toIndex']+1):
            frame_name=f"{a['prefix']}_{i:04}.png";info=table['frames'][frame_name]
            x,y,w,h=numbers(info['textureRect']);sw,sh=numbers(info['spriteSourceSize']);ox,oy=numbers(info['spriteOffset']);pw,ph=numbers(info['spriteSize'])
            crop=atlas.crop((x,y,x+(h if info['textureRotated'] else w),y+(w if info['textureRotated'] else h)))
            if info['textureRotated']:crop=crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size==(pw,ph);l,t=(sw-pw)//2+ox,(sh-ph)//2-oy
            im=Image.new('RGBA',(sw,sh));im.paste(crop,(l,t));indices.append(len(frames))
            frames.append((im,dict(name=frame_name,canonical=frame_name,atlas=path,region=[x,y,w,h],rotated=info['textureRotated'],trim=[l,t,sw-l-pw,sh-t-ph])))
        clips[name]=dict(indices=indices,loop=name=='idle',originalKey='spirit_mausoleum_lvl4_gargoyle_'+name,originalRange=[a['fromIndex'],a['toIndex']],originalPrefix=a['prefix'])
    finish('Gargoyle',4,'fallen_ones_gargoyle',unit['anchor']['y'],14,clips,frames,dict(animationFile=anim_path,metadata=metadata,template=unit_path,animationSha256=sha(ar),metadataSha256=sha(mr),hitTiming=unit['skills'][3]['action_time']))
    outputs['sources.json']=(json.dumps(dict(fps=30,entries=entries,originalHashes=original_hashes,
        method='Original fullhd/HD frames; aliases resolved, trim/rotation restored on unscaled transparent canvas; frame order preserved; no Lua execution'),ensure_ascii=False,indent=2)+'\n').encode()
    if not check:OUT.mkdir(parents=True,exist_ok=True)
    for file,raw in outputs.items():
        if check:assert (OUT/file).read_bytes()==raw,file
        else:(OUT/file).write_bytes(raw)
    assert {p.name for p in OUT.iterdir()}==set(outputs)
    print(json.dumps(dict(soldiers=8,holyStrikeEffect=True,frames=sum(len(e['frames']) for e in entries),files=len(outputs),check=check)))

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'));p.add_argument('--check',action='store_true');a=p.parse_args();main(a.steam_common,a.check)
