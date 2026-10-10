"""Copy the 12 IV tower insert/build events from installed KR1-4, read only.

LuaJIT bytecode is inspected as literal assignments, never executed. Sequence
events retain their complete ordered file list; T200 retains both simultaneous
insert sounds. KR4 follows the explicit level4 build_taunt, not lower-level groups.
"""
import argparse
import json
import plistlib
import zipfile
from pathlib import Path
from extract_hero_portraits import GAMES, read_atlas
from extract_hero_selection_audio import find, sha, vorbis_info
from extract_tower_portraits import SOURCES
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT/'src/KingdomGeneral/Assets/TowerBuildAudio'
BINDINGS = {
    'tower_ranger': ('Rangers', ['ArcherRangerTaunt']),
    'tower_paladin': ('HolyOrder', ['BarrackPaladinTaunt']),
    'tower_sorcerer': ('Sorcerer', ['MageSorcererTaunt']),
    'tower_tesla': ('Tesla', ['EngineerTeslaTaunt']),
    'tower_musketeer': ('Musketeers', ['ArcherMusketeerTaunt']),
    'tower_barbarian': ('Barbarians', ['BarrackBarbarianTaunt']),
    'tower_blade': ('BladeSingers', ['ElvesBarrackBladesingerTaunt']),
    'tower_mech': ('BattleMecha', ['MechTauntReady', 'MechSpawn']),
    'tower_dwaarp': ('Dwaarp', ['EarthquakeTauntReady']),
    'dark_army_blazing_watcher_level4': ('BlazingGem', ['dark_army_blazing_mage_build_taunt_4']),
    'fallen_ones_spirit_mausoleum_level4': ('Mausoleum', ['fallen_ones_spirit_mausoleum_build_taunt_4']),
    'tower_arcane': ('ArcaneArchers', ['ElvesArcherArcaneTaunt']),
}


def insert_binding(raw, entity, expected):
    """Verify a short sound_events.insert assignment inside the entity definition.

    Only KSTR/TDUP/MOV/TGETS/TGETV and TSETS/TSETV are interpreted locally.
    Unsupported instructions stop that candidate, rather than executing Lua.
    """
    p = prototypes(raw)[-1]
    code, gc = p['code'], p['gc']
    starts = [i for i, (op, a, c, b) in enumerate(code[:-2])
              if op == 37 and gc[c+256*b] == entity and code[i+2][0] == 62]
    assert len(starts) == 1, (entity, starts)
    start = starts[0]
    function_reg = code[start+2][1]
    function_load = code[start-1]
    # Function result registers are reused for add_comps and other helpers.
    # Match the actual register_t load, not merely its temporary call register.
    end = next(i for i in range(start+3, len(code)-2)
               if (code[i][0], *code[i][2:]) == (function_load[0], *function_load[2:]) and code[i+1][0] == 37
               and any(t[0] == 62 and t[1] == code[i][1] for t in code[i+2:i+4]))
    matches = []
    for i in range(start, end):
        regs = {}
        for op, a, c, b in code[i:min(i+7, end)]:
            if op in (37, 51): regs[a] = gc[c+256*b]
            elif op == 16: regs[a] = regs.get(c+256*b)
            elif op == 55: regs[a] = ('sound_events',) if gc[c] == 'sound_events' else None
            elif op == 54:
                regs[a] = ('sound_events',) if regs.get(c) == 'sound_events' else None
            elif op in (57, 58):
                key = regs.get(c) if op == 57 else gc[c]
                target = regs.get(b)
                value = regs.get(a)
                if key == 'insert' and target == ('sound_events',):
                    values = [v for k, v in sorted(value.items()) if v is not None] if isinstance(value, dict) else [value]
                    if values == expected: matches.append(i)
                break
            else: break
    assert matches, (entity, expected)
    return {'binding': 'sound_events.insert', 'entity': entity,
            'definition_instruction': start, 'assignment_instruction': min(matches)}


def main(common, check):
    entries, assets = [], {}
    for card, game, entity, _ in SOURCES:
        branch, keys = BINDINGS[entity]
        directory = common/GAMES[game]
        if game == 4:
            settings_path = 'KR4/Settings/towers_settings.plist'
            settings = (directory/settings_path).read_bytes()
            assert find(plistlib.loads(settings), entity)['build_taunt'] == keys[0]
            metadata = 'KR4_PC/Sounds/sounds.plist'
            config = (directory/metadata).read_bytes()
            sounds = plistlib.loads(config)
            info = find(sounds, keys[0])
            assert info['profile'] == 'taunt' and not info.get('loop', False)
            path = 'KR4_PC/Sounds/Fx/VoiceOver/Towers/'+info['file']+'.ogg'
            variants = [[(keys[0], path, (directory/path).read_bytes(), float(info.get('volume', 1)))]]
            evidence = {'binding': 'level4.build_taunt', 'entity': entity,
                        'settings': settings_path, 'settings_sha256': sha(settings)}
            mode = 'single'
        else:
            with zipfile.ZipFile(directory/(GAMES[game]+'.exe')) as archive:
                settings_path = f'kr{game}/game_templates.lua'
                settings = archive.read(settings_path)
                evidence = {**insert_binding(settings, entity, keys),
                            'settings': settings_path, 'settings_sha256': sha(settings)}
                metadata = f'_assets/kr{game}-desktop/sounds/sounds.lua'
                config = archive.read(metadata)
                sounds = read_atlas(config)
                groups = []
                for key in keys:
                    info = sounds[key]
                    assert info['loop'] is False
                    files = [v for _, v in sorted(info['files'].items()) if v is not None]
                    assert len(files) == 1 or info['mode'] == 'sequence'
                    groups.append([(key, f'_assets/kr{game}-desktop/sounds/files/'+f,
                                    archive.read(f'_assets/kr{game}-desktop/sounds/files/'+f), float(info['gain'])) for f in files])
                if len(groups) > 1:
                    assert all(len(group) == 1 for group in groups)
                    variants, mode = [[group[0] for group in groups]], 'simultaneous'
                else:
                    variants = [[clip] for clip in groups[0]]
                    mode = 'sequence' if len(variants) > 1 else 'single'
        clips = []
        for index, variant in enumerate(variants, 1):
            layers = []
            for layer, (key, path, raw, volume) in enumerate(variant, 1):
                filename = f'{branch}_{index:02}_{layer:02}.ogg'
                assert 0 < volume <= 1
                assets[filename] = raw
                layers.append({'sound_key': key, 'source': path, 'resource_file': filename,
                               'sha256': sha(raw), 'volume': volume, **vorbis_info(raw)})
            clips.append(layers)
        entries.append({'card_id': card, 'branch': branch, 'game': game, **evidence,
                        'metadata': metadata, 'metadata_sha256': sha(config),
                        'original_mode': mode, 'playback_order': 'listed_order_loop', 'variants': clips})
    for filename, raw in assets.items():
        if check: assert (OUTPUT/filename).read_bytes() == raw, filename
        else:
            OUTPUT.mkdir(parents=True, exist_ok=True)
            (OUTPUT/filename).write_bytes(raw)
    manifest = OUTPUT/'sources.json'
    if check: assert json.loads(manifest.read_text(encoding='utf-8')) == entries
    else: manifest.write_text(json.dumps(entries, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.ogg')} == set(assets)
    print(json.dumps({'towers': len(entries), 'ogg_files': len(assets),
                      'variants': sum(len(e['variants']) for e in entries), 'check': check,
                      'copied_without_transcoding': True, 'total_bytes': sum(map(len, assets.values()))}))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--common', type=Path, default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    main(args.common, args.check)
