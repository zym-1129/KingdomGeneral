"""Extract IV tower encyclopedia demonstration art from installed KR1-4 data.

Read only: reconstruct the literal tower_data block, follow its icon override or
list index and the original encyclopedia format. Never execute game Lua.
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
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT/'src/KingdomGeneral/Assets/TowerPortraits'
SOURCES = [
    ('GENERAL_RANGERS_HIDEOUT', 1, 'tower_ranger', 'TOWER_RANGERS_NAME'),
    ('GENERAL_HOLY_ORDER', 1, 'tower_paladin', 'TOWER_PALADINS_NAME'),
    ('GENERAL_SORCERER_MAGE', 1, 'tower_sorcerer', 'TOWER_SORCERER_NAME'),
    ('GENERAL_TESLA_X104', 1, 'tower_tesla', 'TOWER_TESLA_NAME'),
    ('GENERAL_MUSKETEER_GARRISON', 1, 'tower_musketeer', 'TOWER_MUSKETEERS_NAME'),
    ('GENERAL_BARBARIAN_HALL', 1, 'tower_barbarian', 'TOWER_BARBARIANS_NAME'),
    ('GENERAL_BLADE_SINGERS_HALL', 3, 'tower_blade', 'TOWER_BARRACKS_BLADE_NAME'),
    ('GENERAL_BATTLE_MECHA_T200', 2, 'tower_mech', 'TOWER_MECH_NAME'),
    ('GENERAL_DWAARP', 2, 'tower_dwaarp', 'TOWER_DWAARP_NAME'),
    ('GENERAL_BLAZING_GEM', 4, 'dark_army_blazing_watcher_level4', 'TOWER_DARK_ARMY_BLAZING_WATCHER_MENU_TITLE'),
    ('GENERAL_SPECTERS_MAUSOLEUM', 4, 'fallen_ones_spirit_mausoleum_level4', 'TOWER_FALLEN_ONES_SPIRITS_MENU_TITLE'),
    ('GENERAL_ARCANE_ARCHERS', 3, 'tower_arcane', 'TOWER_ARCANE_NAME'),
]


def tower_data(raw):
    """Only the contiguous TNEW/TDUP/TSETB literal table ending in tower_data."""
    matches = []
    for p in prototypes(raw):
        code, gc = p['code'], p['gc']
        for end, (op, a, c, b) in enumerate(code):
            if op != 58 or gc[c] != 'tower_data': continue
            start = end-1
            while start >= 0 and code[start][0] in (50, 51, 59): start -= 1
            regs = {}
            for op, ra, rc, rb in code[start+1:end]:
                if op == 50: regs[ra] = {}
                elif op == 51: regs[ra] = gc[rc+256*rb].copy()
                else: regs[rb][rc] = regs[ra]
            table = regs[a]
            assert len(table) == 20 and set(table) == set(range(1,21))
            matches.append(table)
    assert len(matches) == 1
    return matches[0]


def main(common, check):
    cards = {c['id']:c for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    entries = []
    for card_id, game, tower, name_key in SOURCES:
        directory = common/GAMES[game]
        with zipfile.ZipFile(directory/(GAMES[game]+'.exe')) if game != 4 else nullcontext() as archive:
            if game == 4:
                binding = 'KR4/Settings/encyclopedia_settings.plist'
                binding_raw = (directory/binding).read_bytes()
                table = plistlib.loads(binding_raw)['towers']
                matches = [(i,j,t) for i,g in enumerate(table) for j,t in enumerate(g['towers']) if t['name'] == tower]
                assert len(matches) == 1; i,j,item = matches[0]
                assert j == 3 and tower.endswith('level4')
                index = item['img_idx']; path = f'towers/{i}/towers/{j}'
                frame = f'encyclopedia_towers_{index:04}.png'
                localization = 'KR4_PC/Localization/Localized_zh-cn'
                localization_raw = (directory/localization).read_bytes()
                found = re.search(r'^'+re.escape(name_key)+r' = "([^"\n]+)"',localization_raw.decode('utf-8'),re.M)
                assert found; original_name = found[1]
                metadata = 'KR4_PC/Sprites/HD/Encyclopedia/kr4_encyclopedia_towers_pc.plist'
                metadata_raw = (directory/metadata).read_bytes(); atlas = plistlib.loads(metadata_raw)
                info = atlas['frames'][frame]
                x,y,w,h = map(int,re.findall(r'-?\d+',info['textureRect'])); rotated = info['textureRotated']
                image_path = str(Path(metadata).parent/atlas['metadata']['textureFileName']).replace('\\','/')
                image_raw = (directory/image_path).read_bytes()
                evidence = 'Original encyclopedia settings bind level4 entity directly to img_idx; PC HD encyclopedia tower illustration.'
            else:
                binding = f'kr{game}-desktop/data/map_data.lua'; binding_raw = archive.read(binding)
                matches = [(i,t) for i,t in tower_data(binding_raw).items() if t['name'] == tower]
                assert len(matches) == 1; index,item = matches[0]
                assert index > 12; path = f'tower_data/{index}'
                settings = f'kr{game}/game_settings.lua'
                settings_raw = archive.read(settings)
                formats = [c for p in prototypes(settings_raw) for c in p['gc'] if isinstance(c,str) and c.startswith('encyclopedia_towers_')]
                assert len(formats) == 1; frame = formats[0] % item.get('icon',index)
                # The encyclopedia uses tower_data[selected].icon or selected.
                screen_raw = archive.read('all-desktop/screen_map.lua')
                assert any(all(s in p['gc'] for s in ('encyclopedia_tower_fmt','icon','tower_data','encyclopedia_frame')) for p in prototypes(screen_raw))
                localization = f'_assets/kr{game}-desktop/strings/zh-Hans.lua'
                localization_raw = archive.read(localization); original_name = read_atlas(localization_raw)[name_key]
                metadata = f'_assets/kr{game}-desktop/images/fullhd/encyclopedia.lua'
                metadata_raw = archive.read(metadata); info = read_atlas(metadata_raw)[frame]
                x,y,w,h = [info['f_quad'][i] for i in range(1,5)]; rotated = False
                image_path = metadata.rsplit('/',1)[0]+'/'+info['a_name']; image_raw = archive.read(image_path)
                evidence = 'Literal tower_data entry plus original encyclopedia format and icon override (or list index), not thumbnail or skill button.'
            expected = {'GENERAL_TESLA_X104':'特拉斯x104', 'GENERAL_BATTLE_MECHA_T200':'T200 型战斗机甲'}.get(card_id,cards[card_id]['name'])
            assert original_name == expected, (card_id,original_name)
            source = Image.open(io.BytesIO(image_raw)).convert('RGBA')
            right,bottom = x+(h if rotated else w),y+(w if rotated else h)
            assert 0 <= x < right <= source.width and 0 <= y < bottom <= source.height
            crop = source.crop((x,y,right,bottom))
            if rotated: crop = crop.transpose(Image.Transpose.ROTATE_90)
            assert crop.size == (w,h) and crop.getbbox() and min(w,h) >= 200
            buffer = io.BytesIO(); crop.save(buffer,format='PNG'); png = buffer.getvalue(); file = card_id+'.png'
            if check: assert (OUTPUT/file).read_bytes() == png,card_id
            else: OUTPUT.mkdir(parents=True,exist_ok=True); (OUTPUT/file).write_bytes(png)
            entry = dict(card_id=card_id,name=cards[card_id]['name'],original_name=original_name,game=game,tower=tower,name_key=name_key,
                binding=binding,binding_path=path,bindingSha256=sha(binding_raw),localization=localization,localizationSha256=sha(localization_raw),
                metadata=metadata,metadataSha256=sha(metadata_raw),atlas=image_path,atlasSha256=sha(image_raw),frame=frame,
                region=[x,y,w,h],rotated=rotated,size=[w,h],file=file,sha256=sha(png),identity_check=evidence)
            if game != 4: entry.update(format_source=settings,formatSha256=sha(settings_raw),format=formats[0],icon=item.get('icon',index),
                screen_source='all-desktop/screen_map.lua',screenSha256=sha(screen_raw))
            entries.append(entry)
    manifest = json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')} == {e['file'] for e in entries}
    print(json.dumps(dict(towerPortraits=len(entries),sourceGames=sorted({e['game'] for e in entries}),exactAtlasCrops=True,check=check)))


if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true')
    args=parser.parse_args(); main(args.steam_common,args.check)
