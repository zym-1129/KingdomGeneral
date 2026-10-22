# 公开范围候选与历史整理结果

核对日期：2026-10-22。基线为私有开发仓库`c535ff7`，游戏版本保持v0.16.3。用户已选择**公开完整Mod及所用素材，先继续核对发布范围**；无媒体源码仅保留作备用。已准备含运行素材的独立本地候选并构建验证，GitHub现有仓库仍为私有；未发布试玩草稿、未改写原有分支或标签、未替换游戏部署。

## 完整Mod候选

[完整候选README](../artifacts/public-source/KingdomGeneral-full-candidate/README.md)与[完整源码及素材ZIP](../artifacts/public-source/KingdomGeneral-full-source-v0.16.3-review.zip)现已生成：782份文件，含当前216份逐字节一致的C#源码、正式数据、本地化、测试源码和461份实际运行输入；运行输入逐文件SHA256与原项目一致。旧历史、漫画参考档案、废弃草稿、22份未嵌入的SourceImages及游戏/依赖程序集不包含。

独立本地分支`codex/public-preparation`只有1个提交`f5215e9aff0a0eef38567e9d2848d6e0a775e9a2`，采用GitHub隐私署名，不连接远程。ZIP为94,343,154字节，CRC和782文件集合通过，SHA256为`8e83d54f02e203871dfaa55e1d68e812d293d76393230d307b6ca18096f3faa8`；逐项哈希见[完整候选清单](reference/public-full-candidate-files-2026-10-22.json)。

已从候选目录运行Build-General.ps1：461素材/98牌/21段对白前置核对通过，Release构建0警告0错误。不将新构建DLL冒充已试玩文件；它只位于候选的被忽略输出目录，没有替换本地部署或原93MB已测试玩ZIP。候选构建不等于实际游戏重新验收。

## 已整理的素材

逐文件清单见[公开准备审计](reference/public-preparation-2026-10-22.json)：路径、大小、SHA256、分组、是否属于构建运行所需文件及候选是否包含。817份文件包括483份源码资源目录文件和334份美术开发归档；其中461份为项目实际嵌入所需的资源文件。分类用于整理，不等同于逐件版权认定。

下表是全量开发素材分类；“不包含”描述无媒体备用候选。完整候选只取上述461份实际运行输入，是否包含逐文件记录在审计中的`fullCandidateIncluded`，不把817份开发档案全部装入公开候选。

| 整理类别 | 文件数 | 无媒体备用候选 |
| --- | ---: | --- |
| 原作提取物或开发参考图片/音频等 | 444 | 不包含 |
| 生成、编辑的运行时或开发美术 | 256 | 不包含 |
| 拼图、用户提供图片及混合来源图 | 31 | 不包含 |
| 来源记录与动画配置等 | 84 | 不复制私有原件；另提供461份运行输入的路径/哈希清单 |
| 旧动画草稿ZIP | 2 | 不包含 |

用户补充的来源已单列：大部分卡图来自原作；**6元3士兵**、**王国防空战**、**别再点羊了**是游戏画面拼接；**双英雄模式**来自FL改版游戏内截图拼接，具体改版版本、作者和新增素材许可尚未核对。其余5张用户推测来自游戏，逐图目视区分为2张游戏/UI截图与3张漫画画面，尚未逐帧定位原版本及是否经过编辑。**天意宝石**是网上取得的图片，用户明确不记得原帖；图中有“贴吧 @皇家守卫军吧”水印，作者、URL及许可未知，水印不证明作者身份或许可。保留原件和拼接记录，不将这些材料标为原创美术；将军人物、UI及生成插画另归生成/编辑类别。

[98张卡图逐项清单](PUBLIC_CARD_ART.md)现已与实际路由核对：85张原作直接提取、4张原作画面/素材拼图、1张FL改版截图拼图、2张游戏/UI截图、3张漫画画面、2张生成插画及1张网上第三方图片。后三类来源判定保留原帖、原始版本及许可尚未独立核实的边界。

