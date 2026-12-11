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

**v0.19.2 已通过用户试玩**。适配《杀戮尖塔2》v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 和兼容助手。修复初始化失败，保留三语和现有玩法。见[本版验收](docs/reference/acceptance-v0.19.2.json)。

**v0.19.1已通过用户本轮测试**：新增繁体中文与英语，修复图鉴详情卡图覆盖及将军悬浮词条切换缓存。简体/繁体/英语各12表，覆盖98牌、47种Power、物品、事件与对白；1986项详情、2134项英语、709项繁体和完整回归通过。已清理手动部署，复用已测字节发布。GitHub现有私有main和v0.19.1附注标签已同步；Steam原条目3824434334的v0.19.1新版介绍API、文件大小/更新时间及完整改动说明已回读核验；工具最终回执超时，主页面介绍刷新仍未确认。原版自身的部分关键词缓存可能保留旧语言，切换语言后建议重启。

此前v0.18.0繁体版已验收并保存f9cd35d及附注标签；本次一并同步已验收翻译和详情修复，不给未独立验收的v0.19.0补标签。旧v0.17.9发布记录保留为历史。英文出处见[名称记录](docs/localization/english-name-sources.json)，当前验收见[记录](docs/reference/acceptance-v0.19.1.json)。

v0.17.9已获2026-11-25用户游戏反馈并授权发布，适配beta v0.114.0；复用已测DLL及清单，手动部署已清理。

**v0.17.9**，2026-11-25用户本轮测试通过。当前包含：

- 98种卡牌：87张常规、4张基础、5张多人、2张先古牌。
- 英雄驻场与双英雄模式、四系防御塔及12种四级分支。
- 8种独立士兵、冷却法术、流血、灼伤及诅咒。
- 6件专属遗物、3种专属药水、2个专属事件。
- 角色、士兵和事件敌人动画，以及对应卡图、图标和音效。

当前适配环境：Windows Steam版《杀戮尖塔2》v0.114.0 public-beta（Build26909018），BaseLib3.4.8及其兼容助手；最低游戏版本0.114.0。前置完整安装共5文件，将军不内嵌依赖。其他版本兼容性、完整读档、全部联机与Mod组合仍需专项验证。

## 下载与安装

**GitHub 试玩包：[v0.19.2 Release](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)**。登录拥有此私有仓库访问权限的账号，在 **Assets** 下载 [KingdomGeneral-v0.19.2-playtest.zip](https://github.com/zym-1129/KingdomGeneral/releases/download/v0.19.2/KingdomGeneral-v0.19.2-playtest.zip)。旁边的 `.zip.sha256` 可校验下载完整性。GitHub 自动生成的 **Source code (zip)** 和 **Code → Download ZIP** 都是源码。每次发布新版本都会更新试玩包、下载链接和安装说明。

1. 单独安装 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) 3.4.8 或以上，保留它自带的兼容助手。将军 v0.19.2 要求游戏至少 v0.115.0，推荐已测的 BaseLib 3.4.9。
2. 完全退出游戏。若已订阅工坊版将军，先取消将军订阅，保留 BaseLib。然后在 Steam 中选择“管理 → 浏览本地文件”。
3. 解压试玩 ZIP，将其中的 `KingdomGeneral` 文件夹放进游戏的 `mods`；如没有 `mods` 可自行创建。升级前先把旧手动版移出 `mods`。
4. 启动游戏，确认已加载 BaseLib 与“王国保卫战：将军”，按需重启，然后新开一局选择将军。

```text
Slay the Spire 2/
└─ mods/
   └─ KingdomGeneral/
      ├─ KingdomGeneral.dll
      └─ KingdomGeneral.json
```

参见[随包安装说明](docs/releases/PLAYTEST_README_v0.19.2_ZH.txt)与[试玩包验证记录](docs/releases/v0.19.2-playtest.json)。专属三幕地图仍在设计中，不包含在本次试玩包内。

也可通过 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)订阅将军与 BaseLib。改用工坊版时，请先将手动版移出 `mods`。

## 设计与版本记录

- [角色、机制及完整卡牌设计](docs/将军角色设计总览.md)
- [更新记录](CHANGELOG.md)
- [v0.17.8验收与清理记录](docs/reference/acceptance-v0.17.8.json)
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

v0.19.2 试玩 ZIP 随附 LICENSE 和 NOTICE。历史 v0.16.3 标签与旧 ZIP 保持原件。

详见 [NOTICE.md](NOTICE.md)。首次私有上传安排见 [GitHub发布指南](docs/GITHUB_PUBLISHING.md)。当前另有[公开源码候选与整理结果](docs/PUBLIC_PREPARATION.md)：用户目标为公开完整Mod及素材，目前已备好含461份运行输入、可构建且不含旧历史/废弃稿的完整本地候选；无媒体源码仅作备用。完整公开范围仍在核对，现有仓库及 v0.19.2 试玩包仍仅限有权限的账号下载，历史草稿未发布。
