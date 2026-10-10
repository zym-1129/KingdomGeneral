"""Extract original hero-skill / spell icons without executing game scripts.

Read-only installed sources; only writes project artwork and provenance.
--check reproduces all crops and identity bindings in memory.
"""
import argparse
import io
import json
import plistlib
import re
import zipfile
from contextlib import nullcontext
from pathlib import Path

from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES, sha
from extract_tower_skill_portraits import walk
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT/'src/KingdomGeneral/Assets/HeroSpellPortraits'
# ID, source game, localized original name, extraction binding.
SOURCES = [
    ('GENERAL_RAIN_OF_FIRE', 1, 'POWER_FIREBALL_NAME', 'power1'),
    ('GENERAL_LIGHTNING_BOLT', 1, 'POWER_LIGHTNING_NAME', 'fl_lightning'),
    ('GENERAL_REINFORCEMENTS', 1, 'POWER_REINFORCEMENTS_NAME', 'power2'),
    ('GENERAL_ICE_LANCE', 6, 'POWER_WINTERSONGS_WRATH_NAME', 'wintersongs_wrath'),
    ('GENERAL_SOUL_IMPACT', 4, 'POWER_SOUL_IMPACT_NAME', 'power_soul_impact'),
    ('GENERAL_RUNE_SHIELD', 6, 'POWER_ROYAL_EDICT_NAME', 'royal_edict'),
    ('GENERAL_HOLY_AEGIS', 6, 'POWER_TELEPORTATION_SIGIL_NAME', 'teleportation_sigil'),
    ('GENERAL_THUNDER_STRIKE', 3, 'POWER_THUNDER_NAME', 'power1'),
    ('GENERAL_FROZEN_FRONT', 4, 'HERO_EISKALT_SKILL_ICE_PEAKS_1_NAME', 'eiskalt_ice_peaks'),
    ('GENERAL_JOINT_CONSTRUCTION', 6, 'HERO_GERALD_SKILL_A_1_TITLE', 'gerald_inspire'),
    ('GENERAL_SHARED_SUPPLIES', 4, 'HERO_NAGA_SKILL_BANNER_ALLIES_1_NAME', 'banner_courage'),
    ('GENERAL_COVER_ROTATION', 5, 'HERO_SPACE_ELF_BLACK_AEGIS_TITLE', 'black_aegis'),
    ('GENERAL_BATTLEFIELD_COOPERATION', 3, 'HERO_ELVES_DENAS_DEFENDER_TITLE', 'ultimate'),
    ('GENERAL_GENERAL_EPIC', 6, 'HERO_GERALD_SKILL_C_1_TITLE', 'gerald_fate'),
]


def skill_literal(raw, skill, field, anchor=None):
    """Match a literal field assignment under hero.skills[skill], never run Lua.

    KSTR skill; TGETV child; KSTR field; KSTR/KSHORT value; TSETV.
    Validate register links, so nearby constants alone are not identity proof.
    """
    matches = []
    for pi, p in enumerate(prototypes(raw)):
        assert p['version'] == 1
        code, gc = p['code'], p['gc']
        for i in range(len(code)-4):
            k, get, f, v, put = code[i:i+5]
            if [k[0],get[0],f[0],put[0]] != [37,54,37,57] or v[0] not in (37,39): continue
            if gc[k[2]+256*k[3]] != skill or gc[f[2]+256*f[3]] != field: continue
            assert get[2] == k[1] and f[1] == put[2] and get[1] == put[3] and v[1] == put[1]
            value = gc[v[2]+256*v[3]] if v[0] == 37 else v[2]+256*v[3]
            if anchor is not None and not any(x[0]==37 and gc[x[2]+256*x[3]]==anchor for x in code[i:i+90]): continue
            matches.append((value, f'prototype[{pi}]/instruction[{i}]/{skill}/{field}'))
    assert len(matches) == 1, (skill, field, matches)
    return matches[0]


