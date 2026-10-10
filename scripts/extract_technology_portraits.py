"""Extract original technology icons, with reproducible crops and provenance.

Reads installed KR data only. KR1-3/6 identities use original upgrade bindings;
KR4's three identities were visually matched to food, savings and blueprints,
then checked against the original localized technology descriptions.
"""
import argparse
import hashlib
import io
import json
import plistlib
import re
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import GAMES, read_atlas
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT / 'src/KingdomGeneral/Assets/TechnologyPortraits'
GAMES = {**GAMES, 6: 'Kingdom Rush Genesis'}
# Stable design ID, source game, original upgrade, name key, original icon.
SOURCES = [
    ('GENERAL_SUPPLY_LINE', 1, 'reinforcement_level_4', 'UPGRADE_REINFORCEMENTLEVEL4_NAME', 1),
    ('GENERAL_ENGINEER_DRILLS', 1, 'engineer_field_logistics', 'UPGRADE_ENGINEERSUPFIELDLOGISTICS_NAME', 25),
    ('GENERAL_SHIELDWALL_DRILLS', 1, 'barrack_better_armor', 'UPGRADE_BARRACKSUPBETTERARMOR_NAME', 9),
    ('GENERAL_RUNE_RESONANCE', 1, 'mage_empowered_magic', 'UPGRADE_MAGESUPEMPOWEREDMAGIC_NAME', 21),
    ('GENERAL_ROYAL_RESERVES', 1, 'mage_hermetic_study', 'UPGRADE_MAGESUPHERMETICSTUDY_NAME', 20),
    ('GENERAL_ARROW_VOLLEY', 2, 'archer_twin_shot', 'UPGRADE_ARCHER_SV_TWIN_SHOT_NAME', 5),
    ('GENERAL_HOLD_THE_LINE', 2, 'barrack_defensive_techniques', 'UPGRADE_BARRACK_SV_DEFENSIVE_TECHNIQUES_NAME', 6),
    ('GENERAL_RALLY', 2, 'barrack_esprit_des_corps', 'UPGRADE_BARRACK_SV_ESPRIT_DE_CORPS_NAME', 8),
    ('GENERAL_TIME_DISPATCH', 2, 'engineer_gnomish_tinkering', 'UPGRADE_ENGINEER_SV_GNOMISH_TINKERING_NAME', 19),
    ('GENERAL_ARTILLERY_SPOTTER', 2, 'engineer_shock_and_awe', 'UPGRADE_ENGINEER_SV_SHOCK_AND_AWE_NAME', 20),
    ('GENERAL_QUIVER_SUPPLIES', 3, 'archer_el_obsidian_heads', 'UPGRADE_ARCHER_EL_OBSIDIAN_HEADS_NAME', 3),
    ('GENERAL_LEGION_DISCIPLINE', 3, 'barrack_el_moon_forged_blades', 'UPGRADE_BARRACK_EL_MOON_FORGED_BLADES_NAME', 9),
    ('GENERAL_BATTLEFIELD_ACADEMY', 3, 'archer_el_bloodletting_shoot', 'UPGRADE_ARCHER_EL_BLOODLETTING_SHOOT_NAME', 5),
    ('GENERAL_KINGDOM_BANNER', 3, 'barrack_el_enchanted_armor', 'UPGRADE_BARRACK_EL_ENCHANTED_ARMOR_NAME', 8),
    ('GENERAL_FIELD_SUPPLIES', 4, 'war_rations', 'KR4_UPGRADE_TACTICIAN_WAR_RATIONS_TITLE', 7),
    ('GENERAL_QUICK_CAST', 4, 'merchant', 'KR4_UPGRADE_TACTICIAN_MERCHANT_TITLE', 11),
    ('GENERAL_ALLIANCE_OATH', 4, 'supreme_architects', 'KR4_UPGRADE_TACTICIAN_SUPREME_ARCHITECTS_TITLE', 13),
    ('GENERAL_FOCUSED_MEDITATION', 6, 'power_rain_of_fire_l2a', 'POWER_RAIN_OF_FIRE_L2A_NAME', 'power_upgrade_icons_rain_of_fire_1'),
    ('GENERAL_SPELL_COORDINATION', 6, 'power_soaring_shop_l2b', 'POWER_SOARING_SHOP_L2B_NAME', 'power_upgrade_icons_soaring_shop_4'),
]

def sha(raw): return hashlib.sha256(raw).hexdigest()

