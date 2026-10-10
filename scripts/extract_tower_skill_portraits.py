"""Extract original IV tower skill icons; read installed data without running Lua.

KR1-3/5: reconstruct literal menu tables, treating _() as a localization key.
KR4: exact quickmenu tooltip/image binding. KR6: tower research title_key/img.
Only writes project PNGs and provenance; --check recreates every crop in memory.
"""
import argparse
import copy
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
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT / 'src/KingdomGeneral/Assets/TowerSkillPortraits'
# Stable card ID, original game, localized skill key, menu title key (where different).
SOURCES = [
    ('GENERAL_SWORD_THRUST', 2, 'TOWER_TEMPLAR_ARTERIAL_NAME', 'TOWER_TEMPLAR_ARTERIAL_NAME_1'),
    ('GENERAL_SHIELD_BASH', 1, 'TOWER_BARBARIANS_DOUBLE_AXE_NAME', 'TOWER_BARBARIANS_DOUBLE_AXE_NAME_1'),
    ('GENERAL_FOCUS_FIRE', 6, 'TOWER_ARCHERS_4_SKILL_A_NAME', None),
    ('GENERAL_ANTI_CAVALRY', 3, 'TOWER_FOREST_KEEPERS_OAK_NAME', 'TOWER_FOREST_KEEPERS_OAK_NAME_1'),
    ('GENERAL_FOREST_AMBUSH', 2, 'TOWER_ASSASSIN_SNEAK_NAME', 'TOWER_ASSASSIN_SNEAK_NAME_1'),
    ('GENERAL_CLEAR_STRAGGLERS', 1, 'TOWER_MUSKETEERS_SHRAPNEL_NAME', 'TOWER_MUSKETEERS_SHRAPNEL_NAME_1'),
    ('GENERAL_REPEATING_CROSSBOW', 2, 'TOWER_CROSSBOW_BARRAGE_NAME', 'TOWER_CROSSBOW_BARRAGE_NAME_1'),
    ('GENERAL_ARTILLERY_COVER', 2, 'TOWER_DWAARP_BLAST_NAME', 'TOWER_DWAARP_BLAST_NAME_1'),
    ('GENERAL_BRAVE_CHARGE', 3, 'TOWER_BLADE_BLADE_DANCE_NAME', 'TOWER_BLADE_BLADE_DANCE_NAME_1'),
    ('GENERAL_SCOUT_REPORT', 2, 'TOWER_CROSSBOW_FALCONER_NAME', 'TOWER_CROSSBOW_FALCONER_NAME_1'),
    ('GENERAL_TACTICAL_RETREAT', 3, 'TOWER_BLADE_PERFECT_PARRY_NAME', 'TOWER_BLADE_PERFECT_PARRY_NAME_1'),
    ('GENERAL_GARRISON', 6, 'TOWER_PRIESTESS_4_SKILL_A_NAME', None),
    ('GENERAL_HELLFIRE_PILLAR', 5, 'TOWER_FLAMESPITTER_4_SKILL_COLUMNS_1_NAME', 'TOWER_FLAMESPITTER_4_SKILL_COLUMNS_1_NAME'),
    ('GENERAL_DRAGON_BREATH', 4, 'TOWER_DEEP_DEVILS_LEVEL4_STORM_TITLE_1', None),
    ('GENERAL_FINISHING_FIRE', 5, 'TOWER_BALLISTA_4_SKILL_FINAL_SHOT_1_NAME', 'TOWER_BALLISTA_4_SKILL_FINAL_SHOT_1_NAME'),
    ('GENERAL_RAIN_OF_ARROWS', 6, 'TOWER_ARCHERS_4_ULT_NAME', None),
    ('GENERAL_FOUR_FRONT_ASSAULT', 1, 'TOWER_BFG_CLUSTER_NAME', 'TOWER_BFG_CLUSTER_NAME_1'),
    ('GENERAL_ROYAL_ARSENAL', 6, 'TOWER_WIZARD_4_SKILL_B_NAME', None),
]


