"""Original attack/skill-only KR effects. Closed literal readers; no Lua execution.

Restores trim/aliases/rotation, rasterizes literal EXO3 affine layers. Does not
extract a tower actor. User-excluded passive/defensive barracks skills stay silent.
"""
import argparse, hashlib, io, json, math, plistlib, re, zipfile
from pathlib import Path
from PIL import Image
from extract_technology_portraits import GAMES
from extract_hero_portraits import read_atlas
from extract_soldier_animations import literal_animations, numbers
from kr_literal_tables import array
from kr_plain_literal import read_literal
from kr_luajit_constants import prototypes
import combat_effect_sequences as complete
import combat_effect_controller_ports as controllers

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'src/KingdomGeneral/Assets/CombatEffects'

# Asset key, source game, animation key (or @literal frame), visible maximum size.
SPRITES=[
 ('ArterialBlood',2,'bleeding_big_red',150),
 ('AssassinHit',2,'blood_splat_red',135),
 ('BladeHit',3,'blood_splat_red',135),
 ('OakSpearHit',3,'fx_spear_forest_oak_hit',185),
 ('Shrapnel',1,'explosion_shrapnel',260),
 ('CrossbowBolt',2,'@proy_crossbow_special',125),
 ('LavaSmoke',2,'towerdwaarp_sfx_smoke',230),
 ('LavaGround',2,'@EarthquakeTower_Lava1',260),
 ('Fireball',1,'fireball_proyectile',110),
 ('FireballHit',1,'fireball_explosion',260),
 ('ClusterHit',1,'explosion_fragment',235),
 ('ThunderHit',3,'fx_power_thunder_explosion_half',260),
 ('ThunderRay',3,'@ray_0001',620),
 ('FireColumn',5,'dwarven_flamespitter_tower_scorching_torches_fx_idle',350),
 ('FinalBolt',5,'ballista_tower_special_arrow_idle',150),
 ('FinalHit',5,'ballista_tower_special_hit_idle',240),
 ('OverseerRay',5,'overseer_fx_overseer_destroyray_loop',720),
 ('OverseerHit',5,'overseer_fx_overseer_proyectile_explosion_run',310),
 ('OverseerCrater',5,'overseer_fx_overseer_crater_run',390),
 ('FrostSpikes',6,'elora_multi_spiker_1_in',310),
 ('SanctuaryShield',6,'light_priestess_FX_skill_a_shield_big_in',200),
 ('SanctuaryHeal',6,'light_priestess_FX_skill_a_healing_loop',180),
 ('ArrowLaser',6,'arrow_laser_idle',290),
]
PLISTS=[
 ('SoulFall','power_soul_impact_animations.plist','power_soul_impact_run',300),
 ('SoulHit','power_soul_impact_explosion_animations.plist','power_soul_impact_explosion_run',360),
 ('StormCloud','deep_devils_reef_tower_storm_cloud_animations.plist','deep_devils_reef_tower_storm_cloud_shoot',260),
 ('StormBolt','deep_devils_reef_tower_storm_bolt_animations.plist','deep_devils_reef_tower_storm_bolt_travel',310),
]
EXOS=[
 ('RevealHit','go_towers_archers/archerarrow3_hitDef.exo3','armor_breaker_hit_fx',200),
 ('RoyalEdict','go_power_royal_edict/royal_edict_towerbuffDef.exo3','start',310),
 ('Teleport','go_power_teleportation_sigil/tp_fx_defaultDef.exo3','run',300),
]

def route(id,effects,target='selected',repeat=1,gap=0,travel=False):
    return dict(cardId='GENERAL_'+id,effects=effects,target=target,repeat=repeat,gap=gap,travel=travel)