def main(common, check):
    entries = []
    cards = {c['id']: c for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    for card_id, game, upgrade, name_key, icon in SOURCES:
        directory = common/GAMES[game]
        with (zipfile.ZipFile(directory/(GAMES[game]+'.exe')) if game != 4 else io.BytesIO()) as archive:
            if game == 4:
                metadata = 'KR4/Sprites/HD/Map/kr4_map_upgrades.plist'
                raw = (directory/metadata).read_bytes()
                atlas = plistlib.loads(raw)['frames']
                frame = f'upgrade_button_{icon:04}.png'
                info = atlas[frame]
                x,y,w,h = map(int,re.findall(r'-?\d+',info['textureRect']))
                rotated = info['textureRotated']
                image_path = 'KR4/Sprites/HD/Map/kr4_map_upgrades.png'
                image_bytes = (directory/image_path).read_bytes()
                binding = 'KR4_PC/Localization/Localized_zh-cn'
                binding_raw = (directory/binding).read_bytes()
                assert name_key.encode() in binding_raw and cards[card_id]['name'].encode() in binding_raw
                identity = 'Manual visual match: original food (7), savings (11), blueprints (13); original localized technology name/effect checked. Not a recovered UI binding.'
                original_name = cards[card_id]['name']
            else:
                metadata = f'_assets/kr{game}-desktop/images/ipad/'+('screen_map.lua' if game < 4 else 'room_tower.lua')
                raw = archive.read(metadata); atlas = read_atlas(raw)
                frame = f'Upgrades_Icons_{icon:04}' if game < 4 else icon
                info = atlas[frame]; x,y,w,h = [info['f_quad'][i] for i in range(1,5)]
                rotated = False
                image_path = metadata.rsplit('/',1)[0]+'/'+info['a_name']; image_bytes = archive.read(image_path)
                binding = f'kr{game}/upgrades.lua' if game < 4 else 'kr6-desktop/data/map_data.lua'
                binding_raw = archive.read(binding)
                localization_path = f'_assets/kr{game}-desktop/strings/zh-Hans.lua'
                localized = read_atlas(archive.read(localization_path))
                original_name = localized[name_key]
                # Shared KR1 text calls this Shock and Awe "震骇效应";
                # Frontiers' active technology uses the translation "震慑".
                expected_name = '震慑' if card_id == 'GENERAL_ARTILLERY_SPOTTER' else cards[card_id]['name']
                assert original_name == expected_name, (card_id,original_name)
                constants = [c for p in prototypes(binding_raw) for c in p['gc']]
                if game in (2,3):
                    indices = [i for i,c in enumerate(constants) if c == upgrade]
                    assert any(isinstance(constants[i-1],dict) and constants[i-1].get('icon') == icon for i in indices), upgrade
                    identity = 'Original upgrades.lua definition binds upgrade ID to icon index; screen_map uses Upgrades_Icons_%04i.'
                elif game == 6:
                    assert any(isinstance(c,dict) and c.get('title_key') == name_key and c.get('img') == frame for c in constants)
                    identity = 'Original map_data.lua binds localized technology title directly to image frame.'
                else:
                    main = prototypes(binding_raw)[-1]
                    matched = [i for i,(op,a,c,b) in enumerate(main['code'])
                               if op == 58 and main['gc'][c] == upgrade]
                    assert len(matched) == 1
                    before = main['code'][matched[0]-4:matched[0]]
                    assert before[0] == (39,11,icon,0) and before[1][0:2] == (39,12)
                    assert before[2] == (62,10,3,2) and before[3] == (58,10,22,9)
                    # KR1 ix(desktop, mobile) chooses its first argument on desktop.
                    # Do not use mobile IDs or assume tower classes are consecutive.
                    identity = f'Original upgrades.lua desktop ix first argument={icon}; shared screen_map uses Upgrades_Icons_%04i. Desktop binding audited from literal instructions.'
            source_image = Image.open(io.BytesIO(image_bytes)).convert('RGBA')
            right, bottom = x+(h if rotated else w), y+(w if rotated else h)
            assert 0 <= x < right <= source_image.width and 0 <= y < bottom <= source_image.height
            crop = source_image.crop((x,y,right,bottom))
            if rotated: crop = crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size == (w,h) and crop.getbbox()
            output = io.BytesIO(); crop.save(output,format='PNG'); png = output.getvalue()
            file = card_id+'.png'
            if check: assert (OUTPUT/file).read_bytes() == png, card_id
            else: OUTPUT.mkdir(parents=True,exist_ok=True); (OUTPUT/file).write_bytes(png)
            entries.append(dict(card_id=card_id,name=cards[card_id]['name'],original_name=original_name,game=game,upgrade=upgrade,name_key=name_key,
                frame=frame,file=file,metadata=metadata,atlas=image_path,region=[x,y,w,h],rotated=rotated,size=[w,h],
                metadataSha256=sha(raw),atlasSha256=sha(image_bytes),sha256=sha(png),
                identity_check=identity,binding=binding,bindingSha256=sha(binding_raw)))
    manifest = json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')} == {e['file'] for e in entries}
    print(json.dumps(dict(technologyPortraits=len(entries),sourceGames=sorted({e['game'] for e in entries}),exactAtlasCrops=True,check=check)))

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true')
    args = parser.parse_args(); main(args.steam_common,args.check)
