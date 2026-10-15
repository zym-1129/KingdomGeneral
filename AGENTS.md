# 将军角色 Mod：开发入口

更新日期：2026-10-15（Asia/Shanghai）。v0.13.43已接入用户确认的两张专属事件插画：安布拉的封印、决战全视之魔眼；1774×887不透明母版原样内嵌DLL，使用原生事件图片入口与等比居中布局，全部六结局及战斗返回沿用对应主图。23项美术专项、54项来源检查、2纹理原生Exists/Load及独立渲染、144项事件及既有回归通过，Release零警告零错误。已临时部署指定mods/KingdomGeneral，仅DLL＋清单；event-art独立before/after核验6本体/8其他Mod哈希及完整集合一致，游戏显示待用户复测退出后清理，不预建v0.13.43验收标签。最近游戏验收e0d2418/v0.13.42已清理；静态遗物/药水/事件11主题已补齐，角色余7接口、非英雄Power余4，火堆5秒/商店2秒保持。

本文件适用于整个项目。每轮先阅读[开发与工作文档](docs/DEVELOPMENT.md)和[将军角色设计总览](docs/将军角色设计总览.md)，再按任务阅读源码。当前要求以用户最新消息、总览原条目和正式数据为准；历史记录中的“当前”“待实现”只描述当时版本，不能据此恢复旧设计。

## 优先工作守则：文档同步是任务完成条件

以下为全项目强制规则。在遵守上级指令和用户最新要求的前提下，优先于可选优化、额外功能及进入下一项任务；不得以“之后补文档”跳过。

1. 每次设计、代码、素材、修复或游戏验收变更，都必须在同一任务内同步三份文档的对应正文：本文维护当前工作守则和接手状态；开发文档维护实现方法、验证证据和待办；设计总览维护用户查看的当前设计及素材清单。用户明确要求更新三份时，必须实际编辑三份文件。
2. 直接修改原章节、原条目；核对已实现内容、剩余数量、版本、部署状态和下一步。只改日期、页首版本号或追加一句“已更新”，不算完成同步。设计总览不得追加修订章节替代正式条目，历史执行证据只留开发文档和Git。
3. 牌效变更同步正式JSON并导出CSV和总览标记段，回复复述修改牌的基础与升级效果供用户核对；角色、机制、遗物、药水、事件、对白及美术也同步各自原条目。先合并用户手改，不为制造修改记录改动无关数据。
4. 必须先保存文件，再从磁盘回读三份文档的修改段，查看`git diff`并执行适用的一致性检查。计划、口头承诺、工具调用失败或仅打开文件，都不能作为更新成功的证据。没有实际差异的文件只能报告“已核对，无需改动”，不能声称“已更新”。
5. 文档同步及上述核验完成后，才可报告任务完成、提交本轮变更或创建游戏验收标签。最终回复提供三份文件的可点击绝对路径及修改位置，说明实际改动；只有Git命令成功后才能报告提交或标签。未完成时明确说明缺项。
6. 文档维护本身只做相关检查和本地文档提交，不重复构建、部署或游戏测试，不新增游戏验收版本、不移动既有标签。游戏复测通过后的清理顺序仍按下文执行。
7. 原作动画移植必须先追踪技能/科技/等级→实体模板→释放控制器→子弹/命中/残留控制器→动画表/图集，核实回调、图层、锚点、运动和升级是替换还是追加；Lua可读副本对照原始字节码，四代原生C++用RTTI/.pdata/RIP引用定位并锁定RVA及代码SHA256。先建立能识别缺层/错时序的失败回归，再移植控制逻辑；只接表现、不引入原作伤害或消耗玩法随机流。保留用户确认的落点和明确例外（皇家无纸花、火雨0.3秒），持续场只展示一个完整循环。先检查完整时间线/清理及截图，再构建/牌效回归/临时部署/用户反馈/退出清理/原基线核验，最后保存Git。不能用单个clip、30FPS、局部探针或语法通过替代控制器还原证据；原速优先于统一2秒，未核实部分必须标注。
8. 将军人物美术先依据关卡介绍与漫画讨论性格，再按用户指定的4/5/6代画风生成。严格区分原作明示、性格推测和Mod跨代整合；不将国王/英雄的对白、杰拉尔德穿越与王室信物移作将军本人的经历，不据作品发行顺序推算将军年龄。保留用户确认的身份介绍；露面资深统帅方向已获认可，具体面貌和装备仍随初稿讨论，候选稿不能标成定稿或已接入素材。关卡内单位必须直接参考原作英雄单位的画法；将军自身造型与原作画风分开，不准通过杰拉尔德换脸或换道具代替原创统帅。用户要求从头生成时排除失败稿；风格获认可后只按反馈局部编辑，保留认可稿与完整输入记录。关卡内单位面部按用户要求采用疏略笔画，整体轮廓、发色和装备承担辨识度，用户允许双眼不画；眼睛省略，眉线按用户最新要求参考六代杰拉尔德画两条短细棕线，避免粗黑弧线，不再把双眼可见作为验收要求，不为面部增加肖像细节。人物模型只需透明人物，不添加背景、柔光或地面影子；须检查实际Alpha，工具透明开关不等于透明验收。用户已否决v15/v16抠图并重新附图；当前人物基准固定为docs/art/general/animations/Reference/general-unit-approved.png，原样保存，不再次抠裁或用旧稿覆盖。逐帧动画按此图制作真实动作序列，不能用静图整体摇晃、缩放或变形代替。近战动作须先查看原作连续帧，明确剑手、上举和下劈路径，再逐阶段生成；动画草稿、用户验收和游戏接入分别记状态。角色动画接入必须研究现装NCreature/CreateVisuals/TriggerAnim/AttackCommand与BaseLib真实死亡、复活适配，不能只改贴图路径；检查低血量阈值、完整帧序、命中延迟、快速模式、死亡末帧、复活回待机及退出订阅清理，独立探针不能冒称游戏验收。

9. 遗物/药水美术先核对逐件原作文本、漫画及相关人物的游戏内单位/部件；记录精确来源、完整提示词、输入顺序和SHA256，实际检查Alpha及小图辨识度。原作实物造型与Mod瓶型/摆放改编分开，候选、用户认可、运行时接入分别计数。四代马利克百科ENEMY_MALIK_ENCYC_DESCRIPTION已明确Hammer of Ages，远古战锤以四代实际持械图为主；不能再以缺少证据否定此关系，也不据此断定一/六代所有马利克锤子是同一神器。未获确认不覆盖既有占位，不把生成图片写成原作直接提取物。

## 当前内容与入口

- 目标：《杀戮尖塔2》新增可选角色“将军”，即《王国保卫战》关卡简介对玩家指挥官的称呼。取材已扩展到本机1—6代；将军不是杰拉尔德等某位具体英雄。使用中文交流与说明。
- 99种卡牌均已接入效果：88常规＋4基础＋5多人＋2先古，无空效果占位牌。常规20普通/40罕见/28稀有，32攻击/32技能/24能力；全目录33攻击/40技能/26能力。卡图占位与效果占位必须分开表述。
- 已实现18种英雄Power（17常规英雄＋先古杰拉尔德）、四基础塔、12种IV塔分支、8种士兵、10张冷却法术、流血/灼伤/诅咒、六件遗物、三种药水、21段57句对白、两个专属事件与三种事件敌人模型。
- 起始75生命、99金币，4打击＋4防御＋建设阵地＋杰拉尔德，共10张牌；初始遗物为艾纳妮之泪。75已用于代码，但未定为最终平衡值。
- [总览](docs/将军角色设计总览.md)是用户查看设计的唯一主入口；[JSON](docs/design/general-cards.json)为正式结构化数据，[CSV](docs/design/general-cards.csv)为卡牌导出。JSON的soldiers记录9种设计，黑暗骑士未启用、不计当前8种实体；基础兵种的候选附加特性和沙躯未实装。
- [开发文档](docs/DEVELOPMENT.md)保存技术流程、当前待办和历史执行证据；AGENTS不再复制逐版本工作流水，总览不追加设计修订章节。
- [原版卡池统计](docs/reference/sts2-v0.111.0-card-pools.md)保留最初故障机器人80张基准，不能改成将军当前88张，也不能将卡池比例当作奖励概率。

