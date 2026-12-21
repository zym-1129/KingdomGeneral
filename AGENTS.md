# 将军角色 Mod：开发入口

更新日期：2026-12-11（Asia/Shanghai）。2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 GitHub 私有仓库已发布 [v0.19.2 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)。 Steam 工坊原条目 3824434334 的新版元数据、文件大小及完整改动说明已回读核验；官方工具最终回执超时，主页新版介绍刷新未独立确认。

已验收基线记录（v0.16.3，仅描述当时）：v0.16.3按用户要求对齐原版闪躲翻滚：军团士兵立即10/14、延迟6/8的基础数值不变，延迟值在打出时按敏捷/脆弱/坚定不移及适用遗物锁定，Power数字与说明显示锁定值。在AfterBlockCleared以Unpowered发放，不在下回合重新应用敏捷或脆弱；融入黑暗按原版仍可修正非卡牌格挡。移除v0.16.2动态观察者及待结算CardPlay队列。30项原版对照、修订后的32/14项旧专项、46项平衡检查和全部回归通过；2026-10-22用户已验收v0.16.3，随后为工坊订阅测试明确要求删除手动部署；已按原回执核验并删除两文件及空目录，手动部署已清理，原before核对6本体/8其他Mod和完整集合保持，未改工坊下载内容，等待工坊版游戏反馈。已创建附注标签v0.16.3（a2460b2）；同源试玩ZIP已生成，93,215,788字节，CRC/实际解压/逐文件SHA256及中文说明UTF-8 BOM/CRLF均通过，五份历史ZIP保持原字节。

本文件适用于整个项目。每轮先阅读[开发与工作文档](docs/DEVELOPMENT.md)和[将军角色设计总览](docs/将军角色设计总览.md)，再按任务阅读源码。当前要求以用户最新消息、总览原条目和正式数据为准；历史记录中的“当前”“待实现”只描述当时版本，不能据此恢复旧设计。

## 优先工作守则：文档同步是任务完成条件

以下为全项目强制规则。在遵守上级指令和用户最新要求的前提下，优先于可选优化、额外功能及进入下一项任务；不得以“之后补文档”跳过。

**用户原文要求（始终适用）**：“以后每次修改内容都要将修改的内容找到这3个文档中对应的部分并修改和记载。”这里的“更新文档”始终指本AGENTS.md、docs/DEVELOPMENT.md、docs/将军角色设计总览.md三份全文。全文核查不是只改日期、页首、最近状态或自动导出的牌表；须从头至尾查找同一内容在机制摘要、完整卡牌、说明举例、素材数量、实现方法、验证、部署与待办中的全部对应位置，逐一修改原条目。无关且正确的正文保留；开发文档历史事实保留并明确其历史范围，不把旧数值混进现行设计。提交前列出本次变更→三文档具体章节/行号的核对清单；漏改任何现行对应位置就不能报告完成。

1. 每次设计、代码、素材、修复或游戏验收变更，都必须在同一任务内同步三份文档的对应正文：本文维护当前工作守则和接手状态；开发文档维护实现方法、验证证据和待办；设计总览维护用户查看的当前设计及素材清单。用户明确要求更新三份时，必须实际编辑三份文件。
2. 直接修改原章节、原条目；核对已实现内容、剩余数量、版本、部署状态和下一步。全面更新时须扫描三文档所有当前章节，逐项核对源码、正式数据、素材清单和验收证据，修正旧数量、旧占位和旧待办；只改日期、页首版本号或追加一句“已更新”，不算完成同步。设计总览不得追加修订章节替代正式条目，历史执行证据只留开发文档和Git。
3. 牌效变更同步正式JSON并导出CSV和总览标记段，回复复述修改牌的基础与升级效果供用户核对；角色、机制、遗物、药水、事件、对白及美术也同步各自原条目。卡牌正文先对照现装原版中文本地化：不写自身费用、升级说明或重复自动词条，效果分行，固定重复伤害次数用2次/3次等阿拉伯数字（现装飞剑回旋镖使用HitCount:diff()，格式仍为阿拉伯数字＋次），治疗用“回复”，能量用energyIcons，只有变化部分标绿。升级预览须分别覆盖刚升级和FinalizeUpgradeInternal后已升级副本的再预览；后者不能依赖WasJustUpgraded仍存在。GeneralUpgradePreview只在将军GetDescriptionForUpgradePreview调用期间补标与原型基础值不同的动态变量，并在Finalizer恢复，保存既有PreviewValue/EnchantedValue；图鉴None牌堆的普通刷新还须保持易伤层数、次数等IfUpgraded分支的升级色：GeneralCard.IsTextUpgradePending随OnUpgrade设置、FinalizeUpgradeInternal清除；RefreshText只在将军待完成升级的None刷新中将IfUpgradedVar显示模式选为UpgradePreview。实际手牌及其他角色不改。详细判定放机制文档。整批更新后必须用SmokeTests导出的实际基础/升级文本、模型元数据与效果代码核对正式98牌表，再运行scripts/audit_card_documents.py核对三文档原条目；不得只改页首状态或用旧摘要代替运行时结果。先合并用户手改，不为制造修改记录改动无关数据。
4. 必须先保存文件，再从磁盘回读三份文档的修改段，查看`git diff`并执行适用的一致性检查。完整卡牌须逐条精确比较基础/升级正文和全部元数据，不能用“文中包含某段文字”的宽松检查代替。当前运行`export_design_cards.py --runtime .work/card-runtime-0150.json`、`audit_card_documents.py`及`audit_project_documents.py`；证据分别记录98原条目与三份全文的章节/来源核查。计划、口头承诺、工具调用失败或仅打开文件，都不能作为更新成功的证据。没有实际差异的文件只能报告“已核对，无需改动”，不能声称“已更新”。
5. 悬浮词条按实际基础/升级效果维护：无获得/给予格挡效果的牌不显示零值BlockVar产生的格挡说明；保留真实格挡、原生自动关键词和附魔自带提示，通用士兵牌不堆入全部兵种。文档同步及上述核验完成后，才可报告任务完成、提交本轮变更或创建游戏验收标签。最终回复提供三份文件的可点击绝对路径及修改位置，说明实际改动；只有Git命令成功后才能报告提交或标签。未完成时明确说明缺项。
6. 文档维护本身只做相关检查和本地文档提交，不重复构建、部署或游戏测试，不新增游戏验收版本、不移动既有标签。游戏复测通过后的清理顺序仍按下文执行；用户明确要求保留部署时优先保留，只读核验原基线并保存验收记录，跳过Remove/cleanup。2026-10-20用户曾明确保留v0.16.0，2026-10-21已明确授权替换测试，延迟格挡现已按用户要求修正为v0.16.3；2026-10-22用户曾明确保留v0.16.3，现已明确要求删除手动部署以测试工坊订阅；该次已核验回执并完成Remove/cleanup；2026-11-02曾替换为v0.17.2测试；2026-11-03用户反馈通过并要求移除，已核验清理两文件与空目录；2026-11-13的v0.17.3及2026-11-16的v0.17.4均已获反馈通过并按各自回执清理。不能回退、移除工坊内容或删除未知内容。
7. 原作动画移植必须先追踪技能/科技/等级→实体模板→释放控制器→子弹/命中/残留控制器→动画表/图集，核实回调、图层、锚点、运动和升级是替换还是追加；Lua可读副本对照原始字节码，四代原生C++用RTTI/.pdata/RIP引用定位并锁定RVA及代码SHA256。先建立能识别缺层/错时序的失败回归，再移植控制逻辑；只接表现、不引入原作伤害或消耗玩法随机流。保留用户确认的落点和明确例外（皇家无纸花、火雨0.3秒），持续场只展示一个完整循环。先检查完整时间线/清理及截图，再构建/牌效回归/临时部署/用户反馈/退出清理/原基线核验，最后保存Git。不能用单个clip、30FPS、局部探针或语法通过替代控制器还原证据；原速优先于统一2秒，未核实部分必须标注。
8. 将军人物美术先依据关卡介绍与漫画讨论性格，再按用户指定的4/5/6代画风生成。严格区分原作明示、性格推测和Mod跨代整合；不将国王/英雄的对白、杰拉尔德穿越与王室信物移作将军本人的经历，不据作品发行顺序推算将军年龄。保留用户确认的身份介绍；露面资深统帅与现行人物、海报、头像已获认可，定稿与当前动画基准分别锁定；新候选稿不能标成定稿或已接入素材。关卡内单位必须直接参考原作英雄单位的画法；将军自身造型与原作画风分开，不准通过杰拉尔德换脸或换道具代替原创统帅。用户要求从头生成时排除失败稿；风格获认可后只按反馈局部编辑，保留认可稿与完整输入记录。关卡内单位面部按用户要求采用疏略笔画，整体轮廓、发色和装备承担辨识度，用户允许双眼不画；眼睛省略，眉线按用户最新要求参考六代杰拉尔德画两条短细棕线，避免粗黑弧线，不再把双眼可见作为验收要求，不为面部增加肖像细节。人物模型只需透明人物，不添加背景、柔光或地面影子；须检查实际Alpha，工具透明开关不等于透明验收。用户已否决v15/v16抠图并重新附图；当前人物基准固定为docs/art/general/animations/Reference/general-unit-approved.png，原样保存，不再次抠裁或用旧稿覆盖。逐帧动画按此图制作真实动作序列，不能用静图整体摇晃、缩放或变形代替。近战动作须先查看原作连续帧，明确剑手、上举和下劈路径，再逐阶段生成；动画草稿、用户验收和游戏接入分别记状态。角色动画接入必须研究现装NCreature/CreateVisuals/TriggerAnim/AttackCommand与BaseLib真实死亡、复活适配，不能只改贴图路径；检查低血量阈值、完整帧序、命中延迟、快速模式、死亡末帧、复活回待机及退出订阅清理，独立探针不能冒称游戏验收。

9. 遗物/药水美术先核对逐件原作文本、漫画及相关人物的游戏内单位/部件；记录精确来源、完整提示词、输入顺序和SHA256，实际检查Alpha及小图辨识度。原作实物造型与Mod瓶型/摆放改编分开，候选、用户认可、运行时接入分别计数。四代马利克百科ENEMY_MALIK_ENCYC_DESCRIPTION已明确Hammer of Ages，远古战锤以四代实际持械图为主；不能再以缺少证据否定此关系，也不据此断定一/六代所有马利克锤子是同一神器。未获确认不覆盖既有占位，不把生成图片写成原作直接提取物。

10. 现行项目许可为PolyForm Noncommercial 1.0.0；README、NOTICE、贡献约定、发布说明、导出脚本、现行公开候选及私有草稿配套许可须同步，不再生成当前MIT声明；历史许可事实保留且不追溯撤销。公开准备须区分完整私有开发仓与公开候选：媒体、参考图、旧稿、个人路径和旧历史按docs/PUBLIC_PREPARATION.md逐项核对，不能只删最新目录后就把旧仓改为公开。原验收标签、已测ZIP及部署保持；公开源码快照不是新的游戏验收版本。用户现已选择完整Mod与素材公开，先核对范围；含461份运行输入的完整候选只在本地准备，源码-only副本仅作备用。候选构建成功不等于游戏验收，来源记录不等于再分发许可。公开路径由用户选择后执行，不擅自强推、删旧标签或发布内嵌媒体的试玩草稿。现已明确授权Steam工坊上传；必须保留AI制作、非盈利及素材来源声明，保存条目ID并验证返回，不代替用户确认Steam协议，不将工坊授权扩大为GitHub公开。

11. beta适配必须先核对release_info、Steam Build及BaseLib实际清单/助手，再对当前程序集编译并实装全部Harmony目标，不能仅消除编译错误。分别核对普通、极速、恐惧、随机/轮换和联机读档的选角入口及title/shortTitle，普通选角通过不能代替其他模式。检查死亡、群体伤害、士兵独立格挡与显示、选择队列、事件和选角；旧反编译不能作为新版依据。验收包、旧ZIP及标签保持；本地回归、原生探针和用户游戏反馈分别记录，不以兼容助手或其他Mod代替自身迁移。 卡图验证须同时覆盖CardModel.Portrait和BigPortrait，再走原生NCard.SetPortraitTexture；列表显示正常不能代替详情入口。

