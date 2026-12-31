"""Export card and soldier design data; CSV contains cards only, no Mod logic."""

import argparse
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
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--runtime', type=Path, help='SmokeTests actual compiled-model descriptions; verify before exporting.')
    args = parser.parse_args()
    payload = json.loads(DATA.read_text(encoding="utf-8"))
    cards = payload["cards"]
    english = {card['id']:card for card in json.loads((ROOT/'src/KingdomGeneral/Localization/eng/cards.json').read_text('utf-8'))}
    assert english.keys() == {card['id'] for card in cards}
    version = json.loads((ROOT / 'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version']
    if args.runtime:
        # Reuse the native energy-icon normalization; do not copy automatic keyword
        # suffixes into the authored body or silently change a mismatching design.
        from audit_card_documents import plain
        import re
        runtime = {(r['id'], r['upgraded']): r for r in json.loads(args.runtime.read_text('utf-8'))}
        assert len(runtime) == 2 * len(cards)
        for c in cards:
            for upgraded in (False, True):
                r = runtime[c['id'], upgraded]
                assert r['name'] == c['name'] + ('+' if upgraded else '')
                assert r['type'] == c['type'] and r['rarity'] == c['rarity']
                assert r['cost'] == c['upgraded_cost' if upgraded else 'cost']
                body = c['upgraded_card_text' if upgraded else 'card_text']
                body = plain(re.sub(r'(\d+)点能量', lambda m: '{energyPrefix:energyIcons(' + m[1] + ')}', body))
                actual = plain(r['text'])
                start = actual.find(body)
                assert start >= 0, (c['id'], body, actual)
                extra = [line for line in (actual[:start] + actual[start + len(body):]).strip().splitlines() if line]
                automatic = {'消耗。', '保留。', '固有。', '虚无。', '法术。', '英雄。', '防御塔。', f"冷却{c['cooldown']}。"}
                assert all(line in automatic for line in extra), (c['id'], extra)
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
    rarity_labels = {'Basic': '基础', 'Common': '普通', 'Uncommon': '罕见', 'Rare': '稀有', 'Ancient': '先古'}
    lines = []
    for pool, rarity, title in sections:
        lines += ["### " + title, ""]
        for c in cards:
            if (c["pool"], c["rarity"]) != (pool, rarity):
                continue
            tags = "、".join(tag for tag in c["keywords"] if not tag.startswith('冷却')) or "无"
            cooldown = f"｜冷却：{c['cooldown']}" if c['cooldown'] is not None else ''
            lines += [
                "#### " + c["name"], "",
                f"{rarity_labels[c['rarity']]}·{labels[c['type']]}｜费用：{c['cost']}→{c['upgraded_cost']}｜目标：{c['target']}｜词条：{tags}{cooldown}", "",
                "**基础效果**", "",
                *['> ' + line for line in c['base_effect'].splitlines()], "",
                "**升级效果**", "",
                *['> ' + line for line in c['upgraded_effect'].splitlines()], "",
                f"- **设计用途**：{c['design_role']}。", "",
                f"- **确认状态**：{c['status']}", "",
                f"- **原作对应**：{c['origin']}", "",
            ]
            lines += [f"- **英文名**：{english[c['id']]['name']}", "",
                      f"- **牌表标识**：`{c['id']}`；当前核对版本：v{version}。", ""]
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
    DOCUMENT.write_text(document, encoding="utf-8", newline="\n")

    with (DATA.parent / "general-cards.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        fieldnames = list(dict.fromkeys(key for card in cards for key in card))
        writer = csv.DictWriter(stream, fieldnames=fieldnames, lineterminator="\n")
        writer.writeheader()
        writer.writerows({**c, "keywords": "/".join(c["keywords"])} for c in cards)
    print(f"PASS: exported {len(cards)} cards; audited Defect baseline plus documented design adjustments match every cell.")
    if soldiers:
        print(f"PASS: exported {len(soldiers)} soldier designs separately from the card pool.")


if __name__ == "__main__":
    main()
