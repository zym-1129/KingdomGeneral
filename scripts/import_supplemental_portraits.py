"""Import requested supplemental card images and verify exact encyclopedia source bindings.

Read-only original inputs. The collage is an imagegen assembly of the three
extracted illustrations, retained as an authored PNG; --check verifies its hash,
not a claimed deterministic reconstruction. Desktop PNGs are copied unchanged;
the JPG is decoded to PNG with no crop, resize, or text removal.
"""
import argparse
import io
import json
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import GAMES, read_atlas
from extract_technology_portraits import sha
from kr_luajit_constants import prototypes

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'src/KingdomGeneral/Assets/SupplementalPortraits'
INPUTS=OUT/'SourceImages'
ENEMIES=[(5,'enemy_small_stalker','ENEMY_SMALL_STALKER_NAME','腐化云鹰'),
         (1,'enemy_rocketeer','ENEMY_ROCKETEER_NAME','火箭骑兵'),
         (5,'enemy_dust_cryptid','ENEMY_DUST_CRYPTID_NAME','粉尘飞蛾')]
DESKTOP=[('GENERAL_EMERGENCY_BUILD','天意宝石.jpg'),
         ('GENERAL_WE_CAN_HOLD','你能走到这里很了不起！.png'),
         ('GENERAL_ROTATE_GUARDS','我的！.png')]

def literal_field(raw, field):
    result=[]
    for p in prototypes(raw):
        code,gc=p['code'],p['gc']
        for end,(op,a,c,b) in enumerate(code):
            if op!=58 or gc[c]!=field:continue
            start=end-1
            while start>=0 and code[start][0] in (50,51,59):start-=1
            regs={}
            for op,ra,rc,rb in code[start+1:end]:
                if op==50:regs[ra]={}
                elif op==51:regs[ra]=gc[rc+256*rb].copy()
                else:regs[rb][rc]=regs[ra]
            result.append(regs[a])
    assert len(result)==1
    return result[0]

def notification_image(raw, entity):
    found=[]
    for p in prototypes(raw):
        gc,code=p['gc'],p['code']
        for i,(op,a,c,b) in enumerate(code):
            if op!=58 or gc[c]!=entity:continue
            prev=code[i-1]
            assert prev[0]==51 and prev[1]==a
            item=gc[prev[2]+256*prev[3]]
            assert item['template']=='enemy'
            found.append(item['image'])
    assert len(found)==1
    return found[0]

def write_or_check(path, raw, check):
    if check:assert path.read_bytes()==raw,str(path)
    else:path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(raw)

def source_bytes(directory, file):
    original=directory/file
    if original.exists():return original.read_bytes()
    # User files may be moved after import. Reuse only the archived original
    # whose digest is already recorded in this asset family's manifest.
    archive=INPUTS/file;raw=archive.read_bytes()
    entries=json.loads((OUT/'sources.json').read_text(encoding='utf-8'))
    expected=[e['sourceSha256'] for e in entries if e.get('source_file')==file]
    expected += [v['sha256'] for e in entries for v in e.get('sources',[]) if v.get('file')=='SourceImages/'+file]
    assert expected and all(sha(raw)==digest for digest in expected),file
    return raw

