"""Copy original local KR hero selection and taunt Oggs without Lua execution/transcoding.

--check verifies the embedded files/provenance against installed source files.
KR4 has rotating taunt groups rather than separate Select events; use their first line.
"""
import argparse
import hashlib
import json
import plistlib
import struct
import zipfile
from pathlib import Path

from extract_hero_portraits import GAMES, read_atlas

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT / "src/KingdomGeneral/Assets/HeroSelectionAudio"
SELECTIONS = {
    "Gerald": (1, "HeroPaladinTauntSelect"),
    "Alleria": (1, "HeroArcherTauntSelect"),
    "Elora": (1, "HeroFrostTauntSelect"),
    "Magnus": (1, "HeroMageTauntSelect"),
    "TenShi": (1, "TenShiTauntSelect"),
    "Alric": (2, "HeroAlricTauntSelect"),
    "Bonehart": (2, "HeroDracolichTauntSelect"),
    "Ashbite": (2, "HeroDragonTauntSelect"),
    "Nivus": (2, "HeroWizardTauntSelect"),
    "Eridan": (3, "ElvesHeroEridanTauntSelect"),
    "Veznan": (3, "ElvesHeroVeznanTauntSelect"),
    "Denas": (3, "ElvesHeroDenasTauntSelect"),
    "Wilbur": (3, "ElvesHeroGyroTauntSelect"),
    "Asra": (4, "hero_asra"),
    "Eiskalt": (4, "hero_eiskalt"),
    "Dianyun": (4, "hero_dianyun"),
    "Nyru": (5, "HeroNyruTauntSelect"),
}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def find(node, key):
    if isinstance(node, dict):
        if key in node:
            return node[key]
        for child in node.values():
            value = find(child, key)
            if value is not None:
                return value
    return None


def vorbis_info(raw, max_seconds=30):
    """Check Ogg page framing, continuous sequence and Vorbis identification/duration."""
    offset = sequence = 0
    serial = None
    rate = channels = 0
    last_granule = 0
    first = True
    while offset < len(raw):
        assert raw[offset:offset + 5] == b"OggS\0", "Invalid Ogg page"
        flags = raw[offset + 5]
        granule, stream, page = struct.unpack_from("<QII", raw, offset + 6)
        assert page == sequence and (serial is None or serial == stream)
        serial = stream
        sequence += 1
        segments = raw[offset + 26]
        begin = offset + 27 + segments
        size = sum(raw[offset + 27:begin])
        end = begin + size
        assert end <= len(raw)
        if first:
            packet = raw[begin:end]
            assert flags & 2 and packet[:7] == b"\x01vorbis"
            channels, rate = packet[11], struct.unpack_from("<I", packet, 12)[0]
            assert channels in (1, 2) and 8000 <= rate <= 192000
            first = False
        if granule != 0xffffffffffffffff:
            last_granule = granule
        offset = end
    assert flags & 4 and 0 < last_granule / rate < max_seconds
    return {"sample_rate": rate, "channels": channels,
            "duration_seconds": round(last_granule / rate, 6)}


def main(common, check):
    entries = []
    assets = {}
    for hero, (game, key) in SELECTIONS.items():
        directory = common / GAMES[game]
        if game == 4:
            metadata = "KR4_PC/Sounds/sounds.plist"
            raw_config = (directory / metadata).read_bytes()
            settings_path = "KR4/Settings/units_settings.plist"
            settings = (directory / settings_path).read_bytes()
            group_key = find(plistlib.loads(settings), key)["taunt_sound"]
            sounds = plistlib.loads(raw_config)
            group = find(sounds, group_key)
            assert group["iterate"] is True
            sound_key = group["sounds"][0]
            info = find(sounds, sound_key)
            assert sound_key == key + "_taunt_1"
            source = "KR4_PC/Sounds/Fx/VoiceOver/Heroes/" + info["file"] + ".ogg"
            raw = (directory / source).read_bytes()
            volume = float(info.get("volume", 1))
            evidence = {"binding": "first_line_of_rotating_taunt_group", "group": group_key,
                        "settings": settings_path, "settings_sha256": sha(settings)}
            rotation = []
            for slot, clip_key in enumerate(group["sounds"], 1):
                clip = find(sounds, clip_key)
                path = "KR4_PC/Sounds/Fx/VoiceOver/Heroes/" + clip["file"] + ".ogg"
                rotation.append((slot, clip_key, path, (directory / path).read_bytes(), float(clip.get("volume", 1))))
            rotation_mode = "iterate"
        else:
            with zipfile.ZipFile(directory / (GAMES[game] + ".exe")) as archive:
                metadata = f"_assets/kr{game}-desktop/sounds/" + ("extra.lua" if hero == "TenShi" else "sounds.lua")
                raw_config = archive.read(metadata)
                sounds = read_atlas(raw_config)
                if hero == "TenShi":
                    sounds = sounds["sounds"]
                info = sounds[key]
                assert info["loop"] is False
                filenames = [v for v in info["files"].values() if v is not None]
                assert len(filenames) == 1
                source = f"_assets/kr{game}-desktop/sounds/files/" + filenames[0]
                raw = archive.read(source)
                sound_key = key
                volume = float(info["gain"])
                evidence = {"binding": "explicit_select_event"}
                group_key = key.removesuffix("Select")
                group = sounds[group_key]
                assert group["loop"] is False
                rotation_mode = group["mode"]
                rotation = [(slot, group_key, f"_assets/kr{game}-desktop/sounds/files/" + filename,
                             archive.read(f"_assets/kr{game}-desktop/sounds/files/" + filename), float(group["gain"]))
                            for slot, filename in sorted(group["files"].items()) if filename is not None]
        assert 0 < volume <= 1
        entry = {"hero": hero, "game": game, "sound_key": sound_key,
                 "metadata": metadata, "metadata_sha256": sha(raw_config),
                 "source": source, "sha256": sha(raw), "volume": volume,
                 **evidence, **vorbis_info(raw)}
        select_file = hero + ".ogg"
        assets[select_file] = raw
        seen = {sha(raw): select_file}
        clips = []
        for slot, clip_key, path, data, gain in rotation:
            digest = sha(data)
            resource = seen.setdefault(digest, f"{hero}_Taunt{slot:02}.ogg")
            assets[resource] = data
            assert 0 < gain <= 1
            clips.append({"slot": slot, "sound_key": clip_key, "source": path, "sha256": digest,
                          "resource_file": resource, "volume": gain, **vorbis_info(data)})
        entry.update({"resource_file": select_file, "taunt_group": group_key,
                      "original_taunt_mode": rotation_mode, "playback_order": "listed_order_loop",
                      "taunts": clips})
        entries.append(entry)
    for filename, raw in assets.items():
        target = OUTPUT / filename
        if check:
            assert target.read_bytes() == raw, f"Audio differs from source: {filename}"
        else:
            OUTPUT.mkdir(parents=True, exist_ok=True)
            target.write_bytes(raw)
    manifest = OUTPUT / "sources.json"
    if check:
        assert json.loads(manifest.read_text(encoding="utf-8")) == entries
    else:
        manifest.write_text(json.dumps(entries, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    assert {p.name for p in OUTPUT.glob("*.ogg")} == set(assets)
    print(json.dumps({"heroes": len(entries), "ogg_files": len(assets), "check": check,
                      "taunt_slots": sum(len(e["taunts"]) for e in entries),
                      "copied_without_transcoding": True, "total_bytes": sum(map(len, assets.values()))}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--common", type=Path, default=Path("D:/steam/steamapps/common"))
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    main(args.common, args.check)
