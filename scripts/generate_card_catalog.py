"""Export presentation metadata and create missing card files; never replace card logic."""
import argparse
from difflib import SequenceMatcher
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent.parent
MODELS = ROOT / "src/KingdomGeneral/Cards/Models"
OUTPUT = ROOT / "src/KingdomGeneral/Localization/zhs/cards.json"
IMPLEMENTED = {"GENERAL_STRIKE", "GENERAL_DEFEND", "GENERAL_SWORD_THRUST", "GENERAL_RAIN_OF_FIRE", "GENERAL_ESTABLISH_LINE", 'GENERAL_GERALD', 'GENERAL_ALLERIA', 'GENERAL_ALRIC', 'GENERAL_ERIDAN', 'GENERAL_ASRA', 'GENERAL_ELORA', 'GENERAL_MAGNUS', 'GENERAL_EISKALT', 'GENERAL_BONEHART', 'GENERAL_NYRU', 'GENERAL_VEZNAN', 'GENERAL_DIANYUN', 'GENERAL_TEN_SHI', 'GENERAL_WILBUR', 'GENERAL_ASHBITE', 'GENERAL_NIVUS', 'GENERAL_DENAS'}
IMPLEMENTED.update({'GENERAL_ARCANE_ARCHERS', 'GENERAL_DWAARP', 'GENERAL_SORCERER_MAGE', 'GENERAL_MUSKETEER_GARRISON', 'GENERAL_BLADE_SINGERS_HALL', 'GENERAL_TESLA_X104', 'GENERAL_HOLY_ORDER', 'GENERAL_BLAZING_GEM', 'GENERAL_RANGERS_HIDEOUT', 'GENERAL_SPECTERS_MAUSOLEUM', 'GENERAL_BARBARIAN_HALL', 'GENERAL_BATTLE_MECHA_T200'})
IMPLEMENTED.update({'GENERAL_KINGDOM_ATLAS', 'GENERAL_GENERAL_EPIC'})
IMPLEMENTED.update({'GENERAL_COVER_ROTATION', 'GENERAL_JOINT_CONSTRUCTION', 'GENERAL_BATTLEFIELD_COOPERATION', 'GENERAL_ALLIANCE_OATH', 'GENERAL_SHARED_SUPPLIES'})


def class_name(card_id):
    return "".join(part.title() for part in card_id.split("_"))


def upgrade_effect(card):
    base, upgraded = card["base_effect"], card["upgraded_effect"]
    if upgraded.startswith("费用降至"):
        return base
    replacements = [
        (r"(?:即时群体|即时|基础)?伤害(?:增加至|变为)(\d+)", r"\d+(?=伤害)"),
        (r"(?:即时|基础)?格挡(?:各)?增加至(\d+)", r"\d+(?=格挡)"),
        (r"双方格挡各增加至(\d+)", r"\d+(?=格挡)"),
        (r"即时中毒增加至(\d+)", r"\d+(?=中毒)"),
        (r"即时虚弱增加至(\d+)", r"\d+(?=虚弱)"),
        (r"(?:即时)?抽牌增加至(\d+)", r"(?<=抽)\d+(?=张牌)"),
        (r"可选择最多(\d+)张", r"(?<=最多)\d+(?=张牌)"),
        (r"塔行动加成增加至(\d+)", r"(?<=增加)\d+"),
        (r"双方各抽(\d+)张牌", r"(?<=抽)\d+(?=张牌)"),
    ]
    applied = False
    for instruction, target in replacements:
        match = re.search(instruction, upgraded)
        if match:
            base, count = re.subn(target, match[1], base, count=1)
            if count != 1:
                raise ValueError(f"Cannot resolve upgrade: {card['id']}")
            applied = True
    if applied:
        return base
    # Short upgrade notes describe a changed draw count, not the removal of other effects.
    match = re.fullmatch(r"抽(\d+)张牌。", upgraded)
    if match:
        return re.sub(r"(?<=抽)\d+(?=张牌)", match[1], base, count=1)
    upgraded = re.sub(r"[；，](?:费用和冷却|费用|冷却)不变", "", upgraded)
    if "英雄切换和驻场效果不变" in upgraded:
        upgraded = upgraded.split("；")[0] + "。" + base[base.index("切换为英雄："):]
    if re.search(r"增加至|效果不变|费用降至", upgraded):
        raise ValueError(f"Unresolved design note: {card['id']}: {upgraded}")
    return upgraded