def main(common, desktop, downloads, check):
    cards={c['id']:c['name'] for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    enemies=[]
    for game,entity,key,expected in ENEMIES:
        with zipfile.ZipFile(common/GAMES[game]/(GAMES[game]+'.exe')) as z:
            settings=f'kr{game}/game_settings.lua';settings_raw=z.read(settings)
            table=literal_field(settings_raw,'encyclopedia_enemies')
            index,item=next((i,t) for i,t in table.items() if t['name']==entity)
            if game==5:
                binding='kr5-desktop/data/game_gui_data.lua';binding_raw=z.read(binding)
                frame=notification_image(binding_raw,entity)
                ui='sequels/kviews_screen_map_sequels.lua';ui_raw=z.read(ui)
                assert any(all(s in p['gc'] for s in ('notifications','image','polaroid_frame','set_image')) for p in prototypes(ui_raw))
                route='GD.notifications[template_name].image (not enemy list position or info.enc_icon)'
            else:
                binding=settings;binding_raw=settings_raw
                fmt=next(c for p in prototypes(settings_raw) for c in p['gc'] if isinstance(c,str) and c.startswith('encyclopedia_creeps_') and '%' in c)
                frame=fmt % item.get('icon',index)
                ui='all-desktop/screen_map.lua';ui_raw=z.read(ui)
                assert any('encyclopedia_enemy_fmt' in p['gc'] for p in prototypes(ui_raw))
                route='GS.encyclopedia_enemies index with original encyclopedia_enemy_fmt'
            localization=f'_assets/kr{game}-desktop/strings/zh-Hans.lua';loc_raw=z.read(localization)
            assert read_atlas(loc_raw)[key]==expected
            metadata=f'_assets/kr{game}-desktop/images/'+('fullhd' if game==1 else 'ipadhd_bc3')+'/encyclopedia.lua'
            meta_raw=z.read(metadata);info=read_atlas(meta_raw)[frame]
            atlas=metadata.rsplit('/',1)[0]+'/'+info['a_name'];atlas_raw=z.read(atlas)
            source=Image.open(io.BytesIO(atlas_raw)).convert('RGBA')
            x,y,w,h=[info['f_quad'][i] for i in range(1,5)]
            assert 0<=x<x+w<=source.width and 0<=y<y+h<=source.height
            image=source.crop((x,y,x+w,y+h));buffer=io.BytesIO();image.save(buffer,format='PNG');png=buffer.getvalue()
            file=entity+'.png';write_or_check(INPUTS/file,png,check)
            enemies.append(dict(game=game,entity=entity,name=expected,name_key=key,list_index=index,
                binding=binding,bindingSha256=sha(binding_raw),route=route,ui=ui,uiSha256=sha(ui_raw),
                localization=localization,localizationSha256=sha(loc_raw),metadata=metadata,metadataSha256=sha(meta_raw),
                atlas=atlas,atlasSha256=sha(atlas_raw),frame=frame,region=[x,y,w,h],size=[w,h],file='SourceImages/'+file,sha256=sha(png)))
    collage=OUT/'GENERAL_AIR_FIRST.png';raw=collage.read_bytes();image=Image.open(io.BytesIO(raw));image.verify()
    entries=[dict(card_id='GENERAL_AIR_FIRST',name=cards['GENERAL_AIR_FIRST'],kind='encyclopedia_collage',
        file=collage.name,size=list(Image.open(io.BytesIO(raw)).size),sha256=sha(raw),sources=enemies,
        composition='imagegen assembly: three complete encyclopedia scenes side by side, proportional, no added text; authored output retained, not byte-identical to source crops',
        reference_image_order=[e['entity'] for e in enemies],repeated_enemy='火箭骑兵 appeared twice in request; use three distinct enemies')]
    for card_id,file in DESKTOP:
        raw=source_bytes(desktop,file);write_or_check(INPUTS/file,raw,check)
        image=Image.open(io.BytesIO(raw));size=list(image.size)
        if file.endswith('.png'):png=raw;method='Byte-for-byte original PNG, entire image and text preserved'
        else:
            buffer=io.BytesIO();image.convert('RGB').save(buffer,format='PNG');png=buffer.getvalue()
            assert Image.open(io.BytesIO(png)).tobytes()==image.convert('RGB').tobytes()
            method='Original JPG decoded to lossless PNG; identical decoded RGB pixels, no crop or resize'
        target=card_id+'.png';write_or_check(OUT/target,png,check)
        entries.append(dict(card_id=card_id,name=cards[card_id],kind='user_desktop_image',file=target,size=size,sha256=sha(png),
            source_file=file,sourceSha256=sha(raw),archived_source='SourceImages/'+file,import_method=method))
    entries.extend(remaining_portraits(common, downloads, cards, check))
    entries.extend(generated_basic_portraits(common, cards, check))
    manifest=json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    write_or_check(OUT/'sources.json',manifest.encode('utf-8'),check)
    assert {p.name for p in OUT.glob('*.png')}=={e['file'] for e in entries}
    print(json.dumps(dict(cards=len(entries),encyclopediaSources=len(enemies),desktopImages=3,downloadImages=8,
        generatedCards=2,sourceCropsExact=True,authoredOutputHashVerified=True,check=check)))


DOWNLOAD_CARDS=[('GENERAL_ANOTHER_WAVE','再来一波.png'),('GENERAL_HERO_ROTATION','双英雄模式.png'),
                ('GENERAL_FOR_THE_KINGDOM','为了王国.png'),('GENERAL_UNITED_FRONT','联合阵线.png')]
DOWNLOAD_COLLAGES=[('GENERAL_REBUILD_LINE',['6元3士兵1.png','6元3士兵2.png'],'left/right'),
                   ('GENERAL_STOP_CLICKING_SHEEP',['别再点羊了1.png','别再点羊了2.png'],'top/bottom')]

def generated_basic_portraits(common, cards, check):
    from extract_basic_card_references import extract, extract_style
    references = extract(common, check)
    style_references = extract_style(common, check)
    prompts = json.loads((INPUTS/'generated-basic-prompts.json').read_text(encoding='utf-8-sig'))
    entries = []
    for card_id, key in [('GENERAL_STRIKE','strike'),('GENERAL_DEFEND','defend')]:
        raw = (OUT/(card_id+'.png')).read_bytes()
        image = Image.open(io.BytesIO(raw)); image.verify()
        image = Image.open(io.BytesIO(raw)).convert('RGBA')
        assert image.width > image.height and image.getchannel('A').getextrema() == (255,255)
        entries.append(dict(card_id=card_id,name=cards[card_id],kind='generated_basic_card',file=card_id+'.png',
            size=list(image.size),sha256=sha(raw),sources=references,style_references=style_references,generator='built-in imagegen',
            prompt=prompts.get(key+'_final_prompt',prompts['common']+'\n'+prompts[key]),
            reference_order=prompts.get(key+'_reference_order',prompts.get('reference_order')),
            refinement_prompt=prompts.get(key+'_refinement'),
            pose_reference=prompts.get('pose_reference') if key == 'strike' else None,
            approved_pair_reference_sha256=sha((OUT/'GENERAL_DEFEND.png').read_bytes()) if key == 'strike' else None,
            selection_status='User selected final illustration; in-game display awaits verification',
            composition='New authored Slay the Spire 2 style duel illustration using KR4/KR6 character references; not extracted official artwork, no KR1 reference; opaque landscape, basic/upgraded share image; hash verifies retained output, generation is not deterministic'))
    return entries

def authored_entry(card_id, cards, kind, sources, composition):
    raw=(OUT/(card_id+'.png')).read_bytes()
    image=Image.open(io.BytesIO(raw));image.verify()
    return dict(card_id=card_id,name=cards[card_id],kind=kind,file=card_id+'.png',
                size=list(Image.open(io.BytesIO(raw)).size),sha256=sha(raw),sources=sources,
                composition=composition+'; imagegen authored assembly retained and hash checked, not deterministic byte-for-byte source reconstruction')

def remaining_portraits(common, downloads, cards, check):
    entries=[]
    for card_id,file in DOWNLOAD_CARDS:
        raw=source_bytes(downloads,file);Image.open(io.BytesIO(raw)).verify()
        write_or_check(INPUTS/file,raw,check);write_or_check(OUT/(card_id+'.png'),raw,check)
        entries.append(dict(card_id=card_id,name=cards[card_id],kind='user_download_image',file=card_id+'.png',
            size=list(Image.open(io.BytesIO(raw)).size),sha256=sha(raw),source_file=file,sourceSha256=sha(raw),
            archived_source='SourceImages/'+file,import_method='Byte-for-byte original PNG, full image and text preserved'))
    for card_id,files,layout in DOWNLOAD_COLLAGES:
        sources=[]
        for file in files:
            raw=source_bytes(downloads,file);write_or_check(INPUTS/file,raw,check)
            sources.append(dict(file='SourceImages/'+file,sha256=sha(raw),size=list(Image.open(io.BytesIO(raw)).size)))
        entries.append(authored_entry(card_id,cards,'user_download_collage',sources,
            'Two complete source screenshots in 1/2 order '+layout+', proportional, no added text'))
    basic=ROOT/'src/KingdomGeneral/Assets/BasicTowerPortraits'
    catalog=json.loads((basic/'sources.json').read_text(encoding='utf-8'));sources=[]
    for kind in ['ARCHERS','BARRACKS','MAGES','ARTILLERY']:
        source=next(e for e in catalog if e['asset_id']==kind+'_1')
        assert sha((basic/source['file']).read_bytes())==source['sha256']
        sources.append(dict(asset_path='src/KingdomGeneral/Assets/BasicTowerPortraits/'+source['file'],source=source))
    entries.append(authored_entry('GENERAL_ESTABLISH_LINE',cards,'basic_tower_collage',sources,
        'Four complete KR1 level-I encyclopedia scenes in a 2x2 grid: archers/barracks top, mages/artillery bottom'))
    game=2
    with zipfile.ZipFile(common/GAMES[game]/(GAMES[game]+'.exe')) as z:
        binding='kr2-desktop/data/iap_data.lua';binding_raw=z.read(binding)
        # The returned literal iap_data table is read as constants, not executed.
        found=[v for p in prototypes(binding_raw) for v in p['gc'] if isinstance(v,dict) and 'item_idx' in v and v.get('item_idx')==6]
        assert len(found)==1 and found[0]['price']==850
        # Verify the literal table is assigned specifically to shop_data.coins.
        matches=[]
        for p in prototypes(binding_raw):
            for i,(op,a,c,b) in enumerate(p['code']):
                if op==58 and p['gc'][c]=='coins':
                    prev=p['code'][i-1];assert prev[0]==51 and prev[1]==a
                    matches.append(p['gc'][prev[2]+256*prev[3]])
        assert matches==found
        ui='all/shop_views.lua';ui_raw=z.read(ui)
        assert any(all(s in p['gc'] for s in ('shop_data','item_idx','inaps_Icons_%04i')) for p in prototypes(ui_raw))
        localization='_assets/kr2-desktop/strings/zh-Hans.lua';loc_raw=z.read(localization)
        assert read_atlas(loc_raw)['INAPP_NAME_0006']=='金币袋'
        metadata='_assets/kr2-desktop/images/fullhd/gui_shop.lua';meta_raw=z.read(metadata)
        frame='inaps_Icons_0006';info=read_atlas(meta_raw)[frame]
        atlas=metadata.rsplit('/',1)[0]+'/'+info['a_name'];atlas_raw=z.read(atlas)
        source=Image.open(io.BytesIO(atlas_raw)).convert('RGBA');x,y,w,h=[info['f_quad'][i] for i in range(1,5)]
        assert 0<=x<x+w<=source.width and 0<=y<y+h<=source.height
        image=source.crop((x,y,x+w,y+h));buffer=io.BytesIO();image.save(buffer,format='PNG');raw=buffer.getvalue()
        card_id='GENERAL_EMERGENCY_MOBILIZATION';file=card_id+'.png';write_or_check(OUT/file,raw,check)
        entries.append(dict(card_id=card_id,name=cards[card_id],kind='original_shop_item',game=2,original_name='金币袋',
            binding=binding,binding_path='shop_data/coins/item_idx',bindingSha256=sha(binding_raw),item_idx=6,
            ui=ui,uiSha256=sha(ui_raw),localization=localization,localizationSha256=sha(loc_raw),name_key='INAPP_NAME_0006',
            metadata=metadata,metadataSha256=sha(meta_raw),atlas=atlas,atlasSha256=sha(atlas_raw),frame=frame,
            region=[x,y,w,h],size=[w,h],file=file,sha256=sha(raw),
            identity_check='Original shop coins item_idx=6 -> ShopItemView inaps_Icons_%04i; full colored shop icon, not blank board drawing or currency HUD'))
    return entries

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--desktop',type=Path,default=Path('C:/Users/Lenovo/Desktop'));parser.add_argument('--downloads',type=Path,default=Path('C:/Users/Lenovo/Downloads'));parser.add_argument('--check',action='store_true')
    args=parser.parse_args();main(args.steam_common,args.desktop,args.downloads,args.check)