## 环境与源码边界

- 工作目录：`C:/Users/Lenovo/Desktop/codex/sts2王国保卫战将军mod`；项目：`src/KingdomGeneral/KingdomGeneral.csproj`；C#/.NET9，Mod ID为KingdomGeneral。角色运行时Entry由Id生成，当前为KINGDOMGENERAL-GENERAL，不硬编码裸GENERAL作本地化键。
- 已核对环境：游戏`D:/steam/steamapps/common/Slay the Spire 2`，v0.111.0/public-beta/Build24724944；BaseLib3.4.7位于`D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib`。这是已有核查结果，每次环境变化后重新核对实际程序集。
- 用户提供的sts2.beta与BaseLib3.4.5反编译仅作参考，准确API以现装DLL为准。[源码准备记录](docs/reference/2026-10-04-source-readiness.md)是历史调查。不得套用一代Java API。
- 优先原版生命周期、命令、选择、随机流与存档机制；补丁只填实际缺口。战斗状态按玩家和战斗隔离，不用静态可变字段保存塔、士兵或冷却。
- 当前包仅DLL＋清单，has_pck=false；英雄/科技/技能法术/基础及四级塔百科PNG、8士兵/三事件敌人及99组战斗特效PNG动画图集和帧配置、塔Buff建造图标与英雄/基础及四级塔建造/法术/塔技能升级/英雄技能释放Ogg及闪电WAV、将军选角海报PNG及7套84帧角色动画图集/帧配置及8张GeneralUI原生PNG、2张机制Power图标及2套24帧非战斗图集/配置、27张遗物/药水原生尺寸PNG及配置、2张事件插画PNG及来源配置内嵌DLL。不得重打包或修改游戏PCK、本体程序集、其他Mod、玩家存档。
- 六代原作参考档案固定在`C:/Users/Lenovo/Desktop/王国保卫战反编译文件/王国保卫战1`至`王国保卫战6`。主要交付图片、动画配置和原始音频：2948 PNG、1476 DDS、5621 Ogg/57 MP3，EXO3明文表934份及XML plist2256份；DDS另转PNG，动画保留图集与配置，尚未逐帧裁切或转GIF。先查根README及各代素材导航/媒体索引，再查提取清单与处理报告。Lua可读副本仅辅助查资源绑定，严格/不完整/失败分开，语法通过不等于语义完全还原；4代原生C++程序未恢复完整源码。批量脚本为scripts/export_kingdom_rush_reference.py，归档和外部工具放桌面/.work，不纳入Mod包或Git，不执行导出Lua、不反向覆盖安装文件；本轮已核对六代整个安装目录SHA256与文件集合一致，18773份原件及衍生文件哈希通过；浏览导航已生成；当前基础塔百科卡图另按原安装包精确提取并独立核验。

## 必须保持的机制规则

### 英雄、伤害归属与音画

- 将军人物取材已完成本机六代175条关卡介绍及71套漫画定义的文本/静态图像检查，来源与边界见[剧情证据](docs/reference/general-character-story-evidence.json)。462为漫画相关本地化键数，含别名和UI，不是独立对白句数。用户已选择露面的资深统帅；v01单人全身初稿使用银灰甲、蓝披风、两鬓微白和卷轴/指挥手势，采用内置image_gen并参考4/5/6代漫画，图像/完整提示词/参考/SHA256存于docs/art/general。人物形象已获用户认可，作为剧情立绘/海报参考，游戏内单位另做。选角海报按五代加载画面分层布阵，将军在杰拉尔德/迪纳斯/维兹南前方，三类盟军迎战魔眼；v03修正维兹南仅双绿眼、将军凝重表情与五指、迪纳斯直刃长剑，记录见docs/art/general/poster-sources.json及poster-iterations.json。用户已确认海报v03作为选角定稿，SHA256锁定d87a060bc2fbec74827d1749612f47a9d086bf50231495bb8f2b006036ff48ba。GeneralSelectionPoster在现装三处选角方法后仅替换将军背景，TextureRect等比居中覆盖/忽略鼠标，CustomCharacterSelectBg仍保留可预加载原生场景作为失败后备；战斗角色已在v0.13.36另行接入，其他7视觉接口仍占位。海报7项新增/既有回归通过并随v0.13.36包获用户整体反馈，全部宽高比/随机选角/联机读档不据此视为专项验收。

- 将军关卡内单位：用户重新附图为唯一人物基准，SHA256 ee31f81f2720e32c21ed1fdfae9646aeac78f404c6c0f9f2f63303c8661e92ee，原样保留；旧v15/v16抠图和攻击v01仅存历史。攻击v02已获认可并授权接入七套动画。General.CreateCustomVisuals通过BaseLib创建NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，7透明图集/84帧内嵌DLL，逐帧像素与认可导出一致；统一640×512、脚底(320,464)、显示0.9倍。Attack0.30秒对应第7帧，Cast/PowerUp0.25秒对应第5帧，DeathAnimTime1.20秒；Fast模式攻击/施法2倍速与原生半程等待同步。生命≤25%低血量待机，当前生命/最大生命事件及动作完成时更新；受击可打断动作，同名重播从帧0开始，死亡保持末帧，原生胜利事件转放松。复活显式保留原生0.2秒淡出→待机→0.2秒淡入，Priority.First避开BaseLib3.4.7缺失revive片段仍判已处理的问题。保留原生血条、意图、伤害跳字、选中区域、FormVfx及死亡取消/清理；仅资源缓存为静态，播放附着各自节点，退出解除HP订阅，不新增随机流或存档字段。技能/能力仅每次首次结算在原BeforeCardPlayed后施法，状态/诅咒不强制播放。162项专项及84帧原生播放通过，v0.13.36用户游戏反馈通过且临时包已核验清理；角色剩余7个视觉接口待替换。

- 非战斗人物动画：用户认可商店查看卷轴/火堆坐下取暖2套24帧并明确授权接入部署，v0.13.39导出2透明图集内嵌DLL，商店6FPS/2秒、火堆2.4FPS/5秒原帧循环，人物原PNG/84帧保持。GeneralNonCombatAnimations克隆原生NMerchantCharacter/NRestSiteCharacter场景，仅移除人物Spine并添加AnimatedSprite2D，保留原生C#根节点、选中框、Hitbox、气泡和房间火焰；按全部帧实际范围适配交互框。商店Ready/Play仅标记将军节点走新动画，游戏结束die复用既有死亡12帧；火堆Ready保留原逻辑、后缀播放对应三幕别名，FlipX后缀同步人物和原生UI。只缓存不可变SpriteFrames/PackedScene，播放状态各自节点；独立虚拟路径通过既有AssetCache唯一入口绕开释放/线程预加载；v0.13.40必须在Entry.Initialize中PrepareScenes提前构建两PackedScene并TakeOverPath发布，不能只等AssetCache第一次读取才注册。其他Mod的全局角色工厂可能先直接ResourceLoader.Exists/Load校验，不会经过我们的AssetCache补丁；已用现装RitsuLib源码及用户日志核实该回退路径，修复仅在将军实现，正式依赖仍BaseLib。BaseLib对已是目标类型的节点不会再转换，不新增存档或随机流。商店显示0.9倍；火堆人物1.4倍、脚底(60,240)，继续原生根0.760006尺度；尺寸位置已获本轮用户反馈通过。44项源码/真实补丁/资源专项及24帧原生打包播放/镜像/清理通过，另有直接Exists→Load红绿回归；商店与火堆.40均已获用户反馈通过，不冒称全部真实房间验收；角色待补由9减至7。来源、用户确认、提示词及原生接口/单段Spine研究证据在docs/art/general/noncombat。