def format_card_text(text, card):
    """Format authored presentation text without reinterpreting its rules."""
    text = re.sub(r"(\d+)点能量", lambda m: "{energyPrefix:energyIcons(" + m[1] + ")}", text)
    # Placeholder custom keywords keep their established display-only path.
    if not card["id"] in IMPLEMENTED:
        if "防御塔" in card["keywords"]:
            text += "\n防御塔。"
        if card["cooldown"] is not None:
            text += f"\n法术。冷却{card['cooldown']}。"
    words = ["格挡", "力量", "敏捷", "虚弱", "易伤", "中毒", "流血", "灼伤", "诅咒",
             "抽牌堆", "弃牌堆", "手牌", "法术", "英雄", "防御塔", "召集", "击晕", "升级"]
    return re.sub("|".join(sorted(words, key=len, reverse=True)), lambda m: f"[gold]{m[0]}[/gold]", text)


def clean_effect(text, card):
    if "card_text" in card:
        return format_card_text(text, card)
    text = re.sub(r"（以不可叠加Power实现）", "", text)
    text = text.replace("Buff变为：", "效果变为：")
    text = text.replace("（本人回合开始计时，不需要打出技能牌）", "")
    text = text.replace("每1个本人回合", "每个回合").replace("自己回合", "你的回合").replace("本人回合", "你的回合")
    text = text.replace("每个你的回合", "每回合").replace("下个你的回合", "你的下个回合")
    text = text.replace("每2个你的回合自动", "每2个回合开始时，").replace("每个回合自动", "每回合开始时，")
    text = re.sub(r"选择(.+?)分支；当(.+?)达到IV时，效果变为：", r"达到IV级时，切换为\1：\n", text)
    text = re.sub(r"(\d+)伤害", r"\1点伤害", text)
    text = re.sub(r"(\d+)格挡", r"\1点格挡", text)
    text = re.sub(r"(\d+)(流血|灼伤|中毒|易伤|虚弱|力量)", r"\1层\2", text)
    # Standard card keywords are rendered by CardModel.GetDescriptionForPile.
    text = re.sub(r"(?:获得|添加)?(?:消耗|保留|固有|虚无)[。；]?", "", text)
    if "防御塔" in card["keywords"] and card["id"] not in {'GENERAL_ARCANE_ARCHERS', 'GENERAL_DWAARP', 'GENERAL_SORCERER_MAGE', 'GENERAL_MUSKETEER_GARRISON', 'GENERAL_BLADE_SINGERS_HALL', 'GENERAL_TESLA_X104', 'GENERAL_HOLY_ORDER', 'GENERAL_BLAZING_GEM', 'GENERAL_RANGERS_HIDEOUT', 'GENERAL_SPECTERS_MAUSOLEUM', 'GENERAL_BARBARIAN_HALL', 'GENERAL_BATTLE_MECHA_T200'}:
        text = "防御塔。\n" + text
    if card["cooldown"] is not None:
        text = f"法术。冷却{card['cooldown']}。\n" + text
    words = ["格挡", "虚弱", "易伤", "中毒", "流血", "灼伤", "抽牌堆", "弃牌堆", "手牌", "法术", "英雄", "防御塔", "召集"]
    if "card_text" in card:
        words.extend(["力量", "敏捷", "诅咒"])
    text = re.sub("|".join(sorted(words, key=len, reverse=True)), lambda m: f"[gold]{m[0]}[/gold]", text)
    return text


def upgrade_description(base, upgraded):
    # show colors its entire upgraded branch in an upgrade preview. Keep shared
    # text outside it. Treat whole numbers and gold spans as indivisible tokens
    # so e.g. 10 -> 12 highlights 12, and color tags never cross a branch boundary.
    tokens = r"\{energyPrefix:energyIcons\(\d+\)\}|\[gold\].*?\[/gold\]|\d+|."
    before = re.findall(tokens, base, flags=re.DOTALL)
    after = re.findall(tokens, upgraded, flags=re.DOTALL)
    parts = []
    for operation, start, end, new_start, new_end in SequenceMatcher(
        None, before, after, autojunk=False
    ).get_opcodes():
        old = "".join(before[start:end])
        new = "".join(after[new_start:new_end])
        a = re.fullmatch(r"\{energyPrefix:energyIcons\((\d+)\)\}", old)
        b = re.fullmatch(r"\{energyPrefix:energyIcons\((\d+)\)\}", new)
        if operation != "equal" and a and b and 0 < int(a[1]) < int(b[1]) <= 3:
            parts.append(old + "{IfUpgraded:show:{energyPrefix:energyIcons(" + str(int(b[1])-int(a[1])) + ")}|}")
            continue
        parts.append(old if operation == "equal" else "{IfUpgraded:show:" + new + "|" + old + "}")
    return "".join(parts)


