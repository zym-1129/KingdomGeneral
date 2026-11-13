# 王国保卫战：将军

本项目为非营利同人项目，不用于商业盈利。基于本项目的修改版和二次创作也不得用于商业盈利；具体适用范围、许可用途及例外以[LICENSE](LICENSE)和[NOTICE](NOTICE.md)为准。

《杀戮尖塔2》的自定义角色Mod。将军是《王国保卫战》关卡简介中对玩家指挥官的称呼：召集英雄与士兵、修筑防御塔，并用需要冷却的法术指挥战斗。

这是非官方同人项目，与Mega Crit、Ironhide Game Studio没有官方隶属关系。

本Mod的大部分内容由AI辅助生成和制作，包括大部分程序代码、开发文档，以及部分原创美术和动画。角色需求、修改与试玩反馈由作者提出并确认；原作提取的头像、图标、动画和音频不属于AI原创内容。

![将军角色选择海报](src/KingdomGeneral/Assets/CharacterArt/GeneralSelectionPoster.png)

## 核心机制

- **英雄**：英雄牌提供即时效果，并切换驻场英雄能力；双英雄模式允许两名不同英雄同时驻场。
- **防御塔**：箭塔、兵营、法师塔、炮塔各有固定塔位，从基础塔升级至四级分支，组合持续效果。
- **召集**：最多3名士兵，各有生命与攻击，承担敌人攻击并执行指令。
- **法术冷却**：施放后进入冷却区，冷却结束回到抽牌堆，安排下一轮施法。

## 当前版本

**v0.17.3 beta兼容候选**，2026-11-13本地构建与回归通过，等待新版游戏实测；最近用户验收仍为v0.17.2。当前包含：

- 98种卡牌：87张常规、4张基础、5张多人、2张先古牌。
- 英雄驻场与双英雄模式、四系防御塔及12种四级分支。
- 8种独立士兵、冷却法术、流血、灼伤及诅咒。
- 6件专属遗物、3种专属药水、2个专属事件。
- 角色、士兵和事件敌人动画，以及对应卡图、图标和音效。

当前适配环境：Windows Steam版《杀戮尖塔2》v0.113.0 public-beta（Build26625880），BaseLib 3.4.8及其兼容助手；最低要求为0.113.0/3.4.8。v0.111.0＋BaseLib3.4.7仅为v0.17.2历史已测环境，新构建未验证旧版兼容。其他游戏或前置版本的兼容性需要另外验证；完整读档、联机组合和长期平衡仍在持续验证。

## 下载与安装

v0.17.3当前在本地artifacts/KingdomGeneral生成并按作者要求临时部署待测，尚未上传GitHub或Steam工坊；工坊仍是已发布的v0.17.2，不能视作本次新版beta适配包。BaseLib3.4.8需完整安装其DLL/PCK/JSON及BaseLibCompatibilityHelper的DLL/JSON，共5个文件；将军包只含自己的DLL/JSON。不需要RitsuLib或CrossVersionCompat。

已上传至[Steam创意工坊：王国保卫战·将军](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)，并设为公开，依赖BaseLib。介绍已声明大部分内容由AI辅助生成制作、项目不用于盈利。使用工坊版时先订阅BaseLib和将军；如果已有手动版，退出游戏后将手动版移出mods目录，避免重复加载。