- 将军头像：选角竖幅和百科透明小头像v01已获用户“这两个可以”确认，位于docs/art/general/avatars。保留原将军画风，仅借现装尖塔头像的构图/裁切/Alpha格式：选角源132×195，百科/顶部源88×88，实际高分辨率成品1032×1524/1254×1254，均原样锁定哈希。格式源6图、场景绑定、完整提示词及生成输入角色见sources.json/References/sources.json/generation-v01.json；禁止把格式参考当尖塔画风参考，禁止自行重画定稿。已导出原生尺寸并接入v0.13.37的选角/百科/顶部接口，灰度锁定头像和白色轮廓同源派生；v0.13.38获用户包级反馈，余7个视觉接口待补。

- 头像与能量UI：5项定稿均已获用户明确确认并接入v0.13.37。选角132×195、小头像88×88、HUD256×256（显示128×128）、正文24×24、费用74×74；派生锁定灰度/小头像白轮廓/透明层，共8PNG内嵌DLL。GeneralUIAssets通过TakeOverPath注册专属缓存，精确绕开AssetCache的释放/线程预载；原生选角CompressedTexture2D入口仅在5方法6调用点适配Texture2D，其余角色照旧。BaseLib CustomIcon/CustomEnergyCounter及自有卡池前缀分别接小头像、大槽、正文、费用；大槽不画数字，沿用原生Label。正文通过energyIcons格式化，1—3重复图标、≥4数字加图标；再来一波升级仅新增一枚图标标绿，正式数据保留可读文字，生成目录输出原生格式。5母版/8导出SHA256可复核；真实补丁、198描述/99预览及独立引擎检查通过，随v0.13.38获用户包级反馈。17角色接口余7项（地图、4手势、轨迹/转场），不得把本地探针说成游戏验收。


- 自创机制图标：法术冷却沙漏v01与双英雄模式v02（四代圣骑士＋六代黑暗屠杀者）均已获用户明确确认并接入v0.13.38。docs/art/general/power-icons原样锁定两张1254×1254 RGBA及完整提示词/原作人物和技能参考/SHA256，旧骑士＋法师v01仅留历史。import_mechanism_power_icons.py导出2张256×256透明PNG，内嵌Assets/MechanismPowerIcons；GeneralMechanismPowerIcons仅按GeneralCooldownPower/GeneralDualHeroPower路由缓存不可变纹理，接入GeneralHeroPortraits既有Icon/BigIcon和唯一NPower.Reload小图/闪光入口，无新Reload补丁。65项真实模型、内嵌哈希、mutable、血条/闪光/HoverTip与其他Power隔离检查及原生6处小大图显示通过；v0.13.38获用户包级反馈并核验清理。卡图、冷却数值/计数、双英雄换位与音效不改；非英雄37用途已接、4待补（流血/灼伤/诅咒/联合阵线）。五项UI保留于新包，旧v0.13.37包未获验收且已核验清理，不补造验收标签。

- 生成卡图时先查看原作人物及尖塔二卡图，区分人物参考与风格参考，不靠文字猜造型或强加持械方式。用户指定定稿后按清单SHA256锁定；基础/升级共用，不继续替换用户已确认的图。完整提示词与生成/提取来源分别归档。

- 打击/防御新增2张imagegen原创卡图：人物以四代圣骑士及六代enemy_dark_slayer（本机译名黑暗屠夫）为参考，不用一代造型，也不将六代蓝金守卫骑士当圣骑士。风格直接参考现装尖塔二打击、防御、重锤的卡图，采用简洁色块、硬边明暗和动作轮廓；打击表现左侧黑暗屠杀者单手劈中右侧圣骑士盾牌，两人大小相近，防御表现银白圣骑士举盾接刀。用户已认可防御并附图确认打击定稿，逐像素核对打击与用户附图一致，保留两张定稿；基础/升级共用，不改变牌效。SupplementalPortraits现为14张（此前12张＋本轮2张原创图）；99张目录牌均有指定插画，Beta和打击/防御借图均为0。GeneralStrike/GeneralDefend移除铁甲战士CustomPortraitPath覆盖，复用GeneralCard→GeneralSupplementalPortraits及唯一FitPortrait/不透明底层。extract_basic_card_references.py --check只读核对四/六代人物图集和三张尖塔二PCK卡图；参考输入、完整提示词、成品尺寸/SHA256记入来源清单。SourceImages仅开发归档，不内嵌DLL；原创图只验证保留成品，不冒称原作提取图或可确定性重建。

- 本轮补齐8张Beta卡图：再来一波！、双英雄模式、为了王国！、联合阵线分别原样复制下载目录再来一波.png、双英雄模式.png、为了王国.png、联合阵线.png；6元3士兵将同名1/2截图左右拼接，别再点羊了将同名1/2截图上下拼接；建设阵地使用一代弓兵/兵营/法师/炮塔四张I级完整百科演示图组成四宫格；启动资金使用二代《前线》商店金币袋彩色图标。金币袋严格按iap_data.shop_data.coins.item_idx=6→ShopItemView的inaps_Icons_%04i和本地INAPP_NAME_0006核对，裁切完整inaps_Icons_0006，不用空白boardDrawings或顶部金币计数图。三组成品由imagegen组合，归档原件与成品哈希，不冒称逐字节重建；4张下载直用PNG保持字节不变。本轮扩展既有SupplementalPortraits/sources.json至12牌，GeneralSupplementalPortraits按稳定DesignId自动路由，基础/升级共用，继续唯一FitPortrait/防透蓝底层；无新增布局补丁，不改牌效、Power图标或声音。建设阵地复用BasicTowerPortraits已核对的4张I级来源，import_supplemental_portraits.py --check复查下载原件/原作商店绑定与裁图、成品尺寸/哈希；SourceImages仅作开发归档，不内嵌DLL。259项补充图、423项布局及既有回归通过，新图显示待反馈。已导入用户图片若原目录文件被移走，只可退回已入清单且SHA256一致的归档原件。

- 四张补充卡图：王国防空战使用腐化云鹰（五代enemy_small_stalker）、火箭骑兵（一代enemy_rocketeer）、粉尘飞蛾（五代enemy_dust_cryptid）的完整百科演示图横向拼接，重复写出的火箭骑兵按一种处理。五代严格沿EncyclopediaRoomView.show_detail→GD.notifications[template_name].image定位0024/0042，不用列表位置15/42或info.enc_icon38/47猜大图；一代按敌人列表21及原格式定位0021。三张原始裁图与名称/UI/绑定/图集哈希保存在SupplementalPortraits/SourceImages及sources.json；拼图由imagegen组合，保留三幅场景，属于加工成品，不冒称与原图逐字节一致。天意宝石使用桌面天意宝石.jpg，解码为PNG且RGB像素一致；你能走到这里很了不起、我的！分别原样复制桌面同名PNG，保留画面和文字。桌面原件与原作安装文件不修改。GeneralSupplementalPortraits按4个DesignId路由内嵌PNG并缓存不可变纹理，基础/升级共用；接入GeneralCard.CustomPortrait和既有GeneralTechnologyPortraits唯一FitPortrait/GeneralPortraitBackdrop，等比居中、防透蓝、复用节点恢复，不加新布局钩子、不改Power图标/声音或牌效。import_supplemental_portraits.py --check核对三张原作裁图、桌面原件/PNG像素和成品SHA256；拼图只验证保留成品哈希，不声称可确定性重建。SourceImages仅作开发来源归档，不内嵌进DLL。219项新卡图/423项布局及既有回归通过；原生显示待v0.13.20反馈。

