"""Extract original construction-menu tower icons, without executing game Lua."""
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
from extract_tower_skill_portraits import read_menu, walk

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'src/KingdomGeneral/Assets/TowerPowerIcons'
# Base I-III share the original KR1 construction button, not the upgrade arrow.
SOURCES = [
    ('Archers', 1, 'tower_build_archer', 'TOWER_ARCHER_1_NAME'),
    ('Barracks', 1, 'tower_build_barrack', 'TOWER_BARRACK_1_NAME'),
    ('Mages', 1, 'tower_build_mage', 'TOWER_MAGE_1_NAME'),
    ('Artillery', 1, 'tower_build_engineer', 'TOWER_ENGINEER_1_NAME'),
    ('Rangers', 1, 'tower_ranger', 'TOWER_RANGERS_NAME'),
    ('Musketeers', 1, 'tower_musketeer', 'TOWER_MUSKETEERS_NAME'),
    ('ArcaneArchers', 3, 'tower_arcane', 'TOWER_ARCANE_NAME'),
    ('HolyOrder', 1, 'tower_paladin', 'TOWER_PALADINS_NAME'),
    ('Barbarians', 1, 'tower_barbarian', 'TOWER_BARBARIANS_NAME'),
    ('BladeSingers', 3, 'tower_blade', 'TOWER_BARRACKS_BLADE_NAME'),
    ('Sorcerer', 1, 'tower_sorcerer', 'TOWER_SORCERER_NAME'),
    ('BlazingGem', 4, 'dark_army_blazing_watcher_level1', 'TOWER_DARK_ARMY_BLAZING_WATCHER_MENU_TITLE'),
    ('Mausoleum', 4, 'fallen_ones_spirit_mausoleum_level1', 'TOWER_FALLEN_ONES_SPIRITS_MENU_TITLE'),
    ('Tesla', 1, 'tower_tesla', 'TOWER_TESLA_NAME'),
    ('BattleMecha', 2, 'tower_mech', 'TOWER_MECH_NAME'),
    ('Dwaarp', 2, 'tower_dwaarp', 'TOWER_DWAARP_NAME'),
]


def main(common, check):
    entries = []
    for asset_id, game, tower, name_key in SOURCES:
        directory = common / GAMES[game]
        with (zipfile.ZipFile(directory / (GAMES[game] + '.exe')) if game != 4 else nullcontext()) as archive:
            if game == 4:
                binding = 'KR4/Settings/metagame_settings.plist'
                binding_raw = (directory / binding).read_bytes()
                groups = plistlib.loads(binding_raw)['towers']['tower_groups']
                matches = [(i, t['quickmenu']) for i, t in enumerate(groups)
                           if t.get('quickmenu', {}).get('main_level') == tower]
                assert len(matches) == 1
                index, item = matches[0]
                frame = item['main_icon']; path = f'towers/tower_groups/{index}/quickmenu'
                localization = 'KR4_PC/Localization/Localized_zh-cn'
                localization_raw = (directory / localization).read_bytes()
                match = re.search(r'^' + re.escape(name_key) + r' = "([^"\n]+)"', localization_raw.decode('utf-8'), re.M)
                assert match; original_name = match[1]
                metadata = 'KR4/Sprites/HD/Gameplay/Gui/kr4_gui.plist'
                metadata_raw = (directory / metadata).read_bytes(); atlas = plistlib.loads(metadata_raw)
                info = atlas['frames'][frame]
                x, y, w, h = map(int, re.findall(r'-?\d+', info['textureRect']))
                rotated = info['textureRotated']
                image_path = str(Path(metadata).parent / atlas['metadata']['textureFileName']).replace('\\', '/')
                image_raw = (directory / image_path).read_bytes()
                evidence = 'Original tower-group quickmenu.main_level binds its construction main_icon; KR4 shares this tower-group icon across levels, including IV.'
            else:
                binding = f'kr{game}/data/tower_menus_data.lua'; binding_raw = archive.read(binding)
                matches = [(p, v) for p, v in walk(read_menu(binding_raw))
                           if v.get('action') == 'tw_upgrade' and v.get('action_arg') == tower]
                assert len(matches) == 1, (asset_id, matches)
                path, item = matches[0]
                assert item['tt_title'] == name_key
                frame = item['image']
                localization = f'_assets/kr{game}-desktop/strings/zh-Hans.lua'
                localization_raw = archive.read(localization)
                original_name = read_atlas(localization_raw)[name_key]
                metadata = f'_assets/kr{game}-desktop/images/fullhd/gui_common.lua'
                metadata_raw = archive.read(metadata); info = read_atlas(metadata_raw)[frame]
                x, y, w, h = [info['f_quad'][i] for i in range(1, 5)]; rotated = False
                image_path = metadata.rsplit('/', 1)[0] + '/' + info['a_name']; image_raw = archive.read(image_path)
                evidence = 'Whitelisted original construction menu: tw_upgrade action_arg and tt_title bind directly to image; not encyclopedia art or skill/upgrade-arrow icon.'
            with Image.open(io.BytesIO(image_raw)) as source:
                right, bottom = x + (h if rotated else w), y + (w if rotated else h)
                assert 0 <= x < right <= source.width and 0 <= y < bottom <= source.height
                crop = source.convert('RGBA').crop((x, y, right, bottom))
            if rotated: crop = crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size == (w, h) and crop.getbbox()
            buffer = io.BytesIO(); crop.save(buffer, format='PNG'); png = buffer.getvalue()
            file = asset_id + '.png'
            if check: assert (OUTPUT / file).read_bytes() == png, asset_id
            else: OUTPUT.mkdir(parents=True, exist_ok=True); (OUTPUT / file).write_bytes(png)
            entries.append(dict(asset_id=asset_id, game=game, tower=tower, name_key=name_key, original_name=original_name,
                binding=binding, binding_path=path, bindingSha256=sha(binding_raw),
                localization=localization, localizationSha256=sha(localization_raw),
                metadata=metadata, metadataSha256=sha(metadata_raw), atlas=image_path, atlasSha256=sha(image_raw),
                frame=frame, region=[x, y, w, h], rotated=rotated, size=[w, h], file=file, sha256=sha(png), identity_check=evidence))
    manifest = json.dumps(entries, ensure_ascii=False, indent=2) + '\n'
    if check: assert (OUTPUT / 'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT / 'sources.json').write_text(manifest, encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')} == {e['file'] for e in entries}
    print(json.dumps(dict(towerPowerIcons=len(entries), baseIcons=4, branchIcons=12, exactAtlasCrops=True, check=check)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--steam-common', type=Path, default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args(); main(args.steam_common, args.check)
