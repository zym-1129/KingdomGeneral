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
    assert '41种显示用途' not in overview and '知识之卷与14种科技' not in overview
    assert '38种显示用途已补' in overview and '40种显示用途' in overview
    assert '未强化基础生命4、攻击2' in overview
    assert '骑士采用现行5生命/3攻击' in overview
    assert '蜂房取消士兵塞牌' not in overview
    assert '固定两/三/四次沿用原版文字' not in texts[NAMES[1]].split('## 12. 工作记录')[0]
    assert '只跳过士兵来源蜂房回调' not in texts[NAMES[1]].split('## 12. 工作记录')[0]
    assert '以后每次修改内容都要将修改的内容找到这3个文档中对应的部分并修改和记载。' in texts[NAMES[0]]
    for name in NAMES:
        assert '三份全文' in texts[name], name
        current = texts[name].split('## 12. 工作记录')[0]
        assert '40%' in current and '46项' in current
    assert card_audit['smoke']['balance0160Cases'] == 46
    if version in {'0.16.1', '0.16.2', '0.16.3'}:
        assert card_audit['smoke']['fix0161Cases'] == 32
        study = next(c for c in data['cards'] if c['id'] == 'GENERAL_ROYAL_RESERVES')
        assert set(study['keywords']) == {'保留', '消耗'} and '冷却减少1' in study['card_text']
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(key in current for key in ['玄奥研究', '军团士兵', '坚定不移', '融入黑暗'])
    if version == '0.16.2':
        assert card_audit['smoke']['fix0162Cases'] == 14
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert '14项' in current and '预览' in current and '6/8基础' in current, name
    if version == '0.16.3':
        assert card_audit['smoke']['fix0163Cases'] == 30
        assert card_audit['smoke']['fix0162Cases'] == 14
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(k in current for k in ['闪躲翻滚', '打出时', '锁定', 'AfterBlockCleared', '30项']), name
        power = (ROOT/'src/KingdomGeneral/Powers/GeneralTemporaryPowers.cs').read_text('utf-8')
        assert 'ValueProp.Unpowered, null' in power and '_pending' not in power
        assert not (ROOT/'src/KingdomGeneral/Mechanics/GeneralNextTurnBlockDisplay.cs').exists()
        native = json.loads((ROOT/'docs/reference/native-delayed-block-v0.16.3.json').read_text('utf-8'))
        assert digest(Path(native['assembly'])) == native['assemblySha256']
        assert native['tests'] == 30 and not native['renderingTested']
    if version in ('0.17.0', '0.17.1', '0.17.2', '0.17.3', '0.17.4'):
        assert card_audit['smoke']['architectChoiceCases'] == 16
        assert card_audit['smoke']['handAssetCases'] == 17
        assert card_audit['smoke']['mechanismPowerIconCases'] == (80 if version in ('0.17.2', '0.17.3', '0.17.4') else 72)
        united = next(c for c in data['cards'] if c['id'] == 'GENERAL_UNITED_FRONT')
        assert [united['cost'], united['upgraded_cost']] == [3, 2]
        assert united['card_text'] == '每当你打出一张防御塔牌后，触发对应的防御塔效果1次。'
        assert data['basic_tower_rules']['artillery'] == [4, 8, 12]
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(key in current for key in ['BranchingPlayerChoiceContext', 'GeneralHandAssets', '4/8/12', '联合阵线', '无胡须'])
        icon = json.loads((ROOT/'docs/art/general/power-icons/sources.json').read_text('utf-8'))
        approved = next(e for e in icon['entries'] if e['id'] == 'united-front-v04')
        assert approved['userApproved'] and approved['runtimeIntegrated']
        assert digest(ROOT/'docs/art/general/power-icons'/approved['file']) == approved['sha256']
    if version in ('0.17.1', '0.17.2', '0.17.3', '0.17.4'):
        cannon = (ROOT/'src/KingdomGeneral/Powers/GeneralArtilleryTowerPower.cs').read_text('utf-8')
        assert 'EffectAmount, GeneralTowerDamage.CannonAction' in cannon
        assert 'EffectAmount * 2' not in cannon
        assert '不叠加' in data['basic_tower_rules']['artillery_action']
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert '实际8/16/24/24' not in current and '再加一次自身炮塔增伤' not in current
    if version in ('0.17.2', '0.17.3', '0.17.4'):
        assert card_audit['smoke']['generalHoverTipCases'] == 888
        icons = json.loads((ROOT/'docs/art/general/power-icons/sources.json').read_text('utf-8'))
        assert icons['activeMasterCount'] == 4
        curse = next(e for e in icons['entries'] if e['id'] == 'curse-v01')
        assert curse['userApproved'] and curse['runtimeIntegrated'] and curse['active']
        assert digest(ROOT/'docs/art/general/power-icons'/curse['file']) == curse['sha256']
        assert data['card_hover_tip_rules']['base_and_upgrade_variants'] == 196
        assert data['mechanism_power_icon_rules']['covered_nonhero_display_uses'] == 38
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(k in current for k in ['卡牌悬浮词条', '士兵悬浮词条', 'GeneralCardHoverTips', '零值BlockVar'])
    assert data['iv_tower_design_rules']['curse']['damage_multiplier'] == 1.4
    assert data['basic_tower_rules']['artillery'] == [4, 8, 12]
    assert '每次独立25%' in data['combat_effect_rules']['implementation'], 'Unrelated animation probability must stay unchanged'
    assert '存活士兵攻击选中敌人一次' not in overview
    assert '迪纳斯首次召集新兵+4' not in texts[NAMES[1]].split('## 12. 工作记录')[0]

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
                    SupplementalPortraits=14, TowerPowerIcons=16, MechanismPowerIcons=4, Hands=4,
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
    maintenance_path = ROOT/f'docs/reference/maintenance-v{version}.json'
    maintenance = json.loads(maintenance_path.read_text('utf-8')) if maintenance_path.exists() else None
    if maintenance:
        assert maintenance['version'] == version and maintenance['fullSmokePassed']
        assert maintenance['smoke'] == card_audit['smoke']
        assert maintenance['descriptionReportSha256'] == card_audit['runtimeReportSha256']
        for item in maintenance['runtimeFiles']:
            assert digest(ROOT/'artifacts/KingdomGeneral'/item['file']) == item['sha256']
    deployment = {}
    release_path = ROOT/f'docs/releases/v{version}.json'
    if release_path.exists():
        release = json.loads(release_path.read_text('utf-8'))
        accepted = release.get('gameAcceptance', {}).get('confirmed', False)
        current_manual = release.get('currentManualDeployment', {})
        manual_removed = current_manual.get('status') == 'removed-for-workshop-test'
        if accepted:
            assert release['status'] == 'accepted-deployment-retained'
            assert release['deployment']['status'] == 'installed-accepted-retained'
            assert release['deployment']['keepDeployment'] and release['gameAcceptance']['keepDeployment']
            receipt = json.loads((ROOT/'.work/deployment/KingdomGeneral.json').read_text('utf-8-sig'))
            if manual_removed:
                assert receipt['status'] == 'removed' and not receipt['keepDeployment']
                assert not Path(release['deployment']['directory']).exists()
                cleanup = json.loads((ROOT/current_manual['evidence']).read_text('utf-8'))
                assert cleanup['directoryAbsent'] and cleanup['baselineMatchesAfterCleanup']
                assert cleanup['userRequestedRemoval'] and cleanup['workshopContentModified'] is False
                assert cleanup['coreFiles'] == 6 and cleanup['otherModFiles'] == 8
                before_cleanup = json.loads((ROOT/cleanup['originalBaseline']).read_text('utf-8-sig'))
                after_cleanup = json.loads((ROOT/cleanup['cleanupSnapshot']).read_text('utf-8-sig'))
                assert before_cleanup == after_cleanup
                assert not current_manual['workshopSubscriptionTestConfirmed']
            else:
                assert receipt['status'] == 'installed-accepted-retained' and receipt['keepDeployment']
            if release['acceptedTag'] is None:
                assert release['gameAcceptance']['tagStatus'] == 'create-after-verified-commit'
            else:
                tagged = subprocess.check_output(['git', '-c', 'core.excludesFile=.work/git-empty-excludes',
                    'rev-list', '-n', '1', release['acceptedTag']], cwd=ROOT).decode().strip()
                assert tagged == release['acceptedCommit']
                assert subprocess.check_output(['git', 'cat-file', '-t', release['acceptedTag']], cwd=ROOT).decode().strip() == 'tag'
        else:
            assert release['deployment']['status'] == 'installed-awaiting-user-test'
        for item in release['runtimeFiles']:
            assert digest(ROOT/'artifacts/KingdomGeneral'/item['file']) == item['sha256']
            if not manual_removed:
                assert digest(Path(release['deployment']['directory'])/item['file']) == item['sha256']
        if not accepted: assert release['acceptedTag'] is None
        package = release['packageVerification']
        assert digest(ROOT/'artifacts/releases'/release['archive']) == package['sha256']
        assert package['crcVerified'] and package['diskExtractionVerified'] and package['checksumListVerified']
        before = json.loads((ROOT/release['deployment']['baselineBefore']).read_text('utf-8-sig'))
        after = json.loads((ROOT/release['deployment']['baselineAfter']).read_text('utf-8-sig'))
        assert before == after and len(before['game']) == 6 and len(before['existing_mods']) == 8
    else:
        # A deployment-only request does not imply a new distributable ZIP.
        deployment_path = ROOT/f'docs/reference/deployment-v{version}.json'
        if deployment_path.exists():
            deployment = json.loads(deployment_path.read_text('utf-8'))
            removed = deployment['status'] == 'removed-after-user-acceptance'
            if deployment['gameAccepted']:
                assert deployment['gameAcceptance']['confirmed']
                if removed:
                    assert not deployment['keepDeployment'] and deployment['gameAcceptance']['cleanupPerformed']
                    acceptance = json.loads((ROOT/f'docs/reference/acceptance-v{version}.json').read_text('utf-8'))
                    cleanup = acceptance['manualCleanup']
                    assert json.loads((ROOT/cleanup['before']).read_text('utf-8')) == json.loads((ROOT/cleanup['after']).read_text('utf-8'))
                    assert not Path(deployment['directory']).exists()
                    if acceptance['acceptedTag'] is not None:
                        tagged = subprocess.check_output(['git', 'rev-parse', acceptance['acceptedTag']+'^{}'], cwd=ROOT).decode().strip()
                        assert tagged == acceptance['acceptedCommit']
                else:
                    assert deployment['status'] == 'installed-accepted-retained' and deployment['keepDeployment']
                    assert not deployment['gameAcceptance']['cleanupPerformed']
            else:
                assert deployment['status'] == 'installed-awaiting-user-test'
            # Deployment itself does not create a package. An accepted build may
            # later be packaged without changing the original deployment.
            assert not deployment['packageUpdated'] or (
                deployment['gameAccepted'] and (ROOT/f'docs/releases/v{version}-playtest.json').exists())
            receipt = json.loads((ROOT/'.work/deployment/KingdomGeneral.json').read_text('utf-8-sig'))
            assert receipt['status'] == ('removed' if removed else deployment['status'])
            for item in deployment['runtimeFiles']:
                assert digest(ROOT/'artifacts/KingdomGeneral'/item['file']) == item['sha256']
                if not removed:
                    assert digest(Path(deployment['directory'])/item['file']) == item['sha256']
            before = json.loads((ROOT/deployment['baselineBefore']).read_text('utf-8-sig'))
            after = json.loads((ROOT/deployment['baselineAfter']).read_text('utf-8-sig'))
            assert before == after and len(before['game']) == deployment['coreFilesVerified'] == 6
            assert len(before['existing_mods']) == deployment['otherModFilesVerified']
            if version in ('0.17.0', '0.17.1', '0.17.2'):
                assert len(before['workshop']) == deployment['workshopFilesVerified'] == 298
                assert len(before['game_file_set']) == deployment['gameFileSetVerified'] == 221
                assert len(before['existing_mods']) == 0
                assert not deployment['workshop']['modified'] and not deployment['workshop']['subscriptionChanged']
        elif not maintenance:
            assert '本轮仅生成本地v' + version + '构建' in overview
        assert json.loads((ROOT/'artifacts/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))['version'] == version
        for n in ['artifacts/KingdomGeneral/KingdomGeneral.dll', 'artifacts/KingdomGeneral/KingdomGeneral.json']:
            assert digest(ROOT/n) == card_audit['sourceSha256'][n]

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
                  reusedRuntimeReport=not bool(maintenance), rebuilt=False, redeployed=False,
                  categories=['工作守则与全文维护', '角色身份/起始配置/介绍', '98张原条目/196份实际描述/全部元数据',
                              '英雄与双英雄/伤害归属', '四塔I—IV/命令行动/增伤', '9种设计兵种/8种实体/蜂房与反伤',
                              '冷却/流血/灼伤/诅咒', '6遗物/3药水与品质及图标', '2事件/3敌人与奖励',
                              '21段57句对白（独立同步检查）', '图片/动画/声音清单与缺口', '环境/代码入口/验证方法',
                              'Git/ZIP/当前部署/待办', '全部历史记录的边界与原字节保留'])
    # The map names the existing original sections; it is not a revision appendix.
    markers = {
        '军团士兵按闪躲翻滚锁定延迟格挡/移除动态刷新': ['- 现行逐牌核对', 'v0.16.3延迟格挡', '军团士兵立即获得10/14'],
        '22张牌与英雄即时/驻场效果': ['- v0.16.0：', '17名常规英雄＋', '## 完整卡牌'],
        '炮塔I—IV主动行动/兵营命令/本回合士兵增伤': ['- 炮塔I/II/III', '炮塔I/II/III', '### 建设与切换规则'],
        '尼鲁持续至下次出牌/侏儒真实副本回收': ['- 尼鲁首次法术', '尼鲁即时10/12', '### 冷却缩减与费用规则'],
        '诅咒40%': ['- 灼伤在敌方AfterSideTurnStart', '流血在持有者方回合末', '**诅咒Debuff**'],
        '三文档正文维护/运行时精确审计': ['## 优先工作守则', '### 7.1 三份文档', '**文档维护约定'],
        '验收/发布/部署清理与旧ZIP保持': ['## 部署与下一步', '## 10.', '### 构建、临时部署'],
    }
    if version in ('0.17.0', '0.17.1', '0.17.2', '0.17.3', '0.17.4'):
        markers.update({
            '联合阵线3→2费/防御塔牌额外行动': ['- 联合阵线为', '联合阵线为', '联合阵线：'],
            '建筑大师独立队列/捕获战斗/异步续行': ['- 建筑大师保留', '建筑大师保留', '建筑大师：'],
            '四种联机手势/原生格式/接口与待验范围': ['- 联机宝箱手势', '联机宝箱手势', '联机宝箱手势'],
            '联合阵线认可图标/角色脸部简化/剩余缺图': ['- 自创机制图标', '联合阵线图标使用', '联合阵线图标使用'],
        })
    if version in ('0.17.2', '0.17.3', '0.17.4'):
        markers.update({
            '无格挡牌过滤/98牌基础升级状态与词条': ['- 卡牌悬浮词条', '卡牌悬浮词条', '卡牌悬浮词条'],
            '8兵种卡牌及实体介绍/当前生命/升级兵种': ['- 士兵悬浮词条', '士兵悬浮词条', '士兵悬浮词条'],
            '诅咒定稿接入/4图80项/38用途与2缺口': ['- 自创机制图标', '机制图标当前实现', '### 非英雄Power图标'],
        })
    if version == '0.19.1':
        from audit_localizations import audit as audit_localizations
        language = json.loads((ROOT/'docs/reference/localization-eng-v0.19.0.json').read_text('utf-8'))
        fix = json.loads((ROOT/'docs/reference/inspect-portrait-v0.19.1.json').read_text('utf-8'))
        issue = json.loads((ROOT/'docs/reference/known-issue-inspect-portrait.json').read_text('utf-8'))
        assert language['resourceAudit'] == audit_localizations()
        assert fix['tests']['summary'] == card_audit['smoke']
        assert fix['tests']['inspect'] == card_audit['smoke']['inspectPortraitCases'] == 1986
        assert card_audit['smoke']['englishLocalizationCases'] == 2134
        assert card_audit['smoke']['traditionalChineseCases'] == 709 and card_audit['smoke']['beta114Cases'] == 95
        assert fix['tests']['variants'] == 660 and fix['tests']['formalCards'] == 98
        assert fix['gameplayValuesUnchanged'] and fix['artworkBytesUnchanged'] and fix['textResourcesUnchanged']
        accepted_now = deployment.get('gameAccepted', False)
        assert fix['deployed'] and not fix['zipUpdated']
        assert fix['userGameTested'] == accepted_now
        assert deployment['runtimeFiles'] == fix['runtimeFiles'] == issue['runtimeFiles']
        assert issue['productionFixApplied'] and issue['fixVersion'] == '0.19.1'
        assert issue['status'] == ('user-accepted-manual-deployment-removed' if accepted_now else 'local-fix-verified-awaiting-game-feedback')
        if fix['published']:
            published = json.loads((ROOT/'docs/reference/steam-workshop-v0.19.1.json').read_text('utf-8'))
            github = json.loads((ROOT/'docs/reference/github-sync-v0.19.1.json').read_text('utf-8'))
            assert published['published'] and published['changeNoteReadbackVerified']
            assert published['remoteVerification']['descriptionExactMatch']
            assert published['remoteVerification']['serverTimestampAdvanced']
            assert published['remoteVerification']['fileSizeMatchesStagedFourFiles']
            assert github['mainPushed'] and github['tagPushed'] and github['privateBefore'] == github['privateAfter']
            assert github['acceptedCommit'] == json.loads((ROOT/'docs/reference/acceptance-v0.19.1.json').read_text('utf-8'))['acceptedCommit']
            config = json.loads((ROOT/'docs/releases/workshop.json').read_text('utf-8'))
            assert config['changeNote'] == (ROOT/'docs/releases/WORKSHOP_CHANGELOG_v0.19.1_ZH.txt').read_text('utf-8')
            assert config['description'] == (ROOT/'docs/releases/WORKSHOP_DESCRIPTION_ZH.txt').read_text('utf-8')
            assert config['dependencies'] == [3737335127]
            for row in published['contentFiles']:
                assert digest(ROOT/published['workspace']/'content'/row['file']) == row['sha256']
        for path, expected in fix['sourceHashes'].items(): assert digest(ROOT/path) == expected, path
        assert digest(ROOT/fix['tests']['regression']) == fix['tests']['regressionSha256']
        for row in fix['runtimeFiles']: assert digest(ROOT/'artifacts/KingdomGeneral'/row['file']) == row['sha256']
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(term in current for term in ['BigPortrait', '1986项', '660', 'zhs', 'zht', 'eng', 'v0.18.0'])
            assert ('本地部署已清理' if accepted_now else '已临时部署') in current
            assert '已知待修GENERAL-INSPECT-PORTRAIT-001' not in current
            assert '当前按用户要求暂缓' not in current
        markers.update({'图鉴详情独立大图入口/三语660组合/等待游戏复测':
                        ['- GENERAL-INSPECT-PORTRAIT-001', '图鉴详情修复：', '### 卡牌插画：']})
    if version == '0.19.0':
        from audit_localizations import audit as audit_localizations
        local = json.loads((ROOT/'docs/reference/localization-eng-v0.19.0.json').read_text('utf-8'))
        assert audit_localizations() == local['resourceAudit']
        assert local['tests']['summary'] == card_audit['smoke']
        assert local['tests']['english'] == card_audit['smoke']['englishLocalizationCases'] == 2134
        assert local['tests']['traditionalChinese'] == card_audit['smoke']['traditionalChineseCases'] == 709
        assert local['nameSourceAudit'] == dict(games=6, originalNames=95, records=177, originalBytesVerified=True, luaExecuted=False)
        assert digest(ROOT/local['properNames']['file']) == local['properNames']['sha256']
        assert local['gameplayValuesUnchanged'] and local['formatTokensPreserved']
        assert not any(local[key] for key in ['published', 'zipUpdated', 'userGameTested'])
        assert local['deployed'] == bool(deployment)
        if local['deployed']:
            assert local['deploymentRecord'] == 'docs/reference/deployment-v0.19.0.json'
            assert deployment['status'] == 'installed-awaiting-user-test'
            assert deployment['runtimeFiles'] == local['runtimeFiles']
        assert local['baseAcceptedVersion'] == '0.18.0'
        acceptance = json.loads((ROOT/'docs/reference/acceptance-v0.18.0.json').read_text('utf-8'))
        assert acceptance['gameAcceptance']['confirmed'] and acceptance['gameAcceptance']['cleanupPerformed']
        assert subprocess.check_output(['git', 'rev-list', '-n', '1', 'v0.18.0'], cwd=ROOT).decode().strip() == local['baseAcceptedCommit'] == acceptance['acceptedCommit']
        assert subprocess.check_output(['git', 'cat-file', '-t', 'v0.18.0'], cwd=ROOT).decode().strip() == 'tag'
        for row in local['runtimeFiles']:
            assert digest(ROOT/'artifacts/KingdomGeneral'/row['file']) == row['sha256']
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(term in current for term in ['zhs', 'zht', 'eng', '12份', '36表', '2134项', '709项', '未上传', 'f9cd35d'])
            assert ('已临时部署' if local['deployed'] else '未部署') in current
        markers.update({'三语/六代英文原名/原生句式/缓存隔离及未部署边界':
                        ['12. 多语言本地化：', '### 5.2.1 简体、繁体与英语本地化', '### 语言与本地化']})
    if version == '0.18.0':
        from audit_localizations import audit as audit_localizations
        translations = audit_localizations()
        local = json.loads((ROOT/'docs/reference/localization-zht-v0.18.0.json').read_text('utf-8'))
        assert translations == local['resourceAudit']
        assert translations['counts']['tables'] == 12 and translations['counts']['cards'] == 98
        assert card_audit['smoke']['traditionalChineseCases'] == local['tests']['traditionalChinese'] == 709
        assert card_audit['smoke']['beta114Cases'] == 95
        assert local['deployed'] == bool(deployment) and not local['published']
        assert local['userGameTested'] == deployment.get('gameAccepted', False)
        if local['deployed']:
            assert local['deploymentRecord'] == 'docs/reference/deployment-v0.18.0.json'
            assert deployment['status'] == ('removed-after-user-acceptance' if local['userGameTested'] else 'installed-awaiting-user-test')
        assert local['gameplayValuesUnchanged'] and local['formatTokensPreserved']
        for row in local['runtimeFiles']:
            assert digest(ROOT/'artifacts/KingdomGeneral'/row['file']) == row['sha256']
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(key in current for key in ['zhs', 'zht', '709项', '12份'])
            assert ('已清理' if local['userGameTested'] else '已临时部署' if local['deployed'] else '未部署') in current
        markers.update({'简体繁体资源/回调前切换/首版翻译及未部署边界':
                        ['12. 简体/繁体本地化：', '### 5.2.1 简体与繁体中文本地化', '### 语言与本地化']})
    if version == '0.17.9':
        compat = json.loads((ROOT/'docs/reference/beta-compatibility-v0.17.9.json').read_text('utf-8'))
        manifest = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))
        assert manifest['min_game_version'] == compat['game']['version'] == '0.114.0'
        assert compat['game']['build'] == '26909018' and compat['game']['commit'] == 'a7b9a9c0'
        assert manifest['dependencies'] == [{'id': 'BaseLib', 'min_version': '3.4.8'}]
        assert compat['baseLib']['version'] == '3.4.8' and len(compat['baseLib']['files']) == 5
        assert card_audit['smoke']['beta114Cases'] == compat['tests']['beta114'] == 93
        assert compat['tests']['harmonyPatchClasses'] == 54 and compat['tests']['previewAndDamage'] == 39
        assert card_audit['smoke']['soldierRetaliationCases'] == 89
        assert card_audit['smoke']['ancientCardCases'] == 56 and card_audit['smoke']['modeSelectionCases'] == 16
        for name, value in compat['candidate'].items():
            assert digest(ROOT/'artifacts/KingdomGeneral'/name) == value
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(key in current for key in ['GetDamageResults', 'ApplyDamageResults', '0.114.0', '26909018', '93项', '54', '39项'])
        markers.update({'v0.114伤害结果计算/独立格挡/预览隔离':
                        ['- v0.114.0适配：', '### v0.114.0加载与伤害流程适配', 'v0.114.0适配：']})
    if version == '0.17.3':
        compat = json.loads((ROOT/'docs/reference/beta-compatibility-v0.17.3.json').read_text('utf-8'))
        manifest = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))
        assert manifest['min_game_version'] == compat['game']['version'] == '0.113.0'
        assert manifest['dependencies'] == [{'id': 'BaseLib', 'min_version': '3.4.8'}]
        assert compat['baseLib']['version'] == '3.4.8' and len(compat['baseLib']['files']) == 5
        assert compat['game']['build'] == '26625880' and compat['game']['commit'] == '16ac0fe3'
        assert compat['validation']['fullSmokePassed'] and compat['validation']['gameplayDataUnchanged']
        assert compat['validation']['userGameTested'] == deployment.get('gameAccepted', False)
        if not deployment.get('gameAccepted', False):
            assert not compat['publication']['updated']
        if deployment.get('gameAccepted', False):
            for text in texts.values():
                current = text.split('## 12. 工作记录')[0]
                assert '尚未获本轮游戏反馈' not in current
                assert '等待本轮游戏反馈' not in current
                assert 'v0.17.3兼容候选' not in current
                assert '当前v0.17.2' not in current and '当前本地兼容候选v0.17.3' not in current
            if compat['publication']['updated']:
                published = json.loads((ROOT/'docs/reference/steam-workshop-v0.17.3.json').read_text('utf-8'))
                config = json.loads((ROOT/'docs/releases/workshop.json').read_text('utf-8'))
                assert published['published'] and published['existingItemIdPreserved']
                assert published['remoteVerification']['descriptionExactMatch']
                assert published['remoteVerification']['changelogFullTextNormalizedMatch']
                assert published['remoteVerification']['baseLibDependencyVerifiedInPage'] == 3737335127
                assert config['changeNote'] == (ROOT/'docs/releases/WORKSHOP_CHANGELOG_v0.17.3_ZH.txt').read_text('utf-8')
                assert config['description'] == (ROOT/'docs/releases/WORKSHOP_DESCRIPTION_ZH.txt').read_text('utf-8')
                assert config['dependencies'] == [3737335127] and config['visibility'] == 'public'
                assert published['runtimeFiles'] == deployment['runtimeFiles']
                for row in published['contentFiles']:
                    assert digest(ROOT/published['workspace']/'content'/row['file']) == row['sha256']
        assert card_audit['smoke']['selectionPosterCases'] == 7
        assert card_audit['smoke']['soldierRetaliationCases'] == 89
        for name in NAMES:
            current = texts[name].split('## 12. 工作记录')[0]
            assert all(k in current for k in ['DamageTargetData', 'SetIsInteractableInternal',
                'DoRandomCharacterChange', 'BaseLibCompatibilityHelper', '0.113.0', '3.4.8'])
            assert '1—3重复图标、≥4数字加图标' not in current
            assert '1—3重复符号、≥4数字加符号' not in current
        markers.update({
            '新版beta死亡/伤害/士兵显示/选择及海报入口': ['- 新版beta适配', '新版beta适配', '新版beta适配'],
            'BaseLib3.4.8及兼容助手完整安装与依赖边界': ['- BaseLib关联', 'BaseLib关联', 'BaseLib关联'],
            '新版回归/原生探针/用户实测及发布边界': ['- 适配验证', '适配验证', '适配验证'],
        })
    if version == '0.17.4':
        mode = json.loads((ROOT/'docs/reference/mode-selection-v0.17.4.json').read_text('utf-8'))
        assert card_audit['smoke']['modeSelectionCases'] == mode['validation']['modeSelectionCases'] == 16
        assert card_audit['smoke']['selectionPosterCases'] == mode['validation']['selectionPosterCases'] == 10
        assert mode['validation']['fullSmokePassed'] and mode['validation']['gameplayDataUnchanged']
        assert characters['shortTitle'] == characters['title'] == '将军' and len(characters) == 15
        assert mode['game']['version'] == '0.113.1' and mode['game']['build'] == '26660232'
        assert mode['baseLib']['version'] == '3.4.8' and len(mode['baseLib']['files']) == 5
        assert len(mode['nativeMethods']) == 6
        assert len(mode['validation']['renderProbe']['cases']) == 4
        assert not mode['validation']['renderProbe']['fullScreenUiTested']
        assert mode['runtimeFiles'] == deployment['runtimeFiles']
        assert mode['validation']['userGameTested'] == deployment.get('gameAccepted', False)
        if deployment.get('gameAccepted', False):
            for text in texts.values():
                current = text.split('## 12. 工作记录')[0]
                assert '本地待测v0.17.4' not in current and '等待本轮游戏反馈' not in current
                assert '本地部署已清理' in current
        if mode['publication']['updated']:
            published = json.loads((ROOT/'docs/reference/steam-workshop-v0.17.4.json').read_text('utf-8'))
            config = json.loads((ROOT/'docs/releases/workshop.json').read_text('utf-8'))
            assert published['published'] and published['existingItemIdPreserved']
            assert published['runtimeFiles'] == deployment['runtimeFiles']
            assert published['remoteVerification']['descriptionExactMatch']
            assert published['remoteVerification']['changelogFullTextNormalizedMatch']
            assert config['changeNote'] == (ROOT/'docs/releases/WORKSHOP_CHANGELOG_v0.17.4_ZH.txt').read_text('utf-8')
            assert config['description'] == (ROOT/'docs/releases/WORKSHOP_DESCRIPTION_ZH.txt').read_text('utf-8')
            assert config['dependencies'] == [3737335127] and config['visibility'] == 'public'
            for row in published['contentFiles']:
                assert digest(ROOT/published['workspace']/'content'/row['file']) == row['sha256']
        for path, expected in mode['sourceSha256'].items():
            assert digest(ROOT/path) == expected, path
        for text in texts.values():
            current = text.split('## 12. 工作记录')[0]
            assert all(k in current for k in ['NBlitzScreen', 'NDreadScreen', 'shortTitle', '16项', '10项', '0.113.1', '26660232'])
        markers.update({
            '普通/极速/恐惧六入口海报与原生角色名称': ['- 新版beta适配', '新版beta适配', '新版beta适配'],
            '定稿海报/16项路由名称/4组原生布局边界': ['- 将军人物取材', '选角定稿接入', '**选角海报（v03'],
        })
    if version in ('0.19.2', '0.19.3'):
        assert card_audit['smoke']['beta115Cases'] == 96
        assert card_audit['smoke']['handAssetCases'] == (33 if version == '0.19.3' else 17)
    if version == '0.19.3':
        assert maintenance['baseLib']['version'] == '3.4.10' and not maintenance['baseLib']['dependencies']
        assert maintenance['game']['build'] == '27301894'
        prior = json.loads((ROOT/'docs/reference/beta-compatibility-v0.19.2.json').read_text('utf-8'))
        assert maintenance['game']['sha256'] in json.dumps(prior['game'])
        manifest = json.loads((ROOT/'src/KingdomGeneral/KingdomGeneral.json').read_text('utf-8'))
        assert manifest['min_game_version'] == maintenance['game']['version']
        assert manifest['dependencies'] == [{'id': 'BaseLib', 'min_version': '3.4.8'}]
        assert set(maintenance['baseLib']['files']) == {'BaseLib.json','BaseLib.dll','BaseLib.pck'}
        for name, text in texts.items():
            current = text.split('## 12. 工作记录')[0]
            assert all(k in current for k in ('v0.19.3', '3.4.10', '33项', '27301894', '96项')), name
            assert not re.search(r'当前(?:游戏包|本地|已验收)?v0\\.1[678]\\.|助手DLL/JSON共5个文件', current), name
        markers['当前依赖与安装边界'] = ['- BaseLib关联', 'BaseLib关联', 'BaseLib关联']
        markers['联机手势路径与回归'] = ['- 联机宝箱手势', '联机宝箱手势', '联机宝箱手势']
    acceptance_record = ROOT/f'docs/reference/acceptance-v{version}.json'
    if acceptance_record.exists():
        markers['用户验收/Steam更新说明/GitHub同步/本地清理'] = ['- 发布与验收状态', '发布与验收状态', '发布与验收状态']
        accepted_state = json.loads(acceptance_record.read_text('utf-8'))
        assert accepted_state['gameAcceptance']['confirmed']
        for text in texts.values():
            current = text.split('## 12. 工作记录')[0]
            assert '本地待测v0.17.2' not in current and '现已安装待测' not in current
            assert '当前用户验收版本v0.16.3' not in current
        for name in NAMES:
            assert '本地部署已清理' in texts[name] and accepted_state['gameAcceptance']['date'] in texts[name]
    playtest_path = ROOT/f'docs/releases/v{version}-playtest.json'
    if playtest_path.exists():
        playtest = json.loads(playtest_path.read_text('utf-8'))
        package = playtest['packageVerification']
        if maintenance:
            assert playtest['releaseTag'] == 'v' + version
            assert subprocess.check_output(['git','rev-parse',playtest['releaseTag']+'^{}'], cwd=ROOT).decode().strip() == playtest['releaseCommit']
            assert playtest['runtimeFiles'] == maintenance['runtimeFiles']
            assert package['runtimeMatchesPinnedBytes'] and not package['runtimeMatchesAcceptedBytes']
        else:
            assert playtest['acceptedTag'] == accepted_state['acceptedTag']
            assert playtest['acceptedCommit'] == accepted_state['acceptedCommit']
            assert playtest['runtimeFiles'] == accepted_state['runtimeFiles']
        archive = ROOT/'artifacts/releases'/playtest['archive']
        assert archive.stat().st_size == package['bytes'] and digest(archive) == package['sha256']
        assert package['diskExtractionVerified'] and package['checksumListVerified']
        assert package['crcVerified'] and (maintenance is not None or package['runtimeMatchesAcceptedBytes'])
        assert not any(package[k] for k in ['rebuilt', 'deployed', 'dependencyBundled'])
        for name in NAMES:
            assert playtest['archive'] in texts[name]
        assert playtest['archive'] in (ROOT/'README.md').read_text('utf-8')
        result['playtestPackage'] = {k:package[k] for k in ['archive', 'bytes', 'sha256', 'releaseCommit' if maintenance else 'acceptedCommit']}
        markers['每版GitHub试玩包及安装说明'] = ['13. **每版必须交付试玩包。**', '### 10.1 公开试玩压缩包', '### 公开试玩压缩包']
    license_record = json.loads((ROOT/'docs/reference/license-mit-2026-12-22.json').read_text('utf-8'))
    assert license_record['spdx'] == 'MIT' and digest(ROOT/'LICENSE') == license_record['sha256']
    assert all('GitHub 原仓库仅公开最新版' in texts[name] for name in NAMES)
    markers['原仓库公开与 MIT 许可范围'] = ['10. 用户于 2026-12-22', 'GitHub 公开范围（2026-12-22）', '本项目免费、非营利。主分支']
    result['changeMap'] = {
        change: {name: next(i+1 for i,l in enumerate(texts[name].splitlines()) if l.startswith(marker))
                 for name,marker in zip(NAMES, starts)} for change,starts in markers.items()
    }
    result['currentBuildVerification'] = dict(version=version, newBalanceCases=46, cards=98, descriptions=196,
                                            fix0161Cases=card_audit['smoke'].get('fix0161Cases', 0),
                                            fix0162Cases=card_audit['smoke'].get('fix0162Cases', 0),
                                            fix0163Cases=card_audit['smoke'].get('fix0163Cases', 0),
                                            gameTested=release.get('gameAcceptance', {}).get('confirmed', False) if release_path.exists() else deployment.get('gameAccepted', False),
                                            deploymentRetained=(not manual_removed and release.get('deployment', {}).get('keepDeployment', False)) if release_path.exists() else deployment.get('keepDeployment', False),
                                            manualDeploymentRemovedForWorkshop=manual_removed if release_path.exists() else False,
                                            deployedThisTask=deployment.get('status') == 'installed-awaiting-user-test', packagedThisTask=playtest_path.exists(),
                                            existingReleaseRecord=release_path.exists(),
                                            manualDeploymentRemovedAfterAcceptance=deployment.get('status') == 'removed-after-user-acceptance')
    target = ROOT/f'docs/reference/documentation-audit-v{version}.json'
    raw = json.dumps(result, ensure_ascii=False, indent=2) + '\n'
    if args.write:
        target.write_text(raw, encoding='utf-8', newline='\n')
    else:
        assert target.read_text('utf-8') == raw, 'Documentation audit is stale'
    print(json.dumps(dict(documents=len(document_rows), headings=sum(len(d['headings']) for d in document_rows.values()),
                          cards=98, descriptions=196, soldiers=len(soldiers), powers=len(powers),
                          historyPreserved=True, rebuilt=False, redeployed=False, check=not args.write)))


if __name__ == '__main__':
    main()