- 6张英雄技能来源牌均找到原作释放音效：冰刺取四代艾斯酷特eiskalt_ice_peaks.sound_start；鼓舞取六代杰拉尔德inspire_courage的sound；勇气旗帜取四代banner_courage的旗帜命中与恢复启动两层声音；黑曜庇护取五代HeroSpaceElfBlackAegis施法声；誓言守护者取三代hero_elves_denas_ultimate的两句召集语音，按原sequence轮换；背负宿命之人取六代HeroGeraldFatedSurvivorCast。共8个原始Ogg、304635字节，无转码。19张科技来源牌不增加音效；后续技能若无可核实的释放声音，保持静默，不借用升级语音或其他技能音。GeneralHeroSkillAudio由GeneralActionCard、GeneralMultiplayerCard及独立GeneralGeneralEpic.OnPlay调用，仅IsFirstInSeries播放；多人指定队友牌须先通过目标校验，播放归施法者一次，不按受益玩家人数重复。基础/升级、手动/自动共用；重复结算、多段、Buff自然触发和描述预览不重播。独立AssetFile定位DLL原件，BaseLib SFX、原音量、非循环，声音异常不阻断牌效。展示进度弱附着PlayerCombatState、按玩家/DesignId隔离，本场保留、新战斗重置，不消耗玩法随机流。勇气旗帜两层同时播放，誓言守护者两句循环；出牌即播放，不复制背负宿命之人原动画1.2秒延时。extract_hero_skill_audio.py --check静态核对原实体/技能槽位animation/sound寄存器关系及plist路径、音频字节和哈希，不执行Lua、不改原作文件。251项音效专项通过，游戏听感已获v0.13.19用户反馈通过。

- 14种Power图标复用现有科技、英雄技能或法术PNG，不新增图片：科技11种为军团士兵、战地后勤、精良护甲、强化魔力、震骇效应、黑曜石箭头、月铸剑刃、放血射击、附魔护甲、高效补货、建筑大师；英雄技能2种为黑曜庇护、背负宿命之人；法术1种为皇家号令。GeneralTurnTowerDamagePower按GENERAL_RUNE_SHIELD复用六代原作法术PNG，皇家号令与为了王国！共用这一个Power和图标，不新增图片。GeneralCardPowerIcons严格按实际Power类型/CardId路由至GeneralTechnologyPortraits或GeneralHeroSpellPortraits缓存，沿用GeneralHeroPortraits既有Icon/BigIcon及唯一NPower.Reload小图/闪光调用点，覆盖血条下图标与悬停大图/HoverTip。原版力量/活力等状态不替换，也不因技能牌有图而新建Power。宿命消耗后的隐藏标记保持隐藏；其余非英雄Power余4种用途缺图（本轮另补冷却/双英雄）。原13种已获v0.13.19反馈；本轮14种路由共163项专项通过，新增皇家图标随v0.13.32待游戏反馈。

- 英雄牌先结算即时效果，再切换具名Power；新英雄不响应创建它的那次出牌。默认一名，双英雄模式允许两名不同英雄，满额替换最早获得者；同名重打不叠加、不刷新驻场顺序。双英雄模式1→0费、不可叠加，已实现。
- 每回合首次/第二张等计数按本人、战斗与英雄身份隔离；切走切回不刷新本回合记录。电云每回合首次将军直接攻击实际扣敌人生命获得7金币；波恩哈特仅将军直接攻击逐段加毒。塔、士兵、英雄附伤、持续伤害、自身灼伤/腐朽与生命支付均不触发这两项。
- 迪纳斯驻场每回合首次召集的新兵最大/当前生命+4，并通过原版StrengthPower获得2力量；不增加基础攻击字段。将召集来源PlayerChoiceContext传入英雄回调，力量留在该士兵身上、正常叠加/预览/伤害；切换英雄不刷新本回合次数，新英雄不追溯本牌先召集的骑士。
- 杰拉尔德1费8/10格挡，盾反按被将军格挡抵消的敌方攻击伤害；先古版1→0费12/15格挡、双倍反射，攻击牌使存活士兵各获1格挡/1力量。先古版与普通版为不同具名英雄、共用头像。
- 18张英雄牌与18种英雄Power共用17张原作头像，基础/升级同源，先古杰拉尔德复用Gerald；阿斯拉03、电云14、尼鲁第二图集03。小图/闪光及悬停大图均沿用已实现路由。
- 英雄语音17组、67个Ogg/69轮换位置。实际获得Power由AfterApplied播放Select；同名驻场英雄牌仅IsFirstInSeries播放下一句，顺序循环。进度弱附着于原生PlayerCombatState，仅展示用途，不保存玩法资源/随机流；按玩家和具名英雄隔离，本场切换/回合不重置、新战斗重置，普通/先古杰拉尔德共用文件但分别计数。四代三名用taunt首句代Select，天十原随机5位置按原表顺序循环且保留重复。BaseLib SFX、原用途音量、非循环；来源/顺序/哈希在HeroSelectionAudio/sources.json。声音记录必须用独立AssetFile定位内嵌资源，不得复用继承的ModSound.File（含播放ID前缀）；新增测试覆盖真实构造/资源读取到解码入口，v0.13.6已获用户实际语音反馈通过，不代表逐句/全部联机专项覆盖。

- 99张已补卡图的牌在NCard.%Portrait/%AncientPortrait下使用GeneralPortraitBackdrop不透明ColorRect（#2B2520FF，FullRect、ShowBehindParent、忽略鼠标），遮住透明像素和等比留白后方的原生青蓝可用提示层；保留插画比例、外沿提示光、原始PNG和英雄Power头像透明。沿用GeneralTechnologyPortraits唯一UpdatePortrait钩子，覆盖18英雄＋19科技＋18塔技能＋14英雄技能/法术＋12塔百科＋4基础塔建造牌及其等级选择图；复用时只创建一次，非适用卡牌隐藏，随原生插画显隐和CanvasGroup遮罩。不得全局关闭可用提示或给原始PNG永久填底。v0.13.13的399项真实钩子路由/复用检查和独立原生局部渲染探针通过，用户已确认透蓝修复无问题；v0.13.14扩展至423项并通过，新增卡图游戏显示已获本轮用户反馈通过；不扩大为全部先古/模糊遮罩或逐图专项通过。

- 19张科技相关卡图使用原作科技图标，清单Assets/TechnologyPortraits/sources.json，脚本extract_technology_portraits.py --check复现。一/二/三/六代绑定核对，四代军粮7/商人行会11/建筑大师13为原图与效果人工匹配；不可冒称UI绑定。震骇效应对应二代Shock and Awe（本地“震慑”），卡名保留。GeneralTechnologyPortraits按DesignId路由、等比居中并恢复复用节点布局；对应11种Power现复用科技图标，19张科技牌不加音效。

- 18张四级塔技能来源牌使用原作技能图标，资源及来源为Assets/TowerSkillPortraits，复现脚本extract_tower_skill_portraits.py --check。1—3/5代静态重建菜单条目核对技能名与image；四代按四级深渊恶魔quickmenu绑定，六代按研究表title_key→img（含狂袭箭矢终极技能）。只白名单解析字面量/本地化标记，不执行游戏Lua。基础/升级共用，GeneralTowerSkillPortraits按DesignId路由，与科技牌共用唯一等比布局钩子，恢复复用节点；知识之卷Power现复用同一技能图标，其他Power保持。群簇轰炸沿用卡名，原技能为群簇极限轰炸。

- 14张英雄技能/法术牌走GeneralHeroSpellPortraits，来源清单Assets/HeroSpellPortraits/sources.json，extract_hero_spell_portraits.py --check复现。冰刺取四代艾斯酷特冰峰；鼓舞取六代杰拉尔德英勇鼓舞；背负宿命之人取六代同名技能；闪电按用户指示取本机FL版收录的一代Flash图标。按DesignId、基础/升级同源，沿用唯一FitPortrait；不替换已接入的英雄头像/科技/塔技能卡图，黑曜庇护/背负宿命之人Power现复用技能图标，牌效保持。

