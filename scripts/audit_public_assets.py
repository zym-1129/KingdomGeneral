"""Map every current card portrait to its recorded source; do not infer permissions."""
from collections import Counter
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'src/KingdomGeneral/Assets'

def main():
    cards = json.loads((ROOT / 'docs/design/general-cards.json').read_text(encoding='utf-8'))['cards']
    routes = {}
    def add(card_id, group, file, category, evidence, note=''):
        assert card_id not in routes, ('Duplicate portrait route', card_id)
        path = ASSETS / group / file
        content = path.read_bytes()
        routes[card_id] = {'path': path.relative_to(ROOT).as_posix(), 'group': group,
            'category': category, 'sourceManifest': 'src/KingdomGeneral/Assets/' + group + '/sources.json',
            'sourceEvidence': evidence, 'bytes': len(content), 'sha256': hashlib.sha256(content).hexdigest(),
            'redistributionPermission': 'not-established-by-current-records', 'note': note}
    heroes = {entry['hero']: entry for entry in json.loads((ASSETS/'HeroPortraits/sources.json').read_text(encoding='utf-8'))}
    for file in (ROOT/'src/KingdomGeneral/Cards/Models').glob('*.cs'):
        text = file.read_text(encoding='utf-8')
        if ': GeneralHeroCard' not in text:
            continue
        hero = re.search(r'Hero\s*=>\s*GeneralHero\.(\w+)', text).group(1)
        card_id = re.search(r'"(GENERAL_[A-Z_]+)"', text).group(1)
        portrait = 'Gerald' if hero == 'GeraldBeyond' else hero
        add(card_id, 'HeroPortraits', portrait+'.png', 'game-extracted',
            {'game': heroes[portrait]['game'], 'hero': portrait, 'frame': heroes[portrait]['frame']})
    for group in ['TechnologyPortraits','TowerSkillPortraits','HeroSpellPortraits','TowerPortraits','BasicTowerPortraits']:
        for entry in json.loads((ASSETS/group/'sources.json').read_text(encoding='utf-8')):
            if group == 'BasicTowerPortraits' and entry['level'] != 1:
                continue
            add(entry['card_id'], group, entry['file'], 'game-extracted',
                {k:entry[k] for k in ('game','original_name','frame','source_variant') if k in entry})
    confirmed_collages = {'GENERAL_AIR_FIRST','GENERAL_REBUILD_LINE','GENERAL_ESTABLISH_LINE','GENERAL_STOP_CLICKING_SHEEP'}
    comic_captures = {'GENERAL_ROTATE_GUARDS','GENERAL_FOR_THE_KINGDOM','GENERAL_UNITED_FRONT'}
    gameplay_captures = {'GENERAL_WE_CAN_HOLD','GENERAL_ANOTHER_WAVE'}
    for entry in json.loads((ASSETS/'SupplementalPortraits/sources.json').read_text(encoding='utf-8')):
        card_id = entry['card_id']
        note = ''
        if entry['kind'] == 'generated_basic_card':
            category = 'generated-art-with-game-character-reference'
        elif card_id in confirmed_collages:
            category = 'game-screenshot-or-game-art-collage'
        elif entry['kind'] == 'original_shop_item':
            category = 'game-extracted'
        elif card_id == 'GENERAL_EMERGENCY_BUILD':
            category = 'third-party-online-image'
            note = 'User confirms online origin and no longer remembers the original post. Visible watermark: 贴吧 @皇家守卫军吧. Live-action image composite with gem and subtitles; watermark does not establish authorship or permission. Original URL/author/license unknown.'
        elif card_id == 'GENERAL_HERO_ROTATION':
            category = 'fl-mod-game-screenshot-collage'
            note = 'User attributes the FL modification to Tieba account 流辉一枪349. Corroborated by indexed creator-owned Bilibili description; exact installed version, upstream contributors and added-media permission remain unverified.'
        elif card_id in comic_captures:
            category = 'user-reported-game-comic-capture'
            note = 'User believes this is an in-game capture; visual review confirms a comic-panel image. Exact original game, panel binding, crop and any prior edits not independently matched.'
        elif card_id in gameplay_captures:
            category = 'user-reported-gameplay-or-ui-screenshot'
            note = 'User believes this is an in-game capture; visual review confirms gameplay/UI screenshot format. Exact source game/build and any prior edits not independently matched.'
        elif entry['kind'] == 'user_download_collage':
            category = 'user-supplied-collage-underlying-source-unconfirmed'
        else:
            category = 'user-supplied-image-underlying-source-unconfirmed'
        add(card_id, 'SupplementalPortraits', entry['file'], category,
            {k:entry[k] for k in ('kind','game','source_file') if k in entry}, note)
    assert set(routes) == {card['id'] for card in cards}, ('Portrait coverage differs', set(routes) ^ {card['id'] for card in cards})
    result = {'date':'2026-10-22','scope':'All 98 current card portraits; shared hero files are counted once per card usage',
        'cards':98,'categories':dict(Counter(item['category'] for item in routes.values())),
        'entries':[{'id':card['id'],'name':card['name'],**routes[card['id']]} for card in cards],
        'flSource': {'account':'流辉一枪349','platform':'Baidu Tieba (user attribution); matching creator-owned Bilibili result',
            'creatorVideo':'https://www.bilibili.com/video/BV1LxNmeFE7q/',
            'releasePostLinkedByCreator':'https://tieba.baidu.com/p/9480183972',
            'version7Post':'https://tieba.baidu.com/p/10855814017?see_lz=1',
            'verification':'Creator video description available in search index; direct Bilibili open returned 412 and Tieba open returned 403. Local installed FL version not matched.',
            'redistributionPermissionConfirmed':False},
        'permissionReview': {
            'ironhideTerms':'https://www.ironhidegames.com/policies/termsofservice',
            'ironhideContact':'https://www.ironhidegames.com/ContactUs',
            'ironhideFanArtContest':'https://www.ironhidegames.com/News/Details/506',
            'megaCritCommunity':'https://www.megacrit.com/community/',
            'sts2Workshop':'https://steamcommunity.com/app/2868840/workshop/',
            'officialMediaPolicyReview':'docs/IRONHIDE_MEDIA_POLICY.md',
            'presskitUsageStatementFound':True,
            'finding':'Official presskit pages allow specified media/fan-site/forum uses, while Genesis presskit specifies press-related use only. Applicability to this mod\'s installation-extracted sprite/audio/music and cross-game distribution is not explicitly established. No contact messages sent.'},
        'scopeLimits':'Provenance routing and byte hashes only; not an ownership determination, grant, or comprehensive legal assessment.'}
    output = ROOT/'docs/reference/public-card-art-sources-2026-10-22.json'
    output.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    rows=['# 卡图逐项来源与发布范围核对','',
        '核对当前98张卡牌的实际头像/卡图来源。共享图按卡牌用途计数；许可状态均未由现有记录确立，不将来源或用户提供文件当作授权。',
        '', '| 卡牌 | 来源类别 | 资源文件 |', '| --- | --- | --- |']
    labels={'game-extracted':'原作提取','game-screenshot-or-game-art-collage':'原作截图/素材拼图',
        'generated-art-with-game-character-reference':'生成插画（参考原作角色）',
        'third-party-online-image':'网上第三方图片',
        'user-supplied-collage-underlying-source-unconfirmed':'用户截图拼图（底图待核对）',
        'user-supplied-image-underlying-source-unconfirmed':'用户提供图片（底图待核对）'}
    labels.update({'fl-mod-game-screenshot-collage':'FL改版截图拼图（用户确认）',
        'user-reported-game-comic-capture':'游戏漫画画面（已目视；原始帧待定位）',
        'user-reported-gameplay-or-ui-screenshot':'游戏/UI截图（已目视；原始版本待定位）'})
    for card in result['entries']:
        rows.append('| '+card['name']+' | '+labels[card['category']]+' | `'+card['path']+'` |')
    rows += ['', '天意宝石：用户确认来自网上且不记得原帖，图上可见“贴吧 @皇家守卫军吧”水印；原作者、影视/合成底图出处、原帖URL及许可仍未知。水印不是授权证明。',
        '', '6元3士兵、王国防空战、别再点羊了按用户说明归为游戏画面拼接；双英雄模式为FL改版截图拼接，来源署名为用户提供的贴吧账号“流辉一枪349”，其作者视频简介检索结果可佐证，具体安装版本、上游贡献与新增媒体发布条件未确认。其余5张用户推测来自游戏；逐图目视区分2张游戏/UI截图与3张漫画画面，原始版本、帧绑定及是否二次加工尚未独立匹配。',
        '', '详细原作版本、绑定、哈希与核对边界见[结构化清单](reference/public-card-art-sources-2026-10-22.json)。']
    (ROOT/'docs/PUBLIC_CARD_ART.md').write_text('\n'.join(rows)+'\n',encoding='utf-8')
    print(json.dumps({'cards':98,'categories':result['categories']},ensure_ascii=False))

if __name__ == '__main__':
    main()
