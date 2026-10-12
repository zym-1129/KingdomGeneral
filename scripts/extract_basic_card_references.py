"""Read-only KR4/KR6 character reference crops for the two generated basic cards.

These are reference inputs, not the final authored images. No Lua is executed.
"""
import argparse
import io
import json
import plistlib
import re
import zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES, sha
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'src/KingdomGeneral/Assets/SupplementalPortraits/SourceImages'

def extract(common, check):
    references = []
    def save(image, file, entry):
        buffer = io.BytesIO(); image.save(buffer, format='PNG'); raw = buffer.getvalue()
        if check: assert (OUT/file).read_bytes() == raw, file
        else: OUT.mkdir(parents=True, exist_ok=True); (OUT/file).write_bytes(raw)
        references.append(dict(**entry, file='SourceImages/'+file, size=list(image.size), sha256=sha(raw)))

    with zipfile.ZipFile(common/GAMES[6]/(GAMES[6]+'.exe')) as z:
        binding = 'kr6-desktop/data/game_gui_data.lua'; binding_raw = z.read(binding)
        # Match the actual literal assignment, excluding the earlier nil entry.
        matches = []
        for p in prototypes(binding_raw):
            tsets, tdup = (61,53) if p['version'] == 2 else (58,51)
            for i, (op,a,c,b) in enumerate(p['code']):
                if op == tsets and p['gc'][c] == 'enemy_dark_slayer':
                    previous = p['code'][i-1]
                    if previous[0] == tdup and previous[1] == a:
                        item = p['gc'][previous[2]+256*previous[3]]
                        if isinstance(item,dict) and item.get('template') == 'enemy': matches.append(item)
        assert len(matches) == 1
        frame = matches[0]['image']
        metadata = '_assets/kr6-desktop/images/ipadhd_bc3/gui_notifications_bg.lua'
        meta_raw = z.read(metadata); info = read_atlas(meta_raw)[frame]
        atlas = metadata.rsplit('/',1)[0]+'/'+info['a_name']; atlas_raw = z.read(atlas)
        x,y,w,h = [info['f_quad'][i] for i in range(1,5)]
        image = Image.open(io.BytesIO(atlas_raw)).convert('RGBA').crop((x,y,x+w,y+h))
        localization = '_assets/kr6-desktop/strings/zh-Hans.lua'; loc_raw = z.read(localization)
        assert read_atlas(loc_raw)['ENEMY_DARK_SLAYER_NAME'] == '黑暗屠夫'
        save(image,'KR6_DarkSlayer_reference.png',dict(game=6,entity='enemy_dark_slayer',original_name='黑暗屠夫',
            binding=binding,bindingSha256=sha(binding_raw),frame=frame,metadata=metadata,metadataSha256=sha(meta_raw),
            atlas=atlas,atlasSha256=sha(atlas_raw),region=[x,y,w,h],localization=localization,localizationSha256=sha(loc_raw)))

    directory = common/GAMES[4]; binding = 'KR4/Settings/encyclopedia_settings.plist'
    binding_raw = (directory/binding).read_bytes(); data = plistlib.loads(binding_raw)
    item = next(e for e in data['enemies'] if e['name'] == 'paladin')
    frame = f"encyclopedia_enemies_{item['img_idx']:04}.png"
    metadata = 'KR4_PC/Sprites/HD/Encyclopedia/kr4_encyclopedia_enemies_pc.plist'
    meta_raw = (directory/metadata).read_bytes(); table = plistlib.loads(meta_raw); info = table['frames'][frame]
    x,y,w,h = map(int,re.findall(r'-?\d+',info['textureRect'])); rotated = info['textureRotated']
    atlas = str(Path(metadata).parent/table['metadata']['textureFileName']).replace('\\','/')
    atlas_raw = (directory/atlas).read_bytes()
    image = Image.open(io.BytesIO(atlas_raw)).convert('RGBA').crop((x,y,x+(h if rotated else w),y+(w if rotated else h)))
    if rotated: image = image.transpose(Image.Transpose.ROTATE_90)
    localization = 'KR4_PC/Localization/Localized_zh-cn'; loc_raw = (directory/localization).read_bytes()
    assert re.search(r'^ENEMY_PALADIN_NAME = "圣骑士"',loc_raw.decode('utf-8'),re.M)
    save(image,'KR4_Paladin_reference.png',dict(game=4,entity='paladin',original_name='圣骑士',binding=binding,
        bindingSha256=sha(binding_raw),frame=frame,metadata=metadata,metadataSha256=sha(meta_raw),atlas=atlas,
        atlasSha256=sha(atlas_raw),region=[x,y,w,h],rotated=rotated,localization=localization,localizationSha256=sha(loc_raw)))
    raw = (json.dumps(references,ensure_ascii=False,indent=2)+'\n').encode('utf-8')
    path = OUT/'generated-basic-references.json'
    if check: assert path.read_bytes() == raw
    else: path.write_bytes(raw)
    return references

def extract_style(common, check):
    from test_portrait_backdrop_render import read_pck
    pck = common/'Slay the Spire 2/SlayTheSpire2.pck'; references = []
    for name in ['strike_ironclad','defend_ironclad','bludgeon']:
        path = f'images/packed/card_portraits/ironclad/{name}.png'
        metadata = read_pck(pck,path+'.import')
        imported = re.search(rb'path="res://([^"]+)"',metadata)[1].decode()
        raw = read_pck(pck,imported); start = raw.find(b'RIFF'); assert start >= 0
        length = int.from_bytes(raw[start+4:start+8],'little')+8
        image = Image.open(io.BytesIO(raw[start:start+length])); image.load()
        buffer = io.BytesIO(); image.save(buffer,format='PNG'); png = buffer.getvalue()
        file = 'STS2_'+name+'_style.png'
        if check: assert (OUT/file).read_bytes() == png
        else: (OUT/file).write_bytes(png)
        references.append(dict(game='Slay the Spire 2',role='style reference only',path=path,
            metadataSha256=sha(metadata),imported=imported,importedSha256=sha(raw),
            file='SourceImages/'+file,size=list(image.size),sha256=sha(png)))
    raw = (json.dumps(references,ensure_ascii=False,indent=2)+'\n').encode('utf-8')
    path = OUT/'generated-basic-style-references.json'
    if check: assert path.read_bytes() == raw
    else: path.write_bytes(raw)
    return references

if __name__ == '__main__':
    parser=argparse.ArgumentParser(); parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true'); args=parser.parse_args()
    print(json.dumps(dict(references=len(extract(args.steam_common,args.check)),games=[4,6],
        styleReferences=len(extract_style(args.steam_common,args.check)),check=args.check)))