- 12张四级塔牌使用原作百科大全的四级防御塔演示图：游侠匿所、神圣秩序、魔法师、特斯拉X104、火枪手要塞、蛮族大殿、咏剑士殿堂、T200型战斗机甲、自动钻地武器平台、炙热宝石、死灵墓、奥术弓手塔。一至三代按原tower_data表中的实体名、icon覆盖值或索引及encyclopedia_tower_fmt核对大图，三代奥术弓手为17、咏剑士为20，不能按列表位置直接取图；四代按encyclopedia_settings的level4实体和img_idx核对PC高清百科图。完整保留原演示画面和比例，不用缩略图或技能按钮；基础/升级共用，不改Power或牌效。 来源Assets/TowerPortraits/sources.json，extract_tower_portraits.py --check复现；GeneralTowerPortraits按DesignId路由并沿用唯一FitPortrait。

- 四张普通建造牌（修筑箭塔、征召步兵、设立法师塔、架设炮塔）基础/升级均固定使用一代I级百科演示图。建设选择牌通过ConstructionChoiceLevel显示目标I—III级，共12张演示图；IV选项按ConstructionChoiceBranch复用现有分支图。普通牌升级不换成II级图，选择等级仅为展示元数据，不改建造结算。原图由一代tower_data实体、icon/索引、encyclopedia_tower_fmt与百科UI绑定定位，完整裁出高清图集画面并保持比例；不使用建造按钮或技能图标。资源/来源清单为Assets/BasicTowerPortraits，extract_basic_tower_portraits.py --check逐字节复核。GeneralBasicTowerPortraits优先接入CustomPortrait，复用唯一FitPortrait及不透明底层；不另加布局钩子、不改Power或牌效。新增4张目录卡图与8张仅菜单使用的等级变体，不增加卡牌数量。

### 防御塔与增伤

- 18张防御塔技能来源牌按TowerSkillPortraits清单接入原作技能升级音效，共18个原始Ogg、403968字节，无转码。其中17张按原建造菜单的upgrade_power与技能名称/图片绑定核对；狂袭箭矢是六代研究终极技能，无战斗菜单升级语音，使用原研究购买的GUIBuyUpgrade通用升级声，来源清单明确区分。四代完美风暴核对deep_devils_storm_upgrade与技能upgrade_sound，不使用攻击声。GeneralTowerSkillAudio从GeneralActionCard及独立GeneralSwordThrust.OnPlay调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，同次重复结算、多段、塔行动和预览不额外播放。以独立AssetFile读取DLL内嵌原件，经BaseLib SFX保留原音量、非循环；声音异常不阻断牌效。展示进度弱附着PlayerCombatState，按玩家/DesignId隔离，本场保留、新战斗重置，不占玩法随机流或存档。本轮各组均为单音。extract_tower_skill_audio.py --check只静态解析原作菜单字面表、研究购买queue调用和plist，复核绑定/哈希，不执行Lua、不修改原作文件。657项音效专项通过，随v0.13.19获本批听感反馈，不补造v0.13.18标签。

- 这18张牌中只有知识之卷为能力牌：GeneralTowerSkillPortraits按GeneralPassivePower.CardId复用现有GENERAL_ROYAL_ARSENAL技能PNG及纹理缓存，不新增图片。血条下小图、闪光、悬停大图和HoverTip共用技能图标；接入既有GeneralHeroPortraits图标入口及唯一NPower.Reload调用点，不添加第二套Reload补丁。其他技能牌不新增Power；其余非英雄Power缺图由21减至20种。60项图标专项通过，游戏显示已获v0.13.19用户反馈通过。

- 防御塔Buff使用16张原作建造菜单图标：I—III四系分别共用一代Archers/Barracks/Mages/Artillery图，达到IV后按ActiveBranch换12个分支图，未到IV保持基础图；四个上限解锁Power复用基础塔图。一至三代按tower_menus_data的tw_upgrade/action_arg/tt_title→image核对，四代按metagame_settings的tower_groups.quickmenu.main_level→main_icon核对（炙热宝石/死灵墓为塔组各等级共用的建造按钮），不用百科演示图、技能图或通用升级箭头。来源Assets/TowerPowerIcons/sources.json，extract_tower_power_icons.py --check逐字节复现；保留原比例、透明和原按钮边框。GeneralTowerIcons仅缓存不可变纹理，按实时Power等级/分支路由Icon/BigIcon；沿用既有NPower.Reload的英雄/塔共享CombatIcon与CombatFlashIcon调用点，不增加第二个Reload转译补丁。原生OnDisplayAmountChanged前为塔/解锁Power调用Reload，确保升级及同级替换时图像先于闪光刷新；不改变等级数字、玩法、英雄头像、卡图或其他Power图标。 v0.13.16已获用户游戏反馈通过；本轮不改图标或玩法，未据此认定所有读档、联机与遮罩组合均已验收。

- 基础塔音效为四组13个原作Ogg（222584字节），来源Assets/BasicTowerAudio/sources.json及extract_basic_tower_audio.py --check。原kr1/game_templates.lua的tower_archer_1/barrack_1/mage_1/engineer_1分别绑定ArcherTaunt/BarrackTaunt/MageTaunt/EngineerTaunt；II/III直接继承I，无insert覆盖，按原sounds.lua完整sequence顺序循环（箭3/兵4/法3/炮3）、gain=0.6、非循环、无转码。GeneralBasicTowerAudio复用已验证的BaseLib ModSound/SFX模式，以独立AssetFile读取DLL；进度弱附着PlayerCombatState、按玩家/塔系隔离，普通牌和确认选择共用，本场跨回合保留、新战斗重置，不占玩法随机流或存档。GeneralTowerCmd.BuildWithAudio先await原Build，再核实等级实际增加才播放；普通四牌仅IsFirstInSeries走此包装，重复结算继续原Build。建设阵地、两种初始遗物及建筑大师的真实选择确认共用包装，不在选择卡OnPlay或预览时播放；不改原Build签名或牌效。普通牌升已解锁IV仍播放本牌基础塔组；IV能力牌继续既有GeneralTowerAudio，不重复基础音效。腐化药剂等直接Build及塔行动保持静默。 本地240项专项及全部回归通过，v0.13.15基础塔音效已获用户反馈通过并清理。

- 四级塔建造音效覆盖12张牌、28个Ogg/27个轮换位置，原作事件与文件见TowerBuildAudio/sources.json。GeneralTowerCard仅在CardPlay.IsFirstInSeries调用GeneralTowerAudio.PlayBuild；基础/升级、手动/自动打出共用，未到IV也随打牌播放，重复结算不重播。建造牌、初始遗物、药水及直接Build/SelectBranch不额外播放该语音；塔行动也不播放。原建造事件为sequence的按原组顺序循环，按玩家/塔分支弱附着PlayerCombatState，本场保留、新战斗重置；不消费玩法随机流。T200保留Ready＋Spawn两层同时播放，四代炙热宝石/死灵墓取level4的build_taunt_4。保留原gain、BaseLib SFX与非循环；独立AssetFile定位内嵌Ogg，不使用ModSound.File作资源名。提取--check逐字节复核原作绑定/音频，747项本地检查覆盖真实构造/解码入口与OnPlay；实际听感待v0.13.12用户复测。