v0.17.2已更新至原工坊条目，完整改动说明、版本介绍、内容总大小与BaseLib前置已从远端核对。作者已测的本地手动部署已清理；订阅下载后的再次游戏测试与本轮手动版验收分别记录。见[工坊发布记录](docs/reference/steam-workshop-v0.17.2.json)及[变更记录](https://steamcommunity.com/sharedfiles/filedetails/changelog/3824434334)。

GitHub现有仓库保持私有，本轮同步main及v0.17.2验收标签，已同步；不改变可见性，不发布旧v0.16.3草稿，也不重新生成试玩ZIP。当前v0.17.2安装更新请使用Steam创意工坊。旧[私有Release草稿](https://github.com/zym-1129/KingdomGeneral/releases/tag/untagged-e605d1e4606b967cca50)及v0.16.3安装包作为历史保留。GitHub自动生成的 **Source code (zip)** 是源码归档，不能直接当Mod安装。见[GitHub同步记录](docs/reference/github-sync-v0.17.2.json)。

1. 单独安装并启用 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)。这是本Mod唯一的正式前置。
2. 完全退出游戏，在Steam中选择“管理 → 浏览本地文件”。
3. 将试玩ZIP里的 `KingdomGeneral` 文件夹放进游戏的 `mods` 文件夹。
4. 启动游戏，启用BaseLib与将军，按游戏提示重启后选择将军。

安装后应为：

```text
Slay the Spire 2/
└─ mods/
   └─ KingdomGeneral/
      ├─ KingdomGeneral.dll
      └─ KingdomGeneral.json
```

没有将军PCK；不用把中文说明、校验表或源码复制进 `mods`。升级时先退出游戏并备份旧版本，避免同时放入两份将军DLL。试玩包内图片、动画和音频已嵌入DLL。

历史v0.16.3试玩ZIP的SHA256（本轮不更新）：

```text
dcd4eff0ddaf081571696bbdf8c3c66b127eb3adeced577256820222fd5cc100
```

## 设计与版本记录

- [角色、机制及完整卡牌设计](docs/将军角色设计总览.md)
- [更新记录](CHANGELOG.md)
- [v0.17.2验收与清理记录](docs/reference/acceptance-v0.17.2.json)
- [历史v0.16.3发行记录](docs/releases/v0.16.3.json)
- [v0.16.3安装说明](docs/releases/PLAYTEST_README_v0.16.3_ZH.txt)

## 从源码开发

需要.NET 9 SDK、Python 3.11或更高版本，以及本机已安装的游戏和BaseLib程序集。本仓库不提供游戏、本体PCK、BaseLib DLL或反编译源码。

在项目根目录使用PowerShell：

```powershell
python scripts/generate_card_catalog.py --check
python scripts/sync_dialogue_catalog.py --check
./scripts/Build-General.ps1 -GameDirectory 'D:\steam\steamapps\common\Slay the Spire 2' -BaseLibDirectory 'D:\steam\steamapps\workshop\content\2868840\3737335127\BaseLib'
```

请将示例安装路径替换为自己的路径。构建结果位于 `artifacts/KingdomGeneral`，不会自动安装到游戏。构建还依赖项目中嵌入的素材；只取C#代码而缺少 `Assets` 时不能生成当前完整Mod。

开发约定见 [CONTRIBUTING.md](CONTRIBUTING.md)，本地实现与验证方法见 [开发文档](docs/DEVELOPMENT.md)。现有SmokeTests仍有本机固定引用路径，迁移电脑时需先核对测试工程配置。

## 反馈问题

发布仓库后可使用Issues里的问题模板。请提供Mod、游戏、BaseLib版本，复现步骤，其他Mod列表，以及相关截图或日志。提交日志前删除自己不希望公开的个人信息。

## 素材与许可

本项目为非营利同人项目，不用于商业盈利。基于本项目的修改版和二次创作也不得用于商业盈利；具体适用范围、许可用途及例外以[LICENSE](LICENSE)和[NOTICE](NOTICE.md)为准。

维护者有权许可且未另行标注的原创代码、构建脚本、测试及对应原创文档采用 [PolyForm Noncommercial License 1.0.0](LICENSE)。允许在许可范围内学习、游玩、修改和非商业分发；不得将适用内容及其修改版用于商业盈利，分发时须附许可条款及Required Notice。此为非商业源码可用许可，不是允许商业使用的MIT许可。

原作图片、动画、音频、角色、商标及其他第三方内容不因本项目的新许可获得重新授权。旧版已授出的MIT权利不因本次变更追溯撤销；历史版本应核对其当时许可。借用代码与重新使用原作素材，须分别核对条件。

本次许可文件加入当前源码，已验收的v0.16.3标签和试玩ZIP保持原件；当前ZIP未因本次文档变动而新增许可证附件。

详见 [NOTICE.md](NOTICE.md)。首次私有上传安排见 [GitHub发布指南](docs/GITHUB_PUBLISHING.md)。当前另有[公开源码候选与整理结果](docs/PUBLIC_PREPARATION.md)：用户目标为公开完整Mod及素材，目前已备好含461份运行输入、可构建且不含旧历史/废弃稿的完整本地候选；无媒体源码仅作备用。完整公开范围仍在核对，现有仓库继续私有，试玩草稿未发布。
