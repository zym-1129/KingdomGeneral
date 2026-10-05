# 原版角色卡池统计：本机 v0.111.0

核查日期：2026-10-04（Asia/Shanghai）。  
状态：从用户本机游戏程序集提取并统计的技术事实，不是 Mod 的设计建议。

## 1. 来源与版本

- 游戏目录：`D:\steam\steamapps\common\Slay the Spire 2`。
- 游戏 `release_info.json`：版本 `v0.111.0`，提交 `41cef1ea`，发布日期字段 `2026-08-13T17:39:18-07:00`。
- Steam 安装记录：App ID `2868840`，Build ID `24724944`，分支 `public-beta`。
- 程序集：`data_sts2_windows_x86_64\sts2.dll`；SHA-256 记录于[统计 JSON](sts2-v0.111.0-card-pool-summary.json)。
- 工具：本机现有 ILSpy CLI `9.0.0.7889`。本机缺少 .NET 8，首次调用失败；仅在工具进程中设置 `DOTNET_ROLL_FORWARD=Major` 后使用已安装 .NET 9 完成提取，没有安装运行时。
- 此为本机安装版本，不宣称为 2026-10-04 最新发行版本。

## 2. 统计口径与复现

统计五个可选原版角色的 `GenerateAllCards()`，读取每张卡牌构造函数的 `CardType`、`CardRarity`、费用和目标；再读取 `MultiplayerConstraint` 区分单人及多人。使用原版程序集中的静态卡池，未启动游戏、加载或拼接 Mod 卡牌。

- **单人常规卡池**：角色池中 Common、Uncommon、Rare，排除 MultiplayerOnly，按全部解锁后的内容统计。
- **多人专属牌**：同一角色池中 MultiplayerOnly。每个角色 5 张：3 Uncommon、2 Rare。
- **Basic**：起始牌的不同种类。不要与起始牌组中的实体张数混淆。
- **Ancient**：远古专属牌，不计入普通战斗的角色常规卡池。
- **池内总数**：角色 `GenerateAllCards()` 的全部不同卡牌类型，含上面的四组。
- **衍生牌**：其他池中的 Token 等不自动计入角色池，不按名字或主题额外加到分母。
- **稀有度数量**：描述卡池包含多少种牌，不是奖励出现概率。

原始卡牌元数据：[CSV](sts2-v0.111.0-card-pools.csv)。各口径交叉统计与起始牌组：[JSON](sts2-v0.111.0-card-pool-summary.json)。

实际执行命令：

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
& 'C:\Users\Lenovo\.dotnet\tools\ilspycmd.exe' --disable-updatecheck 'D:\steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64\sts2.dll' | Set-Content -LiteralPath '.work/card-audit-v0.111.0/sts2-decompiled.txt' -Encoding UTF8
python '.work/card-audit-v0.111.0/audit_card_pools.py'
```

临时完整反编译文本保存在 `.work`，只用于本机核查，不作为 Mod 实现、资源或发布内容。统计脚本只导出构造元数据和数量，不执行游戏代码。

首次解析发现故障机器人数组声明 91 项、简写类型名正则只提取 90 项。复核定向反编译后，解析器增加全限定类型名支持；之后五个角色的数组声明、提取数量、去重数量全部一致，全部卡牌构造函数解析成功，脚本退出码为 0。

## 3. 五个角色的数量

五个角色的单人常规卡池均为 **80：Common 20、Uncommon 35、Rare 25**。包含多人专属时均为 **85：Common 20、Uncommon 38、Rare 27**。

五个角色的单人常规牌型总数分别为：

- Ironclad／铁甲战士：Attack 34、Skill 28、Power 18。
- Silent／静默猎手：Attack 24、Skill 40、Power 16。
- Defect／故障机器人：Attack 28、Skill 33、Power 19。
- Necrobinder／亡灵契约师：Attack 32、Skill 31、Power 17。
- Regent／储君：Attack 29、Skill 34、Power 17。

不同角色的牌型比例不同，不能称为一套统一的原版比例。需要严格对齐牌型时，应明确选择哪位角色、哪种运行模式作为基准。

## 4. 故障机器人的交叉分布

以下按 Attack／Skill／Power 顺序列出数量：

- 单人 Common：**12／8／0 = 20**。
- 单人 Uncommon：**8／17／10 = 35**。
- 单人 Rare：**8／8／9 = 25**。
- 多人专属 Uncommon：**0／3／0 = 3**。
- 多人专属 Rare：**0／1／1 = 2**。
- Basic：**1／3／0 = 4**。
- Ancient：**0／1／1 = 2**。

因此完整角色池为 **91 种牌**：80 单人常规 + 5 多人专属 + 4 Basic + 2 Ancient。完整角色池的牌型总数为 Attack 29、Skill 41、Power 21。

故障机器人起始牌组为 10 张实体牌：StrikeDefect ×4、DefendDefect ×4、Zap ×1、Dualcast ×1，共 4 种 Basic。该实体数量与不同牌的种类数量分别记录。

## 5. 本轮使用边界

本统计用于将军卡牌设计的数量与分类基准。当前没有创建角色项目或证明多人支持；即使保留多人专属及 Ancient 设计名额，也不代表对应入口、匹配 API 或实际游戏行为已经实现。

网页调研只用于定位资料和交叉理解统计陷阱；以上数量以本机游戏数据为依据。调研入口：[Steam 官方页面](https://store.steampowered.com/app/2868840/Slay_the_spire_2/)、[Spire Codex 提取方法](https://github.com/ptrlrd/spire-codex)。
