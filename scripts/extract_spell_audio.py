"""Copy attack/cast sounds for cards named after original KR spells.

Read installed archives and literal Lua/plist bindings only; never execute Lua.
FL supplies the first-game Flash lightning already used for that card's picture.
No transcoding: keep its WAV and the other original Vorbis files byte-for-byte.
"""
import argparse
import io
import json
import plistlib
import re
import wave
import zipfile
from pathlib import Path

from extract_hero_portraits import read_atlas
from extract_hero_selection_audio import find, sha, vorbis_info
from extract_technology_portraits import GAMES
from extract_tower_build_audio import insert_binding
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'src/KingdomGeneral/Assets/SpellAudio'
BINDINGS = [
    ('GENERAL_RAIN_OF_FIRE', 1, 'all/templates.lua', 'power_fireball', 'sound_events.hit', 'FireballHit'),
    ('GENERAL_REINFORCEMENTS', 1, 'kr1/game_templates.lua', 're_farmer', 'sound_events.insert', 'ReinforcementTaunt'),
    ('GENERAL_ICE_LANCE', 6, 'kr6/templates_game.lua', 'decal_power_wintersongs_wrath_elora', 'sound_cast_base', 'PowersWintersongsWrathBaseCast'),
    ('GENERAL_RUNE_SHIELD', 6, 'kr6/templates_game.lua', 'power_royal_edict_control', 'sound_cast', 'PowersRoyalDecreeCastLvl1'),
    ('GENERAL_HOLY_AEGIS', 6, 'kr6/templates_game.lua', 'aura_teleportation_sigil', 'sound_in_out', 'PowersTeleportSigilInOut'),
    ('GENERAL_THUNDER_STRIKE', 3, 'kr3/game_templates.lua', 'fx_power_thunder_1', 'sound_events.insert', 'CommonLightning'),
]


def literal_binding(raw, entity, field, expected):
    """Verify register_t result and exact literal field assignment in its region.

    Whitelist only straight-line KSTR/MOV/TGETS/TGETV/TSETS/TSETV windows.
    Version-specific opcodes differ between original LuaJIT 1 and 2.
    """
    p = prototypes(raw)[-1]
    code, gc = p['code'], p['gc']
    kstr, mov, gets, getv, sets, setv, call = ((37,16,55,54,58,57,62)
                                            if p['version'] == 1 else (39,18,57,56,61,60,66))
    starts = []
    for i, (op,a,c,b) in enumerate(code[:-4]):
        if op != gets or gc[c] != 'register_t': continue
        arg = code[i+1]
        if arg[0] == kstr and gc[arg[2]+256*arg[3]] == entity:
            ci = next(j for j in range(i+2,i+5) if code[j][0] == call and code[j][1] == a)
            assert code[ci+1][0] == mov and code[ci+1][2]+256*code[ci+1][3] == a
            starts.append((ci+2,code[ci+1][1]))
    assert len(starts) == 1, (entity,starts)
    start, root = starts[0]
    end = next(i for i in range(start,len(code)) if code[i][0] == gets and gc[code[i][2]] in ('register_t','get_template','set_template'))
    wanted = tuple(field.split('.'))
    matches = []
    for i in range(start,end):
        regs = {root: ('entity',)}
        for j in range(i,min(i+8,end)):
            op,a,c,b = code[j]
            if op == kstr: regs[a] = gc[c+256*b]
            elif op == mov: regs[a] = regs.get(c+256*b)
            elif op in (gets,getv):
                key = gc[c] if op == gets else regs.get(c)
                parent = regs.get(b)
                regs[a] = parent+(key,) if isinstance(parent,tuple) else None
            elif op in (sets,setv):
                key = gc[c] if op == sets else regs.get(c)
                parent = regs.get(b)
                if parent == ('entity',)+wanted[:-1] and key == wanted[-1] and regs.get(a) == expected:
                    matches.append(j)
                break
            else: break
    assert matches, (entity,field,expected)
    return {'entity':entity,'binding':field,'definition_instruction':start,
            'assignment_instruction':min(matches),'bytecode_version':p['version']}


def media_info(raw, suffix):
    if suffix == '.ogg': return vorbis_info(raw)
    assert suffix == '.wav'
    with wave.open(io.BytesIO(raw)) as w:
        assert w.getcomptype() == 'NONE' and w.getsampwidth() in (1,2,3,4)
        return {'sample_rate':w.getframerate(),'channels':w.getnchannels(),
                'sample_width':w.getsampwidth(),'duration_seconds':round(w.getnframes()/w.getframerate(),6)}