def export_card(card):
    base = clean_effect(card.get("card_text", card["base_effect"]), card)
    upgraded = clean_effect(card.get("upgraded_card_text", card["card_text"]), card) if "card_text" in card else clean_effect(upgrade_effect(card), card)
    if card["id"] == "GENERAL_STRIKE":
        base = upgraded = "造成{Damage:diff()}点伤害。"
    elif card["id"] == "GENERAL_DEFEND":
        base = upgraded = "获得{Block:diff()}点[gold]格挡[/gold]。"
    elif card["id"] == "GENERAL_ESTABLISH_LINE":
        base = upgraded = "获得{Block:diff()}点[gold]格挡[/gold]。\n选择一个塔系，建造或[gold]升级[/gold]其[gold]防御塔[/gold]。"
    elif card["id"] == "GENERAL_SWORD_THRUST":
        base = upgraded = "造成{Damage:diff()}点伤害。\n给予{Bleed:diff()}层[gold]流血[/gold]。"
    elif card["id"] == "GENERAL_RAIN_OF_FIRE":
        base = upgraded = "对所有敌人造成{Damage:diff()}点伤害。\n给予所有敌人{Burn:diff()}层[gold]灼伤[/gold]。"
    description = upgrade_description(base, upgraded)
    if "英雄" in card["keywords"]:
        immediate, passive = base.split("切换为", 1)
        for name, pattern in [("Damage", r"\d+(?=点伤害)"), ("Block", r"\d+(?=点\[gold\]格挡)"),
                              ("Draw", r"(?<=抽)\d+(?=张牌)"), ("Poison", r"\d+(?=层\[gold\]中毒)"),
                              ("Weak", r"\d+(?=层\[gold\]虚弱)"), ("Burn", r"\d+(?=层\[gold\]灼伤)"),
                              ("Heal", r"(?<=[恢回]复)\d+(?=点生命)"), ("Strength", r"\d+(?=点\[gold\]力量)")]:
            immediate = re.sub(pattern, "{" + name + ":diff()}", immediate)
        description = immediate + "切换为" + passive
    if card["id"] in IMPLEMENTED and card["id"] not in {'GENERAL_DEFEND', 'GENERAL_DWAARP', 'GENERAL_MUSKETEER_GARRISON', 'GENERAL_DENAS', 'GENERAL_BATTLE_MECHA_T200', 'GENERAL_TEN_SHI', 'GENERAL_ELORA', 'GENERAL_SORCERER_MAGE', 'GENERAL_STRIKE', 'GENERAL_ARCANE_ARCHERS', 'GENERAL_NYRU', 'GENERAL_ALLERIA', 'GENERAL_RAIN_OF_FIRE', 'GENERAL_SWORD_THRUST', 'GENERAL_BLAZING_GEM', 'GENERAL_MAGNUS', 'GENERAL_TESLA_X104', 'GENERAL_ASRA', 'GENERAL_WILBUR', 'GENERAL_GERALD', 'GENERAL_ASHBITE', 'GENERAL_BONEHART', 'GENERAL_HOLY_ORDER', 'GENERAL_ERIDAN', 'GENERAL_VEZNAN', 'GENERAL_RANGERS_HIDEOUT', 'GENERAL_BARBARIAN_HALL', 'GENERAL_SPECTERS_MAUSOLEUM', 'GENERAL_BLADE_SINGERS_HALL', 'GENERAL_NIVUS', 'GENERAL_ESTABLISH_LINE', 'GENERAL_ALRIC', 'GENERAL_EISKALT', 'GENERAL_DIANYUN'} and card["type"] != "Power" and card["pool"] != "MultiplayerOnly":
        dynamic_base, dynamic_up = base, upgraded
        for var, pattern in [("Damage", r"\d+(?=点伤害)"), ("Block", r"(?<=获得)\d+(?=点\[gold\]格挡)"), ("Draw", r"(?<=抽)\d+(?=张牌)")]:
            if var == "Draw" and card["id"] in {"GENERAL_RALLY", "GENERAL_QUICK_CAST"}:
                continue
            dynamic_base = re.sub(pattern, "{" + var + ":diff()}", dynamic_base, count=1)
            dynamic_up = re.sub(pattern, "{" + var + ":diff()}", dynamic_up, count=1)
        description = upgrade_description(dynamic_base, dynamic_up)
    if card["id"] == "GENERAL_GENERAL_EPIC":
        description = "本场战斗中，首次受到致命伤害时，防止此次伤害，并将生命恢复至最大生命的{HealPercent:diff()}%。\n不可叠加。"
    multiplayer_text = {
        "GENERAL_JOINT_CONSTRUCTION": "给予另一名玩家{Strength:diff()}点[gold]力量[/gold]。\n你的所有士兵获得1点[gold]力量[/gold]。",
        "GENERAL_COVER_ROTATION": "给予另一名玩家{Block:diff()}点[gold]格挡[/gold]。\n其[gold]格挡[/gold]被敌人击破或下回合开始时，对所有敌人造成{Blast:diff()}点伤害。",
        "GENERAL_SHARED_SUPPLIES": "你和另一名玩家各回复{Heal:diff()}点生命。\n你的所有士兵回复{Heal:diff()}点生命。",
        "GENERAL_ALLIANCE_OATH": "所有玩家各选择建造1座I级[gold]防御塔[/gold]。\n所有玩家的[gold]防御塔[/gold]行动和士兵造成的伤害增加{TowerDamage:diff()}点。",
    }
    description = multiplayer_text.get(card["id"], description)
    if card['id'] == 'GENERAL_HOLD_THE_LINE':
        description = "获得{Block:diff()}点[gold]格挡[/gold]1次。\n每有一名士兵，额外获得{Block:diff()}点[gold]格挡[/gold]1次。"
    if card['id'] == 'GENERAL_SUPPLY_LINE':
        description = "获得{Block:diff()}点[gold]格挡[/gold]。\n下回合开始时，获得{NextTurnBlock:diff()}点[gold]格挡[/gold]。"
    targets = {"另一名存活玩家": "AnyAlly", "自己": "Self", "一个敌人": "AnyEnemy", "所有敌人": "AllEnemies", "随机敌人": "RandomEnemy", "自己及一名队友": "AnyAlly", "所有存活玩家": "AllAllies"}
    # A soldier command still requires choosing the enemy that will receive its attack.
    target = "AnyEnemy" if card["id"] == "GENERAL_RALLY" else targets[card["target"]]
    standard = {"消耗": "Exhaust", "保留": "Retain", "固有": "Innate", "虚无": "Ethereal"}
    return {
        "id": card["id"], "className": class_name(card["id"]), "name": card["name"],
        "pool": card["pool"], "type": card["type"], "rarity": card["rarity"], "target": target,
        "cost": card["cost"], "upgradedCost": card["upgraded_cost"],
        "standardKeywords": [standard[k] for k in card["keywords"] if k in standard],
        "description": description, "baseText": base, "upgradedText": upgraded,
        "implemented": card["id"] in IMPLEMENTED,
    }


