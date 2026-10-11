"""Extract KR1 basic tower insert voices; inspect literals, never execute Lua."""
import argparse
import json
import zipfile
from pathlib import Path
from extract_hero_portraits import read_atlas
from extract_hero_selection_audio import sha, vorbis_info
from extract_tower_build_audio import insert_binding
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT/'src/KingdomGeneral/Assets/BasicTowerAudio'
KINDS = [('ARCHERS','Archers','archer','ArcherTaunt'),
         ('BARRACKS','Barracks','barrack','BarrackTaunt'),
         ('MAGES','Mages','mage','MageTaunt'),
         ('ARTILLERY','Artillery','engineer','EngineerTaunt')]


def inheritance(raw, entity, parent):
    p = prototypes(raw)[-1]
    matches = [i for i,(op,a,c,b) in enumerate(p['code'][:-2])
               if op == 37 and p['gc'][c+256*b] == entity and p['code'][i+2][0] == 62]
    assert len(matches) == 1, entity
    i = matches[0]; op,a,c,b = p['code'][i+1]
    assert op == 37 and p['gc'][c+256*b] == parent, entity
    load = p['code'][i-1]
    end = next(j for j in range(i+3,len(p['code'])-2)
               if (p['code'][j][0],*p['code'][j][2:]) == (load[0],*load[2:])
               and p['code'][j+1][0] == 37
               and any(t[0] == 62 and t[1] == p['code'][j][1] for t in p['code'][j+2:j+4]))
    assert not any(op == 58 and p['gc'][c] == 'insert' for op,a,c,b in p['code'][i:end]),entity
    return {'entity':entity,'inherits':parent,'definition_instruction':i}


def main(common, check):
    assets = {}; entries = []
    with zipfile.ZipFile(common/'Kingdom Rush/Kingdom Rush.exe') as archive:
        settings = 'kr1/game_templates.lua'; raw = archive.read(settings)
        metadata = '_assets/kr1-desktop/sounds/sounds.lua'; config = archive.read(metadata)
        sounds = read_atlas(config)
        for suffix,kind,entity,key in KINDS:
            base = f'tower_{entity}_1'
            evidence = insert_binding(raw,base,[key])
            inherited = [inheritance(raw,f'tower_{entity}_{level}',base) for level in (2,3)]
            info = sounds[key]
            assert info['loop'] is False and info['mode'] == 'sequence'
            files = [v for _,v in sorted(info['files'].items()) if v is not None]
            variants = []
            for index,file in enumerate(files,1):
                path = '_assets/kr1-desktop/sounds/files/'+file; audio = archive.read(path)
                resource = f'{kind}_{index:02}.ogg'; assets[resource] = audio
                variants.append([{'sound_key':key,'source':path,'resource_file':resource,
                                  'sha256':sha(audio),'volume':float(info['gain']),**vorbis_info(audio)}])
            entries.append({'card_id':'GENERAL_BUILD_'+suffix,'kind':kind,'game':1,
                            **evidence,'inherited_levels':inherited,'levels':[1,2,3],
                            'settings':settings,'settings_sha256':sha(raw),
                            'metadata':metadata,'metadata_sha256':sha(config),
                            'original_mode':'sequence','playback_order':'listed_order_loop',
                            'variants':variants})
    for file,audio in assets.items():
        if check: assert (OUTPUT/file).read_bytes() == audio,file
        else: OUTPUT.mkdir(parents=True,exist_ok=True); (OUTPUT/file).write_bytes(audio)
    manifest = json.dumps(entries,ensure_ascii=False,indent=2)+'\n'
    if check: assert (OUTPUT/'sources.json').read_text(encoding='utf-8') == manifest
    else: (OUTPUT/'sources.json').write_text(manifest,encoding='utf-8')
    assert {p.name for p in OUTPUT.glob('*.ogg')} == set(assets)
    print(json.dumps({'basicTowerKinds':len(entries),'oggFiles':len(assets),'check':check,
                      'originalBytes':sum(map(len,assets.values())),'transcoded':False}))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--check',action='store_true')
    args = parser.parse_args(); main(args.common,args.check)
