# 本地反编译源码阅读与编码准备

日期：2026-10-04。状态：源码调查及实现建议；尚未创建、编译或运行Mod。

设计依据：[四级塔规则](../design/2026-10-04-general-card-pool.md#41-基础建设iv级上限与专精)、[法术规则](../design/2026-10-04-spell-options.md)。本轮未修改用户提供的反编译目录或游戏安装目录。

## 1. 阅读材料与版本边界

用户提供的源码根目录为 `C:\Users\Lenovo\Desktop\sts2mod\sts2.beta`，主要代码在 `src\Core`。已定向阅读卡牌、Power、命令、Hook、战斗流程、玩家状态、牌堆及保存/同步相关实现；这不表示逐行读完全部游戏源码。

当前游戏仍为 `D:\steam\steamapps\common\Slay the Spire 2` 下的 **v0.111.0，提交41cef1ea**。重新读取其 `release_info.json`，并从实际 `sts2.dll` 用已有ILSpy核对14个类型。证据含程序集及文件SHA-256，见[本轮源码核对JSON](2026-10-04-source-audit.json)。

核对结果：14个类型中6个去除空白后的文本一致；另3个关键方法体单独核对一致：`CombatManager.SetupPlayerTurn`、`CardModel.GetResultLocationForCardPlay`、`PowerModel.SetAmount`。未找到提供目录自身的 `release_info.json`，其完整游戏版本仍未确定，不能凭文件夹名beta认定版本相同。

差异既有反编译器表现差别，也有实际流程差别。例如当前程序集有 `CombatManager.IsCurrentLiveCombat(CombatId?)`，提供源码没有；当前卡牌结算增加了对应战斗身份检查；`OnTurnEndInHandWrapper` 的逻辑也不同。不能把所有文本差异归为版本差异，也不能把提供源码当作当前游戏完整构建的准确替代品。后续继承签名和行为以目标程序集为准。

提供目录的 `sts2.csproj` 写有 `Godot.NET.Sdk/4.7.1`、`TargetFramework=net90`，`gdre_export.log` 却提示4.5.1 Mono。它们是恢复工程中的信息，不能据此确定应安装的Mod工具版本。不要将恢复工程直接当Mod项目，不编译或修改整份游戏。BaseLib、MegaDot及匹配模板的实际版本仍需核实。

## 2. 卡牌入口与能力牌去向

卡牌继承 `MegaCrit.Sts2.Core.Models.CardModel`。已核对的入口为：

```csharp
protected virtual Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay);
protected virtual void OnUpgrade();
protected virtual CardLocation GetResultLocationForCardPlay();
```

原版示例：[Barricade.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/Cards/Barricade.cs:17) 使用 `base(3, CardType.Power, CardRarity.Rare, TargetType.Self)`，`OnPlay` 调用Power命令，升级降低能量费用。`StrikeDefect` 展示了 `CanonicalVars`、`DamageVar` 和 `DamageCmd.Attack(...).FromCard(this, cardPlay)`；后续使用动态变量让中文数字与逻辑保持一致，不写死两份数值。

卡牌执行顺序为获取最终去向、生成播放次数，然后每次 `BeforeCardPlayed → OnPlay → AfterCardPlayed`，全部播放结束后再处理最终牌堆去向。`CardPlay` 有 `Player`、`Card`、`Target`、`PlayIndex`、`PlayCount`、`IsFirstInSeries`、`IsLastInSeries`。`Player` 是本次出牌者，注释明确其可能不同于之后的 `Card.Owner`。实现塔归属检查应以本次出牌身份为依据，并对回放单独决定计数规则。

默认能力牌和Dupe的结果位置是 `PileType.None`，由正常结算移出战斗；技能默认去弃牌，消耗牌去消耗堆。能力牌无需额外强制加“消耗”。出处：[CardModel.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/CardModel.cs:2085)，该方法体与当前程序集一致；整个结算方法存在上述版本/修复差异，不整体复制。

## 3. Power命令与“不可叠加”的实现约束

`PowerModel` 位于 `MegaCrit.Sts2.Core.Models`；枚举在 `MegaCrit.Sts2.Core.Entities.Powers`。已核对命令：

```csharp
Task<T?> PowerCmd.Apply<T>(PlayerChoiceContext choiceContext,
    Creature target, decimal amount, Creature? applier,
    CardModel? cardSource, bool silent = false) where T : PowerModel;

Task<int> PowerCmd.ModifyAmount(PlayerChoiceContext choiceContext,
    PowerModel power, decimal offset, Creature? applier,
    CardModel? cardSource, bool silent = false);

Task PowerCmd.Remove(PowerModel? power);
Task PowerCmd.Remove<T>(Creature creature) where T : PowerModel;
```

以上省略 `public static async` 以便阅读，实际参数和返回类型来自[PowerCmd.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Commands/PowerCmd.cs:71)，该类型文本与目标程序集一致。施加返回值可为空，战斗结束、目标不能接收Power等情况下不得继续假定施加成功。

`PowerStackType.Single` 表示不显示数量的单一状态；原版[壁垒Power](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/Powers/BarricadePower.cs:17) 使用该类型。`PowerInstanceType.None` 是默认实例策略，同ID在目标上复用；`Instanced` 和 `InstancedPerApplier` 是不同策略，不适合本次塔系唯一上限解锁。

**不要仅凭Single枚举的注释认为重复施加自动固定Amount=1。** 当前 `PowerCmd.Apply` 找到同ID已有Power后会走 `ModifyAmount`，而 `PowerModel.SetAmount` 只夹到通用数值范围。建议四种上限Power使用Single和默认实例策略，施加前通过 `Creature.HasPower<T>()` / `GetPower<T>()` 检查，仅在不存在时施加1；重复出牌只更新所选分支及正常升级。上限由Power是否存在决定为III或IV，不能用累加Amount计算成V、VI。

英雄互斥、同塔系具名Buff互斥仍需共享逻辑：原版同ID去重不阻止不同英雄/不同IV分支各自存在。替换用正常Power命令，保留塔位的稳定状态和本回合次数；避免直接操作生物内部Power列表。

## 4. 四级塔的拟定执行流程

以下是实现建议，不是已写代码。每个塔系至少区分：实际等级、是否解锁IV、所选分支、当回合行动记录。四系互相独立，归属到对应玩家的当前战斗。

能力牌的共享操作按顺序：

1. 检查所属玩家与当前战斗仍有效。
2. 保存/替换此塔系的所选分支；保证此塔系IV上限Power存在且不叠加。
3. 在新上限内提升一级：`新等级 = min(旧等级 + 1, 当前上限)`。空位0升I是本批补充建议。
4. 等级I—III继续基础效果；只有等级IV才施加/展示所选具名效果，撤下旧分支效果。
5. 保留本回合已行动与炮塔出牌计数，不因升级、替换或同名重打重置。

所有通用建设/升级牌调用同一上限检查；明确限定至III的卡牌保持自己的限制。保护条件为 `等级IV ⇒ 该塔系已解锁且存在唯一有效分支`。建议把相关变更作为一个共享操作完成，中间没有不必要的玩家选择或延迟，避免触发观察到“已IV但尚无分支”的状态。

当前尚未选定最终Power类划分。不能先把“待生效专精Power”实现成已经监听IV效果的Power，否则低级塔会提前获得IV能力。也不能将本回合次数只放在马上会被移除的旧Buff中。先用箭塔、基础建设及两种IV分支验证最小状态表达，再推广其他塔系。

## 5. 出牌触发与新建状态不响应自身

已核对 `AbstractModel` 入口：

```csharp
public virtual Task BeforeCardPlayed(CardPlay cardPlay);
public virtual Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay);
public virtual Task BeforeHandDraw(Player player,
    PlayerChoiceContext choiceContext, ICombatState combatState);
```

出处：[AbstractModel.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/AbstractModel.cs:468)，该类型与目标程序集一致。

原版[AfterimagePower](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/Powers/AfterimagePower.cs:30) 在Before记录出牌，在After取出记录，避免新施加的状态响应创建自己的那张牌。提供版本与目标版本的该算法一致，仅有反编译生成集合类型名字差别。

塔与英雄可参考此模式，在出牌前记录当时存在的状态/塔位，在出牌后确认仍有效再结算。原版后置Hook重新取得当前监听者，不能假设它自动排除新Power。多塔固定结算顺序应在共享协调逻辑中明确实现；不依赖Power添加顺序碰巧符合箭塔→兵营→法师塔→炮塔。

回合记录建议使用所属 `PlayerCombatState.TurnNumber`，它包含本人额外回合，可能不同于战斗RoundNumber；不能用全场回合数代替法术与塔的本人回合计时。

## 6. 抽牌前冷却与随机恢复

`CombatManager.SetupPlayerTurn` 的顺序已核对：重置能量→AfterEnergyReset→**BeforeHandDraw**→修改正常抽牌数→正常抽牌→**AfterPlayerTurnStart**。因此冷却减少及恢复使用BeforeHandDraw，而非名称容易误导的AfterPlayerTurnStart。出处：[提供源码](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Combat/CombatManager.cs:874)；该方法体与当前程序集一致。

恢复时可沿用原版随机插入命令：

```csharp
Task<CardPileAddResult> CardPileCmd.Add(CardModel card, PileType newPileType,
    CardPilePosition position = CardPilePosition.Bottom,
    AbstractModel? clonedBy = null, bool skipVisuals = false);
```

`PileType.Draw` 与 `CardPilePosition.Random` 组合在当前实现中用游戏 `RunState.Rng.Shuffle.NextInt(count + 1)` 选择插入位置，再调用 `CardPile.AddInternal`；没有把已有抽牌堆整体洗牌，符合保持其他牌相对顺序的规则。出处：[CardPileCmd.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Commands/CardPileCmd.cs:320)，已与目标程序集对应方法及随机插入核心代码核对。

原版 `PileType` 只有None、Draw、Hand、Discard、Exhaust、Play、Deck，`PlayerCombatState.AllPiles` 只有五个战斗牌堆。**没有可直接使用的Cooldown枚举值。** 需要检查BaseLib的扩展能力，或设计独立战斗容器及相应展示/移动适配；不擅自更改游戏枚举。

冷却牌必须保留原副本身份、升级与其他可保留状态，每张分别计时。不能创建一张新同名牌作为恢复，也不能把消耗堆直接当冷却区。`RemoveFromCombat` 还会调用 `RemoveFromState`，其并非“只暂存到另一牌区”；冷却存入、回放结束后的去向与恢复注册需要先做小范围验证。上述随机Add只核实插牌行为，不代表独立牌区生命周期已经解决。

## 7. 玩家隔离、克隆、清理和保存

`PowerModel.InitInternalData()` / `GetInternalData<T>()` 提供实例私有数据；克隆时 `DeepCloneFields` 会重新调用InitInternalData。可用于当回合记录等临时数据，但不能假定旧实例的数据在更换Power或克隆后自动保留。出处：[PowerModel.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/PowerModel.cs:512)，当前程序集具有相同逻辑。

`Player.ResetCombatState()` 创建新的PlayerCombatState；`Player.AfterCombatEnd()` 移除Power并清理战斗牌堆，战斗开始从永久牌组创建战斗副本。必须把塔、解锁、分支、次数与冷却归属到对应玩家/战斗，不能使用全局静态可变容器。出处：[Player.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Entities/Players/Player.cs:797)、[PlayerCombatState.cs](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Entities/Players/PlayerCombatState.cs:142)。

读取的 `SerializablePlayer` 主要包含永久牌组、遗物等；`NetFullCombatState.PowerState` 记录ID和Amount。不能由此声称自定义Power私有字典、待生效分支或独立冷却容器已经自动保存/同步。记录确定性状态并核对BaseLib适配及实际恢复时点，后续单独验证。出处：[同步Power状态](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Entities/Multiplayer/NetFullCombatState.cs:79)。目前没有承诺支持中途战斗存档或多人。

异步效果必须防止旧战斗的延迟工作作用到新战斗。目标v0.111.0具有 `IsCurrentLiveCombat(CombatId?)`，提供源码没有此方法；是否使用它需与最终目标版本一起确定。当前只记录此差异，不自行建立另一套战斗调度系统。

## 8. 伤害与格挡接口、尚待选择的交互

当前程序集已核对的相关命令重载包括：

```csharp
Task<IEnumerable<DamageResult>> CreatureCmd.Damage(
    PlayerChoiceContext choiceContext, Creature target,
    decimal amount, ValueProp props, Creature dealer);

Task<decimal> CreatureCmd.GainBlock(Creature creature,
    decimal amount, ValueProp props, CardPlay? cardPlay, bool fast = false);
```

常规攻击参考 `DamageCmd.Attack`；独立Power伤害与格挡可参考原版 `ValueProp.Unpowered` 用法，例如Afterimage、Panache。随机目标沿用游戏RNG，不另建 `System.Random`。

**实现前需审阅的玩法差别**：提供源码中力量、虚弱、易伤均通过 `IsPoweredAttack()` 判断，敏捷检查 `IsPoweredCardOrMonsterMoveBlock()`；`Unpowered` 会不满足这些条件。因此“塔不吃力量/虚弱，但仍吃易伤”不能仅传Unpowered就实现。参见[ValuePropExtensions](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/ValueProps/ValuePropExtensions.cs:5)与[VulnerablePower](C:/Users/Lenovo/Desktop/sts2mod/sts2.beta/src/Core/Models/Powers/VulnerablePower.cs:28)。该交互作为待决定项，不在本轮替用户改动卡牌平衡，也不硬编码1.5倍去绕开遗物等修正。

## 9. 下一次实现的最小范围与验收

先核实BaseLib/模板/引擎版本与内容注册；设计阶段不预建完整卡池基础设施。建议第一组原型只做箭塔基础建设、一个IV上限Power和两种IV分支。

对应设计的验收用例：

- 未解锁III箭塔使用建设牌：仍为III，附加效果照常结算。
- III箭塔打出IV能力：先解锁，再升IV，当场获得正确具名Buff。
- II箭塔打出IV能力：升III，基础效果保留；下一次建设升IV才激活专精。
- 低级时更换分支：只保留最新选择，达到IV时正确生效。
- IV同名/异名重打：上限仍IV，只有一份专精；行动次数不刷新。
- 只解锁箭塔：兵营上限仍III；下一场战斗不继承上限、分支或次数。

空位允许打IV牌仍为补充建议，按当前草案预期0→I；实现前确认该玩法细则即可。法术需另一个最小原型验证身份、抽牌前计时、随机插入、回放和战斗结束清理。

## 10. 实际执行与未验证范围

- 使用 `rg --files`、`rg -n`、`Get-Content -Encoding UTF8` 只读检索提供源码；未发现该目录的AGENTS.md。
- 使用已有 `ilspycmd -t MegaCrit.Sts2.Core.<类型> <游戏程序集>` 定向读取当前14个类型；进程内设置 `DOTNET_ROLL_FORWARD=Major`，没有安装工具或运行时。临时输出位于 `.work/source-readiness`，不作为Mod源码或发布内容。
- 用Python导出14个类型的哈希/文本比对及3个方法体比对，退出0。差异和版本限制已保留，未据样本推断整个工程完全兼容。
- 文档/数据验证单独记录在开发文档中。本轮没有编译Mod、打包资源、启动游戏或验证可玩性。