ROUTES=[
 route('SWORD_THRUST',['ArterialBlood']),
 route('FOCUS_FIRE',['RevealHit']),
 route('ANTI_CAVALRY',['OakSpearHit'],repeat=2,gap=.12),
 route('FOREST_AMBUSH',['AssassinHit']),
 route('CLEAR_STRAGGLERS',['Shrapnel'],'enemies'),
 route('REPEATING_CROSSBOW',['CrossbowBolt'],'selected',5,.08,True),
 route('ARTILLERY_COVER',['LavaGround','LavaSmoke'],'enemies'),
 route('BRAVE_CHARGE',['BladeHit'],'selected',2,.1),
 route('GARRISON',['SanctuaryShield','SanctuaryHeal'],'allies'),
 route('HELLFIRE_PILLAR',['FireColumn'],'enemies'),
 route('DRAGON_BREATH',['StormCloud','StormBolt'],'selected',5,.1),
 route('FINISHING_FIRE',['FinalBolt','FinalHit'],'enemyArea',1,0,True),
 route('RAIN_OF_ARROWS',['ArrowLaser'],'selected',4,.1,True),
 route('FOUR_FRONT_ASSAULT',['ClusterHit'],'enemies',3,.1),
 route('RAIN_OF_FIRE',['Fireball','FireballHit'],'enemies',1,0,True),
 route('LIGHTNING_BOLT',['FlashLightning'],'selected'),
 route('ICE_LANCE',['FrostSpikes']),
 route('SOUL_IMPACT',['SoulFall','SoulHit'],'enemies'),
 route('RUNE_SHIELD',['RoyalEdict'],'owner'),
 route('HOLY_AEGIS',['Teleport'],'enemies'),
 route('THUNDER_STRIKE',['ThunderRay','ThunderHit'],'resolved'),
]
EXCLUDED={
 'GENERAL_SHIELD_BASH':'纯被动：多重战斧不添加特效。',
 'GENERAL_SCOUT_REPORT':'原作驯鹰者为被动范围/伤害加成，不添加特效。',
 'GENERAL_ROYAL_ARSENAL':'原作知识之卷为被动光环，不添加特效。',
 'GENERAL_TACTICAL_RETREAT':'兵营防御技能完美闪避，不添加特效。',
 'GENERAL_REINFORCEMENTS':'用户指定呼叫援军不添加法术特效。',
}
def sha(raw):return hashlib.sha256(raw).hexdigest()

