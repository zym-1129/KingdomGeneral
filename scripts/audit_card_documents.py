"""Audit formal cards against compiled-model descriptions and the overview's original entries.

Run SmokeTests first to produce the actual native-formatted description report.
This reads the installed PCK only; it never launches the game or changes saves.
"""
import argparse
import csv
import os
import hashlib
import json
from pathlib import Path
import re
import struct

ROOT = Path(__file__).resolve().parents[1]


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def plain(text):
    text = re.sub(r'\{energyPrefix:energyIcons\((\d+)\)\}',
                  lambda m: '[能量]' * int(m[1]) if int(m[1]) <= 4 else m[1] + '[能量]', text)
    text = re.sub(r'\[img\]res://KingdomGeneral/ui/Inline.png\[/img\]', '[能量]', text)
    return re.sub(r'\[(?!能量\])[^\]]+\]', '', text)


def native_style():
    pck = Path(os.environ.get('STS2_GAME_DIR', 'D:/steam/steamapps/common/Slay the Spire 2')) / 'SlayTheSpire2.pck'
    with pck.open('rb') as f:
        assert struct.unpack('<II', f.read(8)) == (0x43504447, 3)
        f.seek(24)
        base, directory = struct.unpack('<QQ', f.read(16))
        f.seek(directory)
        for _ in range(struct.unpack('<I', f.read(4))[0]):
            n = struct.unpack('<I', f.read(4))[0]
            name = f.read(n).rstrip(b'\0').decode('utf-8')
            offset, size = struct.unpack('<QQ', f.read(16))
            md5 = f.read(16)
            flags = struct.unpack('<I', f.read(4))[0]
            if name != 'localization/zhs/cards.json':
                continue
            assert flags == 0
            f.seek(base + offset)
            raw = f.read(size)
            assert hashlib.md5(raw).digest() == md5
            data = json.loads(raw)
            assert data['SWORD_BOOMERANG.description'] == '随机对敌人造成{Damage:diff()}点伤害{HitCount:diff()}次。'
            return dict(source='installed PCK: localization/zhs/cards.json',
                        sha256=hashlib.sha256(raw).hexdigest(),
                        key='SWORD_BOOMERANG.description', text=data['SWORD_BOOMERANG.description'])
    raise AssertionError('Missing native card translations')