原作来源清单和MIT代码许可证不能替代原作媒体的发布许可。本次查看的[Ironhide官方条款](https://www.ironhidegames.com/policies/termsofservice)保留其内容权利，未据此找到适用于这些媒体的公开再分发授权记录。因此候选明确分离媒体；这不是对所有改编、引用或司法辖区作最终法律判断。

## 历史与个人信息

- 检查全部可达引用：144个提交、2,790个blob、468,096,805未压缩字节；2,082份UTF-8文本及提交元数据进行了凭据规则扫描。
- 两份历史动画ZIP分别38,325,242与41,202,793字节，其不超过2MiB的文本成员也纳入扫描。没有超过100MiB的blob；未发现本次规则的凭据匹配。
- 规则覆盖GitHub/OpenAI令牌、AWS访问密钥、私钥头、带凭据URL、字面量Bearer及部分密码/API键赋值；不包含图片OCR、二进制秘密恢复或专业熵检测，不能宣称“保证没有秘密”。结果只存类型和位置，不输出匹配原文。
- 原历史含1个非GitHub隐私邮箱；不在报告复述地址。新候选使用经GitHub账号ID核实的隐私署名，不将个人旧提交记录带入新历史。
- 完整私有历史已保存为`artifacts/private-backup/KingdomGeneral-before-public-2026-10-22.bundle`，267,971,755字节，44个引用，`git bundle verify`通过且没有外部先决提交。该备份含完整私有历史，不能放入公开源码或Release。

现有GitHub仓库只读检查：main、v0.16.3标签、1个未发布Release草稿及4件附件；Actions运行与Artifacts均为0。原有媒体已存在于私有Git历史及草稿DLL中，所以仅删除最新目录或新建一条无素材分支，并不能把整个现有仓库直接视为已清理。

## 无媒体备用源码候选

- [候选README](../artifacts/public-source/KingdomGeneral-candidate-v3/README.md)
- [候选ZIP](../artifacts/public-source/KingdomGeneral-public-source-v0.16.3-candidate.zip)：645,611字节，319份文件。
- 独立本地Git仓库：`artifacts/public-source/KingdomGeneral-candidate-v3`；分支`codex/public-preparation`，只有1个提交`c1748b56db786e67bf1efe955282c63728672332`，不连接远程、不含旧标签。这是源码导入记录，不能冒称新的游戏验收版本。
- 含当前216份逐字节一致的C#源码、中文本地化、完整98牌数据与描述、测试源码、MIT及整理后的README/三份工作文档；不含媒体、原作参考图、草稿压缩包、个人主目录路径、游戏或依赖程序集。ZIP逐项哈希见[候选文件清单](reference/public-candidate-files-2026-10-22.json)。

候选ZIP的SHA256：

```text
a451fd867db49fe62ce846264296da5cc9f2e601df934d64744c5a082a7f99a3
```

候选不是安装包；**仅克隆不能生成完整可用Mod**。`asset-manifest.json`列出461份需另行准备的私有输入。恢复工具从已有本地私有项目复制并核验，不联网下载；构建脚本及项目构建目标在素材缺失时明确停止。私有素材恢复后仍被Git忽略，不会因构建混入源码提交。

10项准备检查通过：两项目录同步、缺素材失败提示、隔离目录恢复并核对全部461份素材、拒绝覆盖已修改素材、拒绝路径越界、216份C#原字节核对、98牌全文精确比较、备用候选不含媒体目录及凭据扫描探针。ZIP CRC与319文件集合另行通过。原项目没有重新构建；含素材候选另已构建，未运行Godot展示或游戏测试，现装和已测试玩ZIP保持原件。

## 完整公开范围的剩余核对

用户已选择完整Mod与素材公开，无媒体副本不再是默认发布方案。当前完整候选已经具备构建输入，但以下不能由本地提取成功、来源标注或免费同人身份替代：

| 范围 | 已有依据 | 仍缺的确认 |
| --- | --- | --- |
| 原作肖像、塔/技能图标、士兵/魔眼动画、VFX、语音/音效与Boss音乐 | 原安装文件、绑定、提取及SHA256记录 | 适用于跨游戏Mod、GitHub源码媒体及DLL内嵌媒体公开下载的发布依据 |
| 原作截图与漫画裁图/拼接 | 用户说明、目视核对及部分原文件绑定 | 发布依据；5张用户图片的原始版本/帧及编辑情况未完全定位 |
| FL改版截图与Flash来源图 | 用户说明及既有提取清单 | 具体改版版本、改编作者、是否含额外第三方素材及相关条件 |
| 天意宝石网上图片 | 当前原件、哈希及可见水印 | 原帖、作者、影视/合成底图及许可；用户已不记得原帖 |
| 生成/编辑人物、插画和UI | 提示词、输入、用户认可和成品记录 | 与原作角色/参考素材相关的公开范围，不能随代码统一声明MIT |

查看了Ironhide[同人绘画活动](https://www.ironhidegames.com/News/Details/506)、[官方条款](https://www.ironhidegames.com/policies/termsofservice)、Mega Crit[社区页面](https://www.megacrit.com/community/)和[尖塔2创意工坊](https://steamcommunity.com/app/2868840/workshop/)。这些能证明存在同人活动和宿主游戏Mod支持，本次未找到覆盖上述原作媒体跨游戏再分发的通用授权记录；不把活动展示许可扩大到所有游戏资源。此为发布证据核对，不能作为所有改编/引用的最终法律判断。

可通过[Ironhide官方联系入口](https://www.ironhidegames.com/ContactUs)询问具体范围。以下是供用户审阅的询问草稿，**没有发送**：

> Hello Ironhide team, I am preparing an unofficial Kingdom Rush-inspired character mod for Slay the Spire 2. May I publicly distribute selected Kingdom Rush portraits, tower/skill icons, soldier and enemy sprite animations, visual effects, short voice/sound clips, a boss music track, and screenshot/comic crops used by this mod? I would like to share both a playable DLL with embedded media and the mod source with its selected media on GitHub. It would not include your game executables or complete asset archives. Original game content would be credited to Ironhide and excluded from the mod code's MIT license. Please let me know whether you permit this scope and any conditions or exclusions. Content from an FL modification and an unrelated online image would be reviewed separately with the relevant contributors.

是否免费、是否接受赞助及是否仅发布二进制，可在发送前按用户最终计划补充；草稿不是对这些条件作既定承诺。

如果要沿用当前仓库地址公开，需要另行规划私有档案迁移、远程历史/旧标签/草稿附件处理，并核对GitHub仍可访问的旧对象；本轮没有执行强推、删除标签、删除草稿或更改可见性。关于可见性影响，见[GitHub官方说明](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/managing-repository-settings/setting-repository-visibility)。

用户希望同时公开可玩的DLL和原作素材，当前继续核对上述发布范围；现有93MB试玩ZIP的DLL已经内嵌这些图片、动画和音频，不能把备用无媒体源码当作该安装包也不含素材。