def main(common, fl_root, check):
    cards = {c['id']:c for c in json.loads((ROOT/'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']}
    entries, assets = [], {}

    def add(card_id, game, evidence, metadata, config, key, info, read, path_for, source_variant='Steam original'):
        assert not info.get('loop',False), (card_id,key)
        files = info['files']
        if isinstance(files,dict): files = [v for _,v in sorted(files.items()) if v is not None]
        variants = []
        for i,file in enumerate(files,1):
            path = path_for(file); raw = read(path); suffix = Path(path).suffix.lower()
            resource = f'{card_id}_{i:02}{suffix}'
            assets[resource] = raw
            variants.append([{'sound_key':key,'source':path,'resource_file':resource,
                              'sha256':sha(raw),'volume':float(info.get('gain',1)),
                              **media_info(raw,suffix)}])
        entries.append({'card_id':card_id,'name':cards[card_id]['name'],'game':game,
                        'source_variant':source_variant,**evidence,'metadata':metadata,
                        'metadata_sha256':sha(config),'sound_key':key,
                        'original_mode':info.get('mode','single'),
                        'playback_order':'listed_order_loop' if len(variants)>1 else 'single',
                        'variants':variants})

    for card_id,game,settings,entity,field,key in BINDINGS:
        directory = common/GAMES[game]
        with zipfile.ZipFile(directory/(GAMES[game]+'.exe')) as archive:
            raw = archive.read(settings)
            binding = insert_binding(raw,entity,[key]) if entity == 're_farmer' else literal_binding(raw,entity,field,key)
            evidence = {**binding,'settings':settings,'settings_sha256':sha(raw)}
            metadata = f'_assets/kr{game}-desktop/sounds/sounds.lua';config = archive.read(metadata)
            sounds = read_atlas(config)
            add(card_id,game,evidence,metadata,config,key,sounds[key],archive.read,
                lambda file:f'_assets/kr{game}-desktop/sounds/files/'+file)

    # FL holds Flash lightning; verify the exact named entity, event and WAV.
    settings = 'kr3/game_templates-1.lua';raw = (fl_root/settings).read_bytes()
    text = raw.decode('utf-8')
    body = re.search(r'tt = E:register_t\("power_lightning"\)(.*?)(?=tt = (?:RT|E:register_t)\()',text,re.S).group(1)
    assert re.search(r'tt\.sound_events\.insert\s*=\s*"PowerLightning"',body)
    metadata = 'kr3-desktop/assets/sounds/1_sounds.lua';config = (fl_root/metadata).read_bytes()
    group = re.search(r'\bPowerLightning\s*=\s*\{(.*?)\n\s*\},',config.decode('utf-8'),re.S).group(1)
    assert re.search(r'loop\s*=\s*false',group)
    file = re.search(r'files\s*=\s*\{\s*"([^"]+)"\s*\}',group).group(1)
    volume = float(re.search(r'gain\s*=\s*([\d.]+)',group).group(1))
    evidence = {'settings':settings,'settings_sha256':sha(raw),'entity':'power_lightning','binding':'sound_events.insert',
                'note':'FL收录的一代Flash闪电攻击音；保留原WAV，不声称来自Steam一代。'}
    add('GENERAL_LIGHTNING_BOLT',1,evidence,metadata,config,'PowerLightning',
        {'files':[file],'gain':volume},lambda path:(fl_root/path).read_bytes(),
        lambda file:'kr3-desktop/assets/sounds/files/'+file,'FL local: first-game Flash lightning')

    directory = common/GAMES[4]
    settings = 'KR4/Settings/power_settings.plist';raw = (directory/settings).read_bytes()
    field = 'power_soul_impact/object/object/effect/sound_impact/id'
    value = plistlib.loads(raw)
    for part in field.split('/'): value = value[part]
    assert value == 'group_power_soulimpact_impact'
    metadata = 'KR4_PC/Sounds/sounds.plist';config = (directory/metadata).read_bytes();sounds = plistlib.loads(config)
    group = find(sounds,value);files = [];volumes = []
    for member in group['sounds']:
        item = find(sounds,member);assert item['profile']=='fx' and not item.get('loop',False)
        files.append(item['file']+'.ogg');volumes.append(float(item.get('volume',1)))
    assert len(set(volumes)) == 1
    add('GENERAL_SOUL_IMPACT',4,{'settings':settings,'settings_sha256':sha(raw),'binding':field,
        'group_members':group['sounds'],'note':'原作无顺序字段的爆炸组按列出顺序轮换；不消费玩法随机流。'},
        metadata,config,value,{'files':files,'gain':volumes[0],'mode':'group'},
        lambda path:(directory/path).read_bytes(),lambda file:'KR4_PC/Sounds/Fx/Powers/'+file)

    entries.sort(key=lambda e:list(cards).index(e['card_id']))
    expected = {e['card_id'] for e in json.loads((ROOT/'src/KingdomGeneral/Assets/HeroSpellPortraits/sources.json').read_text(encoding='utf-8')) if e['kind']=='spell'}
    assert {e['card_id'] for e in entries} == expected
    manifest = json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if not check: OUTPUT.mkdir(parents=True,exist_ok=True)
    for file,raw in assets.items():
        if check: assert (OUTPUT/file).read_bytes() == raw,file
        else: (OUTPUT/file).write_bytes(raw)
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.iterdir()} == set(assets)|{'sources.json'}
    print(json.dumps({'spellCards':len(entries),'audioFiles':len(assets),
                      'oggFiles':sum(f.endswith('.ogg') for f in assets),'wavFiles':sum(f.endswith('.wav') for f in assets),
                      'originalBytes':sum(map(len,assets.values())),'check':check,'transcoded':False}))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--fl-root',type=Path,default=Path('C:/Users/Lenovo/Desktop/王国保卫战fl版'))
    parser.add_argument('--check',action='store_true')
    args = parser.parse_args(); main(args.common,args.fl_root,args.check)
