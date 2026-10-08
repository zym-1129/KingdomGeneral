"""Read-only verification of the prototype package against the installed Godot PCK."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct


def verify(pck: Path, project_root: Path) -> dict:
    source = "\n".join(path.read_text(encoding="utf-8") for folder in ("Characters", "Cards", "Powers", "Soldiers", "Relics", "Potions", "Events", "Encounters", "Monsters")
                       for path in (project_root / "src/KingdomGeneral" / folder).rglob("*.cs"))
    paths = re.findall(r'"res://([^"\n]+)"', source)
    paths.append("images/atlases/card_atlas.sprites/beta.tres")  # Actual CardModel.MissingPortraitPath.
    # Native NIntent.Create and AttackIntent.AssetPaths in installed v0.111.0.
    paths.append("scenes/combat/intent.tscn")
    paths.extend(f"images/atlases/intent_atlas.sprites/attack/intent_attack_{tier}.tres"
                 for tier in range(1, 6))
    with pck.open("rb") as handle:
        magic, version = struct.unpack("<II", handle.read(8))
        if magic != 0x43504447 or version != 3:
            raise ValueError("This check expects the installed game's Godot PCK v3.")
        handle.seek(24)
        file_base, directory = struct.unpack("<QQ", handle.read(16))
        handle.seek(directory)
        count = struct.unpack("<I", handle.read(4))[0]
        entries = {}
        for _ in range(count):
            length = struct.unpack("<I", handle.read(4))[0]
            path = handle.read(length).rstrip(b"\0").decode("utf-8")
            offset, size = struct.unpack("<QQ", handle.read(16))
            digest = handle.read(16)
            flags = struct.unpack("<I", handle.read(4))[0]
            entries[path] = (file_base + offset, size, digest, flags)
        for path in paths:
            if path in entries:
                continue
            # TexturePacker sprites are virtual resources registered from the
            # atlas sheet at startup, rather than individual PCK .tres files.
            if ".sprites/" in path:
                atlas, sprite = path.split(".sprites/", 1)
                sheet = atlas + ".tpsheet"
                if sheet in entries:
                    offset, size, digest, flags = entries[sheet]
                    handle.seek(offset)
                    content = handle.read(size)
                    if flags & 1 or hashlib.md5(content).digest() != digest:
                        raise ValueError(f"Invalid atlas metadata: {sheet}")
                    textures = json.loads(content)["textures"]
                    filename = str(Path(sprite).with_suffix(".png")).replace("\\", "/")
                    matches = [texture for texture in textures
                               if any(item["filename"] == filename for item in texture["sprites"])]
                    if not matches:
                        raise ValueError(f"Missing atlas sprite: {path}")
                    for texture in matches:
                        image = str(Path(sheet).parent / texture["image"]).replace("\\", "/")
                        if image not in paths:
                            paths.append(image)
                    continue
            metadata = next((path + suffix for suffix in (".import", ".remap") if path + suffix in entries), None)
            if metadata is None:
                raise ValueError(f"Missing resource: {path}")
            offset, size, digest, flags = entries[metadata]
            if flags & 1:
                raise ValueError(f"Encrypted metadata unsupported: {metadata}")
            handle.seek(offset)
            content = handle.read(size)
            if hashlib.md5(content).digest() != digest:
                raise ValueError(f"PCK metadata checksum mismatch: {metadata}")
            targets = re.findall(r'path(?:\.[\w]+)?="res://([^"]+)"', content.decode("utf-8"))
            if not targets or any(target not in entries for target in targets):
                raise ValueError(f"Missing imported target: {metadata}")

    package = project_root / "artifacts/KingdomGeneral"
    if sorted(file.name for file in package.iterdir()) != ["KingdomGeneral.dll", "KingdomGeneral.json"]:
        raise ValueError("The prototype package must contain only its DLL and manifest.")
    manifest = json.loads((package / "KingdomGeneral.json").read_text(encoding="utf-8"))
    if not manifest["has_dll"] or manifest["has_pck"] or manifest["dependencies"][0]["id"] != "BaseLib":
        raise ValueError("Invalid prototype manifest.")
    loc = json.loads((project_root / "src/KingdomGeneral/Localization/zhs/characters.json").read_text(encoding="utf-8"))
    design = (project_root / "docs/将军角色设计总览.md").read_text(encoding="utf-8")
    section = design[design.index("### 选择角色时的介绍"):design.index("**文案状态**")]
    if loc["description"] != "\n".join(re.findall(r"^> (.*)$", section, re.M)):
        raise ValueError("The localization source differs from the current introduction in the design overview.")
    events = json.loads((project_root / "src/KingdomGeneral/Localization/zhs/events.json").read_text(encoding="utf-8"))
    event_section = design[design.index("## 将军专属事件"):design.index("\n## 英雄机制")]
    for part, ident, pages in zip(event_section.split("### 事件")[1:],
            ("GENERAL_EVENT_UMBRA_SEAL", "GENERAL_EVENT_OVERSEER_BATTLE"),
            (("SEAL", "SHADOW", "LEAVE"), ("VICTORY", "CRYSTAL", "LEAVE"))):
        if events[ident]["pages.INITIAL.description"] != "\n\n".join(re.findall(r"^> (.+)$", part, re.M)):
            raise ValueError(f"Event opening differs from design: {ident}")
        for page, ending in zip(pages, re.findall(r"结局文案：\*(.*?)\*", part)):
            if events[ident][f"pages.{page}.description"] != ending:
                raise ValueError(f"Event ending differs from design: {ident}/{page}")
    return {"pck_entries": count, "verified_resource_paths": len(paths), "intro_exact": True, "event_text_exact": True, "package_files": 2}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--pck", type=Path, default=Path(r"D:\steam\steamapps\common\Slay the Spire 2\SlayTheSpire2.pck"))
    arguments = parser.parse_args()
    print(json.dumps(verify(arguments.pck, Path(__file__).resolve().parent.parent), ensure_ascii=False))