12. 多语言本地化：正式设计仍以简体牌表为准，运行时zhs/zht/eng各12份JSON，共36表；只翻译显示文字，不改变ID、费用、数值、枚举、原作音频或玩法。原作卡名及Power名须查六代英文原件的实际键；保留拼写与大小写，只允许记录过的去技能等级、截取物品名或单复数改编，不能将Mod自创名冒称原作原名。出处见docs/localization/english-name-sources.json，原件只读核验用audit_english_name_sources.py。英文效果参考现装尖塔Deal/Gain/Apply/ALL enemies等格式，保留diff()/IfUpgraded、能量图标和自动关键词；英文语法可使用原生plural格式器，但只允许现有变量的纯文字单复数分支。GeneralLocalization按目标语言选择文本；未翻译语言仍回退zhs。BaseLib启动注册后缓存三套不可变模型词条，LocManager.SetLanguageInternal原生回调前注入；对白按LoadTable路径语言选择。悬浮判词仅将繁体/英语术语及兵种单复数映射回源规则，英语按整词最长匹配、一次替换，不改可见文字或战斗状态。语言切换只移除本Mod七种关键词及自有药水的已格式化悬浮缓存，不清其他角色/Mod缓存。未来修改正文须同步三语对应原条目，运行audit_localizations.py、实际基础/升级/完成升级再预览与悬浮回归。

13. **每版必须交付试玩包。** 用户要求以后更新版本都要更新试玩包，并在 GitHub 仓库写明下载与安装方法。每个已验收版本复用该版已测 DLL 和清单，从验收标签及哈希核对同源，生成单独的试玩 ZIP 与 SHA256。同步 README 下载入口、适配版本、BaseLib 前置、Release 正文及包内安装说明；把 ZIP 与校验文件上传至该版 GitHub Release 的 Assets，回读标签、附件状态、大小、摘要及下载地址后才算发布完成。保留旧标签和旧包，不用源码 ZIP 代替。私有仓库保持私有；对外公开仍需另行授权。

## 当前内容与入口

