"""Copy original tower skill upgrade sounds; statically verify menu bindings."""
import argparse,copy,json,plistlib,zipfile
from pathlib import Path
from extract_tower_skill_portraits import read_menu,walk,contains,GAMES
from extract_hero_portraits import read_atlas
from extract_hero_selection_audio import find,sha,vorbis_info
from kr_luajit_constants import prototypes
ROOT=Path(__file__).resolve().parents[1]
OUTPUT=ROOT/'src/KingdomGeneral/Assets/TowerSkillAudio'

def menu(raw):
    ps=prototypes(raw)
    if ps[0]['version']==1:return read_menu(raw)
    assert len(ps)==1
    p=ps[0];r={};gc=p['gc'];result=None
    for op,a,c,b in p['code']:
        d=c+256*b
        if op==53:r[a]=copy.deepcopy(gc[d])
        elif op==52:r[a]={}
        elif op==39:r[a]=gc[d]
        elif op==54:
            assert gc[d]=='_';r[a]=('_',)
        elif op==66:
            assert r[a]==('_',) and c==b==2 and isinstance(r[a+2],str)
            r[a]=r[a+2] # localization marker, never call original Lua
        elif op==61:r[b][gc[c]]=r[a]
        elif op==62:r[b][c]=r[a]
        elif op==60:r[b][r[c]]=r[a]
        elif op==76:result=r[a]
        else:raise ValueError(('Unsupported literal menu instruction',op))
    assert isinstance(result,dict);return result

def ultimate_unlock(raw):
    matches=[]
    for i,p in enumerate(prototypes(raw)):
        if all(k in p['gc'] for k in ('is_upgrade_picked','upgrades_trees','swapable_upgrade','GUIBuyUpgrade','play_buy_animation')):
            # Confirm the actual queue call, not just an unrelated string constant.
            gc=p['gc'];code=p['code']
            for j in range(len(code)-2):
                op,a,c,b=code[j];arg=code[j+1];call=code[j+2]
                if op==57 and gc[c]=='queue' and arg[0]==39 and gc[arg[2]+256*arg[3]]=='GUIBuyUpgrade':
                    assert call[0]==66 and call[1]==a and call[2]==3
                    matches.append({'prototype':i,'queue_instruction':j,'sound_key':'GUIBuyUpgrade'})
    assert len(matches)==1,matches;return matches[0]

def main(common,check):
    portraits=json.loads((ROOT/'src/KingdomGeneral/Assets/TowerSkillPortraits/sources.json').read_text(encoding='utf-8'))
    entries=[];assets={}
    for art in portraits:
        game=art['game'];folder=common/GAMES[game];id=art['card_id'];evidence={}
        if game==4:
            settings='KR4/Settings/towers_settings.plist';raw=(folder/settings).read_bytes()
            data=plistlib.loads(raw)['deep_devils']['deep_devils_reef_level4']
            items=[x for x in data['quickmenu']['items'] if x.get('action_key')==art['skill']]
            skills=[(i,x) for i,x in enumerate(data['skills']) if x.get('id')==art['skill']]
            assert len(items)==len(skills)==1 and items[0]['image']==art['frame'] and items[0]['action_type']=='upgrade_skill'
            index,skill=skills[0];key=skill['upgrade_sound']
            evidence={'binding_path':f'/deep_devils/deep_devils_reef_level4/skills/{index}/upgrade_sound','skill':art['skill'],'menu_image':items[0]['image']}
            metadata='KR4_PC/Sounds/sounds.plist';config=(folder/metadata).read_bytes();info=find(plistlib.loads(config),key)
            assert info['profile']=='taunt' and not info.get('loop',False)
            paths=list((folder/'KR4_PC/Sounds').rglob(info['file']+'.ogg'));assert len(paths)==1
            files=[str(paths[0].relative_to(folder)).replace('\\','/')];read=lambda name:(folder/name).read_bytes()
            gain=float(info.get('volume',1));mode='single'
        else:
            with zipfile.ZipFile(folder/(GAMES[game]+'.exe')) as archive:
                settings=f'kr{game}/data/tower_menus_data.lua';raw=archive.read(settings);data=menu(raw)
                if id=='GENERAL_RAIN_OF_ARROWS':
                    # Ultimate has no in-combat upgrade item. Its research unlock
                    # uses the original common buy-upgrade sound, not attack SFX.
                    assert not any(v.get('action')=='upgrade_power' and contains(v,art['name_key']) for _,v in walk(data))
                    settings='kr6/kviews_screen_map_game.lua';raw=archive.read(settings)
                    evidence={**ultimate_unlock(raw),'binding_path':'research upgrade purchase/queue','note':'狂袭箭矢为终极技能，无战斗菜单技能升级语音；使用原作研究解锁通用购买升级音效。'}
                    key=evidence['sound_key']
                else:
                    matches=[(p,v) for p,v in walk(data) if v.get('action')=='upgrade_power' and contains(v,art['menu_key'] or art['name_key'])]
                    assert len(matches)==1,(id,matches)
                    path,item=matches[0];keys=[v for k,v in sorted(item['sounds'].items()) if v is not None]
                    assert len(keys)==1 and isinstance(keys[0],str)
                    if game!=6:assert item['action_arg']==art['skill'] and item['image']==art['frame']
                    evidence={'binding_path':path+'/sounds/1','skill':item['action_arg'],'menu_image':item['image']};key=keys[0]
                metadata=f'_assets/kr{game}-desktop/sounds/sounds.lua';config=archive.read(metadata);info=read_atlas(config)[key]
                assert not info.get('loop',False)
                files=info['files'];files=[v for k,v in sorted(files.items()) if v is not None] if isinstance(files,dict) else files
                files=[f'_assets/kr{game}-desktop/sounds/files/'+f for f in files]
                original={f:archive.read(f) for f in files};read=original.__getitem__
                gain=float(info.get('gain',1));mode=info.get('mode','single')
        variants=[]
        for i,file in enumerate(files,1):
            audio=read(file);resource=f'{id}_{i:02}.ogg';assets[resource]=audio
            variants.append([{'resource_file':resource,'sound_key':key,'source':file,'sha256':sha(audio),'volume':gain,**vorbis_info(audio)}])
        entries.append({'card_id':id,'name':art['name'],'game':game,'settings':settings,'settings_sha256':sha(raw),**evidence,'metadata':metadata,'metadata_sha256':sha(config),'sound_key':key,'original_mode':mode,'playback_order':'listed_order_loop' if len(variants)>1 else 'single','variants':variants})
    manifest=json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if not check:OUTPUT.mkdir(parents=True,exist_ok=True)
    for file,raw in assets.items():
        if check:assert (OUTPUT/file).read_bytes()==raw,file
        else:(OUTPUT/file).write_bytes(raw)
    if check:assert (OUTPUT/'sources.json').read_text(encoding='utf-8')==manifest
    else:(OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.iterdir()}==set(assets)|{'sources.json'}
    print(json.dumps({'towerSkillCards':len(entries),'audioFiles':len(assets),'originalBytes':sum(map(len,assets.values())),'check':check,'transcoded':False}))
if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'));parser.add_argument('--check',action='store_true')
    args=parser.parse_args();main(args.common,args.check)
