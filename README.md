# 王国保卫战：将军

[下载 v0.19.3 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/download/v0.19.3/KingdomGeneral-v0.19.3-playtest.zip) · [安装说明](#下载与安装) · [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)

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

**v0.19.3 联机手势维护版**。修复联机事件预加载手势贴图时的路径错误，启动日志随清单显示最低版本要求。Windows Steam v0.115.0 public-beta（Build 27301894）与 BaseLib 3.4.10 已通过[本地回归](docs/reference/maintenance-v0.19.3.json)。本版尚未实机复测。

支持简体中文、繁体中文和英语。切换语言后若有原版关键词未刷新，建议重启游戏。

- 98种卡牌：87张常规、4张基础、5张多人、2张先古牌。
- 英雄驻场与双英雄模式、四系防御塔及12种四级分支。
- 8种独立士兵、冷却法术、流血、灼伤及诅咒。
- 6件专属遗物、3种专属药水、2个专属事件。
- 角色、士兵和事件敌人动画，以及对应卡图、图标和音效。

## 下载与安装

**GitHub 试玩包：[v0.19.3 Release](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.3)**。在 **Assets** 下载 [KingdomGeneral-v0.19.3-playtest.zip](https://github.com/zym-1129/KingdomGeneral/releases/download/v0.19.3/KingdomGeneral-v0.19.3-playtest.zip)。用 [SHA256 校验文件](https://github.com/zym-1129/KingdomGeneral/releases/download/v0.19.3/KingdomGeneral-v0.19.3-playtest.zip.sha256) 核对下载完整性。GitHub 自动生成的 **Source code (zip)** 和 **Code → Download ZIP** 都是源码。每次发布新版本都会更新试玩包、下载链接和安装说明。

1. 安装 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) 3.4.8 或以上，按对应版本清单完整安装。3.4.10 无需另装兼容助手。游戏最低版本为 v0.115.0。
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

参见[随包安装说明](docs/releases/PLAYTEST_README_v0.19.3_ZH.txt)与[运行文件校验](docs/reference/maintenance-v0.19.3.json)。专属三幕地图仍在设计中，不包含在本次试玩包内。

也可通过 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)订阅将军与 BaseLib。改用工坊版时，请先将手动版移出 `mods`。

## 设计与版本记录

- [角色、机制及完整卡牌设计](docs/将军角色设计总览.md)
- [更新记录](CHANGELOG.md)
- [v0.19.3 回归与文件记录](docs/reference/maintenance-v0.19.3.json) · [更新说明](docs/releases/GITHUB_v0.19.3.md)
- [英文名称来源](docs/localization/english-name-sources.json)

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

请通过 [Issues](https://github.com/zym-1129/KingdomGeneral/issues) 提交反馈。请提供Mod、游戏、BaseLib版本，复现步骤，其他Mod列表，以及相关截图或日志。提交日志前删除自己不希望公开的个人信息。

## 素材与许可

本项目免费、非营利。维护者有权许可的原创代码、构建脚本、测试及原创文档采用 [MIT 许可证](LICENSE)，允许商业使用。分发这些内容的副本或实质性部分时，请保留版权声明和许可全文。

美术、动画、音频、原作角色、商标、引用文本和第三方依赖不在上述授权范围内。部分素材的再分发许可尚未确认，详见 [来源与许可说明](NOTICE.md)。

v0.19.3 试玩包和工坊使用 MIT 与对应来源说明。历史标签和压缩包保持发行时的声明，v0.19.2 随包附带 PolyForm Noncommercial 1.0.0。