def main(common, check, fl_root):
    cards = {c['id']:c for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    entries=[]
    for card_id, game, name_key, skill in SOURCES:
        directory=common/GAMES[game]
        with (zipfile.ZipFile(directory/(GAMES[game]+'.exe')) if game != 4 else nullcontext()) as archive:
            evidence=[]; note=''
            if skill=='fl_lightning':
                binding='all-desktop/game_gui.lua';binding_raw=(fl_root/binding).read_bytes()
                text=binding_raw.decode('utf-8-sig')
                constructor=text.split('function Power3Button:initialize()',1)[1].split('function ',1)[0]
                assert 'hero_game_ver(ht.template_name) < 3' in constructor
                assert 'Power3Button.super.initialize(self, "lightning_0001", "power_button_mask_0001")' in constructor
                assert 'E:create_entity("power_lightning")' in text
                binding_path='Power3Button:initialize / first- and second-game hero lightning branch'
                localization='kr3-desktop/assets/strings/zh-Hans_1.lua';local_raw=(fl_root/localization).read_bytes()
                names=re.findall(r'\b'+name_key+r'\s*=\s*"([^"\n]+)"',local_raw.decode('utf-8-sig'))
                assert len(names)==1;original_name=names[0]
                metadata='kr3-desktop/assets/images/fullhd/gui_common_123mod.lua';metadata_raw=(fl_root/metadata).read_bytes()
                # Only the named frame's literal fields are parsed. No Lua calls.
                frame='lightning_0001';atlas_text=metadata_raw.decode('utf-8-sig')
                blocks=re.findall(r'\["'+frame+r'"\]\s*=\s*\{(.*?)\n\t\},',atlas_text,re.S)
                assert len(blocks)==1;block=blocks[0]
                files=re.findall(r'\ba_name\s*=\s*"([\w.-]+\.png)"',block);assert len(files)==1
                quads=re.findall(r'\bf_quad\s*=\s*\{([\d,\s]+)\}',block);assert len(quads)==1
                x,y,w,h=map(int,re.findall(r'\d+',quads[0]));rotated=False
                image_path=metadata.rsplit('/',1)[0]+'/'+files[0];image_raw=(fl_root/image_path).read_bytes()
                identity='User-designated FL source; original Flash lightning frame is explicitly bound to the Lightning power button and power_lightning entity.'
                note='用户指定从本机FL版提取其收录的一代Flash闪电图标，不复用三代闪电箭打击。'
            elif game == 4:
                localization='KR4_PC/Localization/Localized_zh-cn'; local_raw=(directory/localization).read_bytes()
                match=re.search(r'^'+re.escape(name_key)+r' = "([^"\n]+)"',local_raw.decode('utf-8'),re.M)
                assert match; original_name=match[1]
                if skill == 'power_soul_impact':
                    binding='KR4/Settings/power_settings.plist'; binding_raw=(directory/binding).read_bytes()
                    item=plistlib.loads(binding_raw)[skill]; assert item['info']['display_name']==name_key
                    frame=item['power_portrait']; binding_path=skill+'/power_portrait'
                    metadata='KR4/Sprites/HD/Gameplay/Gui/kr4_gui.plist'
                else:
                    binding='KR4/Settings/metagame_settings.plist'; binding_raw=(directory/binding).read_bytes()
                    matches=[(p,v) for p,v in walk(plistlib.loads(binding_raw)) if v.get('key')==skill and 'icon' in v]
                    assert len(matches)==1; binding_path,item=matches[0]
                    assert item['texts'][0]['name']==name_key; frame=item['icon']
                    metadata='KR4/Sprites/HD/Map/kr4_map_heroroom.plist'
                metadata_raw=(directory/metadata).read_bytes(); atlas=plistlib.loads(metadata_raw)
                info=atlas['frames'][frame]; x,y,w,h=map(int,re.findall(r'-?\d+',info['textureRect']))
                rotated=info['textureRotated']
                image_path=str(Path(metadata).parent/atlas['metadata']['textureFileName']).replace('\\','/')
                image_raw=(directory/image_path).read_bytes()
                identity='Original settings entry binds the localized skill/spell name directly to its icon.'
                if card_id=='GENERAL_FROZEN_FRONT':note='用户指定冰刺取材自四代艾斯酷特；本机名称为冰峰 I，原作按最大生命百分比伤害。'
            else:
                localization=f'_assets/kr{game}-desktop/strings/zh-Hans.lua'; local_raw=archive.read(localization)
                original_name=read_atlas(local_raw)[name_key]
                res='fullhd' if game<4 else 'ipadhd_bc3'
                if skill in ('power1','power2'):
                    binding='all-desktop/game_gui.lua'; binding_raw=archive.read(binding)
                    klass='Power1Button' if skill=='power1' else 'Power2Button'
                    frame=('fire_0001' if skill=='power1' else 'reinforcements_0001') if game==1 else 'power_button_icons_0017'
                    ps=[(i,p) for i,p in enumerate(prototypes(binding_raw)) if klass in p['gc'] and 'initialize' in p['gc'] and frame in p['gc']]
                    assert len(ps)==1; binding_path=f'prototype[{ps[0][0]}]/{klass}/initialize'
                    metadata=f'_assets/kr{game}-desktop/images/{res}/gui_common.lua'
                    identity='Original spell button constructor selects this frame; localized spell identity checked against the installed name table.'
                elif game==6 and skill in ('gerald_inspire','gerald_fate'):
                    binding='kr6-desktop/data/map_data.lua'; binding_raw=archive.read(binding)
                    matches=[v for p in prototypes(binding_raw) for v in p['gc'] if isinstance(v,dict) and v.get('title_key')==name_key and 'img' in v]
                    assert len(matches)==1; frame=matches[0]['img']; binding_path='hero research/title_key='+name_key
                    metadata=f'_assets/kr6-desktop/images/{res}/room_tower.lua'
                    identity='Original hero research table directly binds the localized skill title to img.'
                    if skill=='gerald_inspire':note='牌名取材一代杰拉尔德鼓舞；使用六代同英雄英勇鼓舞技能图标，一代未有独立升级技能图。'
                elif game==6:
                    binding='sequels/game_gui.lua'; binding_raw=archive.read(binding)
                    ps=[(i,p) for i,p in enumerate(prototypes(binding_raw)) if 'in_game_icon_power_' in p['gc'] and '_MENUBOTTOM_NAME' in p['gc']]
                    assert len(ps)==1 and name_key=='POWER_'+skill.upper()+'_NAME'
                    frame='in_game_icon_power_'+skill; binding_path=f'prototype[{ps[0][0]}]/power_id='+skill
                    metadata=f'_assets/kr{game}-desktop/images/{res}/gui_common.lua'
                    identity='Original HUD constructs in_game_icon_power_ + power_id; localized POWER_<ID> name uses the same ID.'
                else:
                    binding=f'kr{game}/'+('game_templates.lua' if game==3 else 'templates_game.lua'); binding_raw=archive.read(binding)
                    localized_key='DEFENDER' if game==3 else 'BLACK_AEGIS'
                    anchor=localized_key if game==3 else None
                    value,key_path=skill_literal(binding_raw,skill,'key',anchor); assert value==localized_key
                    evidence.append(dict(path=key_path,value=value))
                    field='hr_icon' if game==3 else 'hr_order'
                    value,binding_path=skill_literal(binding_raw,skill,field,anchor)
                    if game==3:
                        assert name_key=='HERO_ELVES_DENAS_'+localized_key+'_TITLE'
                        frame='heroroom_upgradeIcons'+value; metadata=f'_assets/kr3-desktop/images/{res}/screen_map.lua'
                    else:
                        assert name_key=='HERO_SPACE_ELF_'+localized_key+'_TITLE'
                        frame=f'hero_room_skill_icons_hero_space_elf_{value:04d}';metadata=f'_assets/kr5-desktop/images/{res}/room_hero.lua'
                        ui='sequels/kviews_screen_map_sequels.lua'; ui_raw=archive.read(ui)
                        assert any('hero_room_skill_icons_%s_%04i' in p['gc'] and 'hr_order' in p['gc'] for p in prototypes(ui_raw))
                        evidence.append(dict(binding=ui,sha256=sha(ui_raw),format='hero_room_skill_icons_%s_%04i',field='hr_order'))
                    identity='Validated original hero.skills assignment registers and localized key; skill field selects its hero-room icon.'
                metadata_raw=archive.read(metadata); info=read_atlas(metadata_raw)[frame]
                x,y,w,h=[info['f_quad'][i] for i in range(1,5)];rotated=False
                image_path=metadata.rsplit('/',1)[0]+'/'+info['a_name'];image_raw=archive.read(image_path)
            source=Image.open(io.BytesIO(image_raw)).convert('RGBA')
            right,bottom=x+(h if rotated else w),y+(w if rotated else h)
            assert 0<=x<right<=source.width and 0<=y<bottom<=source.height
            crop=source.crop((x,y,right,bottom))
            if rotated:crop=crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size==(w,h) and crop.getbbox()
            out=io.BytesIO();crop.save(out,format='PNG');png=out.getvalue();file=card_id+'.png'
            if check:assert (OUTPUT/file).read_bytes()==png,card_id
            else:OUTPUT.mkdir(parents=True,exist_ok=True);(OUTPUT/file).write_bytes(png)
            entries.append(dict(card_id=card_id,name=cards[card_id]['name'],original_name=original_name,game=game,
                kind='hero_skill' if card_id in {s[0] for s in SOURCES[8:]} else 'spell',skill=skill,name_key=name_key,
                binding=binding,binding_path=binding_path,bindingSha256=sha(binding_raw),evidence=evidence,
                localization=localization,localizationSha256=sha(local_raw),metadata=metadata,metadataSha256=sha(metadata_raw),
                atlas=image_path,atlasSha256=sha(image_raw),frame=frame,region=[x,y,w,h],rotated=rotated,size=[w,h],
                file=file,sha256=sha(png),identity_check=identity,note=note,
                source_variant='FL local: first-game Flash lightning' if skill=='fl_lightning' else 'Steam original'))
    manifest=json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if check:assert (OUTPUT/'sources.json').read_text(encoding='utf-8')==manifest
    else:(OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')}=={e['file'] for e in entries}
    print(json.dumps(dict(heroSpellPortraits=len(entries),heroSkills=sum(e['kind']=='hero_skill' for e in entries),sourceGames=sorted({e['game'] for e in entries}),exactAtlasCrops=True,check=check)))


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--fl-root',type=Path,default=Path('C:/Users/Lenovo/Desktop/王国保卫战fl版'))
    parser.add_argument('--check',action='store_true');args=parser.parse_args();main(args.steam_common,args.check,args.fl_root)
