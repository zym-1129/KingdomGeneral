"""Extract KR1 I-III encyclopedia demonstrations, following original UI bindings."""
import argparse
import io
import json
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES, sha
from extract_tower_portraits import tower_data
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT/'src/KingdomGeneral/Assets/BasicTowerPortraits'
KINDS = [('ARCHERS', 'archer'), ('BARRACKS', 'barrack'),
         ('MAGES', 'mage'), ('ARTILLERY', 'engineer')]


def main(common, check):
    entries = []
    with zipfile.ZipFile(common/GAMES[1]/(GAMES[1]+'.exe')) as archive:
        binding = 'kr1-desktop/data/map_data.lua'; binding_raw = archive.read(binding)
        table = tower_data(binding_raw)
        settings = 'kr1/game_settings.lua'; settings_raw = archive.read(settings)
        formats = [c for p in prototypes(settings_raw) for c in p['gc']
                   if isinstance(c,str) and c.startswith('encyclopedia_towers_')]
        assert len(formats) == 1
        screen = 'all-desktop/screen_map.lua'; screen_raw = archive.read(screen)
        assert any(all(s in p['gc'] for s in ('encyclopedia_tower_fmt','icon','tower_data','encyclopedia_frame'))
                   for p in prototypes(screen_raw))
        localization = '_assets/kr1-desktop/strings/zh-Hans.lua'
        localization_raw = archive.read(localization); names = read_atlas(localization_raw)
        metadata = '_assets/kr1-desktop/images/fullhd/encyclopedia.lua'
        metadata_raw = archive.read(metadata); atlas = read_atlas(metadata_raw)
        for kind, entity in KINDS:
            for level in range(1,4):
                tower = f'tower_{entity}_{level}'
                matches = [(i,t) for i,t in table.items() if t['name'] == tower]
                assert len(matches) == 1
                index,item = matches[0]; assert 1 <= index <= 12
                frame = formats[0] % item.get('icon',index); info = atlas[frame]
                x,y,w,h = [info['f_quad'][i] for i in range(1,5)]
                image_path = metadata.rsplit('/',1)[0]+'/'+info['a_name']; image_raw = archive.read(image_path)
                with Image.open(io.BytesIO(image_raw)) as source:
                    assert 0 <= x < x+w <= source.width and 0 <= y < y+h <= source.height
                    crop = source.convert('RGBA').crop((x,y,x+w,y+h))
                assert crop.getbbox() and min(w,h) >= 200
                out = io.BytesIO(); crop.save(out,format='PNG'); png = out.getvalue()
                asset_id = f'{kind}_{level}'; file = asset_id+'.png'
                if check: assert (OUTPUT/file).read_bytes() == png,asset_id
                else: OUTPUT.mkdir(parents=True,exist_ok=True); (OUTPUT/file).write_bytes(png)
                key = f'TOWER_{entity.upper()}_{level}_NAME'
                entries.append(dict(asset_id=asset_id,card_id='GENERAL_BUILD_'+kind,level=level,game=1,
                    original_name=names[key],name_key=key,tower=tower,binding=binding,binding_path=f'tower_data/{index}',
                    bindingSha256=sha(binding_raw),format_source=settings,formatSha256=sha(settings_raw),format=formats[0],
                    icon=item.get('icon',index),screen_source=screen,screenSha256=sha(screen_raw),localization=localization,
                    localizationSha256=sha(localization_raw),metadata=metadata,metadataSha256=sha(metadata_raw),atlas=image_path,
                    atlasSha256=sha(image_raw),frame=frame,region=[x,y,w,h],rotated=False,size=[w,h],file=file,sha256=sha(png),
                    identity_check='KR1 tower_data entity -> encyclopedia format/icon -> fullhd illustration; complete frame, unchanged aspect ratio.'))
    manifest = json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.png')} == {e['file'] for e in entries}
    print(json.dumps(dict(basicTowerPortraits=len(entries),sourceGame=1,levels=[1,2,3],exactAtlasCrops=True,check=check)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true')
    args = parser.parse_args(); main(args.steam_common,args.check)