def read_menu(raw):
    """Whitelist table literals and localization markers, never arbitrary calls."""
    ps = prototypes(raw)
    assert len(ps) == 1 and ps[0]['version'] == 1
    p = ps[0]; gc = p['gc']; registers = {}; result = None
    for op, a, c, b in p['code']:
        d = c + 256*b
        if op == 51: registers[a] = copy.deepcopy(gc[d])  # TDUP
        elif op == 50: registers[a] = {}  # TNEW
        elif op == 37: registers[a] = gc[d]  # KSTR
        elif op == 52:  # GGET: localization markers only, no real module loading.
            assert gc[d] in ('_', 'require'); registers[a] = (gc[d],)
        elif op == 16: registers[a] = registers[d]  # MOV
        elif op == 42:  # KNIL, used only by KR5's unrelated panda taunt lists.
            for index in range(a, d+1): registers[index] = None
        elif op == 54:  # TGETV: the only supported module member is i18n.cjk.
            assert registers[b] == ('i18n',) and registers[c] == 'cjk'
            registers[a] = ('cjk',)
        elif op == 62:
            function = registers[a]
            if function == ('require',):
                assert c == b == 2 and registers[a+1] == 'i18n'
                registers[a] = ('i18n',)
            elif function == ('_',):
                assert c == b == 2 and isinstance(registers[a+1], str)
                registers[a] = registers[a+1]
            else:
                # Preserve both possible sound IDs as metadata; never run i18n.
                assert function == ('cjk',) and c == 6 and b == 0 and registers[a+1] == ('i18n',)
                registers[a] = {'__cjk_sound_choices': [registers[a+2], registers[a+3]]}
        elif op == 58: registers[b][gc[c]] = registers[a]  # TSETS
        elif op == 59: registers[b][c] = registers[a]  # TSETB
        elif op == 57: registers[b][registers[c]] = registers[a]  # TSETV
        elif op == 60:  # TSETM: one opaque cjk result into an empty taunt list.
            assert d == 0 and not registers[a-1] and '__cjk_sound_choices' in registers[a]
            registers[a-1][1] = registers[a]
        elif op == 72: result = registers[a]  # RET1
        else: raise ValueError(('Unsupported menu instruction', op))
    assert isinstance(result, dict)
    return result


def walk(value, path=''):
    if isinstance(value, dict):
        yield path, value
        for key, child in value.items(): yield from walk(child, path+'/'+str(key))
    elif isinstance(value, list):
        for index, child in enumerate(value): yield from walk(child, path+'/'+str(index))


def contains(value, key):
    if value == key: return True
    if isinstance(value, dict): return any(contains(v, key) for v in value.values())
    if isinstance(value, list): return any(contains(v, key) for v in value)
    return False