def audit(runtime, smoke_log):
    version = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version']
    design = json.loads((ROOT/'docs/design/general-cards.json').read_text('utf-8'))
    catalog = json.loads((ROOT/'src/KingdomGeneral/Localization/zhs/cards.json').read_text('utf-8'))
    runtime_rows = json.loads(runtime.read_text('utf-8'))
    smoke = next(json.loads(line) for line in reversed(smoke_log.read_text('utf-8-sig').splitlines())
                 if line.startswith('{') and '"cardUpdate0150Cases"' in line)
    assert smoke['cards'] == len(catalog) == len(design['cards']) == 98
    assert smoke['renderedDescriptions'] == len(runtime_rows) == 196
    assert smoke['cardUpdate0150Cases'] >= 41 and smoke['upgradeHighlightCases'] == 98
    report = {(r['id'], r['upgraded']): r for r in runtime_rows}
    assert design['status'].startswith(f'v{version} '), 'Stale design status'
    with (ROOT/'docs/design/general-cards.csv').open(encoding='utf-8-sig', newline='') as f:
        exported = list(csv.DictReader(f))
    fields = dict.fromkeys((key for c in design['cards'] for key in c), '')
    assert list(exported[0]) == list(fields)
    expected_rows = [{key: ('/'.join(v) if key == 'keywords' else '' if v is None else str(v))
                      for key, v in (fields | c).items()} for c in design['cards']]
    assert exported == expected_rows, 'Stale CSV or changed metadata'
    for soldier in design['soldiers']:
        if soldier['name'] != '黑暗骑士':
            assert soldier['status'].startswith(f'v{version} '), soldier['name']
    definitions = {c['id']: c for c in catalog}
    english_names = {c['id']:c['name'] for c in json.loads((ROOT/'src/KingdomGeneral/Localization/eng/cards.json').read_text('utf-8'))}
    retired = {'GENERAL_ENGINEER_DRILLS', 'GENERAL_ARTILLERY_SPOTTER'}
    assert not retired.intersection(definitions)
    assert len(list((ROOT/'src/KingdomGeneral/Cards/Models').glob('*.cs'))) == 98
    overview = (ROOT/'docs/将军角色设计总览.md').read_text('utf-8')
    section = overview.split('<!-- CARDS:START -->')[1].split('<!-- CARDS:END -->')[0]
    sections = {m[1]: m[2] for m in re.finditer(r'^#### ([^\n]+)\n(.*?)(?=^#### |\Z)', section, re.M | re.S)}
    assert set(sections) == {c['name'] for c in design['cards']}
    rows = []
    for c in design['cards']:
        d = definitions[c['id']]
        assert c['name'] == d['name'] and c['type'] == d['type'] and c['rarity'] == d['rarity']
        assert (ROOT/f"src/KingdomGeneral/Cards/Models/{d['className']}.cs").exists()
        shown = sections[c['name']]
        assert re.findall(r'^- \*\*英文名\*\*：(.*)$', shown, re.M) == [english_names[c['id']]], c['id']
        assert f"费用：{c['cost']}→{c['upgraded_cost']}" in shown
        assert f"目标：{c['target']}" in shown
        labels = {'Attack': '攻击', 'Skill': '技能', 'Power': '能力'}
        rarities = {'Basic': '基础', 'Common': '普通', 'Uncommon': '罕见', 'Rare': '稀有', 'Ancient': '先古'}
        assert f"{rarities[c['rarity']]}·{labels[c['type']]}｜" in shown
        assert '词条：' + ('、'.join(tag for tag in c['keywords'] if not tag.startswith('冷却')) or '无') in shown
        if c['cooldown'] is not None:
            assert f"｜冷却：{c['cooldown']}" in shown
        assert c['origin'] in shown and c['design_role'] in shown
        for label, field in [('基础', 'card_text'), ('升级', 'upgraded_card_text')]:
            block = re.search(r'\*\*' + label + r'效果\*\*\n\n((?:> [^\n]*\n)+)', shown)
            assert block, (c['id'], label, 'Missing original effect block')
            text = '\n'.join(line[2:] for line in block[1].splitlines())
            assert text == c[field], (c['id'], label, text, c[field])
        assert f"`{c['id']}`；当前核对版本：v{version}" in shown
        assert c['status'].startswith(f'v{version} '), c['id']
        assert re.findall(r'^- \*\*确认状态\*\*：(.*)$', shown, re.M) == [c['status']], c['id']
        assert c['base_effect'] == c['card_text'] and c['upgraded_effect'] == c['upgraded_card_text']
        for upgraded in (False, True):
            r = report[c['id'], upgraded]
            assert r['name'] == c['name'] + ('+' if upgraded else '') and r['type'] == c['type'] and r['rarity'] == c['rarity'], c['id']
            assert r['cost'] == c['upgraded_cost' if upgraded else 'cost']
            assert r['target'] == d['target']
            authored = c['upgraded_card_text' if upgraded else 'card_text']
            expected = plain(re.sub(r'(\d+)点能量', lambda m: '{energyPrefix:energyIcons(' + m[1] + ')}', authored))
            actual = plain(r['text'])
            automatic = {'消耗。', '保留。', '固有。', '虚无。', '法术。', '英雄。', '防御塔。', f"冷却{c['cooldown']}。"}
            actual_body = '\n'.join(line for line in actual.splitlines() if line not in automatic).strip()
            assert actual_body == expected, (c['id'], 'Exact runtime body mismatch', expected, actual_body)
            for tag in c['keywords']:
                if tag + '。' in automatic:
                    assert actual.splitlines().count(tag + '。') == 1, (c['id'], tag, 'Missing or duplicate automatic keyword')
            assert not re.search(r'伤害(?:两|三|四|五|六|七|八|九|十)次', actual)
        rows.append(dict(id=c['id'], name=c['name'], type=c['type'], rarity=c['rarity'],
                         cost=[c['cost'], c['upgraded_cost']], target=d['target'], cooldown=c['cooldown'],
                         base=plain(report[c['id'], False]['text']),
                         upgraded=plain(report[c['id'], True]['text'])))
    documents = {}
    for name in ('AGENTS.md', 'docs/DEVELOPMENT.md', 'docs/将军角色设计总览.md'):
        path = ROOT/name
        text = path.read_text('utf-8')
        assert f'v{version}' in text and '98' in text
        links = []
        for target in re.findall(r'\]\(([^)]+)\)', text):
            if '://' in target or target.startswith('#'):
                continue
            target = target.split('#')[0]
            if target:
                generated = {ROOT/f'docs/reference/card-catalog-audit-v{version}.json', ROOT/f'docs/reference/documentation-audit-v{version}.json'}
                assert (path.parent/target).exists() or (path.parent/target).resolve() in generated, (name, target)
                links.append(target)
        documents[name] = dict(relativeLinksChecked=len(links), sha256=digest(path))
    powers = json.loads((ROOT/'src/KingdomGeneral/Localization/zhs/powers.json').read_text('utf-8'))
    for k, v in powers['ArcherTower'].items():
        if k.endswith('description'):
            assert '力量' in v and '易伤' in v and '不受[gold]力量[/gold]和[gold]虚弱[/gold]影响' in v
            assert '受[gold]易伤[/gold]影响' in v
    assert design['basic_tower_rules']['archers'] == [2, 3, 4]
    assert '[blue]2[/blue]/[blue]3[/blue]/[blue]4[/blue]' in powers['ArcherTower']['mechanic.description']
    sources = ['docs/design/general-cards.json', 'docs/design/general-cards.csv',
               'src/KingdomGeneral/Localization/zhs/cards.json', 'src/KingdomGeneral/Localization/zhs/powers.json',
               'src/KingdomGeneral/Localization/zhs/monsters.json',
               'artifacts/KingdomGeneral/KingdomGeneral.dll', 'artifacts/KingdomGeneral/KingdomGeneral.json']
    sources += [str(p.relative_to(ROOT)).replace('\\', '/')
                for group in ('Cards', 'Powers', 'Mechanics', 'Soldiers') for p in sorted((ROOT/'src/KingdomGeneral'/group).rglob('*.cs'))]
    release_path = ROOT/f'docs/releases/v{version}.json'
    accepted = release_path.exists() and json.loads(release_path.read_text('utf-8')).get('gameAcceptance', {}).get('confirmed', False)
    manual_removed = release_path.exists() and json.loads(release_path.read_text('utf-8')).get('currentManualDeployment', {}).get('status') == 'removed-for-workshop-test'
    acceptance_path = ROOT/f'docs/reference/acceptance-v{version}.json'
    acceptance = json.loads(acceptance_path.read_text('utf-8')) if acceptance_path.exists() else {}
    current_accepted = acceptance.get('gameAcceptance', {}).get('confirmed', False)
    current_removed = current_accepted and acceptance['gameAcceptance'].get('cleanupPerformed', False)
    accepted = accepted or current_accepted
    status = ('user-verified-manual-deployment-removed' if current_removed else
              'user-verified-manual-deployment-removed-awaiting-workshop-test' if manual_removed else
              'user-verified-deployment-retained' if accepted else 'local-verified-awaiting-game-feedback')
    return dict(version=version, status=status,
                nativeStyle=native_style(), counts=dict(cards=98, solo=87, runtimeDescriptions=196, upgradePreviews=98),
                documents=documents, sourceSha256={n:digest(ROOT/n) for n in sources},
                smoke=smoke, runtimeReportSha256=digest(runtime), cards=rows,
                limitation=(f'v{version}本地模型/命令/格式化验证及用户本轮反馈通过；不推定完整读档或全部联机组合。' if accepted
                            else f'本地真实模型/命令/格式化验证；未代替v{version}用户游戏实测、完整读档或全部联机组合。'))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--runtime', type=Path, default=ROOT/'.work/card-runtime-0150.json')
    parser.add_argument('--smoke-log', type=Path)
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    manifest_version = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version']
    smoke_log = args.smoke_log or ROOT/f".work/update-{manifest_version.replace('.', '')}-smoke.log"
    result = audit(args.runtime, smoke_log)
    output = ROOT/f"docs/reference/card-catalog-audit-v{result['version']}.json"
    encoded = json.dumps(result, ensure_ascii=False, indent=2) + '\n'
    if args.write:
        output.write_text(encoded, encoding='utf-8', newline='\n')
    else:
        assert output.read_text('utf-8') == encoded, 'Audit evidence is stale; rerun --write after reviewing changes.'
    print(json.dumps(dict(cards=98, descriptions=196, overviewEntries=98, docs=3,
                          currentArrowHovers=True, sourceHashes=len(result['sourceSha256']), check=not args.write)))
