# GitHub 公开范围与历史整理

## 原仓库与最新版试玩包

2026-12-22 用户指定直接公开 [zym-1129/KingdomGeneral](https://github.com/zym-1129/KingdomGeneral)，保留已有历史、标签和素材。主分支原创代码等适用 [MIT](../LICENSE)，媒体和第三方内容不在许可内，详见 [NOTICE](../NOTICE.md)。先前的[独立源码候选](reference/mit-public-candidate-2026-12-22.json)只留本地。

[公开试玩包](https://github.com/zym-1129/KingdomGeneral/releases/latest)仅保留 v0.19.3 ZIP 和 SHA256 校验文件。v0.19.2 已在新包匿名验证后转为草稿，附件及标签保留，v0.16.3 保留为草稿。原 ZIP 内的许可不变。历史包含提交邮箱、个人路径及媒体，未改写。公开前对 185 个提交做了限定模式检查，未命中 7 类凭据规则。第三方媒体再分发授权范围仍未完全确认。

以下为 2026-10-22 的历史核对与候选记录。

核对日期：2026-10-22。基线为私有开发仓库`c535ff7`，游戏版本保持v0.16.3。用户已选择**公开完整Mod及所用素材，先继续核对发布范围**；无媒体源码仅保留作备用。已准备含运行素材的独立本地候选并构建验证，GitHub现有仓库仍为私有；未发布试玩草稿、未改写原有分支或标签、未替换游戏部署。

后续Steam发布：用户明确授权后，已通过官方工具将已测v0.16.3上传至[工坊条目3824434334](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)并设为公开，AI制作与非盈利声明已随介绍发布，BaseLib为必需前置。结果见[工坊记录](reference/steam-workshop-v0.16.3.json)。这不公开GitHub源码/历史，也不将此前第三方媒体范围缺项改记为已经解决。

## 完整Mod候选

[现行完整候选README](../artifacts/public-source/KingdomGeneral-full-noncommercial-candidate/README.md)与[非商业完整源码及素材ZIP](../artifacts/public-source/KingdomGeneral-full-source-v0.16.3-noncommercial-review.zip)按新许可重新准备：783文件、单提交f83e720，ZIP为94,066,118字节，SHA256为242c3d9980c23481d92cde4c64d62b0d7c4131b81c7454bdd81e89f75208ea40。216份C#、98牌正式数据、21段对白及461份运行输入保持；不导入旧MIT候选的提交。文件数、提交和ZIP哈希见[结构化审计](reference/public-preparation-2026-10-22.json)的fullCandidate及[逐文件清单](reference/public-full-candidate-files-2026-10-22.json)。

当前维护者有权许可的原创代码、脚本、测试及原创文档采用PolyForm Noncommercial License 1.0.0；本项目不用于商业盈利，适用的修改版和二次创作也不得用于商业盈利，分发须附条款与Required Notice。第三方媒体不纳入代码许可，非商业声明不代替其授权；旧版已授出的MIT权利不追溯撤销。 LICENSE为PolyForm官方1.0.0原文，Required Notice放在NOTICE。新候选分别以新许可建立独立根提交；旧MIT候选仅留在本机历史目录，不能作为现行发布输入，也不能通过修改当前文件宣称旧MIT权利已经撤销。

此前f5215e9候选实际Release构建0警告0错误。当前仅许可、署名和文档变化；逐项比较构建源码、工程、工具及461资源后承接这项证据，不声称本轮重建或游戏验收。原93MB试玩ZIP、本地部署和验收标签不改。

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

用户补充的来源已单列：大部分卡图来自原作；**6元3士兵**、**王国防空战**、**别再点羊了**是游戏画面拼接；**双英雄模式**来自FL改版游戏内截图拼接，来源署名为用户提供的贴吧账号**流辉一枪349**。其[作者宣传视频](https://www.bilibili.com/video/BV1LxNmeFE7q/)的检索正文可佐证，并给出[早期原发布贴](https://tieba.baidu.com/p/9480183972)；本次直接打开B站为412、贴吧为403，未逐条核对原帖许可。具体本机FL版本、上游贡献者和新增素材许可仍待核对。其余5张用户推测来自游戏，逐图目视区分为2张游戏/UI截图与3张漫画画面，尚未逐帧定位原版本及是否经过编辑。**天意宝石**是网上取得的图片，用户明确不记得原帖；图中有“贴吧 @皇家守卫军吧”水印，作者、URL及许可未知，水印不证明作者身份或许可。保留原件和拼接记录，不将这些材料标为原创美术；将军人物、UI及生成插画另归生成/编辑类别。

[98张卡图逐项清单](PUBLIC_CARD_ART.md)现已与实际路由核对：85张原作直接提取、4张原作画面/素材拼图、1张FL改版截图拼图、2张游戏/UI截图、3张漫画画面、2张生成插画及1张网上第三方图片。后三类来源判定保留原帖、原始版本及许可尚未独立核实的边界。

原作来源清单和非商业代码许可证不能替代原作媒体的发布许可。本次查看的[Ironhide官方条款](https://www.ironhidegames.com/policies/termsofservice)保留其内容权利，未据此找到适用于这些媒体的公开再分发授权记录。完整候选据此分别记录媒体权利范围；这不是对所有改编、引用或司法辖区作最终法律判断。

## 历史与个人信息

- 检查全部可达引用：144个提交、2,790个blob、468,096,805未压缩字节；2,082份UTF-8文本及提交元数据进行了凭据规则扫描。
- 两份历史动画ZIP分别38,325,242与41,202,793字节，其不超过2MiB的文本成员也纳入扫描。没有超过100MiB的blob；未发现本次规则的凭据匹配。
- 规则覆盖GitHub/OpenAI令牌、AWS访问密钥、私钥头、带凭据URL、字面量Bearer及部分密码/API键赋值；不包含图片OCR、二进制秘密恢复或专业熵检测，不能宣称“保证没有秘密”。结果只存类型和位置，不输出匹配原文。
- 原历史含1个非GitHub隐私邮箱；不在报告复述地址。新候选使用经GitHub账号ID核实的隐私署名，不将个人旧提交记录带入新历史。
- 完整私有历史已保存为`artifacts/private-backup/KingdomGeneral-before-public-2026-10-22.bundle`，267,971,755字节，44个引用，`git bundle verify`通过且没有外部先决提交。该备份含完整私有历史，不能放入公开源码或Release。

现有GitHub仓库只读检查：main、v0.16.3标签、1个未发布Release草稿及4件附件；Actions运行与Artifacts均为0。原有媒体已存在于私有Git历史及草稿DLL中，所以仅删除最新目录或新建一条无素材分支，并不能把整个现有仓库直接视为已清理。

## 无媒体备用源码候选

[现行无媒体README](../artifacts/public-source/KingdomGeneral-source-noncommercial-candidate/README.md)与[非商业源码ZIP](../artifacts/public-source/KingdomGeneral-public-source-v0.16.3-noncommercial-candidate.zip)同样使用新许可和独立根提交e53c0f2：319文件，ZIP为636,733字节，SHA256为3cbe2bcd9f93eb30aea3c3a2febd2a6c9217bd38d184313ceef268141b8a0932；不包含媒体及旧MIT候选历史。提交、字节数和SHA256见结构化审计candidate及[逐文件清单](reference/public-candidate-files-2026-10-22.json)。

备用副本保留216份C#、98牌全文及21段对白；461份输入须另行恢复，仅克隆不能生成完整Mod。恢复工具和工程检查保持原样，素材缺失时明确停止；原备用副本的10项源码/隔离恢复/拒绝覆盖和越界检查记录保留。本轮比较相关源码字节，并检查新许可、原始牌表及ZIP，不把旧结果冒称新增游戏测试。

旧MIT源码候选c1748b5及含素材候选f5215e9/334ca留在本机，仅为历史准备记录；现行候选不导入它们的Git历史。原始备份和已测文件保持。

## 完整公开范围的剩余核对

用户已选择完整Mod与素材公开，无媒体副本不再是默认发布方案。当前完整候选已经具备构建输入，但以下不能由本地提取成功、来源标注或免费同人身份替代：

| 范围 | 已有依据 | 仍缺的确认 |
| --- | --- | --- |
| 原作肖像、塔/技能图标、士兵/魔眼动画、VFX、语音/音效与Boss音乐 | 原安装文件、绑定、提取及SHA256记录 | 适用于跨游戏Mod、GitHub源码媒体及DLL内嵌媒体公开下载的发布依据 |
| 原作截图与漫画裁图/拼接 | 用户说明、目视核对及部分原文件绑定 | 发布依据；5张用户图片的原始版本/帧及编辑情况未完全定位 |
| FL改版截图与Flash来源图 | 用户署名“流辉一枪349”、作者视频检索正文及既有提取清单 | 本机具体版本、上游贡献者、额外第三方素材和公开条件；作者已知不代表许可已知 |
| 天意宝石网上图片 | 当前原件、哈希及可见水印 | 原帖、作者、影视/合成底图及许可；用户已不记得原帖 |
| 生成/编辑人物、插画和UI | 提示词、输入、用户认可和成品记录 | 与原作角色/参考素材相关的公开范围，不能随代码统一套用代码许可 |

已按用户要求进一步核对铁皮官网，找到二/四/六代主站Presskit可用于媒体、粉丝网站、论坛等的正面说明；六代实际Presskit另写新闻用途限定，四代包页面列宣传图、截图及展示视频等。未下载170MB/661MB官方包或逐文件匹配，尚不能把本Mod安装文件提取的精灵帧、音频和音乐直接套入这些用途。证据、适用边界与来源链接见[铁皮官网媒体说明核对](IRONHIDE_MEDIA_POLICY.md)。同人活动与宿主游戏工坊也不自动扩大该范围；这是具体用途尚未建立的记录，不是“官网没有任何媒体使用依据”或本Mod必然违法的判断。

可通过[Ironhide官方联系入口](https://www.ironhidegames.com/ContactUs)询问具体范围。以下是供用户审阅的询问草稿，**没有发送**：

> Hello Ironhide team, I am preparing an unofficial Kingdom Rush-inspired character mod for Slay the Spire 2. May I publicly distribute selected Kingdom Rush portraits, tower/skill icons, soldier and enemy sprite animations, visual effects, short voice/sound clips, a boss music track, and screenshot/comic crops used by this mod? I would like to share both a playable DLL with embedded media and the mod source with its selected media on GitHub. It would not include your game executables or complete asset archives. Original game content would be credited to Ironhide and excluded from the mod code's noncommercial license. Please let me know whether you permit this scope and any conditions or exclusions. Content from an FL modification and an unrelated online image would be reviewed separately with the relevant contributors.

项目已确定不用于商业盈利，草稿若将来获授权发送，应明确这一条件；当前尚未发送，也未建立赞助等额外安排。

如果要沿用当前仓库地址公开，需要另行规划私有档案迁移、远程历史/旧标签/草稿附件处理，并核对GitHub仍可访问的旧对象；本轮没有执行强推、删除标签、删除草稿或更改可见性。关于可见性影响，见[GitHub官方说明](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/managing-repository-settings/setting-repository-visibility)。

用户希望同时公开可玩的DLL和原作素材，当前继续核对上述发布范围；现有93MB试玩ZIP的DLL已经内嵌这些图片、动画和音频，不能把备用无媒体源码当作该安装包也不含素材。