def main(common, check):
    cards = {c['id']: c for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    entries = []
    for card_id, game, name_key, menu_key in SOURCES:
        directory = common/GAMES[game]
        with (zipfile.ZipFile(directory/(GAMES[game]+'.exe')) if game != 4 else nullcontext()) as archive:
            if game == 4:
                binding = 'KR4/Settings/towers_settings.plist'
                binding_raw = (directory/binding).read_bytes()
                path = 'deep_devils/deep_devils_reef_level4/quickmenu/items'
                items = plistlib.loads(binding_raw)['deep_devils']['deep_devils_reef_level4']['quickmenu']['items']
                matches = [item for item in items if item.get('tooltip_key') == 'TOWER_DEEP_DEVILS_LEVEL4_STORM']
                assert len(matches) == 1 and matches[0]['action_type'] == 'upgrade_skill'
                item = matches[0]; frame = item['image']; skill = item['action_key']
                localization = 'KR4_PC/Localization/Localized_zh-cn'
                localization_raw = (directory/localization).read_bytes()
                match = re.search(r'^'+re.escape(name_key)+r' = "([^"\n]+)"', localization_raw.decode('utf-8'), re.M)
                assert match; original_name = match[1]
                metadata = 'KR4/Sprites/HD/Gameplay/Gui/kr4_gui.plist'
                metadata_raw = (directory/metadata).read_bytes()
                atlas = plistlib.loads(metadata_raw); info = atlas['frames'][frame]
                x, y, w, h = map(int, re.findall(r'-?\d+', info['textureRect']))
                rotated = info['textureRotated']
                image_path = str(Path(metadata).parent/atlas['metadata']['textureFileName']).replace('\\', '/')
                image_raw = (directory/image_path).read_bytes()
                identity = 'Original level-IV quickmenu tooltip_key binds the localized Storm skill directly to image.'
            else:
                localization = f'_assets/kr{game}-desktop/strings/zh-Hans.lua'
                localization_raw = archive.read(localization)
                original_name = read_atlas(localization_raw)[name_key]
                if game == 6:
                    binding = 'kr6-desktop/data/map_data.lua'; binding_raw = archive.read(binding)
                    matches = [c for p in prototypes(binding_raw) for c in p['gc']
                               if isinstance(c, dict) and c.get('title_key') == name_key and 'img' in c]
                    assert len(matches) == 1; frame = matches[0]['img']; skill = name_key
                    path = 'tower research/title_key='+name_key
                    metadata = f'_assets/kr{game}-desktop/images/ipadhd_bc3/room_tower.lua'
                    identity = 'Original tower research table binds localized title_key directly to img, including the IV ultimate.'
                else:
                    binding = f'kr{game}/data/tower_menus_data.lua'; binding_raw = archive.read(binding)
                    menus = read_menu(binding_raw)
                    matches = [(p, v) for p, v in walk(menus) if v.get('action') == 'upgrade_power' and contains(v, menu_key)]
                    assert len(matches) == 1, (card_id, matches)
                    path, item = matches[0]; frame = item['image']; skill = item['action_arg']
                    resolution = 'ipadhd_bc3' if game == 5 else 'fullhd'
                    metadata = f'_assets/kr{game}-desktop/images/{resolution}/gui_common.lua'
                    identity = 'Original menu table reconstructed with whitelisted literal operations and localization markers; skill title and image belong to the same upgrade_power entry.'
                metadata_raw = archive.read(metadata); info = read_atlas(metadata_raw)[frame]
                x, y, w, h = [info['f_quad'][i] for i in range(1, 5)]; rotated = False
                image_path = metadata.rsplit('/', 1)[0]+'/'+info['a_name']; image_raw = archive.read(image_path)
            expected = '群簇极限轰炸' if card_id == 'GENERAL_FOUR_FRONT_ASSAULT' else cards[card_id]['name']
            assert original_name == expected, (card_id, original_name)
            source = Image.open(io.BytesIO(image_raw)).convert('RGBA')
            right, bottom = x+(h if rotated else w), y+(w if rotated else h)
            assert 0 <= x < right <= source.width and 0 <= y < bottom <= source.height
            crop = source.crop((x, y, right, bottom))
            if rotated: crop = crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size == (w, h) and crop.getbbox()
            output = io.BytesIO(); crop.save(output, format='PNG'); png = output.getvalue()
            file = card_id+'.png'
            if check: assert (OUTPUT/file).read_bytes() == png, card_id
            else: OUTPUT.mkdir(parents=True, exist_ok=True); (OUTPUT/file).write_bytes(png)
            entries.append(dict(card_id=card_id, name=cards[card_id]['name'], original_name=original_name,
                game=game, skill=skill, name_key=name_key, menu_key=menu_key, binding=binding, binding_path=path,
                bindingSha256=sha(binding_raw), localization=localization, localizationSha256=sha(localization_raw),
                metadata=metadata, metadataSha256=sha(metadata_raw), atlas=image_path, atlasSha256=sha(image_raw),
                frame=frame, region=[x,y,w,h], rotated=rotated, size=[w,h], file=file, sha256=sha(png), identity_check=identity))
    manifest = json.dumps(entries, ensure_ascii=False, indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest, encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')} == {e['file'] for e in entries}
    print(json.dumps(dict(towerSkillPortraits=len(entries), sourceGames=sorted({e['game'] for e in entries}), exactAtlasCrops=True, check=check)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--steam-common', type=Path, default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args(); main(args.steam_common, args.check)