def main(check):
    data = json.loads((ROOT / "docs/design/general-cards.json").read_text(encoding="utf-8"))
    IMPLEMENTED.update(c["id"] for c in data["cards"] if c["pool"] in {"Basic", "Solo"})
    catalog = [export_card(card) for card in data["cards"]]
    assert len(catalog) == len({c["id"] for c in catalog}) == len({c["className"] for c in catalog}) == 98
    encoded = json.dumps(catalog, ensure_ascii=False, indent=2) + "\n"
    if check:
        assert OUTPUT.read_text(encoding="utf-8") == encoded, "Run generate_card_catalog.py to synchronize the card catalog."
    else:
        OUTPUT.parent.mkdir(parents=True, exist_ok=True)
        OUTPUT.write_text(encoded, encoding="utf-8")
        MODELS.mkdir(parents=True, exist_ok=True)
    created = 0
    for card in catalog:
        file = MODELS / (card["className"] + ".cs")
        if not file.exists():
            if check or card["implemented"]:
                raise ValueError(f"Missing card source: {file}")
            file.write_text(
                "// Catalog scaffold. Implement this card here when its mechanics are ready.\n"
                "namespace KingdomGeneral.Cards.Models;\n\n"
                f"public sealed class {card['className']} : GeneralCard\n{{\n"
                f"    public {card['className']}() : base(\"{card['id']}\") {{ }}\n}}\n", encoding="utf-8")
            created += 1
    assert len(list(MODELS.glob("*.cs"))) == 98, "Unexpected source count in Cards/Models."
    print(json.dumps({"cards": len(catalog), "implemented": len(IMPLEMENTED), "created_files": created, "check": check}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    main(parser.parse_args().check)
