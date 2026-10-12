"""Read-only KR5 stage-16 boss music extraction; original Ogg, no transcoding/Lua execution."""
import argparse
import json
import zipfile
from pathlib import Path
from extract_hero_portraits import read_atlas
from extract_hero_selection_audio import sha, vorbis_info
from kr_luajit_constants import prototypes

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'src/KingdomGeneral/Assets/OverseerMusic'

def main(common, check):
    with zipfile.ZipFile(common/'Kingdom Rush Alliance/Kingdom Rush Alliance.exe') as archive:
        sounds = '_assets/kr5-desktop/sounds/sounds.lua'
        groups = '_assets/kr5-desktop/sounds/groups.lua'
        level = 'kr5/data/levels/level16_data.lua'
        originals = {p: archive.read(p) for p in [sounds, groups, level]}
        event = 'MusicBossFight_16'
        sound = read_atlas(originals[sounds])[event]
        group = read_atlas(originals[groups])['music_stage16']['sounds']
        assert event in group.values()
        proto = prototypes(originals[level])[-1]
        assert any(op == 51 and isinstance(proto['gc'][c+256*b],dict)
                   and 'music_stage16' in proto['gc'][c+256*b].values()
                   and proto['code'][i+1][0] == 37
                   and proto['gc'][proto['code'][i+1][2]+256*proto['code'][i+1][3]] == 'required_sounds'
                   and proto['code'][i+2][:3] == (57,a,proto['code'][i+1][1])
                   for i,(op,a,c,b) in enumerate(proto['code'][:-2]))
        assert sound['source_group'] == 'MUSIC' and sound['loop'] and sound['stream']
        file = sound['files'][1]
        assert file == 'kr5_bgmusic_t3_boss2_v1.ogg' and sound['gain'] == .4
        path = '_assets/kr5-desktop/sounds/files/' + file
        raw = archive.read(path)
        info = dict(game=5, stage=16, event=event, source=path, file=file, gain=sound['gain'], loop=True,
                    sha256=sha(raw), bytes=len(raw), media=vorbis_info(raw, max_seconds=600),
                    binding='level16_data.required_sounds → music_stage16 → MusicBossFight_16',
                    originalHashes={p:sha(b) for p,b in originals.items()})
        outputs = {file:raw, 'sources.json':(json.dumps(info,ensure_ascii=False,indent=2)+'\n').encode()}
        if check:
            assert {p.name for p in OUT.iterdir()} == set(outputs)
            for name,data in outputs.items(): assert (OUT/name).read_bytes() == data, name
        else:
            OUT.mkdir(parents=True,exist_ok=True)
            for name,data in outputs.items(): (OUT/name).write_bytes(data)
        print(json.dumps(info,ensure_ascii=False))

if __name__ == '__main__':
    p=argparse.ArgumentParser();p.add_argument('--common',type=Path,default=Path('D:/steam/steamapps/common'));p.add_argument('--check',action='store_true')
    a=p.parse_args();main(a.common,a.check)
