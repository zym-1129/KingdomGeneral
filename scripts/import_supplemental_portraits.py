"""Import four requested card images and verify exact encyclopedia source bindings.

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

def main(common, desktop, check):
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
        raw=(desktop/file).read_bytes();write_or_check(INPUTS/file,raw,check)
        image=Image.open(io.BytesIO(raw));size=list(image.size)
        if file.endswith('.png'):png=raw;method='Byte-for-byte original PNG, entire image and text preserved'
        else:
            buffer=io.BytesIO();image.convert('RGB').save(buffer,format='PNG');png=buffer.getvalue()
            assert Image.open(io.BytesIO(png)).tobytes()==image.convert('RGB').tobytes()
            method='Original JPG decoded to lossless PNG; identical decoded RGB pixels, no crop or resize'
        target=card_id+'.png';write_or_check(OUT/target,png,check)
        entries.append(dict(card_id=card_id,name=cards[card_id],kind='user_desktop_image',file=target,size=size,sha256=sha(png),
            source_file=file,sourceSha256=sha(raw),archived_source='SourceImages/'+file,import_method=method))
    manifest=json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    write_or_check(OUT/'sources.json',manifest.encode('utf-8'),check)
    assert {p.name for p in OUT.glob('*.png')}=={e['file'] for e in entries}
    print(json.dumps(dict(cards=len(entries),encyclopediaSources=len(enemies),desktopImages=3,sourceCropsExact=True,authoredCollageHashVerified=True,check=check)))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--desktop',type=Path,default=Path('C:/Users/Lenovo/Desktop'));parser.add_argument('--check',action='store_true')
    args=parser.parse_args();main(args.steam_common,args.desktop,args.check)
