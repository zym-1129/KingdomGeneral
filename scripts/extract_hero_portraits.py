"""Extract selected local KR atlas frames; read LuaJIT literals without executing Lua.

Only writes this project's embedded portraits and provenance manifest. --check
recreates crops in memory and verifies files against the installed source assets.
"""
import argparse
import copy
import hashlib
import io
import json
import plistlib
import re
import struct
import zipfile
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT / 'src/KingdomGeneral/Assets/HeroPortraits'
GAMES = {1: 'Kingdom Rush', 2: 'Kingdom Rush Frontiers', 3: 'Kingdom Rush Origins',
         4: 'Kingdom Rush Vengeance', 5: 'Kingdom Rush Alliance'}
FRAMES = {
    'Gerald': (1, 'heroPortrait_portraits_0002'), 'Alleria': (1, 'heroPortrait_portraits_0004'),
    'Elora': (1, 'heroPortrait_portraits_0008'), 'Magnus': (1, 'heroPortrait_portraits_0005'),
    'TenShi': (1, 'heroPortrait_portraits_0013'), 'Alric': (2, 'hero_portraits_0001'),
    'Bonehart': (2, 'hero_portraits_0016'), 'Ashbite': (2, 'hero_portraits_0009'),
    'Nivus': (2, 'hero_portraits_0006'), 'Eridan': (3, 'hero_portraits_0001'),
    'Veznan': (3, 'hero_portraits_0006'), 'Denas': (3, 'hero_portraits_0005'),
    'Wilbur': (3, 'hero_portraits_0017'), 'Asra': (4, 'hero_portrait_0003'),
    'Eiskalt': (4, 'hero_portrait_0013'), 'Dianyun': (4, 'hero_portrait_0014'),
    'Nyru': (5, 'hero_portraits_0003'),
}

class Reader:
    def __init__(self, data): self.data, self.pos = data, 0
    def take(self, count):
        assert 0 <= count <= len(self.data) - self.pos
        result = self.data[self.pos:self.pos+count]; self.pos += count
        return result
    def uleb(self):
        value, shift = 0, 0
        while True:
            byte = self.take(1)[0]; value |= (byte & 127) << shift
            if byte < 128: return value
            shift += 7; assert shift <= 35
    def constant(self):
        kind = self.uleb()
        if kind >= 5: return self.take(kind-5).decode('utf-8')
        if kind == 3:
            value = self.uleb(); return value-2**32 if value >= 2**31 else value
        if kind == 4: return struct.unpack('<d', struct.pack('<II', self.uleb(), self.uleb()))[0]
        return [None, False, True][kind]

def read_atlas(data):
    r = Reader(data); assert r.take(3) == b'\x1bLJ'
    version = r.take(1)[0]; assert version in (1, 2)
    flags = r.uleb()
    if not flags & 2: r.take(r.uleb())
    length = r.uleb(); end = r.pos + length
    _, params, _, uv = r.take(4); kgc, knum, nbc = r.uleb(), r.uleb(), r.uleb()
    assert params == uv == knum == 0
    debug = 0
    if not flags & 2:
        debug = r.uleb()
        if debug: r.uleb(); r.uleb()
    code = r.take(nbc*4); constants = []
    for _ in range(kgc):
        kind = r.uleb()
        if kind >= 5: value = r.take(kind-5).decode('utf-8')
        elif kind == 1:
            array, hashes = r.uleb(), r.uleb()
            value = {i: r.constant() for i in range(array)}
            for _ in range(hashes): key = r.constant(); value[key] = r.constant()
        else: raise ValueError(f'Unsupported atlas GC constant {kind}')
        constants.append(value)
    r.take(debug); assert r.pos == end and r.uleb() == 0 and r.pos == len(data)
    constants.reverse(); registers = {}; result = None
    opcodes = (51, 50, 37, 58, 57, 72) if version == 1 else (53, 52, 39, 61, 60, 76)
    duplicate, new, string, set_string, set_value, return_one = opcodes
    # Restrict interpretation to literal-table bytecode, not arbitrary Lua.
    for op, a, c, b in struct.iter_unpack('BBBB', code):
        if op == duplicate: registers[a] = copy.deepcopy(constants[c + 256*b])  # TDUP
        elif op == new: registers[a] = {}  # TNEW
        elif op == string: registers[a] = constants[c + 256*b]  # KSTR
        elif op == set_string: registers[b][constants[c]] = registers[a]  # TSETS
        elif op == set_value: registers[b][registers[c]] = registers[a]  # TSETV
        elif op == return_one: result = registers[a]  # RET1
        else: raise ValueError(f'Unsupported atlas instruction {op}')
    assert isinstance(result, dict)
    return result