- 目标：《杀戮尖塔2》新增可选角色“将军”，即《王国保卫战》关卡简介对玩家指挥官的称呼。取材已扩展到本机1—6代；将军不是杰拉尔德等某位具体英雄。使用中文交流与说明。
- 98种卡牌均已接入效果：87常规＋4基础＋5多人＋2先古，无空效果占位牌。常规20普通/39罕见/28稀有，32攻击/32技能/23能力；全目录33攻击/40技能/25能力。卡图占位与效果占位必须分开表述。
- 已实现18种英雄Power（17常规英雄＋先古杰拉尔德）、四基础塔、12种IV塔分支、8种士兵、10张冷却法术、流血/灼伤/诅咒、六件遗物、三种药水、21段57句对白、两个专属事件与三种事件敌人模型。
- 起始75生命、99金币，4打击＋4防御＋建设阵地＋杰拉尔德，共10张牌；初始遗物为艾纳妮之泪。75已用于代码，但未定为最终平衡值。
- [总览](docs/将军角色设计总览.md)是用户查看设计的唯一主入口；[JSON](docs/design/general-cards.json)为正式结构化数据，[CSV](docs/design/general-cards.csv)为卡牌导出。JSON的soldiers记录9种设计，黑暗骑士未启用、不计当前8种实体；基础兵种的候选附加特性和沙躯未实装。
- [开发文档](docs/DEVELOPMENT.md)保存技术流程、当前待办和历史执行证据；AGENTS不再复制逐版本工作流水，总览不追加设计修订章节。
- [90秒宣传片分镜](docs/TRAILER_STORYBOARD.md)已完成首稿，参考铁皮五代商店预告和六代实机片；录制待补。实机展示已发布内容，第一幕至第三幕的专属地图设计不作已上线卖点。未剪成片、未发布。
- 将军专属地图取材自一代主线和支线。第一幕利尼维亚，第二幕雪山，第三幕按瓦拉杜勒、黑暗之塔、万魔殿推进。单人冒险是首轮目标。第一幕 23 种直接登场单位和两种衍生单位已有尖塔面板，原 8 种生命与伤害均已上调，进阶 8／9 分档。关底按毁灭者、金并（原版简中金井）、古拉克准备，三套均有Boss编队草案。第一幕另有3套入门、9套常规、3套首测精英及1套候补，共18套首轮＋1套候补；[逐回合编队压力](docs/将军角色设计总览.md#第一幕遭遇编队)已列A0/A9，下轮由用户定案后再排地图。已查近战、远程、治疗、产卵与下马来源，石像鬼飞行、金并范围攻击按原版动画表辨别。设计见[第一幕利尼维亚敌人](docs/将军角色设计总览.md#第一幕利尼维亚敌人)，原作证据与接入边界见[开发文档](docs/DEVELOPMENT.md#专属地图设计准备)。三幕仍为设计准备，与v0.19.1已实现内容分别统计。
- [原版卡池统计](docs/reference/sts2-v0.111.0-card-pools.md)保留最初故障机器人80张基准，不能改成将军当前88张，也不能将卡池比例当作奖励概率。

## 环境与源码边界

- v0.19.2 已适配 v0.115.0 public-beta（5b7e59a8，Steam Build 27301894），实际测试 BaseLib 3.4.9 和兼容助手 0.0.0；清单仍要求 BaseLib ≥3.4.8，未用 3.4.8 单独实测本版。 新版 GetDamageResults 末参由 CardPlay 改为 DamagePreviewTiming。将军仍只在原生计算中替换一次士兵格挡归属读取。承伤、咏剑士整次代挡及两种致命保护按新钩子保留，伤害预览可计算格挡与免死结果，但不登记待扣格挡或触发免死。直接击打士兵不复用此前预览留下的重定向标记。

- 工作目录：`C:/Users/Lenovo/Desktop/codex/sts2王国保卫战将军mod`；项目：`src/KingdomGeneral/KingdomGeneral.csproj`；C#/.NET9，Mod ID为KingdomGeneral。角色运行时Entry由Id生成，当前为KINGDOMGENERAL-GENERAL，不硬编码裸GENERAL作本地化键。
- 已核对环境：2026-11-25游戏`D:/steam/steamapps/common/Slay the Spire 2`为v0.114.0/a7b9a9c0/public-beta/Build26909018；BaseLib3.4.8及BaseLibCompatibilityHelper0.0.0位于`D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib`，5文件保持。v0.113.1/d09d48e5/Build26660232是v0.17.8历史已测环境，v0.113.0和v0.111.0分别为更早验收环境。v0.17.9最低游戏0.114.0，不宣称兼容旧版；准确API以现装DLL为准。
- v0.114.0历史迁移：CreatureCmd将伤害分为GetDamageResults纯计算与ApplyDamageResults应用；GeneralSoldierDamagePatches改接8参数GetDamageResults，只替换其中唯一PetOwner格挡归属读取，保留真实归属、奥斯蒂及全部原生伤害钩子。GeneralSoldier.ModifyHpLostAfterOsty只在target为本士兵时重置待扣格挡，避免随后计算主人溢出结果时清空。实际扣格挡仍在AfterModifyingHpLostAfterOsty，伤害预览不扣生命/格挡。按当前DLL重编译UpgradeInternal(bool silent=false)、DamageBlockInternal(...,bool dryRun=false)调用；测试反射传false，LoseHpInternal移除旧ValueProp参数。炮塔穿透仍用原生Damage入口，不重写总伤害流程。

- v0.113系列适配（历史迁移、其余规则沿用）：死亡回调AfterDeath增加CardModel? source；炮塔穿透沿用CreatureCmd.Damage的IEnumerable<DamageTargetData>＋ModifyDamageHookType入口；士兵独立格挡在v0.114已迁至GetDamageResults，仍只替换唯一PetOwner格挡归属读取；士兵显示改接SetIsInteractableInternal，重排使用SetIsInteractable(true, true)。建筑大师的BranchingPlayerChoiceContext改为三参数，从原上下文继承GameActionType，每位队友仍独立排队。魔眼事件直接覆盖原生ScenePath，不再覆盖BaseLib已废弃的CustomScenePath。选角海报分别接收新版SelectCharacter的按钮参数、DoRandomCharacterChange的实际玩家及联机读档入口；随机背景在原生首次等待前替换，保持将军以外角色的流程。 模式选角修复：v0.17.4沿用已认可v03海报与头像，不生成新图。GeneralSelectionPoster共六个入口：普通SelectCharacter／DoRandomCharacterChange、联机AfterMultiplayerStarted、极速NBlitzScreen.SelectCharacter／DoRandomCharacterChange、恐惧NDreadScreen.SetSelectedCharacterVisuals。恐惧按临时显示覆盖→当前轮换角色→传入角色解析真实画面，保持原生名称横幅、灰度层及轮换/大厅流程；其背景未命名，使用不要求名称的替换。characters新增shortTitle=将军，由BaseLib原生模型本地化注册；极速沿用已有title=将军，不覆盖其他角色或原生模式标题。
- BaseLib关联：正式直接前置为BaseLib≥3.4.8；该版本自己的BaseLibCompatibilityHelper也必须完整安装，保留BaseLib的DLL/PCK/JSON及助手DLL/JSON共5个文件。助手属于BaseLib的依赖，不内嵌、不复制进将军包；不新增RitsuLib或CrossVersionCompat依赖，也不靠它们修复将军。依据现装清单与[BaseLib v3.4.8官方说明](https://github.com/Alchyr/BaseLib-StS2/releases/tag/v3.4.8)。
- v0.17.4适配验证（沿用该轮证据）：在v0.113.1／BaseLib3.4.8完整SmokeTests通过：98牌196份实际正文、98份升级预览、888项悬浮、16项联机选塔、89项士兵反伤、112项蜂房、162项角色动画、30项延迟格挡均保留。新增16项模式选角回归执行实际Harmony屏幕包装器（仅拦截原生绘制/大厅主体及最终纹理请求）和原生恐惧名称方法；海报检查由7项增至10项，安装全部六处后缀。独立引擎按现装极速/恐惧AnimatedBg变换在1280×720、1024×768共4组核对原图、铺满、父变换与鼠标穿透；不代表完整选角画面或真实轮换/联机验收。v0.17.3的40条资源、8张UI、84战斗帧及24非战斗帧原生检查保留为前版证据；2026-11-16用户确认本轮包测试无问题，本地部署已清理；包级反馈与上述局部探针分别记录，不外推完整联机/轮换组合。
- 用户提供的sts2.beta与BaseLib3.4.5反编译仅作参考，准确API以现装DLL为准。[源码准备记录](docs/reference/2026-10-04-source-readiness.md)是历史调查。不得套用一代Java API。
- 优先原版生命周期、命令、选择、随机流与存档机制；补丁只填实际缺口。战斗状态按玩家和战斗隔离，不用静态可变字段保存塔、士兵或冷却。
- 当前包仅DLL＋清单，has_pck=false；英雄/科技/技能法术/基础及四级塔百科PNG、8士兵/三事件敌人及99组战斗特效PNG动画图集和帧配置、塔Buff建造图标与英雄/基础及四级塔建造/法术/塔技能升级/英雄技能释放Ogg及闪电WAV、将军选角海报PNG及7套84帧角色动画图集/帧配置及8张GeneralUI原生PNG、4张机制Power图标、4张联机手势及2套24帧非战斗图集/配置、27张遗物/药水原生尺寸PNG及配置、2张事件插画PNG及来源配置内嵌DLL。不得重打包或修改游戏PCK、本体程序集、其他Mod、玩家存档。
- 六代原作参考档案固定在`C:/Users/Lenovo/Desktop/王国保卫战反编译文件/王国保卫战1`至`王国保卫战6`。主要交付图片、动画配置和原始音频：2948 PNG、1476 DDS、5621 Ogg/57 MP3，EXO3明文表934份及XML plist2256份；DDS另转PNG，动画保留图集与配置，尚未逐帧裁切或转GIF。先查根README及各代素材导航/媒体索引，再查提取清单与处理报告。Lua可读副本仅辅助查资源绑定，严格/不完整/失败分开，语法通过不等于语义完全还原；4代原生C++程序未恢复完整源码。批量脚本为scripts/export_kingdom_rush_reference.py，归档和外部工具放桌面/.work，不纳入Mod包或Git，不执行导出Lua、不反向覆盖安装文件；原档案建立时已核对六代整个安装目录SHA256与文件集合一致，18773份原件及衍生文件哈希通过；浏览导航已生成；当前基础塔百科卡图另按原安装包精确提取并独立核验。

## 必须保持的机制规则

- Power悬停预览须显式传入牌效实际参数：原生PowerModel的原型GetDumbHoverTip默认Amount为1；百分比/伤害等非层数参数不能省略。背负宿命之人通过HealPercent为卡牌悬停传入50/70，实际Power继续读取自身Amount；不以通用1层预览替代具体牌效。47种Power的原型/实例说明检查与行为回归证据见docs/reference/power-audit-v0.17.8.json。用户已确认按说明修正：诅咒40%也增强箭塔的普通、穿透及分支群伤，与易伤乘算；建筑大师持续增伤覆盖本人全部士兵每段伤害，头顶意图同步。直接失血、状态层数及月铸附伤不变。85项真实命令检查见docs/reference/power-scope-v0.17.8.json。

- 卡牌悬浮词条：GeneralCardHoverTips仅合并将军牌的原生HoverTips，按当前基础/升级正文补齐力量、敏捷、活力、易伤、虚弱、中毒、流血、灼伤、诅咒、击晕、法术/冷却、英雄及四塔说明，保留已有具名英雄和分支介绍并按Id去重。没有获得或给予格挡效果的牌移除零值BlockVar引起的自动格挡说明；无视/检查格挡不算获得格挡。真实自身、队友或士兵格挡仍保留说明，附魔/负面附魔明确提供的格挡词条保留。不修改GainsBlock、附魔资格、牌效、费用、正文、关键词或原版角色。

- 士兵悬浮词条：8种已启用兵种在相关卡牌及实体悬停中都有介绍，记录基础生命/每段攻击及已实现特性；实体另显示当前生命，当前伤害仍看头顶意图，不预选随机敌人。通用士兵牌只显示召集共用规则，具名召集牌显示实际兵种；6元3士兵基础/升级分别介绍民兵/步兵，圣骑士不误匹配为骑士，黑暗骑士仍未启用。民兵3/1、步兵4/2、骑士5/3、沙漠勇士4/1、圣骑士8/3、蛮族6/4、咏剑士6/2×2、守墓石像鬼5/2及特殊能力不变。

### 英雄、伤害归属与音画

- 联机宝箱手势：新增指向、石头、布、剪刀4张422×1200透明PNG，沿用原生NHandImage指向锚点(163,10)、猜拳锚点(197,600)、玩家旋转及交互。将军银甲/金边/蓝袖/棕手套造型；剪刀按用户反馈改为手背朝观者。GeneralHandAssets仅替换将军四个原生纹理getter，路径纳入GeneralUIAssets既有资源归属/预加载绕开；不修改其他角色。母版与格式参考在docs/art/general/hands，导出参数/哈希及脚本可重建；初次生成逐字提示词未找回，已明确记录，不冒称完整提示词。17项资源/真实getter检查和独立引擎PNG加载截图通过；实际宝箱位置、四人旋转与猜拳反馈待游戏验证。

- 联合阵线为3→2费能力：每打出一张带防御塔词条的牌，完成自身效果后让本人对应塔额外行动1次；多层逐层触发。四张普通建造牌和12张IV牌按所属塔系；建设阵地按实际选择，建筑大师仅施法者自己的选塔触发本人联合阵线，队友没有打牌，不触发队友的联合阵线。固定塔系牌即使已满级仍可触发；未建塔、无有效目标按既有Act规则处理。额外行动推进四级行动计数，不推进回合计时；不由药水、遗物、自然塔行动或额外行动递归触发，不再奖励四塔行动后的能量/抽牌。

- 建筑大师保留原牌效与费用。每位受益玩家使用独立BranchingPlayerChoiceContext/异步任务，选择者和行动队列归属一致；在出牌时捕获原战斗，选择恢复后用玩家所属战斗校验，不依赖能力牌已离开PlayPile后的CombatState。原生分支上下文只能切换一次受益队列，不能跨全部队友复用。四玩家及本地身份1—4、延迟选择后牌离区16项回归通过；尚待真实双客户端联机验证。

- 艾瑞莉雅现行效果（v0.19.2沿用v0.17.8）：1费攻击，造成9/12点伤害，切换英雄；每回合首次打出攻击牌后，对所有敌人造成12点伤害。被动仍每回合仅一次，切换不刷新当回合额度，自伤状态/诅咒不触发。

- v0.16.0：天十统计本人本回合所有完成的牌，第3张后+1力量/+1敏捷，创建其自身的出牌不触发；维兹南法术与法师塔共用每回合首次额度，最低生命敌人失去13、击杀回1能量；马格纳斯首次法术全体18，艾瑞丹箭塔+4，阿什比特首次攻击全体3灼伤。即时数值及本轮22牌改动以总览原卡条目为准。

- 将军人物取材已完成本机六代175条关卡介绍及71套漫画定义的文本/静态图像检查，来源与边界见[剧情证据](docs/reference/general-character-story-evidence.json)。462为漫画相关本地化键数，含别名和UI，不是独立对白句数。用户已选择露面的资深统帅；v01单人全身初稿使用银灰甲、蓝披风、两鬓微白和卷轴/指挥手势，采用内置image_gen并参考4/5/6代漫画，图像/完整提示词/参考/SHA256存于docs/art/general。人物形象已获用户认可，作为剧情立绘/海报参考，游戏内单位另做。选角海报按五代加载画面分层布阵，将军在杰拉尔德/迪纳斯/维兹南前方，三类盟军迎战魔眼；v03修正维兹南仅双绿眼、将军凝重表情与五指、迪纳斯直刃长剑，记录见docs/art/general/poster-sources.json及poster-iterations.json。用户已确认海报v03作为选角定稿，SHA256锁定d87a060bc2fbec74827d1749612f47a9d086bf50231495bb8f2b006036ff48ba。GeneralSelectionPoster覆盖普通、极速、恐惧及联机读档共六处入口后仅替换将军背景，TextureRect等比居中覆盖/忽略鼠标，CustomCharacterSelectBg仍保留可预加载原生场景作为失败后备；战斗角色已在v0.13.36另行接入，其他3视觉接口仍占位。海报现为10项资源/六处补丁检查，另有16项模式路由/名称回归及4组引擎布局；早期7项随v0.13.36包获用户整体反馈，全部宽高比/随机选角/联机读档不据此视为专项验收。

- 将军关卡内单位：用户重新附图为唯一人物基准，SHA256 ee31f81f2720e32c21ed1fdfae9646aeac78f404c6c0f9f2f63303c8661e92ee，原样保留；旧v15/v16抠图和攻击v01仅存历史。攻击v02已获认可并授权接入七套动画。General.CreateCustomVisuals通过BaseLib创建NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，7透明图集/84帧内嵌DLL，逐帧像素与认可导出一致；统一640×512、脚底(320,464)、显示0.9倍。Attack0.30秒对应第7帧，Cast/PowerUp0.25秒对应第5帧，DeathAnimTime1.20秒；Fast模式攻击/施法2倍速与原生半程等待同步。生命≤25%低血量待机，当前生命/最大生命事件及动作完成时更新；受击可打断动作，同名重播从帧0开始，死亡保持末帧，原生胜利事件转放松。复活显式保留原生0.2秒淡出→待机→0.2秒淡入，Priority.First避开BaseLib3.4.7缺失revive片段仍判已处理的问题。保留原生血条、意图、伤害跳字、选中区域、FormVfx及死亡取消/清理；仅资源缓存为静态，播放附着各自节点，退出解除HP订阅，不新增随机流或存档字段。技能/能力仅每次首次结算在原BeforeCardPlayed后施法，状态/诅咒不强制播放。162项专项及84帧原生播放通过，v0.13.36用户游戏反馈通过且临时包已核验清理；角色剩余3个视觉接口待替换。

- 非战斗人物动画：用户认可商店查看卷轴/火堆坐下取暖2套24帧并明确授权接入部署，v0.13.39导出2透明图集内嵌DLL，商店6FPS/2秒、火堆2.4FPS/5秒原帧循环，人物原PNG/84帧保持。GeneralNonCombatAnimations克隆原生NMerchantCharacter/NRestSiteCharacter场景，仅移除人物Spine并添加AnimatedSprite2D，保留原生C#根节点、选中框、Hitbox、气泡和房间火焰；按全部帧实际范围适配交互框。商店Ready/Play仅标记将军节点走新动画，游戏结束die复用既有死亡12帧；火堆Ready保留原逻辑、后缀播放对应三幕别名，FlipX后缀同步人物和原生UI。只缓存不可变SpriteFrames/PackedScene，播放状态各自节点；独立虚拟路径通过既有AssetCache唯一入口绕开释放/线程预加载；v0.13.40必须在Entry.Initialize中PrepareScenes提前构建两PackedScene并TakeOverPath发布，不能只等AssetCache第一次读取才注册。其他Mod的全局角色工厂可能先直接ResourceLoader.Exists/Load校验，不会经过我们的AssetCache补丁；已用现装RitsuLib源码及用户日志核实该回退路径，修复仅在将军实现，正式依赖仍BaseLib。BaseLib对已是目标类型的节点不会再转换，不新增存档或随机流。商店显示0.9倍；火堆人物1.4倍、脚底(60,240)，继续原生根0.760006尺度；尺寸位置已获本轮用户反馈通过。44项源码/真实补丁/资源专项及24帧原生打包播放/镜像/清理通过，另有直接Exists→Load红绿回归；商店与火堆.40均已获用户反馈通过，不冒称全部真实房间验收；角色待补由9减至7。来源、用户确认、提示词及原生接口/单段Spine研究证据在docs/art/general/noncombat。 2026-11-16只读核查极速商店：NBlitzMerchantRoom._Ready调用NMerchantRoom._Ready，后者AfterRoomIsLoaded仍读取本人Character.MerchantAnimPath；BaseLib将其映射至将军CustomMerchantAnimPath，因此现有查看卷轴relaxed_loop（12帧、6FPS、2秒循环）已覆盖该入口，无需另一个极速专属片段。顶部NBlitzTopBarMap只画地图点/路径，不加载角色模型；NBlitzMerchantVfx属于商人特效。此结论来自现装代码及已测DLL内嵌资源核对，尚无本轮进入极速商店的专门画面验收；未改代码、构建或部署。 证据见docs/reference/blitz-merchant-animation-audit.json。

- 将军头像：选角竖幅和百科透明小头像v01已获用户“这两个可以”确认，位于docs/art/general/avatars。保留原将军画风，仅借现装尖塔头像的构图/裁切/Alpha格式：选角源132×195，百科/顶部源88×88，实际高分辨率成品1032×1524/1254×1254，均原样锁定哈希。格式源6图、场景绑定、完整提示词及生成输入角色见sources.json/References/sources.json/generation-v01.json；禁止把格式参考当尖塔画风参考，禁止自行重画定稿。已导出原生尺寸并接入v0.13.37的选角/百科/顶部接口，灰度锁定头像和白色轮廓同源派生；v0.13.38获用户包级反馈，余3个视觉接口待补。

- 头像与能量UI：5项定稿均已获用户明确确认并接入v0.13.37。选角132×195、小头像88×88、HUD256×256（显示128×128）、正文24×24、费用74×74；派生锁定灰度/小头像白轮廓/透明层，共8PNG内嵌DLL。GeneralUIAssets通过TakeOverPath注册专属缓存，精确绕开AssetCache的释放/线程预载；原生选角CompressedTexture2D入口仅在5方法6调用点适配Texture2D，其余角色照旧。BaseLib CustomIcon/CustomEnergyCounter及自有卡池前缀分别接小头像、大槽、正文、费用；大槽不画数字，沿用原生Label。正文通过energyIcons格式化，1—4重复图标、≥5数字加图标；再来一波升级仅新增一枚图标标绿，正式数据保留可读文字，生成目录输出原生格式。5母版/8导出SHA256可复核；真实补丁、198描述/99预览及独立引擎检查通过，随v0.13.38获用户包级反馈。17角色接口余3项（地图、轨迹/转场），不得把本地探针说成游戏验收。


- 自创机制图标（当前4张）：法术冷却沙漏v01与双英雄模式v02（四代圣骑士＋六代黑暗屠杀者）均已获用户明确确认并接入v0.13.38。docs/art/general/power-icons原样锁定四张现行1254×1254 RGBA及完整提示词/原作人物和技能参考/SHA256，旧骑士＋法师v01仅留历史。import_mechanism_power_icons.py导出4张256×256透明PNG，内嵌Assets/MechanismPowerIcons；GeneralMechanismPowerIcons仅按GeneralCooldownPower/GeneralDualHeroPower/GeneralUnitedFrontPower/GeneralCursePower路由缓存不可变纹理，接入GeneralHeroPortraits既有Icon/BigIcon和唯一NPower.Reload小图/闪光入口，无新Reload补丁。65项真实模型、内嵌哈希、mutable、血条/闪光/HoverTip与其他Power隔离检查及原生6处小大图显示通过；v0.13.38获用户包级反馈并核验清理。卡图、冷却数值/计数、双英雄换位与音效不改；非英雄38用途已接、2待补（流血/灼伤）。五项UI保留于新包，旧v0.13.37包未获验收且已核验清理，不补造验收标签。 联合阵线图标使用用户2026-11-01附图确认的v04：绿色死灵法师与紫金奥术法师双人半身，五代奥术法师单位图为人物参考；黄色为衣领/衣服镶边，无胡须，脸部省略眼鼻嘴细节。1254×1254透明母版和完整末次提示词/输入顺序/哈希保存在docs/art/general/power-icons；导出256×256透明PNG并加入GeneralMechanismPowerIcons第三条白名单，沿用唯一NPower.Reload小图/闪光及大图/HoverTip入口。三种原创机制图标共72项模型/资源/路由检查通过；本图随v0.17.2获用户本轮包级反馈通过，完整联机/读档组合另行验证。 诅咒图标v01已获用户确认并授权接入：金橙晶核＋魔法师折线符文，少量紫色咒纹为Mod美术改编，参考一代魔法师及已认可金色宝石。1254×1254 RGBA母版SHA256 b98cdb0a402048b382feaf843d0475065e8b8da9b1b61fc7520be83c60664dbe原样锁定；完整提示词、有序参考及哈希见docs/art/general/power-icons/generation-curse-v01.json。整图导出256×256透明Curse.png，GeneralCursePower复用GeneralMechanismPowerIcons及唯一NPower.Reload入口，同源覆盖Buff小图、闪光、悬停大图。共4张原创机制图标、80项模型/资源/路由检查；独立引擎4图×32/64/128共12规格已目视核对，游戏显示随v0.17.2用户本轮包级反馈通过。诅咒40%增伤、4失血与叠加持续时间不变。

- 生成卡图时先查看原作人物及尖塔二卡图，区分人物参考与风格参考，不靠文字猜造型或强加持械方式。用户指定定稿后按清单SHA256锁定；基础/升级共用，不继续替换用户已确认的图。完整提示词与生成/提取来源分别归档。

- 打击/防御新增2张imagegen原创卡图：人物以四代圣骑士及六代enemy_dark_slayer（本机译名黑暗屠夫）为参考，不用一代造型，也不将六代蓝金守卫骑士当圣骑士。风格直接参考现装尖塔二打击、防御、重锤的卡图，采用简洁色块、硬边明暗和动作轮廓；打击表现左侧黑暗屠杀者单手劈中右侧圣骑士盾牌，两人大小相近，防御表现银白圣骑士举盾接刀。用户已认可防御并附图确认打击定稿，逐像素核对打击与用户附图一致，保留两张定稿；基础/升级共用，不改变牌效。SupplementalPortraits现为14张（此前12张＋本轮2张原创图）；98张目录牌均有指定插画，Beta和打击/防御借图均为0。GeneralStrike/GeneralDefend移除铁甲战士CustomPortraitPath覆盖，复用GeneralCard→GeneralSupplementalPortraits及唯一FitPortrait/不透明底层。extract_basic_card_references.py --check只读核对四/六代人物图集和三张尖塔二PCK卡图；参考输入、完整提示词、成品尺寸/SHA256记入来源清单。SourceImages仅开发归档，不内嵌DLL；原创图只验证保留成品，不冒称原作提取图或可确定性重建。

- 本轮补齐8张Beta卡图：再来一波！、双英雄模式、为了王国！、联合阵线分别原样复制下载目录再来一波.png、双英雄模式.png、为了王国.png、联合阵线.png；6元3士兵将同名1/2原作截图左右拼接，别再点羊了将同名1/2截图上下拼接；建设阵地使用一代弓兵/兵营/法师/炮塔四张I级完整百科演示图组成四宫格；启动资金使用二代《前线》商店金币袋彩色图标。金币袋严格按iap_data.shop_data.coins.item_idx=6→ShopItemView的inaps_Icons_%04i和本地INAPP_NAME_0006核对，裁切完整inaps_Icons_0006，不用空白boardDrawings或顶部金币计数图。三组成品由imagegen组合，归档原件与成品哈希，不冒称逐字节重建；4张下载直用PNG保持字节不变。用户补充双英雄模式为FL改版（用户署名贴吧“流辉一枪349”）截图拼接、别再点羊了为游戏截图拼接；其余5张（再来一波！、为了王国！、联合阵线、我的！、你能走到这里很了不起）用户推测为游戏图片，已目视分为2张游戏/UI截图与3张漫画画面，原始版本、帧绑定及是否二次改编未独立匹配。本轮扩展既有SupplementalPortraits/sources.json至12牌，GeneralSupplementalPortraits按稳定DesignId自动路由，基础/升级共用，继续唯一FitPortrait/防透蓝底层；无新增布局补丁，不改牌效、Power图标或声音。建设阵地复用BasicTowerPortraits已核对的4张I级来源，import_supplemental_portraits.py --check复查下载原件/原作商店绑定与裁图、成品尺寸/哈希；SourceImages仅作开发归档，不内嵌DLL。259项补充图、423项布局及既有回归通过；后续v0.13.22卡图包已获用户反馈，保留逐图/遮罩专项边界。已导入用户图片若原目录文件被移走，只可退回已入清单且SHA256一致的归档原件。

- 四张补充卡图：王国防空战为原作画面拼接，使用腐化云鹰（五代enemy_small_stalker）、火箭骑兵（一代enemy_rocketeer）、粉尘飞蛾（五代enemy_dust_cryptid）的完整百科演示图横向拼接，重复写出的火箭骑兵按一种处理。五代严格沿EncyclopediaRoomView.show_detail→GD.notifications[template_name].image定位0024/0042，不用列表位置15/42或info.enc_icon38/47猜大图；一代按敌人列表21及原格式定位0021。三张原始裁图与名称/UI/绑定/图集哈希保存在SupplementalPortraits/SourceImages及sources.json；拼图由imagegen组合，保留三幅场景，属于加工成品，不冒称与原图逐字节一致。天意宝石使用桌面天意宝石.jpg，解码为PNG且RGB像素一致；用户已补充该图片来自网上且不记得原帖，原作者、原始链接及再分发许可未知，不将其归为原创或原作提取图；你能走到这里很了不起、我的！分别原样复制桌面同名PNG，保留画面和文字。桌面原件与原作安装文件不修改。GeneralSupplementalPortraits按4个DesignId路由内嵌PNG并缓存不可变纹理，基础/升级共用；接入GeneralCard.CustomPortrait和既有GeneralTechnologyPortraits唯一FitPortrait/GeneralPortraitBackdrop，等比居中、防透蓝、复用节点恢复，不加新布局钩子、不改Power图标/声音或牌效。import_supplemental_portraits.py --check核对三张原作裁图、桌面原件/PNG像素和成品SHA256；拼图只验证保留成品哈希，不声称可确定性重建。SourceImages仅作开发来源归档，不内嵌进DLL。219项新卡图/423项布局及既有回归通过；四图随后保留于已验收卡图包，v0.13.20没有单独验收标签，不把整包反馈当作每图专项。

- 6张英雄技能来源牌均找到原作释放音效：冰刺取四代艾斯酷特eiskalt_ice_peaks.sound_start；鼓舞取六代杰拉尔德inspire_courage的sound；勇气旗帜取四代banner_courage的旗帜命中与恢复启动两层声音；黑曜庇护取五代HeroSpaceElfBlackAegis施法声；誓言守护者取三代hero_elves_denas_ultimate的两句召集语音，按原sequence轮换；背负宿命之人取六代HeroGeraldFatedSurvivorCast。共8个原始Ogg、304635字节，无转码。18张科技来源牌不增加音效；后续技能若无可核实的释放声音，保持静默，不借用升级语音或其他技能音。GeneralHeroSkillAudio由GeneralActionCard、GeneralMultiplayerCard及独立GeneralGeneralEpic.OnPlay调用，仅IsFirstInSeries播放；多人指定队友牌须先通过目标校验，播放归施法者一次，不按受益玩家人数重复。基础/升级、手动/自动共用；重复结算、多段、Buff自然触发和描述预览不重播。独立AssetFile定位DLL原件，BaseLib SFX、原音量、非循环，声音异常不阻断牌效。展示进度弱附着PlayerCombatState、按玩家/DesignId隔离，本场保留、新战斗重置，不消耗玩法随机流。勇气旗帜两层同时播放，誓言守护者两句循环；出牌即播放，不复制背负宿命之人原动画1.2秒延时。extract_hero_skill_audio.py --check静态核对原实体/技能槽位animation/sound寄存器关系及plist路径、音频字节和哈希，不执行Lua、不改原作文件。251项音效专项通过，游戏听感已获v0.13.19用户反馈通过。

- 13种Power图标使用对应科技、英雄技能或法术PNG，智能瞄准新增原作科技图标，其余复用既有图片：科技10种为军团士兵、智能瞄准、精良护甲、强化魔力、黑曜石箭头、月铸剑刃、放血射击、附魔护甲、高效补货、建筑大师；英雄技能2种为黑曜庇护、背负宿命之人；法术1种为皇家号令。GeneralTurnTowerDamagePower按GENERAL_RUNE_SHIELD复用六代原作法术PNG，皇家号令与为了王国！共用这一个Power和图标，不新增图片。GeneralCardPowerIcons严格按实际Power类型/CardId路由至GeneralTechnologyPortraits或GeneralHeroSpellPortraits缓存，沿用GeneralHeroPortraits既有Icon/BigIcon及唯一NPower.Reload小图/闪光调用点，覆盖血条下图标与悬停大图/HoverTip。原版力量/活力等状态不替换，也不因技能牌有图而新建Power。宿命消耗后的隐藏标记保持隐藏；当前非英雄Power余2种用途缺图（流血/灼伤），联合阵线与诅咒已补。v0.13.19及后续旧图标保留历史验收；当前13种路由通过154项本地专项，新增智能瞄准待游戏显示反馈，皇家图标随已验收后续包保留，不单列未经实测的逐图验收。

- 英雄牌先结算即时效果，再切换具名Power；新英雄不响应创建它的那次出牌。默认一名，双英雄模式允许两名不同英雄，满额替换最早获得者；同名重打不叠加、不刷新驻场顺序。双英雄模式2→1费、不可叠加，已实现。
- 每回合首次/第二张等计数按本人、战斗与英雄身份隔离；切走切回不刷新本回合记录。电云每回合首次将军直接攻击实际扣敌人生命获得7金币；波恩哈特仅将军直接攻击逐段加毒。塔、士兵、英雄附伤、持续伤害、自身灼伤/腐朽与生命支付均不触发这两项。
- 迪纳斯驻场每回合首次召集的新兵最大/当前生命+6，并通过原版StrengthPower获得3力量；不增加基础攻击字段。将召集来源PlayerChoiceContext传入英雄回调，力量留在该士兵身上、正常叠加/预览/伤害；切换英雄不刷新本回合次数，新英雄不追溯本牌先召集的骑士。
- 杰拉尔德1费8/10格挡，盾反按被将军格挡抵消的敌方攻击伤害；先古版1→0费12/15格挡、双倍反射，攻击牌使存活士兵各获1格挡/1力量。先古版与普通版为不同具名英雄、共用头像。
- 18张英雄牌与18种英雄Power共用17张原作头像，基础/升级同源，先古杰拉尔德复用Gerald；阿斯拉03、电云14、尼鲁第二图集03。小图/闪光及悬停大图均沿用已实现路由。
- 英雄语音17组、67个Ogg/69轮换位置。实际获得Power由AfterApplied播放Select；同名驻场英雄牌仅IsFirstInSeries播放下一句，顺序循环。进度弱附着于原生PlayerCombatState，仅展示用途，不保存玩法资源/随机流；按玩家和具名英雄隔离，本场切换/回合不重置、新战斗重置，普通/先古杰拉尔德共用文件但分别计数。四代三名用taunt首句代Select，天十原随机5位置按原表顺序循环且保留重复。BaseLib SFX、原用途音量、非循环；来源/顺序/哈希在HeroSelectionAudio/sources.json。声音记录必须用独立AssetFile定位内嵌资源，不得复用继承的ModSound.File（含播放ID前缀）；新增测试覆盖真实构造/资源读取到解码入口，v0.13.6已获用户实际语音反馈通过，不代表逐句/全部联机专项覆盖。

- 98张已补卡图的牌在NCard.%Portrait/%AncientPortrait下使用GeneralPortraitBackdrop不透明ColorRect（#2B2520FF，FullRect、ShowBehindParent、忽略鼠标），遮住透明像素和等比留白后方的原生青蓝可用提示层；保留插画比例、外沿提示光、原始PNG和英雄Power头像透明。沿用GeneralTechnologyPortraits唯一UpdatePortrait钩子，覆盖18英雄＋18科技＋18塔技能＋14英雄技能/法术＋12塔百科＋4基础塔建造牌及其等级选择图；复用时只创建一次，非适用卡牌隐藏，随原生插画显隐和CanvasGroup遮罩。不得全局关闭可用提示或给原始PNG永久填底。v0.13.13的399项真实钩子路由/复用检查和独立原生局部渲染探针通过，用户已确认透蓝修复无问题；v0.13.14扩展至423项并通过，新增卡图游戏显示已获本轮用户反馈通过；不扩大为全部先古/模糊遮罩或逐图专项通过。

- 18张科技卡图来源见Assets/TechnologyPortraits/sources.json，extract_technology_portraits.py --check复现。智能瞄准为一代engineer_efficiency/桌面图标27，卡图与能力图标同源；已移除战地后勤、震骇效应的当前白名单。科技牌不加音效，四代三图的人工匹配边界保持。

- 18张四级塔技能来源牌使用原作技能图标，资源及来源为Assets/TowerSkillPortraits，复现脚本extract_tower_skill_portraits.py --check。1—3/5代静态重建菜单条目核对技能名与image；四代按四级深渊恶魔quickmenu绑定，六代按研究表title_key→img（含狂袭箭矢终极技能）。只白名单解析字面量/本地化标记，不执行游戏Lua。基础/升级共用，GeneralTowerSkillPortraits按DesignId路由，与科技牌共用唯一等比布局钩子，恢复复用节点；知识之卷Power现复用同一技能图标，其他Power保持。群簇轰炸沿用卡名，原技能为群簇极限轰炸。

- 14张英雄技能/法术牌走GeneralHeroSpellPortraits，来源清单Assets/HeroSpellPortraits/sources.json，extract_hero_spell_portraits.py --check复现。冰刺取四代艾斯酷特冰峰；鼓舞取六代杰拉尔德英勇鼓舞；背负宿命之人取六代同名技能；闪电按用户指示取本机FL版收录的一代Flash图标。按DesignId、基础/升级同源，沿用唯一FitPortrait；不替换已接入的英雄头像/科技/塔技能卡图，黑曜庇护/背负宿命之人Power现复用技能图标，牌效保持。

- 12张四级塔牌使用原作百科大全的四级防御塔演示图：游侠匿所、神圣秩序、魔法师、特斯拉X104、火枪手要塞、蛮族大殿、咏剑士殿堂、T200型战斗机甲、自动钻地武器平台、炙热宝石、死灵墓、奥术弓手塔。一至三代按原tower_data表中的实体名、icon覆盖值或索引及encyclopedia_tower_fmt核对大图，三代奥术弓手为17、咏剑士为20，不能按列表位置直接取图；四代按encyclopedia_settings的level4实体和img_idx核对PC高清百科图。完整保留原演示画面和比例，不用缩略图或技能按钮；基础/升级共用，不改Power或牌效。 来源Assets/TowerPortraits/sources.json，extract_tower_portraits.py --check复现；GeneralTowerPortraits按DesignId路由并沿用唯一FitPortrait。

- 四张普通建造牌（修筑箭塔、征召步兵、设立法师塔、架设炮塔）基础/升级均固定使用一代I级百科演示图。建设选择牌通过ConstructionChoiceLevel显示目标I—III级，共12张演示图；IV选项按ConstructionChoiceBranch复用现有分支图。普通牌升级不换成II级图，选择等级仅为展示元数据，不改建造结算。原图由一代tower_data实体、icon/索引、encyclopedia_tower_fmt与百科UI绑定定位，完整裁出高清图集画面并保持比例；不使用建造按钮或技能图标。资源/来源清单为Assets/BasicTowerPortraits，extract_basic_tower_portraits.py --check逐字节复核。GeneralBasicTowerPortraits优先接入CustomPortrait，复用唯一FitPortrait及不透明底层；不另加布局钩子、不改Power或牌效。新增4张目录卡图与8张仅菜单使用的等级变体，不增加卡牌数量。

### 防御塔与增伤

- 18张防御塔技能来源牌按TowerSkillPortraits清单接入原作技能升级音效，共18个原始Ogg、403968字节，无转码。其中17张按原建造菜单的upgrade_power与技能名称/图片绑定核对；狂袭箭矢是六代研究终极技能，无战斗菜单升级语音，使用原研究购买的GUIBuyUpgrade通用升级声，来源清单明确区分。四代完美风暴核对deep_devils_storm_upgrade与技能upgrade_sound，不使用攻击声。GeneralTowerSkillAudio从GeneralActionCard及独立GeneralSwordThrust.OnPlay调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，同次重复结算、多段、塔行动和预览不额外播放。以独立AssetFile读取DLL内嵌原件，经BaseLib SFX保留原音量、非循环；声音异常不阻断牌效。展示进度弱附着PlayerCombatState，按玩家/DesignId隔离，本场保留、新战斗重置，不占玩法随机流或存档。本轮各组均为单音。extract_tower_skill_audio.py --check只静态解析原作菜单字面表、研究购买queue调用和plist，复核绑定/哈希，不执行Lua、不修改原作文件。657项音效专项通过，随v0.13.19获本批听感反馈，不补造v0.13.18标签。

- 这18张牌中只有知识之卷为能力牌：GeneralTowerSkillPortraits按GeneralPassivePower.CardId复用现有GENERAL_ROYAL_ARSENAL技能PNG及纹理缓存，不新增图片。血条下小图、闪光、悬停大图和HoverTip共用技能图标；接入既有GeneralHeroPortraits图标入口及唯一NPower.Reload调用点，不添加第二套Reload补丁。其他技能牌不新增Power；当前非英雄Power共40种显示用途，38种已接专属图，流血/灼伤2种待补。60项图标专项通过，游戏显示已获v0.13.19用户反馈通过。

- 防御塔Buff使用16张原作建造菜单图标：I—III四系分别共用一代Archers/Barracks/Mages/Artillery图，达到IV后按ActiveBranch换12个分支图，未到IV保持基础图；四个上限解锁Power复用基础塔图。一至三代按tower_menus_data的tw_upgrade/action_arg/tt_title→image核对，四代按metagame_settings的tower_groups.quickmenu.main_level→main_icon核对（炙热宝石/死灵墓为塔组各等级共用的建造按钮），不用百科演示图、技能图或通用升级箭头。来源Assets/TowerPowerIcons/sources.json，extract_tower_power_icons.py --check逐字节复现；保留原比例、透明和原按钮边框。GeneralTowerIcons仅缓存不可变纹理，按实时Power等级/分支路由Icon/BigIcon；沿用既有NPower.Reload的英雄/塔共享CombatIcon与CombatFlashIcon调用点，不增加第二个Reload转译补丁。原生OnDisplayAmountChanged前为塔/解锁Power调用Reload，确保升级及同级替换时图像先于闪光刷新；不改变等级数字、玩法、英雄头像、卡图或其他Power图标。 v0.13.16已获用户游戏反馈通过；本轮不改图标或玩法，未据此认定所有读档、联机与遮罩组合均已验收。

- 基础塔音效为四组13个原作Ogg（222584字节），来源Assets/BasicTowerAudio/sources.json及extract_basic_tower_audio.py --check。原kr1/game_templates.lua的tower_archer_1/barrack_1/mage_1/engineer_1分别绑定ArcherTaunt/BarrackTaunt/MageTaunt/EngineerTaunt；II/III直接继承I，无insert覆盖，按原sounds.lua完整sequence顺序循环（箭3/兵4/法3/炮3）、gain=0.6、非循环、无转码。GeneralBasicTowerAudio复用已验证的BaseLib ModSound/SFX模式，以独立AssetFile读取DLL；进度弱附着PlayerCombatState、按玩家/塔系隔离，普通牌和确认选择共用，本场跨回合保留、新战斗重置，不占玩法随机流或存档。GeneralTowerCmd.BuildWithAudio先await原Build，再核实等级实际增加才播放；普通四牌仅IsFirstInSeries走此包装，重复结算继续原Build。建设阵地、两种初始遗物及建筑大师的真实选择确认共用包装，不在选择卡OnPlay或预览时播放；不改原Build签名或牌效。普通牌升已解锁IV仍播放本牌基础塔组；IV能力牌继续既有GeneralTowerAudio，不重复基础音效。腐化药剂等直接Build及塔行动保持静默。 本地240项专项及全部回归通过，v0.13.15基础塔音效已获用户反馈通过并清理。

- 四级塔建造音效覆盖12张牌、28个Ogg/27个轮换位置，原作事件与文件见TowerBuildAudio/sources.json。GeneralTowerCard仅在CardPlay.IsFirstInSeries调用GeneralTowerAudio.PlayBuild；基础/升级、手动/自动打出共用，未到IV也随打牌播放，重复结算不重播。建造牌、初始遗物、药水及直接Build/SelectBranch不额外播放该语音；塔行动也不播放。原建造事件为sequence的按原组顺序循环，按玩家/塔分支弱附着PlayerCombatState，本场保留、新战斗重置；不消费玩法随机流。T200保留Ready＋Spawn两层同时播放，四代炙热宝石/死灵墓取level4的build_taunt_4。保留原gain、BaseLib SFX与非循环；独立AssetFile定位内嵌Ogg，不使用ModSound.File作资源名。提取--check逐字节复核原作绑定/音频，747项本地检查覆盖真实构造/解码入口与OnPlay；内容保留于后续已验收包，v0.13.12未单独建立验收标签；逐塔逐句仍按专项验证。

- 四固定塔位，I—IV等级；默认上限III。IV能力牌先保存/替换分支并以不可叠加Power解锁本塔系IV，再升1级；真正达IV才启用分支。同系互换、不同系共存，不能建出无分支IV。
- 非炮IV牌1→0费，炮系IV牌2→1费，升级仅降费。III基础与分支重合行动合并一次：游侠总共4伤害＋1中毒，魔法师8穿透/-1敏捷/1回合诅咒；炮塔穿透/+9仅一份。
- 防御姿态费用1→0，获得3格挡1次，每有一名存活士兵额外获得3格挡1次；每次分别结算敏捷和触发。两处格挡数字必须复用{Block:diff()}，不能把士兵追加格挡写成固定数字；灵巧附魔、敏捷和脆弱的预览与每次实际结算一致。v0.17.6已用64项专项复现修复，修复保留至本轮已获用户确认的v0.17.8。
- 炮塔I/II/III的群体攻击牌每段增伤为4/8/12，IV保留12；建造、实际升级及卡牌命令触发时的基础群伤为4/8/12/12，不叠加自身炮塔的群体攻击牌增伤，未受其他修正时实际4/8/12/12。易伤、通用塔增伤与知识之卷照常结算；通用塔增伤只加一次；不吃力量或虚弱。IV命令行动不触发特斯拉/导弹/熔炉自然附伤，不消耗首次群攻额度，同级换分支不算升级。 兵营命令召集当前兵种，保留自然补兵进度；为了王国按箭/兵/法/炮循环2轮。
- 箭塔每张单体攻击后随机2/3/4伤害，所有等级及四级分支的伤害受目标易伤和诅咒40%影响，不受本人力量或虚弱影响；炮塔全部群体攻击穿透且每段+4/8/12；法师每本人回合第2张技能后随机4/6/8穿透、同一存活目标-1敏捷。不绑定法术。
- 兵营每次实际升级含0→I立即召集当前等级/分支兵种，保留进度；I—III、神圣秩序、咏剑士殿堂每3本人回合，蛮族大殿每2回合。同级IV切换不赠兵、不改现有士兵。
- “触发N次塔效果”逐次执行当前基础行动及附带状态，推进火枪手3次、奥术弓手/死灵墓2次计数，到阈值正常追加；不直接重复整套周期效果、不推进游侠回合计时、不消耗/刷新法师自然机会。无塔不造塔；攻击型塔无目标跳过、不虚增计数，兵营有塔时仍可召集。
- 通用塔增伤覆盖箭/炮/法师及IV所有行动、命令行动、导弹/射线/闪电/爆炸；炮塔仅增加其对群体牌的附加贡献，不重复增加整张牌本体。建筑大师持续增伤与本回合增伤均覆盖本人全部士兵逐段伤害（含英雄/死灵墓召集、圣击和蛮族群伤），不提高月铸附伤。强化魔力对法师塔行动与法术直接伤害每段+8，纽维斯+6。
- 知识之卷不可叠加，50%/100%增加本人全部对敌伤害，含塔、士兵、英雄被动和持续伤害；不增加状态层数/时间，不增加自伤、生命支付或敌人自身来源伤害。

- 所有会被原生转向的AnimatedSprite2D，Body节点Position必须保持脚底原点；图集登记使用未缩放的Offset，DisplayScale只通过Scale应用一次。原生SurroundedPower翻转Body.Scale，不加全局拦截、不移动角色节点或士兵阵型来补偿。维持Visuals名称、类型及唯一节点，保留BaseLib死亡/复活、原生血条/意图和神圣打击地面锚点；新增或调整单位须运行test_general_facing_render.py和真实死亡转向回归。

### 士兵及兼容修复

- 每玩家最多3名GeneralSoldier混编，原生奥斯蒂不占名额；所有召集来源共用。满员自动退场最早存活者，替换不算死亡。本人回合末自然攻击，也可按牌面额外命令攻击。
- 敌方攻击先结算受益玩家格挡，再由其最早召集的存活士兵承受剩余攻击；普通士兵溢出直达主人、不接力。咏剑士承受整次、溢出不伤主人，仅限敌人攻击，不代付生命或承担状态失血。
- 民兵3/1、步兵4/2、骑士5/3、圣骑士8/3、蛮族6/4、沙漠勇士4/1、咏剑士6/2×2、守墓石像鬼5/2（生命/攻击）。不吃将军力量/虚弱及士兵虚弱，受士兵自身力量和目标易伤；正常受格挡。
- 圣骑士每本人回合开始自疗3，回合末独立交替单体3/全体4神圣打击；圣击由本人发动并替代普通攻击。咏剑士同目标两段、目标死亡停止；蛮族主攻击后其他敌人2伤害。候选特性与沙躯仍未启用。
- 直接攻击士兵的荆棘等反伤先扣该士兵自身格挡/生命，不消耗主人格挡、不转前排、致死溢出不伤主人。GeneralSoldierDamagePatches仅替换原生GetDamageResults中一次格挡归属查询，要求精确匹配一处，不改真实PetOwner或奥斯蒂行为。
- 士兵攻击正常触发原生人体蜂巢和荆棘。SoldierPersonalHiveRecipient仅把原生PersonalHivePower.AfterDamageReceived的局部dealer参数映射到士兵所属玩家以生成Dazed；不改真实伤害来源、PetOwner、原生塞牌流程或时序。包括多段、群攻、完全格挡、反伤致死及队友士兵；状态牌归该士兵持有者，荆棘仍由实际攻击士兵承担。
- 士兵固定间距、独立原生血条、伤害跳字、头顶原版攻击意图图标已实现；预览按自身力量、本回合塔增伤和知识之卷更新；按用户新确认不显示目标易伤，不提前选敌、不消费随机流、不发起攻击。圣骑士神圣打击悬停同样显示修正后的每段数值。8种士兵本体已替换为原作逐帧图：民兵/步兵/骑士使用一代I—III兵营单位，圣骑士/蛮族使用一代各自四级兵营单位，咏剑士使用三代soldier_blade，沙漠勇士使用二代soldier_sand_warrior，守墓石像鬼使用四代fallen_ones_gargoyle。每种均有待机、普通攻击和死亡动作；圣骑士额外使用一代soldier_paladin_holystrike（31—59帧）及decal_paladin_holystrike（1—12帧），自然第二次攻击的全体4伤害由本人发动，卡牌命令仍为普通攻击、不推进圣击周期。现有动画素材与时序保持，玩法按v0.14.0当前数值及蜂巢规则。
- GeneralSoldierAnimations通过BaseLib CreateCustomVisuals创建原生NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，不新增PCK或Spine依赖；按真实兵种选择图片，攻击非循环、结束回待机，死亡保持末帧并沿原生死亡等待/淡出。保留%Visuals/%Bounds/%IntentPos/%CenterPos/%OrbPos/%TalkPos唯一节点、原生血条/跳字/意图及固定阵型；AssetPaths剔除未存在的默认场景，仅保留原生意图资源，不再预加载铁甲场景。图片/帧数据仅缓存不可变资源，播放与普通攻击轮换存于各自节点；不占玩法随机流、不新增战斗存档资源。将军/原版奥斯蒂与事件敌人不走士兵动画入口。
- extract_soldier_animations.py从现装原件只读提取9张图集、316帧、30段动作（PNG共895529字节）；一至三代静态核对动画表、render prefix字面量赋值和FPS=30，解析alias并还原trim；四代核对单位animations_file、anchor、action_time及plist帧，还原trim/rotation。统一未裁切透明画布保留脚底和挥刀偏移，显示等比缩放到可读兵种尺寸。源绑定、动作范围、各帧区域/偏移、源件及成品SHA256见Assets/SoldierAnimations/sources.json，--check逐字节复现，不执行Lua、不修改原作；咏剑士命中显示时点第6帧明确为本Mod适配，不冒称原作时序。

### 事件敌人原作动画、站位与音乐

- 全视之魔眼、邪教仆从、仆从触手现使用五代原作本体和动画：魔眼使用overseerDef与overseer_backDef主体/背部触须两层，按原偏移(20,620)和部件旋转、缩放、透明度离线合成；仆从使用acolyte_enemy逐帧图，触手使用acolyte_tentacle逐帧图。3种本体、8张透明PNG图集、769帧、14段动作，共28211191字节；不再借用TwigSlimeS。
- 魔眼待机idle2、凝视marktower2、连击marktower3、召唤swaptowers1、死亡death，是原作动作到Mod回合行动的展示映射，不新增攻击次数。仆从普通攻击后按原sacrifice献祭动作退场，再由触手播放raise钻出；触手两种原攻击按自身节点顺序轮换。动作结束返回待机，献祭/死亡保持末帧；死亡使用原生等待和淡出，背部触须在魔眼死亡期间渐隐。保留160/18/18生命、16/8×2/6/9伤害、2虚弱、召唤槽位/新怪下回合行动及全部事件奖励。
- GeneralEventMonsterAnimations沿BaseLib CreateCustomVisuals创建NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，补齐唯一Owner的%Visuals/%Bounds/%IntentPos/%CenterPos/%OrbPos/%TalkPos；原生血条、意图和跳字保持，按三种本体分别设边界及地面基点。AssetPaths排除不存在的默认场景，死亡前缀仅处理GeneralEventMonster；将军/士兵/原版敌人不走此入口。攻击在源动作内等待展示命中点，再调用原DamageCmd；等待按有限时长执行，不依赖必须收到的动画完成信号，节点销毁/死亡及TestMode下安全退出。只缓存不可变帧资源，触手轮换在节点上，不占玩法随机流或新增存档资源；没有新增PCK或游戏本体改动。
- extract_event_monster_animations.py只读现装五代原件；kr_literal_tables.py仅接受单根纯字面量表的白名单指令，拒绝函数调用/全局/控制流，不执行Lua。核对templates_game实体、render.prefix与背层V(20,620)字节码；DDS按trim/alias还原，小怪地面基点适配独立战斗站位；魔眼按render_utils的部件pivot、ref_scale和仿射变换逐帧转换为最大4096边长PNG页，按原控制器隐藏hurt1/hurt2替代受伤皮肤、保留默认hurt0；按LÖVE R×Scale×Skew顺序还原不等比缩放和斜切，保留30 FPS、共同画布和原动作长度，避免逐帧重新居中。源绑定、动作索引、图集区域/偏移、原件/成品SHA256在Assets/EventMonsterAnimations/sources.json，--check可逐字节复现。
- 魔眼居于敌方阵型中央，小怪分列两侧：逻辑first仍为魔眼，标记位置(1400,720)；second/third仍为召唤槽，位置(1040,760)/(1770,760)。仅对GeneralOverseerEncounter的原生CreateScene结果调整Marker2D，不改敌人列表顺序、目标排序或召唤判定。魔眼待机可见高度由280提高至392（放大40%），显示比例1.451852，边界560×400，意图/悬浮/伤害中心随之调整；PNG帧、原始轴心和两种小怪大小不变。
- 进入魔眼事件战斗时播放五代第16关全视魔眼Boss战MusicBossFight_16（kr5_bgmusic_t3_boss2_v1.ogg），原始双声道44100Hz、96.350363秒、2115095字节，gain=0.4，无转码、循环播放。原level16_data.required_sounds→music_stage16→事件→文件绑定与SHA256见Assets/OverseerMusic/sources.json，extract_overseer_music.py --check只读复核；不是普通地形音乐。GeneralOverseerEncounter.CustomBgm通过原生战斗入口请求专属标识，GeneralOverseerPresentation只拦截该标识，以独立资源名读取DLL并走BaseLib Music，遵循音乐/主音量和实时设置；停止原FMOD音乐但保留当前章节曲目状态。音乐播放器归本战房间，弱附着控制器记录展示会话、防止重复启动；原生UpdateTrack判定战斗结束、房间退出或StopCustomMusic/StopMusic均停止并移除本曲，恢复原生章节/事件音乐流程，读档/重复进入重新开始。无玩法随机流、新增存档或本体/PCK改动。
- 17项站位/音乐专项和既有回归、独立引擎动画/音乐验证通过；v0.13.25已获用户游戏反馈通过，全部读档/联机专项仍保留。


- 魔眼强化特效保持已验收的五代毁灭射线、命中与地面冲击。卡牌原图整体放大1.5倍、灵魂冲击2倍，火柱/熔岩/冰刺落在脚下；原作重力900的抛物线按真实飞行时长计算，弹幕直线600单位/秒按距离计算；灵魂冲击原射线与爆炸同时出现。单体/群体跟随牌面目标，闪电箭打击在原生随机选敌后逐段显示，不另选目标。

- 21张不同牌接入原作特效：动脉打击、揭示弱点、远古橡木矛、偷袭、霰弹射击、弹幕、熔炉爆裂、剑刃乱舞、守护圣域、烈焰火柱、完美风暴、终结一钉、狂袭箭矢、群簇轰炸、天降火雨、闪电、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击。14张主动塔技能来源牌与9张法术有2张重合，按21张统计；呼叫援军除外。用户指定纯被动不加特效；兵营仅主动攻击技能显示血花/命中等攻击特效，不新增兵营或士兵本体。多重战斧、驯鹰者、知识之卷、完美闪避保持无新增特效；呼叫援军不加法术特效。圣骑士本人神圣打击继续既有原作动画与地面冲击，不受这次卡牌筛选影响。

- 灵魂冲击使用独立GeneralSoulImpactEffects控制器，GeneralCombatEffects.PlayCard只进入一次该路由，不再用通用soulHoming路径。Plan按原作安排4主冲击（0/0.8/1.6/2.4秒）和2单次风暴（0.8/1.2秒），每次独立25%产生1秒后的同点回响；每条光束的射线本体与7段run粒子和原爆炸同时出现，0.566秒后向最多4名不同的已有敌人释放幽魂。原生0.5秒衰减冲量、45度向上分散、5速度上限、120力上限及10追踪倍率逐步积分，原单帧尾迹每0.03秒生成、0.25秒缩小淡出；不再固定0.22秒到达或0.04秒折线转向。HD贴图统一2倍/原生世界坐标4倍，运动固定60Hz子步、原图30FPS；沿用已确认的SoulHit原画布(.5,.5)轴心。每次施法可变状态附着唯一房间节点/补间，房间退出取消，全部层播放完提前清理，幽魂6秒异常寿命上限；玩法随机流、伤害、状态、冷却和存档不变。皇家无纸花/法术Buff图标和火雨0.3秒下落保持。 其他20条路由按原控制器复核，其中15套表现程序修正。揭示弱点换成58帧鹰＋第28帧后标记start/idle/fade；霰弹同时六发、飞行4—8帧；弹幕采用600单位/秒直线与3帧间隔；远古橡木矛使用真正飞行帧、14帧抛物线。烈焰火柱每2帧铺一段、六段后第12帧升柱；终结一钉改射线，hit_time/hit_delay/ray_duration共用同一ts，命中第3帧而非把等待相加；群簇七枚碎片各按10/30+i/30×整数1或2飞行。守护圣域第6帧插入地印/护盾/治疗；凛冬补艾罗拉和雾气、六轮18冰刺，按最长一循环共享退场时点；传送粒子直接idle，先完成粒子out再关符印，传送两闪间隔0.44秒。四代风暴云原生cooldown/action_time均为0，立即shoot/发射，再回travel，恢复65地面高度、±3晃动及0.3/0.5秒渐显隐。狂袭箭矢按fixed_height=35计算飞行与0.3秒间隔；闪电每次已选目标只显示一道原作射线和一轮20滴雨。静态路径映射、确定性散布、持续场一循环后保持末帧及有限环境粒子为明确适配；不导入原作伤害、不改变现行98牌效果。
- 特效完整性必须检查原作控制器的发射次数、子弹/粒子/命中/残留及入场/循环/退场，不得把一个clip解码成功当成整套特效完成。至少保留缺阶段能失败的回归与完整时间线截图；完整时长包括静态残留和退场，全部21条路由保留源帧速与时钟，不再自动压到2.5秒；法术释放/落点/顺序以原作优先，不统一倍速、不压缩源波次；用户最新确认持续场只播一个完整循环；新增明确例外为火雨飞行0.3秒（5/3运动倍率）与皇家号令不显示纸花，灵魂冲击优先按本轮已检查的原生满级控制器执行，不再保留0.22秒/0.04秒调速方案；其他法术已确认例外保持。原配置字段、坐标缩放、控制器触发/运动和实际游戏对照分开核验，未验证控制器不得称完全还原；原作未提供帧的定义如圣域proj不能借图冒充完整。画面排程与牌效/随机目标分开，反馈认可范围单独记录。

- 本轮逐条追踪20张非灵魂冲击主动牌的模板、控制函数和图集，docs/reference/kr-effect-controllers.json记录16份原始文件、32段Lua函数及6段KRCOFollowTarget原生RVA/SHA256；check_effect_controller_sources.py从现装原作ZIP/EXE只读核对，不执行Lua。可读反编译只作辅助，复杂函数按原始字节码追踪。灵魂冲击既有12段原生代码证据与专用控制器保持；未恢复完整C++引擎、不把局部哈希锁定视为完整程序语义证明。当前99图集/2177帧/19642770字节；新增鹰标记、艾罗拉/雾气、霰弹烟气与熔岩变体，远古橡木矛改用真正飞行图，其余旧原图保留供来源审计，未引用的旧片段不再填充播放。 v0.13.34 Release/SmokeTests零警告零错误，5196项特效专项及全部99牌既有回归通过。check_effect_controller_ports.py先因揭示弱点误用激光失败，修正后通过六发霰弹、地面六段火迹、射线命中同一时钟、七片不同飞行时间、鹰标记、凛冬18冰刺/艾罗拉/雾气、粒子先退场和云立即发射检查。16源文件/32 Lua函数/6云代码区域及既有12段灵魂代码哈希复核通过；99图集2177帧提取--check通过。独立原生引擎20路由607节点全部清理，8时点截图检查，火雨10颗/10命中保持。独立探针与测试模式不是实际C#游戏显示验收；v0.13.33灵魂冲击已获用户确认，用户本轮确认v0.13.34法术和塔技能动画没有问题，联机/读档和全部原生引擎等价未扩大认定。

- 月铸剑刃1费，士兵每段实际对敌造成正生命伤害后追加3/4穿透伤害；咏剑士两段分别触发，圣击及蛮族群伤逐目标触发，自身附伤不递归。完全格挡、对友方伤害和将军自伤不触发。
- 强化魔力2→1费，法术牌直接伤害与法师塔I—IV所有行动每段+8；纽维斯对应每段+6，可相加且各计一次，不增灼伤/流血/中毒层数或持续失血。
- 阿尔里奇2→1费、即时7伤害/7格挡；每回合混合出牌最多召集一次，每次驻场最多3名。额度存英雄Power实例，同名不重置、重新驻场重置，本回合记录仍保留。
- 游侠周期全体失去1力量；火枪手每3次全体18；钻地平台首次群体牌后全体8＋3灼伤；其他IV分支触发不改。

### 法术与持续状态

- 8张原作法术来源牌（天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击）使用对应原作攻击/施法音效，共14 Ogg＋1 WAV、707365字节。火雨取FireballHit命中声；闪电取本机FL收录的一代PowerLightning原WAV；援军取ReinforcementTaunt；凛冬取基础施法声；灵魂冲击取爆炸组；皇家号令取一级皇家诏令施法；传送符印取传送进出声；闪电箭打击取CommonLightning。援军4、灵魂冲击3、闪电箭打击3变体按原表顺序轮换，其余单音；原组随机/无顺序时也使用列出顺序，不占玩法随机流。GeneralSpellAudio由GeneralActionCard和独立GeneralRainOfFire的OnPlay入口调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，重复结算、多段伤害、冷却进入/返回、描述预览和持续伤害不额外播放。进度弱附着PlayerCombatState，按玩家和DesignId隔离，同名副本共享本场顺序、回合不重置、新战斗重置。独立AssetFile读取DLL内嵌原件，Ogg走AudioStreamOggVorbis、WAV走AudioStreamWav，保留原音量、非循环及BaseLib SFX；播放异常不阻断牌效。烈焰火柱/完美风暴是塔技能来源、冰刺是英雄技能，本次不因法术词条扩大音效范围。来源Assets/SpellAudio/sources.json，extract_spell_audio.py --check复核原作绑定与音频字节；不执行Lua、不改原作文件、不新增PCK。354项本地专项及既有回归通过，随v0.13.19获本批听感反馈，不补造v0.13.17标签。

- 10张法术走GeneralSpellCard与BaseLib CustomPile，每玩家/副本独立计时，最后一次回放后启动一次冷却；BeforeHandDraw自然减1，归零随机插回抽牌堆、其他牌顺序保持。正常消耗/临时复制移除优先。
- 尼鲁首次法术选择冷却真实副本：减冷却1最低1，AddUntilPlayed(-1)可累加至下次出牌；选择当前施放副本时用一次性Played事件在原生清理后安装优惠，避免立刻失效。
- 主动缩减最低1；侏儒技术取回抽牌堆、弃牌堆和冷却区的全部真实法术，排除消耗堆，并为取回者本回合减费1/2；玄奥研究1→0费、保留/消耗，对所选手牌真实法术本战费用置0并使每次冷却减少1，可叠加最低1，词条同步；高效补货逐次减费。临时本回合降费与本战费用修改沿用原版持续期，不因冷却复制/重建牌。
- 流血在持有者所属方BeforeSideTurnEnd按层数失血、不衰减；目标存活且层数≥12，在AfterSideTurnEndLate加1易伤。放血射击等来源均已实现。
- 灼伤在敌方AfterSideTurnStart、清空格挡后且行动前按层数失血，连续两次、不衰减；成功叠层整体刷新2，人工制品挡住不刷新。诅咒同阶段失血4，敌方回合末减持续时间，重复仅加时间、40%倍率不叠。保留0.11.2致死不中断其他敌人的修复。

### 物品、事件、对白与多人

- 六件遗物/三瓶药水使用独立自有池，IsShared=false，正常获取仅本人专属＋通用池；图鉴/控制台注册不扩大自然掉落，显式授予例外。不加全局禁取得补丁。
- 初始艾纳妮之泪开战选1塔系建I，腐化版由欧洛巴斯之触替换后选2不同塔系各建I；不进入普通遗物袋。其余4件普通/罕见/稀有/商店各一。仅远古战锤显示计数，每累计3张攻击牌全体6＋1虚弱，跨回合累计、每战清零。烈阳宝石每本人回合首次实际建造/升级获1能量，开战预建奖励等能量重置后发放。
- GeneralRelicPool.GetUnlockedRelics保留全部6件供解锁/图鉴，普通袋Starter过滤另走原版。圣剑WasUsed整局持久保存；背负宿命之人本战仅一次、不可叠加，圣剑/宿命同击只触发一项。
- 药水普通神奇药酒召集1步兵，罕见冰冻药水全体2虚弱＋8格挡，稀有腐化药剂建造/升级四塔各1级后本人失去2生命；不授予IV分支；实际炮塔升级照常结算新增建造群伤，自损不经士兵、不保底1生命。均CombatOnly。
- 六遗物/三药水9张v01母版均已获用户确认并授权接入，docs/art/general/items原样锁定1254×1254 RGBA及输入哈希。import_general_item_art.py导出27PNG：遗物小图/白轮廓85×85，药水80×80，大图256×256；整画布等比缩放，仅导出副本清除Alpha<32及透明RGB、白轮廓膨胀1px，不重画/抠裁母版。GeneralItemArt以DesignId路由27个精确白名单路径，Initialize提前TakeOverPath发布；直接ResourceLoader的Exists/Load及大图回退检查可识别，沿用GeneralUIAssets唯一AssetCache归属/线程预载绕开，避免跨菜单Dispose释放，无新增NRelic/NPotion补丁。140专项/189来源/27纹理原生加载与独立截图通过，实际游戏显示已获v0.13.42包级反馈通过。原生计数/状态灰置/小大图和其他角色逻辑保持；物品缺图9→0；两事件主图已在v0.13.43接入并获本轮包级反馈通过。独立瓶型改编与四代马利克战锤来源边界继续保留，不把母版认可当作全部游戏界面验收。
- 事件插画：用户已确认docs/art/general/events/Candidates的两张v01并授权接入。原样保留1774×887 RGB及SHA256；安布拉参考二代终战关卡/漫画04与finalBoss实体（青色双眼），魔眼参考五代关卡/漫画04—05、实际魔眼/教徒和现代漫画画风。Mod封印遗迹与再次集结不冒称原作现成画面。GeneralEventArt按两个稳定DesignId路由，BaseLib CustomInitialPortraitPath→EventModel.CreateInitialPortrait→NEventLayout；Entry提前TakeOverPath，扩展现有唯一AssetCache归属/预载补丁，严格只处理两路径，不新增布局补丁、存档或玩法随机。原生2560×1200框stretch5完整等比居中；结局刷新不换图，战斗返回新布局重读同路径。23模型/六结局专项、54来源与2纹理原生独立显示通过；v0.13.43本轮获用户反馈通过；游戏退出后event-art基线after→Remove→cleanup已完成，原基线一致；保留整包反馈与逐页面/读档专项的范围区分。
- 两事件已实现：安布拉封印仅单人将军第二幕以后，魔眼决战仅第一幕未知房间，每局各至多一次。魔眼胜利100金币＋2正常袋遗物＋原版Boss稀有牌三选一；不另发普通战斗奖励或地图Boss结算。显式控制台可绕过自然候选限制。 恐惧模式沿用同一事件资格：安布拉无战斗，不触发战斗支配；魔眼使用RoomType.Monster的事件内嵌战斗，继承本幕原版Boss的Dominion，不清除、不替换支配，也没有魔眼专属支配。不能为此把遭遇改为地图Boss。2026-11-23现装v0.113.1/BaseLib3.4.8下150项既有事件＋79项恐惧专项及完整回归通过；12种原版支配逐一强制验证，非所有类型均会自然出现在第一幕。记录见docs/reference/dread-events-v0.17.8.json；本次只补测试/文档，已测DLL、工坊版、标签及部署状态不变。
- 魔眼基础意图16、8×2，召唤施加2虚弱，仆从6/触手9；原生意图会受力量/虚弱等修正。排查旧数值须核对实际加载DLL与原生意图，测试要设置LocalContext.NetId才能覆盖本地玩家预览修正；无虚弱显示旧数值尚未复现，不只凭源码或虚弱推断关闭问题。旧包Entry启动日志硬编码0.13.13；v0.13.16改为读取内嵌同源清单version，避免再误报旧版本。
- 两张先古牌稳定ID保留，杰拉尔德经古老牙齿转化；背负宿命之人经达弗尘封魔典指定获得升级牌。不得让其自然混入常规奖励。
- 专属对话21段57句覆盖8位先古之民及建筑师，使用真实角色Entry与BaseLib分组；保留全局firstVisitEver优先、访问/胜利索引、原版WinRun/Both收尾。用户已确认正常通关，无新增对白配音。
- 五张多人牌均已实现并于v0.13.0获用户反馈通过；每受益玩家各自控制士兵、承伤、塔和增伤。建筑大师由每名受益Player选择空塔位建I、满塔不升级，独立GeneralArchitectPower持续增伤2/3；不得由施法者替队友选塔。

## 文档、描述与版本维护

- 2026-12-22 开源交接：用户提出按 MIT 公开。已核对原仓库历史和 Releases 含第三方素材，准备独立的 v0.19.2 无媒体 MIT 源码候选。拟用 zym-1129/KingdomGeneral-Source，地址变更待用户确认；原仓库、历史发布包和许可保持。见[当前公开准备](docs/PUBLIC_PREPARATION.md#v0192-mit-源码候选)。

- 设计修改直接更新总览原章节及JSON正式cards，执行`python scripts/export_design_cards.py`同步卡牌/兵种标记段和CSV；先合并用户手改。不得用追加修订章代替原条目。角色、遗物、药水、事件、对白同理。
- 本轮v0.16.3验证：Release零警告零错误；30项闪躲翻滚对照、按新规则修订的32/14项旧专项、46项平衡和全部回归通过，98模型/196正文/98升级着色已重新导出核对，已获用户本轮反馈通过；手动部署现已按新要求清理，待工坊订阅测试。军团士兵打出时锁定延迟6/8的修正值，敏捷、脆弱、坚定不移和适用遗物在此时计算；AfterBlockCleared以Unpowered/null发放。融入黑暗原版对非卡牌格挡仍生效，不屏蔽该倍率。Power.Amount/数字/悬停即已锁定值；移除未来动态预览、NPower观察者及CardPlay队列，不再为该Buff增加状态变化监听。
- 费用不写卡牌正文，标准消耗/保留/固有/虚无由CardKeyword自动追加；即时动态数值用DamageVar/BlockVar及diff()。升级只对变化数字/文字局部IfUpgraded:show，共同正文置于分支外；只降费不标绿正文。必须核对真实GetDescriptionForUpgradePreview。
- `generate_card_catalog.py`同步98张本地化并只创建缺失模型，不覆盖既有逻辑；Build-General.ps1先--check。对白改总览原段后运行`sync_dialogue_catalog.py`。
- 三文档维护必须执行本文开头的优先工作守则，以及[开发文档第7.1节](docs/DEVELOPMENT.md#71-三份文档同步与完成核验)；保存、磁盘回读、差异核对和适用检查均为完成条件，不能只更新页首状态。
- Git跟踪源码/脚本/测试/正式数据/文档，忽略.work、artifacts、bin/obj、依赖程序集、反编译材料及个人缓存。仅管理本地仓库；远程创建/推送需另有用户指示。
- GitHub配套资料已补齐：README、LICENSE、NOTICE、CONTRIBUTING、CHANGELOG、Issue/PR模板、上传及Release指南。首次私有上传时使用MIT，main及既有v0.16.3标签已推送；私有草稿ID420333643及原93,215,788字节已测ZIP保留，当前草稿许可附件和说明按新要求同步。私有草稿新LICENSE/NOTICE已上传并核对服务端SHA256，记录见docs/reference/github-license-update-2026-10-22.json；原ZIP及校验附件保持。当前维护者有权许可的原创代码、脚本、测试及原创文档采用PolyForm Noncommercial License 1.0.0；本项目不用于商业盈利，适用的修改版和二次创作也不得用于商业盈利，分发须附条款与Required Notice。第三方媒体不纳入代码许可，非商业声明不代替其授权；旧版已授出的MIT权利不追溯撤销。现行公开准备改用全新的非商业许可候选：artifacts/public-source/KingdomGeneral-full-noncommercial-candidate及无媒体备用KingdomGeneral-source-noncommercial-candidate，均不连接远程，历史不导入旧MIT候选提交。原MIT候选仅作本机历史档案；原私有main历史、v0.16.3标签和已测试玩包保留。新候选的216份C#及461份运行输入与已验证候选逐项比较；本轮许可/文档变化不重新构建或部署游戏。目录、提交、文件数及ZIP哈希以docs/reference/public-preparation-2026-10-22.json现行candidate/fullCandidate为准。 已按c535ff7基线完成817份素材/来源清单、144提交/2790 blob限定凭据扫描、267971755字节完整私有bundle核验；此前含素材候选实际Release构建0警告0错误，不扩大为新游戏验收。98卡图来源为85原作提取、4原作画面拼图、1 FL拼图、2游戏/UI截图、3漫画画面、2生成插画、1网上图；天意宝石原帖未知。用户已将FL改版来源署名为贴吧“流辉一枪349”，作者视频检索正文及早期原帖链接可佐证身份，具体本机版本、上游贡献和媒体许可未确认。铁皮二/四/六代官网确有Presskit用于媒体、粉丝网站、论坛等说明；六代具体包另限新闻用途，尚未核对官方包与461输入的文件对应，未建立安装文件提取图集/动画/音频嵌入跨游戏Mod公开分发的完整范围。证据见docs/IRONHIDE_MEDIA_POLICY.md，不把来源或非盈利许可当作第三方授权。 原库仍私有、草稿未发布、旧ref未重写、未对外发送询问；见docs/PUBLIC_PREPARATION.md及许可和来源结构化记录。 2026-10-22用户随后明确授权上传Steam创意工坊，介绍须声明大部分内容由AI辅助生成制作、项目免费且非盈利；原作素材不冒称AI原创。已按官方ModUploader v0.2.0整理独立工作目录（已测DLL/原清单/新LICENSE/工坊NOTICE共4文件），封面复用917449字节已认可头像，Character标签、BaseLib必需前置3737335127、已测public-beta分支。官方工具已成功上传，条目3824434334已设为public，匿名API核对标题/介绍全文、Character标签、预览及未封禁状态通过，BaseLib前置添加成功；HTML页面抓取返回HTTP错误，未冒称网页截图或订阅游戏验收。 以docs/reference/steam-workshop-v0.16.3.json及工坊发布指南为准。此请求不授权公开GitHub，不修改原部署、验收标签或已测ZIP；不把非盈利声明当作第三方授权。 随后用户曾要求删除v0.16.3手动部署以测试订阅版，已按原回执完成after→Remove→cleanup；2026-11-01再次授权本地测试，11月2日曾部署v0.17.2，11月3日用户反馈通过后已清理手动目录并更新工坊，证据见docs/reference/manual-deployment-cleanup-v0.16.3.json。 当前部署另见docs/reference/deployment-v0.17.2.json。
- 游戏复测通过后默认：确认退出→本轮文件归属核验→Remove→原before哈希/完整集合核对→同步文档→提交→创建新v版本附注标签。若用户明确保留部署，则只读核验已测文件与原基线后保存验收，不执行Remove；v0.16.0采用此例外。不得为失败/未测版本造验收标签或强制覆盖旧标签。首次基线v0.2.1，当前用户验收版本为v0.19.1，已测本地部署已按要求清理；纯文档整理不升游戏版本，验收标签在本轮实际提交成功后创建，不在文档预填未知提交号。

## 部署与下一步

- 2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 见[部署回执](docs/reference/deployment-v0.19.2.json)。

- GENERAL-INSPECT-PORTRAIT-001已在v0.19.1修复并获用户本轮游戏反馈通过：列表使用BaseLib CustomPortrait，而详情在UpdateVisuals后另取BigPortrait，旧路径把内嵌图替换为beta.tres。本轮在既有卡图注册入口为GeneralCard接入BigPortrait，直接复用当前完整纹理；原版/其他Mod卡继续原流程。98牌基础/升级与建塔I—IV变体共660个三语组合、1986项通过，已加入默认SmokeTests。此问题不限定英语，也不要求切换语言才出现。 证据见[问题记录](docs/reference/known-issue-inspect-portrait.json)和[本轮回归](docs/reference/inspect-portrait-v0.19.1.json)。

- 发布与验收状态：2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 GitHub 私有仓库已发布 [v0.19.2 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)。 Steam 工坊原条目 3824434334 的新版元数据、文件大小及完整改动说明已回读核验；官方工具最终回执超时，主页新版介绍刷新未独立确认。 见[验收记录](docs/reference/acceptance-v0.19.2.json)。

2026-11-29用户确认v0.18.0繁体测试无问题。已核验已测99,360,256字节DLL及437字节清单，仅清理归属一致的两文件与空目录；6本体/0其他手动Mod/330工坊文件/225项游戏集合与清理前及原部署基线一致。未重建、未上传、不移动旧标签或更新ZIP；已测字节另存.work/english-0190/accepted-v0.18.0。繁体709项专项及完整回归保留，不外推全部联机/读档/热切换组合。该验收阶段未重建v0.18.0；随后已另行构建v0.19.0英语候选，原已测字节保持。验收见docs/reference/acceptance-v0.18.0.json及docs/reference/deployment-v0.18.0.json。

- 已验收v0.17.9的历史工坊重传证据：docs/reference/steam-workshop-retry-v0.17.9-2026-11-28.json。2026-11-28仅重传1次，结果仍超时且服务器时间戳未更新；不得把public可见性、banned=0或元数据匹配当作审核通过/新版订阅分发成功。代码、验收和本地清理状态保持，后续操作待用户选择。

已验收v0.17.9基线于2026-11-25获用户游戏反馈并授权保存发布（以下为该轮记录）。游戏已退出，按本轮回执核验99,226,624字节DLL及459字节清单后，仅删除两文件及空目录。6本体/0其他手动Mod/321工坊文件/225项游戏集合与清理前及原测试基线一致；BaseLib3.4.8及助手5文件保持。该次复用v0.17.9已测两文件，未重建或更新ZIP；该段记录时artifacts另为未验收v0.18.0翻译候选（随后已验收并另存原字节；本轮产物为v0.19.1详情修复候选），不改工坊下载和存档；2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。原v0.17.8字节、标签与历史记录保持。记录见docs/reference/acceptance-v0.17.9.json和docs/reference/deployment-v0.17.9.json。

- 已验收v0.17.9基线于2026-11-25获用户游戏反馈并授权保存发布（以下为该轮记录）。游戏已退出，按本轮回执核验99,226,624字节DLL及459字节清单后，仅删除两文件及空目录。6本体/0其他手动Mod/321工坊文件/225项游戏集合与清理前及原测试基线一致；BaseLib3.4.8及助手5文件保持。该次复用v0.17.9已测两文件，未重建或更新ZIP；该段记录时artifacts另为未验收v0.18.0翻译候选（随后已验收并另存原字节；本轮产物为v0.19.1详情修复候选），不改工坊下载和存档；2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。原v0.17.8字节、标签与历史记录保持。记录见docs/reference/acceptance-v0.17.9.json和docs/reference/deployment-v0.17.9.json。

- 已验收基线的发布记录（v0.17.9）：2026-11-25用户确认v0.17.9测试无问题，授权保存版本、更新三文档、GitHub及Steam工坊（含改动说明）。2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。手动部署已清理；最低游戏0.114.0，直接前置BaseLib≥3.4.8及其助手。GitHub继续私有、工坊原条目与AI/非盈利/素材来源声明保持，不发布旧Release草稿或改历史ZIP和标签。记录见docs/reference/acceptance-v0.17.9.json；完整联机、读档与其他Mod组合仍按专项验证。

- v0.17.2本轮修正悬浮词条并接入诅咒图标，牌效保持；沿用此前炮塔建造/升级与命令行动：基础4/8/12/12，不叠加群攻牌增伤；群体攻击牌仍逐段+4/8/12，易伤与通用塔增伤/知识之卷保持。旧v0.17.1未获游戏验收，已按本轮回执核验清理并替换；新包已获2026-11-03用户反馈通过，手动部署已清理。

- 2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

- **当前用户指令优先**：2026-12-11 确认 v0.19.2 测试通过，要求同步三份全文、更新试玩包、GitHub 和 Steam 工坊及更新说明，并清理本地测试版。

- 历史v0.16.3手动版曾于2026-10-22为工坊测试清理，其记录保留；2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。
- 朋友试玩分发：GitHub 私有仓库已发布 [v0.19.2 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)。 ZIP 为 KingdomGeneral-v0.19.2-playtest.zip，含中文安装说明、校验及许可，见[打包验证](docs/releases/v0.19.2-playtest.json)。
- 唯一授权手动目录为`D:/steam/steamapps/common/Slay the Spire 2/mods/KingdomGeneral`。2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。
- 当前美术缺口：地图标记、卡牌轨迹、选角转场共3个角色接口；流血、灼伤共2种非英雄Power图标。角色5个声音入口、士兵攻击/事件敌人死亡音与对白配音尚沿用原声或未制作，可按用户优先级补充；不得记成已获认可的新原创素材。 诅咒v01已获认可、接入并随v0.17.2用户本轮包级反馈通过。
- 后续验证：各宽高比/随机选角/重复切换，低血量与死亡复活组合，完整战斗/事件保存恢复，多个将军及其他宠物共存、断线重连，逐英雄逐句声音和长期数值平衡。已有包级反馈不替代所有专项。基础兵种候选特性、沙躯和黑暗骑士仍未启用，实施前须用户确认。
- 炮塔平衡选择（2026-11-01）：用户选择保留群攻体系并提高至4/8/12；追加调整为建造/升级群伤不受自身群体攻击牌增伤。此前A/B/C互斥草案均未采用；不新增单体自然触发或2能量自动炮击。III级完美风暴5段现在额外60；四级分支特斯拉全体6、T200随机14×2、钻地8＋3灼伤保持。 炮塔I/II/III的群体攻击牌每段增伤为4/8/12，IV保留12；建造、实际升级及卡牌命令触发时的基础群伤为4/8/12/12，不叠加自身炮塔的群体攻击牌增伤，未受其他修正时实际4/8/12/12。易伤、通用塔增伤与知识之卷照常结算；通用塔增伤只加一次；不吃力量或虚弱。IV命令行动不触发特斯拉/导弹/熔炉自然附伤，不消耗首次群攻额度，同级换分支不算升级。
- 间歇卡顿调查（2026-10-21）：用户反馈Buff悬停与出牌/回合均可能卡顿；当前仅只读核对日志、存档和现场进程，尚未复现严重停顿、未确认根因。存档均不足1MB，图标已有缓存；现场存在低可用内存与提交压力，但尚未关联卡顿时刻。使用scripts/collect_performance_evidence.py及Watch-GeneralPerformance.ps1，证据和后续步骤见[性能调查](docs/reference/performance-investigation-2026-10-21.md)。不能把窗口启动未响应、Canceled提示或退出泄漏警告当作已证实根因；不据此删存档、禁用其他Mod或改玩法。性能调查当时保留v0.16.0部署及原ZIP，未构建/替换；后续修复任务已换为v0.16.3，原ZIP仍保持，待取得实际卡顿时刻再建立回归。本轮用户整局仅第一幕1次轻微卡顿；后续1,315条采样窗口均响应，进度存档仅增加110字节，严重问题未复现，不据此宣称修复或排除泄漏。
- 历次实现/验收证据集中在开发文档及Git，AGENTS只保留现行规则和交接；不再把旧版本流水列作下一步。