def main(common,fl_root,check):
    originals={};outputs={};entries=[]
    def record(key,raw):originals[key]=sha(raw);return raw
    archives={g:zipfile.ZipFile(common/GAMES[g]/(GAMES[g]+'.exe')) for g in [1,2,3,5,6]}
    for g,z in archives.items():record(str(common/GAMES[g]/(GAMES[g]+'.exe')),Path(z.filename).read_bytes())
    def read(g,path):return record(f'{g}:{path}',archives[g].read(path))
    indexes={};images={};animation_cache={}
    def index(g):
        if g not in indexes:
            pre=f'_assets/kr{g}-desktop/images/'+('fullhd/' if g<4 else 'ipadhd_bc3/' if g==5 else 'fullhd_bc3/')
            result={}
            for path in sorted(n for n in archives[g].namelist() if n.startswith(pre) and n.endswith('.lua') and '/go_' in n):
                a=read_atlas(archives[g].read(path))
                for name,info in a.items():
                    if not isinstance(info,dict) or 'f_quad' not in info:continue
                    result.setdefault(name,(name,info,path))
                    for alias in info.get('alias',{}).values():
                        if isinstance(alias,str):result.setdefault(alias,(name,info,path))
            indexes[g]=result
        return indexes[g]
    def cut(g,name):
        canonical,info,metadata=index(g)[name];read(g,metadata)
        path=metadata.rsplit('/',1)[0]+'/'+info['a_name']
        if (g,path) not in images:images[g,path]=Image.open(io.BytesIO(read(g,path))).convert('RGBA')
        atlas=images[g,path];x,y,w,h=array(info['f_quad']);sw,sh=array(info['size']);l,t,r,b=array(info['trim'])
        assert x>=0 and y>=0 and x+w<=atlas.width and y+h<=atlas.height and l+w+r==sw and t+h+b==sh
        full=Image.new('RGBA',(sw,sh));full.paste(atlas.crop((x,y,x+w,y+h)),(l,t))
        return full,dict(name=name,canonical=canonical,metadata=metadata,atlas=path,region=[x,y,w,h],trim=[l,t,r,b]),info
    def animations(g):
        if g not in animation_cache:
            if g<4:
                path=f'kr{g}/data/game_animations.lua';a=literal_animations(read(g,path));a={k:(v,path) for k,v in a.items()}
            else:
                a={}
                for path in sorted(n for n in archives[g].namelist() if '/animations/' in n and n.endswith('.lua') and 'game_animations' not in n):
                    raw=archives[g].read(path)
                    try:d=read_atlas(raw)
                    except (AssertionError,ValueError):continue
                    for k,v in d.items():
                        if isinstance(v,dict) and 'prefix' in v:a[k]=(v,path)
            animation_cache[g]=a
        return animation_cache[g]
    def save(key,g,frames,maxsize,source,origin=None):
        if key in ['SoulFall','SoulRay','FlashLightning','ThunderRay','ThunderRayAlt']:
            origin=[frames[0][0].width*.5,frames[0][0].height]
            source['presentationAnchor']='bottom-center beam/lightning endpoint on StS2 ground'
        if key=='SoulHit':
            # KR4 explosion.anchor=(.5,.5) is defined on the untrimmed source.
            origin=[frames[0][0].width*.5,frames[0][0].height*.5]
            source['anchor']=[.5,.5]
        if key=='FireballHit':
            # KR1 fx_fireball_explosion anchor=(.5,.15), original y-up.
            origin=[frames[0][0].width*.5,frames[0][0].height*.85]
            source['anchor']=[.5,.15]
        anchors={'OakSpear':[.8260869565,.5],'Shrapnel':[.5,.2],
          'StormCloud':[.5,.166],'StormCloudTravel':[.5,.166],'StormHit':[.5,.625]}
        if key in anchors:
            ax,ay=anchors[key];origin=[frames[0][0].width*ax,frames[0][0].height*(1-ay)]
            source['anchor']=[ax,ay]
        # All original frames retain one common origin, including sparse frames.
        w=max(im.width for im,meta in frames);h=max(im.height for im,meta in frames)
        assert all(im.size==(w,h) for im,meta in frames),(key,'unstable source canvas')
        bbox=None
        for im,meta in frames:
            b=im.getbbox()
            if b:bbox=b if bbox is None else (min(bbox[0],b[0]),min(bbox[1],b[1]),max(bbox[2],b[2]),max(bbox[3],b[3]))
        assert bbox,key
        # Crop only the union, preserving motion; native scale is applied later.
        if origin is None and key.startswith(('WinterTornado','WinterGround','SanctuaryShield')):origin=[w/2,h/2]
        x0,y0,x1,y1=bbox;frames=[(im.crop(bbox),meta) for im,meta in frames];w,h=x1-x0,y1-y0
        origin=([w/2,h] if key in ['FireColumn','FrostSpikes','SoulHit','ThunderHit'] else [w/2,h/2]) if origin is None else [origin[0]-x0,origin[1]-y0]
        columns=min(8,max(1,4096//w));capacity=columns*max(1,4096//h);files=[];records=[]
        assert w<=4096 and h<=4096
        for first in range(0,len(frames),capacity):
            chunk=frames[first:first+capacity];sheet=Image.new('RGBA',(min(columns,len(chunk))*w,math.ceil(len(chunk)/columns)*h));file=f'{key}-{len(files)+1}.png'
            for i,(im,meta) in enumerate(chunk):
                x=i%columns*w;y=i//columns*h;sheet.paste(im,(x,y));records.append(dict(**meta,file=file,rect=[x,y,w,h]))
            stream=io.BytesIO();sheet.save(stream,format='PNG');raw=stream.getvalue();outputs[file]=raw
            files.append(dict(file=file,sha256=sha(raw),size=list(sheet.size)))
        entries.append(dict(id=key,game=g,fps=30,canvas=[w,h],origin=origin,displayScale=round(maxsize/max(w,h),6),
            files=files,frames=records,source=source))
    for key,g,anim,maxsize in SPRITES+complete.SPRITES+controllers.SPRITES:
        if anim.startswith('@'):names=[anim[1:]];source={'literalFrame':names[0]}
        else:
            a,path=animations(g)[anim];read(g,path)
            nums=array(a['frames']) if 'frames' in a else list(range(a['from'],a['to']+1))
            nums=array(a.get('pre',{}))+nums+array(a.get('post',{}))
            if key=='OverseerCrater':
                # KR5's table says 33, but its installed atlas ends at 32.
                # Keep the 32 real frames; do not invent the missing source frame.
                assert nums==list(range(1,34));nums=nums[:-1]
            names=[a['prefix']+f'_{n:04}' for n in nums];source=dict(animationTable=path,animation=anim,range=nums)
        frames=[]
        for name in names:
            try:im,meta,info=cut(g,name)
            except KeyError:
                assert name.endswith('_0001');im,meta,info=cut(g,name[:-5])
            frames.append((im,meta))
        if key=='ThunderHit':
            # The original asset is a half-impact. Display a mirrored pair as
            # one complete impact. Remove the transparent authoring margin at
            # the cut edge first, otherwise the two halves have a visible gap.
            paired=[]
            edge=max(im.getbbox()[2] for im,_ in frames if im.getbbox())
            for im,meta in frames:
                im=im.crop((0,0,edge,im.height))
                full=Image.new('RGBA',(im.width*2,im.height));full.paste(im,(0,0));full.paste(im.transpose(Image.Transpose.FLIP_LEFT_RIGHT),(im.width,0))
                paired.append((full,dict(**meta,adaptation='Mirrored original half-impact pair at opaque cut edge',cutEdge=edge)))
            frames=paired
        save(key,g,frames,maxsize,source)
    g4=common/GAMES[4];pi={};pimages={}
    def pcut(name):
        if not pi:
            for path in sorted((g4/'KR4/Sprites/HD').rglob('*.plist')):
                d=plistlib.loads(path.read_bytes())
                for n,info in d.get('frames',{}).items():pi.setdefault(n,(info,path,d['metadata']))
        info,path,metadata=pi[name];record('4:'+path.relative_to(g4).as_posix(),path.read_bytes())
        tex=path.parent/metadata['textureFileName']
        if tex not in pimages:pimages[tex]=Image.open(io.BytesIO(record('4:'+tex.relative_to(g4).as_posix(),tex.read_bytes()))).convert('RGBA')
        x,y,w,h=numbers(info['textureRect']);sw,sh=numbers(info['spriteSourceSize']);ox,oy=map(float,re.findall(r'-?\d+(?:\.\d+)?',info['spriteOffset']));pw,ph=numbers(info['spriteSize'])
        crop=pimages[tex].crop((x,y,x+(h if info['textureRotated'] else w),y+(w if info['textureRotated'] else h)))
        if info['textureRotated']:crop=crop.transpose(Image.Transpose.ROTATE_90)
        assert crop.size==(pw,ph);l,t=round((sw-pw)/2+ox),round((sh-ph)/2-oy)
        full=Image.new('RGBA',(sw,sh));full.paste(crop,(l,t))
        return full,dict(name=name,metadata=path.relative_to(g4).as_posix(),atlas=tex.relative_to(g4).as_posix(),region=[x,y,w,h],rotated=info['textureRotated'])
    for key,basename,anim,maxsize in PLISTS+complete.PLISTS:
        if basename.startswith('@'):
            frames=[pcut(basename[1:])]
            save(key,4,frames,maxsize,dict(literalFrame=basename[1:]))
            continue
        path,=list((g4/'KR4/Animations').rglob(basename));raw=record('4:'+path.relative_to(g4).as_posix(),path.read_bytes());a=plistlib.loads(raw)['animations'][anim]
        frames=[pcut(a['prefix']+f'_{i:04}.png') for i in range(a['fromIndex'],a['toIndex']+1)]
        save(key,4,frames,maxsize,dict(animationTable=path.relative_to(g4).as_posix(),animation=anim))
    for key,relative,clip,maxsize in EXOS+complete.EXOS+controllers.EXOS:
        path='kr6/data/exoskeletons/'+relative;d=read_literal(read(6,path));assert d['version']==3 and d['fps']==30
        sourceframes=array(next(a for a in array(d['animations']) if a['name']==clip)['frames']);cache={}
        def parts(frame):
            for p in array(frame):
                typ,idx,alpha,x,y,sx,sy,r,kx,ky=array(p)
                if typ==8 or alpha==0:continue
                assert typ==1,typ
                name,pox,poy=array(d['parts'][idx])
                if name not in cache:cache[name]=cut(6,name)
                full,meta,info=cache[name];l,t,rr,bb=array(info['trim']);im=full.crop((l,t,full.width-rr,full.height-bb))
                # fullhd_bc3 ref_scale=1; EXO compensation is source authoring
                # metadata, not an additional render-time factor (render_utils).
                ox=.5*full.width-l-pox;oy=.5*full.height-t-poy
                c,s=math.cos(r),math.sin(r);A=c*sx-ky*s*sy;B=kx*c*sx-s*sy;D=s*sx+ky*c*sy;E=kx*s*sx+c*sy
                det=A*E-B*D
                if abs(det)<1e-9:continue
                yield im,(A,B,D,E,x-A*ox-B*oy,y-D*ox-E*oy),alpha,name
        bounds=[math.inf,math.inf,-math.inf,-math.inf]
        for fr in sourceframes:
            for im,(A,B,D,E,tx,ty),alpha,name in parts(fr):
                for x,y in [(0,0),(im.width,0),(0,im.height),im.size]:
                    xx,yy=A*x+B*y+tx,D*x+E*y+ty;bounds=[min(bounds[0],xx),min(bounds[1],yy),max(bounds[2],xx),max(bounds[3],yy)]
        bounds=[math.floor(bounds[0])-2,math.floor(bounds[1])-2,math.ceil(bounds[2])+2,math.ceil(bounds[3])+2]
        size=[bounds[2]-bounds[0],bounds[3]-bounds[1]];frames=[]
        for i,fr in enumerate(sourceframes):
            out=Image.new('RGBA',size)
            for im,(A,B,D,E,tx,ty),alpha,name in parts(fr):
                tx-=bounds[0];ty-=bounds[1];det=A*E-B*D
                inv=(E/det,-B/det,(B*ty-E*tx)/det,-D/det,A/det,(D*tx-A*ty)/det)
                patch=im.transform(tuple(size),Image.Transform.AFFINE,inv,Image.Resampling.BICUBIC)
                if alpha!=1:patch.putalpha(patch.getchannel('A').point(lambda a:round(a*alpha)))
                out.alpha_composite(patch)
            frames.append((out,dict(originalFrame=i+1,originalClip=clip)))
        save(key,6,frames,maxsize,dict(exo=path,clip=clip,parts=sorted(cache)),[-bounds[0],-bounds[1]])
    # The user's existing FL first-game Flash source supplies its actual 10-frame
    # lightning, not a substitute from Origins or a repeated icon.
    animation_path='kr3/data/game_animations-rebbborn.lua';raw=record('FL:'+animation_path,(fl_root/animation_path).read_bytes())
    assert re.search(rb'lightning_attack\s*=\s*{\s*prefix\s*=\s*"power_lightning",\s*to\s*=\s*10,\s*from\s*=\s*1',raw)
    metadata='kr3-desktop/assets/images/fullhd/gui_common_123mod.lua';a=read_literal(record('FL:'+metadata,(fl_root/metadata).read_bytes()));frames=[]
    for i in range(1,11):
        name=f'power_lightning_{i:04}';info=a[name];path=metadata.rsplit('/',1)[0]+'/'+info['a_name']
        im=Image.open(io.BytesIO(record('FL:'+path,(fl_root/path).read_bytes()))).convert('RGBA');x,y,w,h=array(info['f_quad']);sw,sh=array(info['size']);l,t,r,b=array(info['trim'])
        assert l+w+r==sw and t+h+b==sh
        full=Image.new('RGBA',(sw,sh));full.paste(im.crop((x,y,x+w,y+h)),(l,t));frames.append((full,dict(name=name,atlas=path,region=[x,y,w,h])))
    save('FlashLightning',1,frames,650,dict(sourceVariant='FL first-game Flash lightning',animationTable=animation_path,animation='lightning_attack'))
    # Prove template references from original bytes; source strings are inspected,
    # not executed. Individual animation tables and atlas bytes above are hashed.
    evidence={}
    for g in [1,2,3,5,6]:
        path='all/templates.lua' if g==1 else f'kr{g}/'+('game_templates.lua' if g<4 else 'templates_game.lua')
        raw=read(g,path);strings=[v for p in prototypes(raw) for v in p['gc'] if isinstance(v,str)]
        evidence[str(g)]=dict(template=path,sha256=sha(raw),relevantConstants=sorted({s for s in strings if re.search(r'shrapnel|cluster|bleeding|lava|multishot|blood_splat|spear_forest|overseer_fx|fx_power_thunder|royal_edict|tp_fx_default|archerarrow3_hit|light_priestess_FX_skill_a',s)}))
    for path in ['KR4/Settings/power_settings.plist','KR4/Settings/units_settings.plist']:
        record('4:'+path,(g4/path).read_bytes())
    for r in ROUTES:
        r['impactDelay']=.4 if r['cardId']=='GENERAL_HELLFIRE_PILLAR' else .43 if r['cardId']=='GENERAL_SOUL_IMPACT' else .22 if r['travel'] else .07
    recipes=complete.sequences()
    controllers.apply(recipes,entries)
    for r in ROUTES:
        recipe=recipes[r['cardId']]
        r['sequence']=recipe['sequence']
        r['effects']=list(dict.fromkeys(c['effect'] for c in r['sequence']))
        if r['cardId']=='GENERAL_SOUL_IMPACT':
            r['controller']='kr4SoulImpact'
            r['effects']+=['SoulSpirit','SoulSpiritHit','SoulSpiritTrail']
        if recipe['wait'] is not None:r['impactDelay']=recipe['wait']
        if r['cardId'] in ['GENERAL_RAIN_OF_FIRE','GENERAL_SOUL_IMPACT','GENERAL_FOUR_FRONT_ASSAULT']:
            r['target']='enemyArea';r['repeat']=1;r['gap']=0
        if r['cardId']=='GENERAL_DRAGON_BREATH':r['repeat']=1;r['gap']=0;r['target']='enemies'
        if r['cardId']=='GENERAL_RAIN_OF_ARROWS':r['gap']=.3
        if r['cardId']=='GENERAL_REPEATING_CROSSBOW':r['gap']=3/30
        if r['cardId']=='GENERAL_ANTI_CAVALRY':r['gap']=.28
    # Read native controller fields, not just the animation clip FPS.
    power_cfg=plistlib.loads((g4/'KR4/Settings/power_settings.plist').read_bytes())
    units_cfg=plistlib.loads((g4/'KR4/Settings/units_settings.plist').read_bytes())
    soul=power_cfg['power_soul_impact']['object']
    cloud=units_cfg['deep_devils']['deep_devils_shooter_lvl4']['skills'][0]['object']
    assert soul['object']['delay']==.8 and soul['call_damned']['proyectile']['impulse']['duration']==.5
    assert cloud['proyectile']['duration']==.633 and cloud['proyectile']['hit_time']==.066
    reference_timing={
      'GENERAL_RAIN_OF_FIRE':dict(source='all/scripts.lua power_fireball/control + all/templates.lua',burstInterval=.33,initialSpeed=300,maxSpeed=450,accelerationFactor=.05,emissionRate=60,viewportFlightSourceDistance=215,userFallDuration=.3,userMovementRate=5/3),
      'GENERAL_SOUL_IMPACT':dict(source='KR4/Settings/power_settings.plist + native KRPowerControllerSoulImpact / KRCOSoulImpactRayController / KRBulletWithForce',
        evidence='docs/reference/kr4-soul-impact-native.json',rainInterval=.8,mainImpacts=4,stormExtraImpacts=2,stormInitialDelay=.8,stormInterval=.4,
        maxDistinctSpectres=4,impactCallback=.566,spiritImpulseDuration=.5,maxSpeed=5,maxForce=120,forceMultiplier=10,
        particleInterval=.03,echoChance=.25,echoDelay=1,rayWidthCycle=[.5,1.6,1],rayWidthStep=.2,rayHeightScale=400,rayTiles=7,rayTileSpacing=306,
        splitOrigin='ground impact',nativeCppTriggerVerified=True,fullCppSourceRecovered=False,fixedVisualTick=1/60,
        adaptations=['StS2 static enemy centers/feet replace original unit paths','HD source pixels and original world coordinates share one scale',
          'Local seeded cosmetic random only; no original damage/stun/slow/cooldown effects imported','Finite six-second projectile safety lifetime']),
      'GENERAL_DRAGON_BREATH':dict(source='KR4/Settings/units_settings.plist deep_devils_shooter_lvl4.skills[0].object',rayDuration=.633,hitDelay=.066,persistentCycles=1,nativeCppControllerVerified=False),
      'GENERAL_RUNE_SHIELD':dict(source='kr6/templates_game.lua + scripts_game.lua:31735 + EXO3',confettiExcludedByUser=True,persistentCycles=1,anchor='ground'),
      'GENERAL_ICE_LANCE':dict(source='kr6/templates_game.lua + data/balance/balance.lua',tornadoStartFrame=1,groundStartFrame=15,spikeDelay=.05,spikeInterval=.1,persistentCycles=1),
      'GENERAL_HOLY_AEGIS':dict(source='kr6 EXO3 sigil/portal',persistentCycles=1),
      'GENERAL_LIGHTNING_BOLT':dict(source='FL lightning_attack',fps=30),
      'GENERAL_THUNDER_STRIKE':dict(source='kr3 animation tables',fps=30),
      'GENERAL_HELLFIRE_PILLAR':dict(source='kr5 scorching_torches animation tables',fps=30,controllerOrderVerified=False),
    }
    for r in ROUTES:
        if r['cardId'] in reference_timing:r['nativeTiming']=reference_timing[r['cardId']]
    controller_evidence=json.loads((ROOT/'docs/reference/kr-effect-controllers.json').read_text('utf8'))
    for r in ROUTES:
        if r['cardId'] in controller_evidence['cards']:
            r['nativeTiming']=dict(controller_evidence['cards'][r['cardId']],evidence='docs/reference/kr-effect-controllers.json')
    by_id={e['id']:e for e in entries}
    for r in ROUTES:
        def lifetime(c):
            a=by_id[c['effect']];n=len(a['frames']);duration=c.get('duration',0)
            return duration if c.get('loop') else max(duration,(n if n>1 else (0 if duration>0 else 10))/a['fps'])
        end=max(c['at']+lifetime(c) for c in r['sequence'])+(r['repeat']-1)*r['gap']
        r['visualScale']=2 if r['cardId']=='GENERAL_SOUL_IMPACT' else 1.5
        r['originalSpeed']=True
        r['playbackRate']=1
    # A family keeps one pixels-per-source-unit ratio across its in/loop/out.
    # Independent per-clip fit would cause obvious size jumps at transitions.
    for family in ['RoyalKing','RoyalRug','TeleportSigil','TeleportParticles','WinterTornado','WinterGround','WinterElora','EagleMarkIn','EagleMarkLoop','EagleMarkOut','SanctuaryShield']:
        members=[e for e in entries if e['id'].startswith(family)]
        scale=min(e['displayScale'] for e in members)
        for e in members:e['displayScale']=scale
    # Royal rug/king come from EXOs sharing the same world pivot and must also
    # share one scale, not independently fit their differing visible bounds.
    royal=[e for e in entries if e['id'].startswith(('RoyalKing','RoyalRug'))]
    for e in royal:e['displayScale']=min(x['displayScale'] for x in royal)
    for group in [['EagleMarkIn','EagleMarkLoop','EagleMarkOut']]:
        members=[e for e in entries if e['id'] in group]
        for e in members:e['displayScale']=min(x['displayScale'] for x in members)
    for path in ['all/scripts.lua','kr1/upgrades.lua']:
        read(1,path)
    manifest=dict(version=1,entries=entries,cards=ROUTES,excluded=EXCLUDED,templateEvidence=evidence,originalHashes=originals,
        notes='Original effect sprites and complete finite presentation sequences; no tower bodies or added soldier actors. Barracks offensive cards use original attack FX. Passive and defensive barracks cards excluded by user. KR1 fire rain uses fully researched 5 primary + 5 cataclysm meteors at native 0.33s burst interval, deterministic cosmetic spread, trails/shadows/impacts and finite scorched earth. Card effects are 1.5x larger (Soul Impact 2x); non-spell timelines speed up towards 2s, never over 2.5s including repeats. User prioritizes native animation speed for all nine animated spells, including tower-skill-origin spells; these keep 30FPS and may exceed 2.5s. Release/impact/end clips retain native 30FPS; persistent fields display one full loop per user request. Source-verified intervals are not compressed. Fire rain uses native 0.33s waves with shortened static ground hold, all ten original meteors retained, vertically falling from directly above each shared shadow/impact point, paired primary/cataclysm waves retain their original simultaneous emission. All rain layers share source-pixel scale 2.2 before overall enlargement; 215-source-pixel accelerating path, .3s descent by user request (movement-only 5/3x adaptation; source curve retained), Original 60Hz trail samples are compressed with the user-requested descent (100Hz presentation); explosion ground anchor restored. Royal cannon confetti is excluded by user. Soul shockwave retains its native untrimmed center pivot. Inspected native max-level controller: four primary impacts plus two single-impact storm controllers; independent 25% echoes, original static ray plus seven particle tiles, .566s impact callbacks and force-integrated distinct-target spectres with .03s native static trails. StS2 target mapping, HD scale, fixed 60Hz visual stepping and local cosmetic random are explicit adaptations, not full C++ engine recovery. Cosmetic event counts never change damage. Soul optional researched spirits included visually, no extra damage. Ambient indefinite loops are bounded for StS2. Royale in/loop/out preserves original full clips. No gameplay RNG changes.')
    manifest['notes']='Controller-first source review: twenty non-Soul routes inspected and fifteen visual programs corrected; source evidence in docs/reference/kr-effect-controllers.json. All 21 routes retain native 30FPS/clock, no automatic duration compression. Continuous fields show one complete cycle then hold the last frame until the shared finish callback; source exit clips play fully. Static StS2 centers/feet replace source moving paths; deterministic cosmetic spread and finite ambient emissions are explicit adaptations. Never execute original damage or modify gameplay RNG. Barracks attack FX only, no tower bodies, passive or defensive barracks FX, or reinforcement spell FX. Accepted KR1 rain stays unchanged: ten paired meteors, .33s waves, source acceleration and user-requested .3s descent. Accepted native KR4 Soul Impact controller and boss effects stay unchanged. Royal confetti remains excluded and royal layers remain at feet. Native cloud callback/position/fade/bob regions are hash-locked, not full C++ source recovery. Remaining unreferenced old assets are retained in the catalog for source audit, not played as filler.'
    outputs['sources.json']=(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n').encode('utf8')
    if check:
        assert {p.name for p in OUT.iterdir() if p.is_file()}==set(outputs)
        for name,raw in outputs.items():assert (OUT/name).read_bytes()==raw,name
    else:
        OUT.mkdir(parents=True,exist_ok=True)
        for name,raw in outputs.items():(OUT/name).write_bytes(raw)
    print(json.dumps(dict(check=check,cards=len(ROUTES),effects=len(entries),frames=sum(len(e['frames']) for e in entries),pngBytes=sum(len(v) for k,v in outputs.items() if k.endswith('.png')))))

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'));p.add_argument('--fl-root',type=Path,default=Path('C:/Users/Lenovo/Desktop/王国保卫战fl版'));p.add_argument('--check',action='store_true');a=p.parse_args();main(a.common,a.fl_root,a.check)
