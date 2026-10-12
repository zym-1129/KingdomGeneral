"""Copy original hero-skill cast sounds with static source identity checks."""
import argparse,json,plistlib,zipfile
from pathlib import Path
from extract_technology_portraits import GAMES
from extract_hero_portraits import read_atlas
from extract_hero_selection_audio import find,sha,vorbis_info
from extract_spell_audio import literal_binding
from kr_luajit_constants import prototypes
ROOT=Path(__file__).resolve().parents[1]
OUTPUT=ROOT/'src/KingdomGeneral/Assets/HeroSkillAudio'

def skill_binding(raw,entity,field,key,skill):
    # Extend the established literal reader only for constant numeric table indexes.
    p=prototypes(raw)[-1];code,gc=p['code'],p['gc'];v=p['version']
    ks,mov,gets,getv,getb,sets,setv,call=(37,16,55,54,56,58,57,62) if v==1 else (39,18,57,56,58,61,60,66)
    starts=[]
    for i,(op,a,c,b) in enumerate(code[:-4]):
        if op==gets and gc[c]=='register_t' and code[i+1][0]==ks and gc[code[i+1][2]+256*code[i+1][3]]==entity:
            ci=next(j for j in range(i+2,i+5) if code[j][0]==call and code[j][1]==a)
            assert code[ci+1][0]==mov and code[ci+1][2]+256*code[ci+1][3]==a
            starts.append((ci+2,code[ci+1][1]))
    assert len(starts)==1,(entity,starts)
    start,root=starts[0];end=next(i for i in range(start,len(code)) if code[i][0]==gets and gc[code[i][2]] in ('register_t','get_template','set_template'))
    matches=[]
    for i in range(start,end):
        regs={root:('entity',)}
        for j in range(i,min(i+12,end)):
            op,a,c,b=code[j]
            if op==ks:regs[a]=gc[c+256*b]
            elif op==mov:regs[a]=regs.get(c+256*b)
            elif op in (gets,getv,getb):
                k=gc[c] if op==gets else c if op==getb else regs.get(c);parent=regs.get(b)
                regs[a]=parent+(k,) if isinstance(parent,tuple) else None
            elif op in (sets,setv):
                k=gc[c] if op==sets else regs.get(c);parent=regs.get(b)
                if parent==('entity',)+field[:-1] and k==field[-1] and regs.get(a)==key:matches.append(j)
                break
            else:break
    assert matches,(entity,field,key)
    # Verify the same attack entry identifies the intended skill, not another slot.
    identity=skill_binding(raw,entity,field[:-1]+("animation",),skill,None)["assignment_instruction"] if skill is not None else None
    return {'entity':entity,'binding':'.'.join(map(str,field)),'skill':skill,'assignment_instruction':min(matches),'skill_identity_instruction':identity,'bytecode_version':v}