- 四固定塔位，I—IV等级；默认上限III。IV能力牌先保存/替换分支并以不可叠加Power解锁本塔系IV，再升1级；真正达IV才启用分支。同系互换、不同系共存，不能建出无分支IV。
- 非炮IV牌1→0费，炮系IV牌2→1费，升级仅降费。III基础与分支重合行动合并一次：游侠总共4伤害＋1中毒，魔法师8穿透/-1敏捷/1回合诅咒；炮塔穿透/+9仅一份。
- 箭塔每张单体攻击后随机1/2/4伤害，不吃力量/虚弱/易伤；炮塔全部群体攻击穿透且每段+3/6/9；法师每本人回合第2张技能后随机3/5/7穿透、同一存活目标-1敏捷。不绑定法术。
- 兵营每次实际升级含0→I立即召集当前等级/分支兵种，保留自动补兵等待进度；I—III每2回合，神圣秩序2、蛮族大殿1、咏剑士殿堂2。同级IV切换不赠士兵、不改已有实体。
- “触发N次塔效果”逐次执行当前基础行动及附带状态，推进火枪手3次、奥术弓手/死灵墓2次计数，到阈值正常追加；不直接重复整套周期效果、不推进游侠回合计时、不消耗/刷新法师自然机会。无塔/无目标不造塔、不虚增计数。
- 通用塔增伤覆盖箭/炮/法师及IV所有行动、命令行动、导弹/射线/闪电/爆炸；炮塔仅增加其对群体牌的附加贡献，不重复增加整张牌本体。不包括兵营士兵。强化魔力仅加法师塔行动。
- 知识之卷不可叠加，50%/100%增加本人全部对敌伤害，含塔、士兵、英雄被动和持续伤害；不增加状态层数/时间，不增加自伤、生命支付或敌人自身来源伤害。

### 士兵及兼容修复

- 每玩家最多3名GeneralSoldier混编，原生奥斯蒂不占名额；所有召集来源共用。满员自动退场最早存活者，替换不算死亡。本人回合末自然攻击，也可按牌面额外命令攻击。
- 敌方攻击先结算受益玩家格挡，再由其最早召集的存活士兵承受剩余攻击；普通士兵溢出直达主人、不接力。咏剑士承受整次、溢出不伤主人，仅限敌人攻击，不代付生命或承担状态失血。
- 民兵6/2、步兵8/3、骑士10/4、圣骑士12/3、蛮族8/5、沙漠勇士6/3、咏剑士10/3、守墓石像鬼10/2（生命/攻击）。不吃将军力量/虚弱及士兵虚弱，受士兵自身力量和目标易伤；正常受格挡。
- 圣骑士每本人回合开始自疗4，从召集当回合末起独立交替单体3/全体6神圣打击，圣击由本人发动并替代普通攻击。咏剑士同目标两段，目标死亡停止；蛮族攻击后对其他敌人2伤害。基本兵种额外候选特性与沙躯不自动启用。
- 直接攻击士兵的荆棘等反伤先扣该士兵自身格挡/生命，不消耗主人格挡、不转前排、致死溢出不伤主人。GeneralSoldierDamagePatches仅替换原生Damage异步体中一次格挡归属查询，要求精确匹配一处，不改真实PetOwner或奥斯蒂行为。
- GeneralCombatPatches.SoldierIgnoresPersonalHive仅跳过GeneralSoldier来源的PersonalHivePower状态牌生成，并返回Task.CompletedTask；将军本人/原版奥斯蒂仍走原版。群攻、多段、队友士兵同样不塞牌，伤害/荆棘/回合继续正常。
- 士兵固定间距、独立原生血条、伤害跳字、头顶原版攻击意图图标已实现；预览不提前选敌、不消费随机流、不发起攻击。8种士兵本体已替换为原作逐帧图：民兵/步兵/骑士使用一代I—III兵营单位，圣骑士/蛮族使用一代各自四级兵营单位，咏剑士使用三代soldier_blade，沙漠勇士使用二代soldier_sand_warrior，守墓石像鬼使用四代fallen_ones_gargoyle。每种均有待机、普通攻击和死亡动作；圣骑士额外使用一代soldier_paladin_holystrike（31—59帧）及decal_paladin_holystrike（1—12帧），自然第二次攻击的全体6伤害由本人发动，卡牌命令仍为普通攻击、不推进圣击周期。原有生命/攻击/承伤/力量/易伤及荆棘/蜂房规则不变。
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

- 灵魂冲击使用独立GeneralSoulImpactEffects控制器，GeneralCombatEffects.PlayCard只进入一次该路由，不再用通用soulHoming路径。Plan按原作安排4主冲击（0/0.8/1.6/2.4秒）和2单次风暴（0.8/1.2秒），每次独立25%产生1秒后的同点回响；每条光束的射线本体与7段run粒子和原爆炸同时出现，0.566秒后向最多4名不同的已有敌人释放幽魂。原生0.5秒衰减冲量、45度向上分散、5速度上限、120力上限及10追踪倍率逐步积分，原单帧尾迹每0.03秒生成、0.25秒缩小淡出；不再固定0.22秒到达或0.04秒折线转向。HD贴图统一2倍/原生世界坐标4倍，运动固定60Hz子步、原图30FPS；沿用已确认的SoulHit原画布(.5,.5)轴心。每次施法可变状态附着唯一房间节点/补间，房间退出取消，全部层播放完提前清理，幽魂6秒异常寿命上限；玩法随机流、伤害、状态、冷却和存档不变。皇家无纸花/法术Buff图标和火雨0.3秒下落保持。 其他20条路由按原控制器复核，其中15套表现程序修正。揭示弱点换成58帧鹰＋第28帧后标记start/idle/fade；霰弹同时六发、飞行4—8帧；弹幕采用600单位/秒直线与3帧间隔；远古橡木矛使用真正飞行帧、14帧抛物线。烈焰火柱每2帧铺一段、六段后第12帧升柱；终结一钉改射线，hit_time/hit_delay/ray_duration共用同一ts，命中第3帧而非把等待相加；群簇七枚碎片各按10/30+i/30×整数1或2飞行。守护圣域第6帧插入地印/护盾/治疗；凛冬补艾罗拉和雾气、六轮18冰刺，按最长一循环共享退场时点；传送粒子直接idle，先完成粒子out再关符印，传送两闪间隔0.44秒。四代风暴云原生cooldown/action_time均为0，立即shoot/发射，再回travel，恢复65地面高度、±3晃动及0.3/0.5秒渐显隐。狂袭箭矢按fixed_height=35计算飞行与0.3秒间隔；闪电每次已选目标只显示一道原作射线和一轮20滴雨。静态路径映射、确定性散布、持续场一循环后保持末帧及有限环境粒子为明确适配；不导入原作伤害、不改变99牌效果。
- 特效完整性必须检查原作控制器的发射次数、子弹/粒子/命中/残留及入场/循环/退场，不得把一个clip解码成功当成整套特效完成。至少保留缺阶段能失败的回归与完整时间线截图；完整时长包括静态残留和退场，全部21条路由保留源帧速与时钟，不再自动压到2.5秒；法术释放/落点/顺序以原作优先，不统一倍速、不压缩源波次；用户最新确认持续场只播一个完整循环；新增明确例外为火雨飞行0.3秒（5/3运动倍率）与皇家号令不显示纸花，灵魂冲击优先按本轮已检查的原生满级控制器执行，不再保留0.22秒/0.04秒调速方案；其他法术已确认例外保持。原配置字段、坐标缩放、控制器触发/运动和实际游戏对照分开核验，未验证控制器不得称完全还原；原作未提供帧的定义如圣域proj不能借图冒充完整。画面排程与牌效/随机目标分开，反馈认可范围单独记录。

- 本轮逐条追踪20张非灵魂冲击主动牌的模板、控制函数和图集，docs/reference/kr-effect-controllers.json记录16份原始文件、32段Lua函数及6段KRCOFollowTarget原生RVA/SHA256；check_effect_controller_sources.py从现装原作ZIP/EXE只读核对，不执行Lua。可读反编译只作辅助，复杂函数按原始字节码追踪。灵魂冲击既有12段原生代码证据与专用控制器保持；未恢复完整C++引擎、不把局部哈希锁定视为完整程序语义证明。当前99图集/2177帧/19642770字节；新增鹰标记、艾罗拉/雾气、霰弹烟气与熔岩变体，远古橡木矛改用真正飞行图，其余旧原图保留供来源审计，未引用的旧片段不再填充播放。 v0.13.34 Release/SmokeTests零警告零错误，5196项特效专项及全部99牌既有回归通过。check_effect_controller_ports.py先因揭示弱点误用激光失败，修正后通过六发霰弹、地面六段火迹、射线命中同一时钟、七片不同飞行时间、鹰标记、凛冬18冰刺/艾罗拉/雾气、粒子先退场和云立即发射检查。16源文件/32 Lua函数/6云代码区域及既有12段灵魂代码哈希复核通过；99图集2177帧提取--check通过。独立原生引擎20路由607节点全部清理，8时点截图检查，火雨10颗/10命中保持。独立探针与测试模式不是实际C#游戏显示验收；v0.13.33灵魂冲击已获用户确认，用户本轮确认v0.13.34法术和塔技能动画没有问题，联机/读档和全部原生引擎等价未扩大认定。

