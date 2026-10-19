"""Read all three entry documents and check current cross-section facts against project sources.

This is a documentation audit. It never builds, launches, deploys, or edits game files.
Historical execution paragraphs retain their original numbers and acceptance scope.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[1]
NAMES = ['AGENTS.md', 'docs/DEVELOPMENT.md', 'docs/将军角色设计总览.md']


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    texts = {name: (ROOT/name).read_text('utf-8') for name in NAMES}
    version = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version']
    data = json.loads((ROOT/'docs/design/general-cards.json').read_text('utf-8'))
    card_audit = json.loads((ROOT/f'docs/reference/card-catalog-audit-v{version}.json').read_text('utf-8'))
    for name in NAMES:
        assert digest(ROOT/name) == card_audit['documents'][name]['sha256'], name
    overview = texts[NAMES[2]]
    assert not re.search(r'99(?:张|种|牌)', overview), 'Old current card count'
    assert '## 完整卡牌\n' in overview and 'v' + version in overview
    assert '37种显示用途' not in overview and '知识之卷与14种科技' not in overview
    assert '36种显示用途已补' in overview and '40种显示用途' in overview
    assert '未强化基础生命4、攻击2' in overview
    assert '骑士采用现行5生命/3攻击' in overview
    assert '蜂房取消士兵塞牌' not in overview
    assert '固定两/三/四次沿用原版文字' not in texts[NAMES[1]].split('## 12. 工作记录')[0]
    assert '只跳过士兵来源蜂房回调' not in texts[NAMES[1]].split('## 12. 工作记录')[0]
    assert '以后每次修改内容都要将修改的内容找到这3个文档中对应的部分并修改和记载。' in texts[NAMES[0]]
    for name in NAMES:
        assert '三份全文' in texts[name], name

    # Explicitly compare every enabled soldier to its concrete C# stats, rather
    # than treating a candidate trait in the design JSON as implemented.
    models = dict(民兵='Militia', 步兵='Footman', 骑士='Knight', 圣骑士='Paladin',
                  蛮族='Barbarian', 沙漠勇士='DesertWarrior', 咏剑士='BladeSinger', 守墓石像鬼='Gargoyle')
    soldiers = []
    for s in data['soldiers']:
        if s['name'] not in models:
            assert s['name'] == '黑暗骑士' and '未启用' in s['status']
            continue
        source = ROOT/f"src/KingdomGeneral/Soldiers/General{models[s['name']]}.cs"
        code = source.read_text('utf-8')
        assert int(re.search(r'MinInitialHp => (\d+)', code)[1]) == s['max_hp']
        assert int(re.search(r'BaseAttackDamage => (\d+)', code)[1]) == s['attack']
        assert f"**{s['name']}**：**{s['max_hp']}生命／{s['attack']}攻击**" in overview
        soldiers.append(dict(name=s['name'], hp=s['max_hp'], attack=s['attack'], source=str(source.relative_to(ROOT))))

    # Current inventory uses distinct resources, not cards plus upgrade copies.
    asset_counts = {}
    expected = dict(HeroPortraits=17, TechnologyPortraits=18, TowerSkillPortraits=18,
                    HeroSpellPortraits=14, TowerPortraits=12, BasicTowerPortraits=12,
                    SupplementalPortraits=14, TowerPowerIcons=16, MechanismPowerIcons=2,
                    GeneralUI=8, ItemArt=27, EventArt=2, SoldierAnimations=9, CombatEffects=99)
    for folder, count in expected.items():
        paths = list((ROOT/'src/KingdomGeneral/Assets'/folder).glob('*.png'))
        assert len(paths) == count, folder
        asset_counts[folder] = count
    audio = {}
    for folder, count in dict(HeroSelectionAudio=67, TowerBuildAudio=28, BasicTowerAudio=13,
                             SpellAudio=14, TowerSkillAudio=18, HeroSkillAudio=8).items():
        assert len(list((ROOT/'src/KingdomGeneral/Assets'/folder).glob('*.ogg'))) == count
        audio[folder] = count
    assert len(list((ROOT/'src/KingdomGeneral/Assets/SpellAudio').glob('*.wav'))) == 1
    powers = [name for p in (ROOT/'src/KingdomGeneral/Powers').glob('*.cs')
              for name in re.findall(r'public sealed class (\w+)', p.read_text('utf-8')) if name != 'GeneralHeroTurn']
    assert len(powers) == 47
    for label, count in [('Relics', 6), ('Potions', 3), ('Events', 2)]:
        # Base classes lack a DesignId override or concrete ID constructor.
        loc = json.loads((ROOT/f'src/KingdomGeneral/Localization/zhs/{label.lower()}.json').read_text('utf-8'))
        assert len(loc) == count
    characters = json.loads((ROOT/'src/KingdomGeneral/Localization/zhs/characters.json').read_text('utf-8'))
    for paragraph in characters['description'].splitlines():
        assert paragraph in overview
    character = (ROOT/'src/KingdomGeneral/Characters/General.cs').read_text('utf-8')
    assert 'StartingHp => 75' in character and 'StartingGold => 99' in character

    # All history remains byte-for-byte identical after the explicit new boundary
    # note. Never rewrite past test counts or manufacture acceptance evidence.
    historical = texts[NAMES[1]].split('## 12. 工作记录\n', 1)[1]
    original = subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
        'show', 'e773ed9:docs/DEVELOPMENT.md'], cwd=ROOT).decode('utf-8').split('## 12. 工作记录\n', 1)[1]
    assert historical.endswith(original)
    history_hash = hashlib.sha256(original.encode('utf-8')).hexdigest()
    release = json.loads((ROOT/f'docs/releases/v{version}.json').read_text('utf-8'))
    assert release['deployment']['status'] == 'installed-awaiting-user-test'
    for item in release['runtimeFiles']:
        assert digest(ROOT/'artifacts/KingdomGeneral'/item['file']) == item['sha256']
    assert release['acceptedTag'] is None

    document_rows = {}
    for name, text in texts.items():
        lines = text.splitlines()
        headings = [dict(line=i+1, title=line) for i, line in enumerate(lines) if re.match(r'^#{1,6} ', line)]
        previous = subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
            'show', 'e773ed9:' + name], cwd=ROOT).decode('utf-8')
        def sections(content):
            rows = content.splitlines()
            starts = [i for i, line in enumerate(rows) if re.match(r'^#{1,6} ', line)]
            stack = []
            out = {}
            for start, end in zip(starts, starts[1:] + [len(rows)]):
                title = rows[start]
                level = len(title) - len(title.lstrip('#'))
                stack = [(n, t) for n, t in stack if n < level] + [(level, title)]
                key = ' / '.join(t for _, t in stack)
                out[key] = dict(line=start+1, text='\n'.join(rows[start:end]))
            return out
        before, after = sections(previous), sections(text)
        changed = [dict(section=key, line=row['line']) for key, row in after.items()
                   if key not in before or row['text'] != before[key]['text']]
        document_rows[name] = dict(bytes=(ROOT/name).stat().st_size, lines=len(lines), sha256=digest(ROOT/name),
                                   headings=headings, updatedSectionsComparedWithE773ed9=changed)
    result = dict(version=version, scope='three complete files; current facts checked against sources; historical facts retained',
                  documents=document_rows, cards=card_audit['counts'], soldiers=soldiers,
                  imageResources=asset_counts, oggResources=audio, concretePowerModels=len(powers),
                  historyPreservedFrom='e773ed9', historySha256=history_hash,
                  reusedRuntimeReport=True, rebuilt=False, redeployed=False,
                  categories=['工作守则与全文维护', '角色身份/起始配置/介绍', '98张原条目/196份实际描述/全部元数据',
                              '英雄与双英雄/伤害归属', '四塔I—IV/命令行动/增伤', '9种设计兵种/8种实体/蜂房与反伤',
                              '冷却/流血/灼伤/诅咒', '6遗物/3药水与品质及图标', '2事件/3敌人与奖励',
                              '21段57句对白（独立同步检查）', '图片/动画/声音清单与缺口', '环境/代码入口/验证方法',
                              'Git/ZIP/当前部署/待办', '全部历史记录的边界与原字节保留'])
    target = ROOT/f'docs/reference/documentation-audit-v{version}.json'
    raw = json.dumps(result, ensure_ascii=False, indent=2) + '\n'
    if args.write:
        target.write_text(raw, encoding='utf-8')
    else:
        assert target.read_text('utf-8') == raw, 'Documentation audit is stale'
    print(json.dumps(dict(documents=len(document_rows), headings=sum(len(d['headings']) for d in document_rows.values()),
                          cards=98, descriptions=196, soldiers=len(soldiers), powers=len(powers),
                          historyPreserved=True, rebuilt=False, redeployed=False, check=not args.write)))


if __name__ == '__main__':
    main()