def main(common, check):
    sources = []; cache = {}
    # Identity is separate from crop accuracy. The original unit configuration
    # explicitly binds the two KR4 heroes; Nyru's 03 was confirmed by the user.
    units = plistlib.loads((common / GAMES[4] / 'KR4/Settings/units_settings.plist').read_bytes())
    def unit(node, key):
        if isinstance(node, dict):
            if key in node: return node[key]
            for value in node.values():
                result = unit(value, key)
                if result is not None: return result
    for hero, key in [('Asra', 'hero_asra'), ('Dianyun', 'hero_dianyun'), ('Eiskalt', 'hero_eiskalt')]:
        assert FRAMES[hero][1]+'.png' == unit(units, key)['portrait']['background'], f'Wrong original hero identity: {hero}'
    for hero, (game, frame) in FRAMES.items():
        directory = common / GAMES[game]
        if game not in cache:
            if game == 4:
                metadata = 'KR4/Sprites/SD/Gameplay/Gui/kr4_gui.plist'
                raw = (directory/metadata).read_bytes()
                atlas = plistlib.loads(raw)['frames']
                image_path = 'KR4/Sprites/SD/Gameplay/Gui/kr4_gui.png'
                cache[game] = (atlas, metadata, raw, {image_path: (directory/image_path).read_bytes()})
            else:
                with zipfile.ZipFile(directory/(GAMES[game]+'.exe')) as archive:
                    metadata = f'_assets/kr{game}-desktop/images/ipad/gui_portraits.lua'
                    raw = archive.read(metadata); atlas = read_atlas(raw)
                    images = {f'{metadata.rsplit("/",1)[0]}/{v["a_name"]}' for v in atlas.values() if isinstance(v, dict) and 'a_name' in v}
                    cache[game] = (atlas, metadata, raw, {name: archive.read(name) for name in images})
        atlas, metadata, raw, images = cache[game]
        info = atlas[frame+'.png' if game == 4 else frame]; rotated = False
        if game == 4:
            x, y, w, h = map(int, re.findall(r'-?\d+', info['textureRect'])); rotated = info['textureRotated']
            image_path = 'KR4/Sprites/SD/Gameplay/Gui/kr4_gui.png'
        else:
            x, y, w, h = [info['f_quad'][i] for i in range(1,5)]
            image_path = f'{metadata.rsplit("/",1)[0]}/{info["a_name"]}'
        image_bytes = images[image_path]; image = Image.open(io.BytesIO(image_bytes)).convert('RGBA')
        right, bottom = x+(h if rotated else w), y+(w if rotated else h)
        assert 0 <= x < right <= image.width and 0 <= y < bottom <= image.height
        crop = image.crop((x,y,right,bottom))
        if rotated: crop = crop.transpose(Image.Transpose.ROTATE_90)
        assert crop.size == (w,h) and crop.getbbox() is not None
        buffer = io.BytesIO(); crop.save(buffer, format='PNG'); png = buffer.getvalue()
        output = OUTPUT/f'{hero}.png'
        if check: assert output.read_bytes() == png, f'Portrait differs from source frame: {hero}'
        else: OUTPUT.mkdir(parents=True,exist_ok=True); output.write_bytes(png)
        sources.append({'hero':hero,'game':game,'frame':frame,'metadata':metadata,'atlas':image_path,
                        'region':[x,y,w,h],'rotated':rotated,'size':list(crop.size),
                        'metadataSha256':hashlib.sha256(raw).hexdigest(),
                        'atlasSha256':hashlib.sha256(image_bytes).hexdigest(),'sha256':hashlib.sha256(png).hexdigest()})
    manifest = json.dumps(sources,ensure_ascii=False,indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.stem for p in OUTPUT.glob('*.png')} == set(FRAMES)
    print(json.dumps({'portraits':len(sources),'sourceGames':len(cache),'exactAtlasCrops':True,'check':check}))

if __name__ == '__main__':
    parser = argparse.ArgumentParser(); parser.add_argument('--steam-common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true'); args = parser.parse_args(); main(args.steam_common,args.check)