### 法术与持续状态

- 8张原作法术来源牌（天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击）使用对应原作攻击/施法音效，共14 Ogg＋1 WAV、707365字节。火雨取FireballHit命中声；闪电取本机FL收录的一代PowerLightning原WAV；援军取ReinforcementTaunt；凛冬取基础施法声；灵魂冲击取爆炸组；皇家号令取一级皇家诏令施法；传送符印取传送进出声；闪电箭打击取CommonLightning。援军4、灵魂冲击3、闪电箭打击3变体按原表顺序轮换，其余单音；原组随机/无顺序时也使用列出顺序，不占玩法随机流。GeneralSpellAudio由GeneralActionCard和独立GeneralRainOfFire的OnPlay入口调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，重复结算、多段伤害、冷却进入/返回、描述预览和持续伤害不额外播放。进度弱附着PlayerCombatState，按玩家和DesignId隔离，同名副本共享本场顺序、回合不重置、新战斗重置。独立AssetFile读取DLL内嵌原件，Ogg走AudioStreamOggVorbis、WAV走AudioStreamWav，保留原音量、非循环及BaseLib SFX；播放异常不阻断牌效。烈焰火柱/完美风暴是塔技能来源、冰刺是英雄技能，本次不因法术词条扩大音效范围。来源Assets/SpellAudio/sources.json，extract_spell_audio.py --check复核原作绑定与音频字节；不执行Lua、不改原作文件、不新增PCK。354项本地专项及既有回归通过，随v0.13.19获本批听感反馈，不补造v0.13.17标签。

- 10张法术走GeneralSpellCard与BaseLib CustomPile，每玩家/副本独立计时，最后一次回放后启动一次冷却；BeforeHandDraw自然减1，归零随机插回抽牌堆、其他牌顺序保持。正常消耗/临时复制移除优先。
- 主动缩减最低1；侏儒技术按牌面例外直接取回所有冷却法术并临时减费；玄奥研究对所选手牌法术本战费用置0，高效补货逐次减费。临时本回合降费与本战费用修改沿用原版持续期，不因冷却复制/重建牌。
- 流血在持有者所属方BeforeSideTurnEnd按层数失血、不衰减；目标存活且层数≥10，在AfterSideTurnEndLate加1易伤。放血射击等来源均已实现。
- 灼伤在敌方AfterSideTurnStart、清空格挡后且行动前按层数失血，连续两次、不衰减；成功叠层整体刷新2，人工制品挡住不刷新。诅咒同阶段失血4，敌方回合末减持续时间，重复仅加时间、25%倍率不叠。保留0.11.2致死不中断其他敌人的修复。

### 物品、事件、对白与多人

- 六件遗物/三瓶药水使用独立自有池，IsShared=false，正常获取仅本人专属＋通用池；图鉴/控制台注册不扩大自然掉落，显式授予例外。不加全局禁取得补丁。
- 初始艾纳妮之泪开战选1塔系建I，腐化版由欧洛巴斯之触替换后选2不同塔系各建I；不进入普通遗物袋。其余4件普通/罕见/稀有/商店各一。仅远古战锤显示计数，每累计3张攻击牌全体6＋1虚弱，跨回合累计、每战清零。烈阳宝石每本人回合首次实际建造/升级获1能量，开战预建奖励等能量重置后发放。
- GeneralRelicPool.GetUnlockedRelics保留全部6件供解锁/图鉴，普通袋Starter过滤另走原版。圣剑WasUsed整局持久保存；背负宿命之人本战仅一次、不可叠加，圣剑/宿命同击只触发一项。
- 药水普通神奇药酒召集1步兵，罕见冰冻药水全体2虚弱＋8格挡，稀有腐化药剂建造/升级四塔各1级后本人失去2生命；不授予IV分支、不额外行动，自损不经士兵、不保底1生命。均CombatOnly。
- 六遗物/三药水9张v01母版均已获用户确认并授权接入，docs/art/general/items原样锁定1254×1254 RGBA及输入哈希。import_general_item_art.py导出27PNG：遗物小图/白轮廓85×85，药水80×80，大图256×256；整画布等比缩放，仅导出副本清除Alpha<32及透明RGB、白轮廓膨胀1px，不重画/抠裁母版。GeneralItemArt以DesignId路由27个精确白名单路径，Initialize提前TakeOverPath发布；直接ResourceLoader的Exists/Load及大图回退检查可识别，沿用GeneralUIAssets唯一AssetCache归属/线程预载绕开，避免跨菜单Dispose释放，无新增NRelic/NPotion补丁。140专项/189来源/27纹理原生加载与独立截图通过，实际游戏显示已获v0.13.42包级反馈通过。原生计数/状态灰置/小大图和其他角色逻辑保持；物品缺图9→0；两事件主图已在v0.13.43接入，游戏显示待测。独立瓶型改编与四代马利克战锤来源边界继续保留，不把母版认可当作全部游戏界面验收。
- 事件插画：用户已确认docs/art/general/events/Candidates的两张v01并授权接入。原样保留1774×887 RGB及SHA256；安布拉参考二代终战关卡/漫画04与finalBoss实体（青色双眼），魔眼参考五代关卡/漫画04—05、实际魔眼/教徒和现代漫画画风。Mod封印遗迹与再次集结不冒称原作现成画面。GeneralEventArt按两个稳定DesignId路由，BaseLib CustomInitialPortraitPath→EventModel.CreateInitialPortrait→NEventLayout；Entry提前TakeOverPath，扩展现有唯一AssetCache归属/预载补丁，严格只处理两路径，不新增布局补丁、存档或玩法随机。原生2560×1200框stretch5完整等比居中；结局刷新不换图，战斗返回新布局重读同路径。23模型/六结局专项、54来源与2纹理原生独立显示通过；v0.13.43临时包待用户测试，测试后按event-art基线after→Remove→cleanup，不提前建立验收标签。
- 两事件已实现：安布拉封印仅单人将军第二幕以后，魔眼决战仅第一幕未知房间，每局各至多一次。魔眼胜利100金币＋2正常袋遗物＋原版Boss稀有牌三选一；不另发普通战斗奖励或地图Boss结算。显式控制台可绕过自然候选限制。
- 魔眼基础意图16、8×2，召唤施加2虚弱，仆从6/触手9；原生意图会受力量/虚弱等修正。排查旧数值须核对实际加载DLL与原生意图，测试要设置LocalContext.NetId才能覆盖本地玩家预览修正；无虚弱显示旧数值尚未复现，不只凭源码或虚弱推断关闭问题。旧包Entry启动日志硬编码0.13.13；v0.13.16改为读取内嵌同源清单version，避免再误报旧版本。
- 两张先古牌稳定ID保留，杰拉尔德经古老牙齿转化；背负宿命之人经达弗尘封魔典指定获得升级牌。不得让其自然混入常规奖励。
- 专属对话21段57句覆盖8位先古之民及建筑师，使用真实角色Entry与BaseLib分组；保留全局firstVisitEver优先、访问/胜利索引、原版WinRun/Both收尾。用户已确认正常通关，无新增对白配音。
- 五张多人牌均已实现并于v0.13.0获用户反馈通过；每受益玩家各自控制士兵、承伤、塔和增伤。建筑大师由每名受益Player选择空塔位建I、满塔不升级，独立GeneralArchitectPower持续增伤2/3；不得由施法者替队友选塔。