def main(common,check):
    art=json.loads((ROOT/'src/KingdomGeneral/Assets/HeroSpellPortraits/sources.json').read_text(encoding='utf-8'))
    scope=[e for e in art if e['kind']=='hero_skill'];assets={};entries=[]
    bindings={
      'GENERAL_JOINT_CONSTRUCTION':(6,'kr6/templates_game.lua','hero_gerald',('timed_attacks','list',1,'sound'),'HeroGeraldInspireCourageCast','inspire_courage'),
      'GENERAL_GENERAL_EPIC':(6,'kr6/templates_game.lua','hero_gerald',('timed_attacks','list',3,'sound'),'HeroGeraldFatedSurvivorCast','fated_survivor'),
      'GENERAL_COVER_ROTATION':(5,'kr5/templates_game.lua','hero_space_elf',('timed_attacks','list',2,'sound'),'HeroSpaceElfBlackAegis','ability3'),
      'GENERAL_BATTLEFIELD_COOPERATION':(3,'kr3/game_templates.lua','hero_elves_denas_ultimate',None,'ElvesHeroDenasKingsguardTaunt',None)}
    for e in scope:
        id=e['card_id'];game=e['game'];folder=common/GAMES[game];variant_groups=[];clips=[]
        if game==4:
            settings='KR4/Settings/units_settings.plist';raw=(folder/settings).read_bytes();d=plistlib.loads(raw)
            hero='hero_eiskalt' if id=='GENERAL_FROZEN_FRONT' else 'hero_naga'
            skill=e['skill'];matches=[(i,s) for i,s in enumerate(d['heroes'][hero]['skills']) if s.get('id')==skill];assert len(matches)==1
            i,s=matches[0]
            paths=['sound_start/id'] if hero=='hero_eiskalt' else ['fx/1/init_sound/id','object/init_sound/id']
            keys=[]
            for path in paths:
                x=s
                for part in path.split('/'):x=x[int(part)] if isinstance(x,list) else x[part]
                keys.append(x)
            evidence={'settings':settings,'settings_sha256':sha(raw),'entity':hero,'skill':skill,'binding_paths':[f'/heroes/{hero}/skills/{i}/'+p for p in paths]}
            metadata='KR4_PC/Sounds/sounds.plist';config=(folder/metadata).read_bytes();sounds=plistlib.loads(config)
            for k in keys:
                info=find(sounds,k);assert info['profile']=='fx' and not info.get('loop',False)
                matches=list((folder/'KR4_PC/Sounds').rglob(info['file']+'.ogg'));assert len(matches)==1
                source=matches[0];rawaudio=source.read_bytes();clips.append((k,source.relative_to(folder).as_posix(),rawaudio,float(info.get('volume',1)),0))
            variant_groups=[clips];mode='simultaneous' if len(clips)>1 else 'single'
        else:
            game,settings,entity,field,k,skill=bindings[id]
            with zipfile.ZipFile(folder/(GAMES[game]+'.exe')) as z:
                raw=z.read(settings)
                b=literal_binding(raw,entity,'sound_events.insert',k) if field is None else skill_binding(raw,entity,field,k,skill)
                evidence={'settings':settings,'settings_sha256':sha(raw),**b}
                metadata=f'_assets/kr{game}-desktop/sounds/sounds.lua';config=z.read(metadata);info=read_atlas(config)[k];assert not info.get('loop',False)
                files=info['files'];files=[f for _,f in sorted(files.items()) if f is not None] if isinstance(files,dict) else files
                for f in files:
                    path=f'_assets/kr{game}-desktop/sounds/files/'+f
                    variant_groups.append([(k,path,z.read(path),float(info.get('gain',1)),float(info.get('delay',0)))])
                mode=info.get('mode','single')
        variants=[];n=0
        for group in variant_groups:
            layer=[]
            for k,path,rawaudio,gain,delay in group:
                n+=1;file=f'{id}_{n:02}.ogg';assets[file]=rawaudio
                layer.append({'sound_key':k,'source':path,'resource_file':file,'sha256':sha(rawaudio),'volume':gain,'original_delay':delay,**vorbis_info(rawaudio)})
            variants.append(layer)
        entries.append({'card_id':id,'name':e['name'],'game':game,'name_key':e['name_key'],**evidence,'metadata':metadata,'metadata_sha256':sha(config),'original_mode':mode,'playback_order':'listed_order_loop' if len(variants)>1 else 'simultaneous' if len(variants[0])>1 else 'single','note':'出牌即播放原技能音频；保留原件/音量，不复制原作施法动画延时。','variants':variants})
    assert len(entries)==6
    manifest=json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if not check:OUTPUT.mkdir(parents=True,exist_ok=True)
    for f,raw in assets.items():
        if check:assert (OUTPUT/f).read_bytes()==raw
        else:(OUTPUT/f).write_bytes(raw)
    if check:assert (OUTPUT/'sources.json').read_text(encoding='utf-8')==manifest
    else:(OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.iterdir()}==set(assets)|{'sources.json'}
    print(json.dumps({'heroSkillCards':len(entries),'oggFiles':len(assets),'originalBytes':sum(map(len,assets.values())),'check':check,'transcoded':False}))
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'));p.add_argument('--check',action='store_true');args=p.parse_args();main(args.common,args.check)
