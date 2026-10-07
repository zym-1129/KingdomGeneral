"""Export card and soldier design data; CSV contains cards only, no Mod logic."""

import csv
from copy import deepcopy
import json
from collections import Counter
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "docs/design/general-cards.json"
DOCUMENT = ROOT / "docs/将军角色设计总览.md"
START = "<!-- CARDS:START -->"
END = "<!-- CARDS:END -->"
SOLDIERS_START = "<!-- SOLDIERS:START -->"
SOLDIERS_END = "<!-- SOLDIERS:END -->"


def count(cards):
    return {
        "total": len(cards),
        "rarity": dict(Counter(c["rarity"] for c in cards)),
        "type": dict(Counter(c["type"] for c in cards)),
        "rarity_by_type": {
            r: dict(Counter(c["type"] for c in cards if c["rarity"] == r))
            for r in sorted({c["rarity"] for c in cards})
        },
    }


def main():
    payload = json.loads(DATA.read_text(encoding="utf-8"))
    cards = payload["cards"]
    reference = json.loads(
        (ROOT / "docs/reference/sts2-v0.111.0-card-pool-summary.json").read_text(encoding="utf-8")
    )["characters"]["Defect"]
    reference_rows = list(csv.DictReader(
        (ROOT / "docs/reference/sts2-v0.111.0-card-pools.csv").open(encoding="utf-8-sig")
    ))
    adjustment = payload.get("card_pool_adjustment", {})
    delta = adjustment.get("cell_delta", {})
    # Keep the original audited baseline intact; only apply explicitly recorded
    # design changes. This exporter does not create or modify runtime cards.
    expected_solo = deepcopy(reference["solo_reward"])
    expected_all = deepcopy(reference["all_character_pool"])
    for pool, rarities in delta.items():
        assert pool == "Solo", "Extra pools require a separate design decision."
        for rarity, types in rarities.items():
            for card_type, amount in types.items():
                assert isinstance(amount, int)
                for expected in (expected_solo, expected_all):
                    expected["total"] += amount
                    expected["rarity"][rarity] = expected["rarity"].get(rarity, 0) + amount
                    expected["type"][card_type] = expected["type"].get(card_type, 0) + amount
                    row = expected["rarity_by_type"].setdefault(rarity, {})
                    row[card_type] = row.get(card_type, 0) + amount
    if adjustment:
        assert expected_solo["total"] == adjustment["confirmed_total"]
    assert len(cards) == expected_all["total"]
    assert len({c["id"] for c in cards}) == len({c["name"] for c in cards}) == len(cards)
    assert count([c for c in cards if c["pool"] == "Solo"]) == expected_solo
    assert count(cards) == expected_all
    for cell in {(c["pool"], c["rarity"], c["type"]) for c in cards}:
        pool, rarity, card_type = cell
        originals = [r for r in reference_rows if r["character"] == "Defect"
                     and r["rarity"] == rarity and r["type"] == card_type
                     and ((pool == "MultiplayerOnly") == (r["multiplayer_constraint"] == "MultiplayerOnly"))]
        extra = delta.get(pool, {}).get(rarity, {}).get(card_type, 0)
        assert sum((c["pool"], c["rarity"], c["type"]) == cell for c in cards) == len(originals) + extra
    assert sum(payload["starting_deck"].values()) == 10
    assert all(c["cost"] >= 0 and c["upgraded_cost"] >= 0 for c in cards)
    assert all(c["cooldown"] and c["cooldown"] > 0 and "消耗" not in c["keywords"]
               for c in cards if "法术" in c["keywords"])
    assert payload["solo_summary"] == count([c for c in cards if c["pool"] == "Solo"])
    assert payload["complete_summary"] == count(cards)

    sections = [
        ("Basic", "Basic", "基础牌：4种，起始牌组10张"),
        ("Solo", "Common", "普通牌：20种"),
        ("Solo", "Uncommon", f"罕见牌：{expected_solo['rarity']['Uncommon']}种"),
        ("Solo", "Rare", f"稀有牌：{expected_solo['rarity']['Rare']}种"),
        ("MultiplayerOnly", "Uncommon", "多人专属罕见牌：3种"),
        ("MultiplayerOnly", "Rare", "多人专属稀有牌：2种"),
        ("Ancient", "Ancient", "远古专属牌：2种"),
    ]
    labels = {"Attack": "攻击", "Skill": "技能", "Power": "能力"}
    lines = []
    for pool, rarity, title in sections:
        lines += ["### " + title, ""]
        for c in cards:
            if (c["pool"], c["rarity"]) != (pool, rarity):
                continue
            tags = "、".join(c["keywords"]) or "无"
            lines += [
                "#### " + c["name"], "",
                f"{labels[c['type']]}｜费用：{c['cost']}→{c['upgraded_cost']}｜目标：{c['target']}｜词条：{tags}", "",
                f"- **基础效果**：{c['base_effect']}",
                f"- **升级效果**：{c['upgraded_effect']}",
                f"- **设计用途**：{c['design_role']}。", "",
                f"- **确认状态**：{c['status']}", "",
                f"- **原作对应**：{c['origin']}", "",
            ]
            if "card_text" in c:
                lines += ["- **游戏牌面（基础）**：" + c["card_text"].replace("\n", " "),
                          "- **游戏牌面（升级）**：" + c.get("upgraded_card_text", c["card_text"]).replace("\n", " "), ""]
    document = DOCUMENT.read_text(encoding="utf-8")
    assert document.count(START) == document.count(END) == 1
    before, rest = document.split(START)
    _, after = rest.split(END)
    document = before + START + "\n\n" + "\n".join(lines) + END + after
    soldiers = payload.get("soldiers", [])
    if soldiers:
        assert len({s["id"] for s in soldiers}) == len({s["name"] for s in soldiers}) == len(soldiers)
        assert not ({s["id"] for s in soldiers} & {c["id"] for c in cards})
        assert all(isinstance(s["max_hp"], int) and s["max_hp"] > 0
                   and isinstance(s["attack"], int) and s["attack"] >= 0 for s in soldiers)
        assert document.count(SOLDIERS_START) == document.count(SOLDIERS_END) == 1
        soldier_lines = []
        for s in soldiers:
            soldier_lines += [
                f"- **{s['name']}**：**{s['max_hp']}生命／{s['attack']}攻击**；"
                f"“{s['trait_name']}”：{s['trait_effect']} "
                f"定位：{s['design_role']}。状态：{s['status']}", "",
            ]
        before_soldiers, rest = document.split(SOLDIERS_START)
        _, after_soldiers = rest.split(SOLDIERS_END)
        document = before_soldiers + SOLDIERS_START + "\n\n" + "\n".join(soldier_lines) + SOLDIERS_END + after_soldiers
    DOCUMENT.write_text(document, encoding="utf-8")

    with (DATA.parent / "general-cards.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        fieldnames = list(dict.fromkeys(key for card in cards for key in card))
        writer = csv.DictWriter(stream, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows({**c, "keywords": "/".join(c["keywords"])} for c in cards)
    print(f"PASS: exported {len(cards)} cards; audited Defect baseline plus documented design adjustments match every cell.")
    if soldiers:
        print(f"PASS: exported {len(soldiers)} soldier designs separately from the card pool.")


if __name__ == "__main__":
    main()