## 文档、描述与版本维护

- 设计修改直接更新总览原章节及JSON正式cards，执行`python scripts/export_design_cards.py`同步卡牌/兵种标记段和CSV；先合并用户手改。不得用追加修订章代替原条目。角色、遗物、药水、事件、对白同理。
- 费用不写卡牌正文，标准消耗/保留/固有/虚无由CardKeyword自动追加；即时动态数值用DamageVar/BlockVar及diff()。升级只对变化数字/文字局部IfUpgraded:show，共同正文置于分支外；只降费不标绿正文。必须核对真实GetDescriptionForUpgradePreview。
- `generate_card_catalog.py`同步99张本地化并只创建缺失模型，不覆盖既有逻辑；Build-General.ps1先--check。对白改总览原段后运行`sync_dialogue_catalog.py`。
- 三文档维护必须执行本文开头的优先工作守则，以及[开发文档第7.1节](docs/DEVELOPMENT.md#71-三份文档同步与完成核验)；保存、磁盘回读、差异核对和适用检查均为完成条件，不能只更新页首状态。
- Git跟踪源码/脚本/测试/正式数据/文档，忽略.work、artifacts、bin/obj、依赖程序集、反编译材料及个人缓存。仅管理本地仓库；远程创建/推送需另有用户指示。
- 游戏复测通过后：确认退出→本轮文件归属核验→Remove→原before哈希/完整集合核对→同步文档→提交→创建新v版本附注标签。不得为失败/未测版本造验收标签或强制覆盖旧标签。首次基线v0.2.1，最近v0.13.36；仅文档维护另作提交、不升游戏版本。

## 部署与下一步

- v0.13.36用户游戏反馈通过，确认无游戏进程后，general-character-animation-baseline.py after核验两部署文件归属/哈希，Deploy-General.ps1 -Mode Remove仅删除本轮DLL/清单及空目录，再以cleanup核对game-general-character-animation-before.json。receipt=removed、mods/KingdomGeneral不存在，6本体/8其他Mod SHA256及完整集合一致；源码与artifacts保留。保存本地v0.13.36验收，不补造v0.13.35标签，不修改既有标签。

- 用户确认v0.13.34测试无问题；确认无游戏进程后controller-baseline.py after核验两部署文件归属/哈希，Deploy-General.ps1 -Mode Remove删除，再以cleanup复核game-controller-before.json的6本体/8其他Mod SHA256及完整集合一致，receipt=removed、mods/KingdomGeneral不存在。源码与artifacts保留，验收提交be8fe43及附注标签v0.13.34已保存；不改已有标签，不扩大为完整原生引擎、联机或读档等价。

- v0.13.25魔眼居中放大及五代末关BGM已获用户“没有问题”反馈（实现9009e16），游戏已退出。overseer-presentation-baseline.py after核验两文件归属/哈希后执行Remove与cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256及完整文件集合与原before一致。仅删除本轮DLL/清单和空目录；保存v0.13.25验收，不补造v0.13.24标签，不扩大为全部读档/联机验证。

- v0.13.23士兵原作图片与动画已获用户“可以，没有问题”反馈通过（实现86fc505）。确认游戏退出后，soldier-animation-baseline.py after核验本轮两文件归属/哈希，再执行Deploy-General.ps1 -Mode Remove及cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256及完整文件集合与原before一致。仅删除本轮DLL/清单和空目录，源码/artifacts保留；保存本地验收，不扩大为全部联机/读档专项。

- v0.13.22打击/防御卡图已获用户“没有问题”反馈（实现ba80048）。确认无游戏进程后，basic-card-art-baseline.py after核验归属→Deploy-General.ps1 Remove→cleanup完成；receipt=removed、临时目录不存在，6本体/8其他Mod的SHA256及完整集合与原before一致。此前素材保留，不补造v0.13.20/21标签，不扩大为全部读档/联机专项通过。

- v0.13.19已获用户“这些都没有问题”反馈，覆盖本批英雄技能释放音效与科技/英雄技能Buff图标，以及随包保留的法术/塔技能音画。确认游戏退出后已按hero-skill-media原before核验归属、Remove及cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256和完整集合一致。保存v0.13.19验收，不补造v0.13.17/18标签，不扩大为逐句语音、联机或读档全部通过。

- v0.13.20四张补充卡图旧包尚未单独验收；确认无游戏进程，supplemental-portraits-baseline.py after核验归属后按receipt Remove及cleanup，临时目录已删除，6本体/8其他Mod SHA256和完整集合与原before一致。四张卡图随v0.13.21保留，不创建v0.13.20标签。

- v0.13.21临时包已在确认无游戏进程后核验receipt，执行remaining-card-art-baseline.py after→Remove→cleanup，所属两文件和空目录已删除，6本体/8其他Mod的SHA256与完整集合对照原before一致；此前12张补图保留。未创建v0.13.21验收标签。

- 唯一授权临时目录：`D:/steam/steamapps/common/Slay the Spire 2/mods/KingdomGeneral`。只装本轮DLL/清单，测试结束且退出后必须删除；按receipt核对绝对目录/文件哈希，只删所属两文件及空目录，不递归清理未知内容。
- v0.13.13卡图透蓝修复已获用户反馈通过；确认游戏进程退出，portrait-backdrop-baseline.py after核验两文件归属及哈希后执行Deploy-General.ps1 -Mode Remove，再执行cleanup。上轮清理时receipt=removed、mods/KingdomGeneral不存在，game-portrait-backdrop-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致。源码与artifacts保留；下轮部署另建独立基线。v0.13.11/12未补验收标签；保留的塔百科卡图与建造音效不据本次透蓝反馈视为逐项专项通过。
- v0.13.14基础塔百科卡图已获用户“没有问题”反馈，游戏进程已退出；按本轮receipt核验两文件后执行Remove及basic-tower-art-baseline.py cleanup。临时目录已删除，receipt=removed，6本体/8其他Mod的SHA256及完整集合与原before一致。实现提交f4ed013，保存v0.13.14验收；此前未单项验收的音效、读档与联机专项不扩大认定。
- v0.13.15基础塔建造音效已获用户“没有问题”反馈，游戏进程已退出；按本轮receipt核验两文件后执行Remove及basic-tower-audio-baseline.py cleanup。临时目录已删除，receipt=removed，6本体/8其他Mod的SHA256及完整集合与原before一致。实现提交fcc2908，保存v0.13.15验收；本次反馈不扩大为全部语音、读档或联机专项通过。
- v0.13.16塔Buff图标已获用户“没有问题”反馈，实现提交d1379a9。确认游戏退出后，tower-power-icons-baseline.py after核验两文件归属/哈希，执行Deploy-General.ps1 -Mode Remove及cleanup；receipt=removed、mods/KingdomGeneral不存在。game-tower-power-icons-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致，仅删除本轮DLL/清单和空目录。源码/artifacts保留，保存v0.13.16验收，不补造旧标签或扩大本次反馈范围。
- 当前99张已补卡图，无Beta或借图；8士兵及3事件敌人本体/动画、魔眼居中放大/BGM已获用户反馈通过。21牌/99组特效已接入；灵魂冲击v0.13.33已认可并清理。本轮15套表现修正已获v0.13.34反馈通过并清理；六代剧情取材已完成，露面资深统帅形象获认可，选角海报v03保持；将军单位7套84帧已接入v0.13.36并获本轮用户反馈通过、临时包已清理。角色剩余7视觉接口及余4种Power图标仍待补；物品9主题及事件2主图已接入，事件图待v0.13.43游戏复测；完整读档/联机与各窗口比例另行验证。
- 需继续验证：英雄卡图专项、逐英雄逐句/联机语音、完整战斗读档、断线重连和平衡。v0.13.13反馈覆盖本次卡图透蓝修复，不扩大为上述专项全部通过。
