# 《杀戮尖塔 2》“将军”角色 Mod：开发与工作文档

更新日期：2026-12-22（Asia/Shanghai）。2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 GitHub 原仓库仅公开最新版 [v0.19.2 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)。 Steam 工坊原条目 3824434334 的新版元数据、文件大小及完整改动说明已回读核验；官方工具最终回执超时，主页新版介绍刷新未独立确认。

已验收基线记录（v0.16.3，仅描述当时）：v0.16.3按用户要求对齐原版闪躲翻滚：军团士兵立即10/14、延迟6/8的基础数值不变，延迟值在打出时按敏捷/脆弱/坚定不移及适用遗物锁定，Power数字与说明显示锁定值。在AfterBlockCleared以Unpowered发放，不在下回合重新应用敏捷或脆弱；融入黑暗按原版仍可修正非卡牌格挡。移除v0.16.2动态观察者及待结算CardPlay队列。30项原版对照、修订后的32/14项旧专项、46项平衡检查和全部回归通过；2026-10-22用户已验收v0.16.3，随后为工坊订阅测试明确要求删除手动部署；已按原回执核验并删除两文件及空目录，手动部署已清理，原before核对6本体/8其他Mod和完整集合保持，未改工坊下载内容，等待工坊版游戏反馈。已创建附注标签v0.16.3（a2460b2）；同源试玩ZIP已生成，93,215,788字节，CRC/实际解压/逐文件SHA256及中文说明UTF-8 BOM/CRLF均通过，五份历史ZIP保持原字节。

历史v0.16.3手动版曾于2026-10-22为工坊测试清理，其记录保留；2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

## 1. 接手时先读

先读根目录[AGENTS.md](../AGENTS.md)、本文第1—11节及[将军角色设计总览](将军角色设计总览.md)，再按用户最新任务阅读代码。总览记录当前设计，本文保存开发方法与执行证据，AGENTS提供接手约定。开工即把三文档同步纳入本轮完成条件；执行AGENTS开头的优先工作守则及本文第7.1节，不能做完代码后仅口头声称文档已更新。第12节是历史工作记录，其中“本轮”“待实现”“最近版本”仅描述当时，不能覆盖前文现状。

当前98种牌效全部接入；18英雄牌、18科技、18四级塔技能、14英雄技能/法术、12四级塔百科和4普通建造牌共84张使用原作图，另有12张补充图＋2张原创图，合计98张；Beta和借图均为0。18英雄Power及英雄17组67 Ogg/69轮换位置保持，另有IV塔12组28 Ogg/27轮换位置、基础塔四组13 Ogg，8张原作法术来源牌14 Ogg＋1 WAV，本轮18张塔技能来源牌新增18 Ogg及知识之卷Power技能图标；资源接入、本地验证、原生显示反馈分别统计。 现有6张英雄技能牌8 Ogg及13种科技/英雄技能/法术Power图标，科技牌不加音效。

卡牌唯一正式数据为[general-cards.json](design/general-cards.json)，[CSV](design/general-cards.csv)与总览逐牌段由导出脚本同步。常规87＋基础4＋多人5＋先古2＝98；常规20普通/39罕见/28稀有、32攻击/32技能/23能力，全目录33攻击/40技能/25能力。9种兵种设计中8种启用，黑暗骑士仅候选。

v0.16.3按用户要求对齐原版闪躲翻滚：军团士兵立即10/14、延迟6/8的基础数值不变，延迟值在打出时按敏捷/脆弱/坚定不移及适用遗物锁定，Power数字与说明显示锁定值。在AfterBlockCleared以Unpowered发放，不在下回合重新应用敏捷或脆弱；融入黑暗按原版仍可修正非卡牌格挡。移除v0.16.2动态观察者及待结算CardPlay队列。30项原版对照、修订后的32/14项旧专项、46项平衡检查和全部回归通过；2026-10-22用户已验收v0.16.3，随后为工坊订阅测试明确要求删除手动部署；已按原回执核验并删除两文件及空目录，手动部署已清理，原before核对6本体/8其他Mod和完整集合保持，未改工坊下载内容，等待工坊版游戏反馈。已创建附注标签v0.16.3（a2460b2）；同源试玩ZIP已生成，93,215,788字节，CRC/实际解压/逐文件SHA256及中文说明UTF-8 BOM/CRLF均通过，五份历史ZIP保持原字节。

## 2. 已确认需求与角色身份

- “将军”为《王国保卫战》关卡简介中对玩家指挥官的称呼，不替换成某个具名英雄；核心是英雄、塔、法术与独立士兵调遣，并加入原作梗卡。
- 取材扩展为本机王国保卫战1—6代。原作名称/文本与Mod回合制数值分开；不得将跨代整合设定说成官方已确定的同一人物生平。
- 起始75生命、99金币，4打击/4防御/建设阵地/杰拉尔德、艾纳妮之泪。75是已编码的测试值，最终平衡未定；不每战回满。选角介绍保留用户指定身份称谓并分两段，正文见总览。
- 所有设计与说明集中在固定总览原章节；卡牌改动同时改正式牌表，不追加修订章节。每轮同步AGENTS、开发文档和总览的正文及状态。
- 临时部署仅到指定mods/KingdomGeneral，测试结束且游戏退出后必须删除，不修改本体/其他Mod。每次用户测试通过后完成清理核验再保存本地Git版本。

### 将军人物剧情取材、立绘与选角海报

联机宝箱手势：新增指向、石头、布、剪刀4张422×1200透明PNG，沿用原生NHandImage指向锚点(163,10)、猜拳锚点(197,600)、玩家旋转及交互。将军银甲/金边/蓝袖/棕手套造型；剪刀按用户反馈改为手背朝观者。GeneralHandAssets仅替换将军四个原生纹理getter，路径纳入GeneralUIAssets既有资源归属/预加载绕开；不修改其他角色。母版与格式参考在docs/art/general/hands，导出参数/哈希及脚本可重建；初次生成逐字提示词未找回，已明确记录，不冒称完整提示词。17项资源/真实getter检查和独立引擎PNG加载截图通过；实际宝箱位置、四人旋转与猜拳反馈待游戏验证。

联合阵线图标使用用户2026-11-01附图确认的v04：绿色死灵法师与紫金奥术法师双人半身，五代奥术法师单位图为人物参考；黄色为衣领/衣服镶边，无胡须，脸部省略眼鼻嘴细节。1254×1254透明母版和完整末次提示词/输入顺序/哈希保存在docs/art/general/power-icons；导出256×256透明PNG并加入GeneralMechanismPowerIcons第三条白名单，沿用唯一NPower.Reload小图/闪光及大图/HoverTip入口。三种原创机制图标共72项模型/资源/路由检查通过；本图随v0.17.2获用户本轮包级反馈通过，完整联机/读档组合另行验证。

人物研究阶段已读取本机六代中文关卡介绍175条（27/24/24/42/40/18），包括170条编号/教程介绍及5条无尽介绍；漫画相关本地化键462条（33/39/52/80/160/98），含别名、继承文本和UI，不等于独立对白数。五个Lua版采用归档可读副本的严格字面量解析，四代采用明文Localized_zh-cn；不执行原作Lua，也不以叙事阅读声称全部语义还原。来源路径、SHA256、覆盖键、关键原文及解释保存到固定[剧情证据](reference/general-character-story-evidence.json)。

漫画检查覆盖55个CSV定义（一代2/二代9/三代9/五代23/六代12），及四代comics_settings.plist的16套有效序列/18页定义，合计71套。按原图集元数据读取PNG并查看静态画面，CSV顺序与本地化对照，四代同时查看原图集和plist；研究合成图仅在.work/general-story/comics，不打包、不当作原创素材或完整运行时漫画复原。一二三五六代最终图片引用缺失数为0；静态合成布局不作为原生锚点或播放时序验收。该研究过程没有改原作文件。

原作明确证据以一代调查和守护者任命、二代LEVEL_15_HISTORY的榜样/战术赞誉、三代LEVEL_7_HISTORY的命令撤守为主；四代协定、五代联盟、六代救民任务作为角色处境补充。人物推测为沉稳、能凝聚军心、善于协同和取舍；亲和力与幽默仅创作候选。不把维兹南/国王/英雄台词当将军独白，不把六代杰拉尔德穿越与王室信物移给将军，不用跨代发行顺序推算年龄。

用户选择露面的资深统帅并要求先画初稿。已使用内置image_gen生成v01全身人物：约四十多岁的男性形象、短发两鬓微白、短胡须、银灰铠甲/深蓝披风/少量金边，手持卷轴、另一手指挥、佩剑入鞘；这些细节是首稿创作，不是逐项获用户确认的设定。已查看四代kr4_comic5原图集和五代comic01/六代comic02静态漫画研究图作为画风参考，后两者不冒称精确原生页面。

成品保存为[general-concept-v01.png](art/general/general-concept-v01.png)，完整提示词、内置工具记录、参考归档/角色与画风用途、尺寸/哈希见[sources.json](art/general/sources.json)。保存PNG为1024×1536，与工具生成原件SHA256一致；已目视查看全身/面容/双手道具/入鞘武器，无新增UI文字。用户认可人物形象，并明确其是剧情画风；保留作立绘/海报人物参考，游戏内单位画风另做。游戏内单位现以用户重新附图为基准生成七套84帧，攻击v02获认可后接入v0.13.36；选角背景保持定稿海报，当前其余3角色视觉接口仍借用铁甲资源，头像/UI与商店/火堆均已接入。角色玩法数据未改，v0.13.36已获用户游戏反馈通过；后续UI/非战斗接口反馈独立记录。

将军头像定稿：用户要求只参考尖塔二头像格式、保留当前将军画风。已从现装PCK只读提取铁甲/静默/储君的选角与小头像共6图；选角源纹理132×195，char_select_button内显示88×130（按钮100×148、Mask裁切），近景头肩；百科card_library.tscn的IroncladPool/Image及Shadow共用top_panel/character_icon_ironclad.png，源纹理88×88透明底，滤镜图像56×56、控件64×64、0.9缩放。用现装引擎独立项目解码CTEX，未启动游戏项目/Mod/存档。尺寸/绑定/源件与解码PNG SHA256见[格式来源](art/general/avatars/References/sources.json)。初次PCK目录偏移误读32，已改24后提取通过；百科类型名从场景核实为NCardLibrary而非NCardLibraryScreen，未使用失败输出作证据。

内置image_gen生成的两张头像v01和三张能量美术均已获用户明确确认。5个母版、完整提示词、参考用途与SHA256保留在art/general/avatars及energy；import_general_ui_art.py整图等比导出选角132×195、小头像88×88、大槽256×256、正文24×24、费用74×74，不重画或改原稿。另派生灰度锁定头像、白色小头像轮廓、透明层，共8张PNG内嵌DLL，来源见Assets/GeneralUI/sources.json。用户确认素材与游戏显示验收分别记录。

运行时v0.13.37：GeneralUIAssets读取内嵌PNG为ImageTexture，通过TakeOverPath注册8个res://KingdomGeneral/ui专属路径；静态只缓存不可变纹理，不保存玩家状态。AssetCache.GetAsset精确匹配非泛型私有方法并仅拦截8路径，CreateSession排除这些路径，防止原生菜单边界Dispose和线程预加载释放/重载虚拟资源；其他路径完全保留。原版选角getter返回CompressedTexture2D，不能直接返回ImageTexture；仅适配NCharacterSelectButton的Init/LockForAnimation/DebugUnlock/UnlockIfPossible/AnimateUnlock.MoveNext共6处TextureRect调用。General.CustomIcon及两个纹理入口共用Small/SmallOutline；CustomEnergyCounter在第1层放大槽、其他层透明，沿用BaseLib真实能量Label/VFX与更新。CardPool使用BaseLib自有EnergyColorName，BigEnergyIconPath为费用74×74、TextEnergyIconPath为正文24×24，RelicPool共用前缀；不得混成HUD图片。

能量描述写法：正式JSON的card_text维持可读的“获得N点能量”，generate_card_catalog.py在表示层输出{energyPrefix:energyIcons(N)}，由原版CardModel/RelicModel提供energyPrefix，BaseLib将路径指向将军Inline.png。1—3枚重复符号，0及≥4数字加一枚图标；能量支付/累计同样只改显示，费用降减、金币、冷却和伤害不替换。SmartFormat能量表达式必须按完整token比较；再来一波2→3保留前2枚，仅新增1枚进入IfUpgraded绿色分支。军粮、商人行会、再来一波、艾斯酷特、维兹南共5牌（联合阵线重做后不再产生能量）与烈阳宝石正文转换，99牌数值、费用、关键词不变。GeneralPassivePower为可能复用牌面文本提供专属前缀；其动态Bonus正文保持现有描述。

验证与边界：Release零警告零错误；GeneralUIChecks共27项，实际安装BaseLib能量格式和将军补丁，核对5方法6调用、8内嵌导出哈希、自有/其他角色费用路径、2→3符号及仅新增符号绿色；99模型、198基础/升级描述、99预览及全部既有SmokeTests通过。首次Harmony遇GetAsset泛型重载歧义，已改显式非泛型匹配后重跑通过。import_general_ui_art.py --check、6头像/7能量原生参考哈希核验通过。独立现装引擎test_general_ui_render.py在最小PCK验证8虚拟资源、RichTextLabel内嵌图标、3个HUD文字状态及节点清理后缓存保留，并保存preview.png/result.json；不运行游戏项目/Mod/存档，不冒称实际选角或战斗验收。探针首次将PNG解码副作用写在release构建被移除的assert中，已改为实际调用和显式失败退出后通过。五项UI随v0.13.38获用户包级反馈；菜单往返全部组合、卡牌费用/X及联机/读档仍单列专项；不得据独立探针扩大验收。角色17接口在该UI阶段已接8项；商店/火堆随后补齐，当前共接14项、余3项，正文及卡牌费用图标另计2入口。临时部署/退出清理遵守第7节，用户反馈前不创建验收标签。

自创Power图标：用户先确认法术冷却蓝沙漏v01，再建议双英雄改为圣骑士＋黑暗屠杀者，并认可新v02。绘制前查看已提取四代圣骑士与六代enemy_dark_slayer百科图、原作呼叫援军/灵魂冲击/月铸剑刃技能及科技按钮；不把六代守卫骑士当圣骑士。两张定稿为1254×1254 RGBA、Alpha0—255，SHA256分别9188a35253df2e98843c549f046ab394b36c0fe17a40c12c48139e142ae99d00/b399c3a1d54d18f8cf21d1477a52a93a3e7a2a898468d8d940db49dbd411d7d6。原PNG、完整提示词/输入角色与原件哈希位于art/general/power-icons；旧骑士＋法师v01仅留历史，不入包。import_mechanism_power_icons.py整图LANCZOS导出256×256，保留Alpha，无抠裁/填底/重画，--check逐字节及像素哈希可复现。

机制图标当前实现：GeneralMechanismPowerIcons有Cooldown、DualHero、UnitedFront、Curse四项白名单；读取内嵌PNG并缓存不可变纹理，沿用GeneralHeroPortraits的Icon/BigIcon及CombatIcon/CombatFlashIcon、唯一NPower.Reload调用点，无新增Power或图标Reload补丁。当前38/40种非英雄用途有专属图，剩流血/灼伤2种。诅咒图标v01已获用户确认并授权接入：金橙晶核＋魔法师折线符文，少量紫色咒纹为Mod美术改编，参考一代魔法师及已认可金色宝石。1254×1254 RGBA母版SHA256 b98cdb0a402048b382feaf843d0475065e8b8da9b1b61fc7520be83c60664dbe原样锁定；完整提示词、有序参考及哈希见art/general/power-icons/generation-curse-v01.json。整图导出256×256透明Curse.png，GeneralCursePower复用GeneralMechanismPowerIcons及唯一NPower.Reload入口，同源覆盖Buff小图、闪光、悬停大图。共4张原创机制图标、80项模型/资源/路由检查；独立引擎4图×32/64/128共12规格已目视核对，游戏显示随v0.17.2用户本轮包级反馈通过。诅咒40%增伤、4失血与叠加持续时间不变。

历史v0.13.38验证：Release零警告零错误；MechanismPowerIconChecks65项核对2PNG签名/尺寸/内嵌SHA256、全部具体Power白名单隔离、原生Icon/BigIcon/血条/闪光/HoverTip及mutable同缓存、唯一Reload调用；99模型、198描述、99升级预览与全部既有回归通过，五项UI27项和136遗物检查保持通过。test_mechanism_power_icons_render.py使用现装引擎独立最小PCK，在深底绘制2图×32/64/128三规格、RGBA实际解码及截图，preview.png已目视检查；不运行游戏项目/存档，不冒称实际游戏验收。仅DLL＋清单包/49原生资源路径、介绍/事件文案检查通过。检测游戏已退出后，以general-ui-baseline.py after→Remove→cleanup核验清理v0.13.37，6本体/8其他Mod及完整集合与before一致；旧五项UI未获反馈，不补验收标签，全部保留于v0.13.38。新包采用独立mechanism-power-icons-baseline.py基线，用户现反馈“没有问题”，确认无游戏进程后按本轮after→Remove→cleanup清理，两文件归属/哈希与6本体/8其他Mod及完整集合均核对通过；保存v0.13.38验收，v0.13.37无独立验收标签。

商店/火堆动画：用户已认可两套12帧并明确要求接入及部署。已核对现装NMerchantCharacter._Ready→relaxed_loop与PlayAnimation、NRestSiteCharacter._Ready三幕overgrowth/hive/glory_loop、FlipX/HideFlameGlow及原生Hitbox/气泡；BaseLib3.4.7的SceneConversionPatch/NodeFactory.TryAutoConvert检测目标已是NMerchantCharacter/NRestSiteCharacter即保留原节点。此前原生4场景/hash证据保留；本轮另以独立最小PCK加载现装Spine扩展DLL和只读原PCK，不启动游戏项目/存档，实际播放铁甲火堆overgrowth_loop并记录14个槽位与bounds；槽位均人物/影子/高光，无火焰本体。不是完整还原全部原版Spine时间线；将军两套原创序列各12帧；v0.13.41按用户最新要求将火堆设为2.4FPS/5秒，商店仍为6FPS/2秒；不以原作帧速声称原创动作。

v0.13.40实现（两套动画始于v0.13.39）：GeneralNonCombatAnimations从内嵌2图集/配置创建不可变SpriteFrames与三幕别名。通过专属res://KingdomGeneral/noncombat/merchant/rest路径克隆原生场景，仅移除人物SpineSprite，新增AnimatedSprite2D并保留原生根C#类型/脚本、Owner与UniqueName、ControlRoot/Hitbox/SelectionReticle/左右ThoughtBubble及环境。火堆按所有24帧中对应12帧边界和统一缩放计算交互框/气泡；人物Scale1.4、脚底(60,240)，保留根0.760006缩放；商店Scale0.9、脚底0。这些是当前显示适配值，实际房间尺寸/位置已获本轮用户反馈通过。Native Ready原逻辑继续执行，只在火堆Ready后缀启动当前幕别名；FlipX保留原UI镜像并后缀镜像人物。商店原Ready/Play只对带标记的将军根接管，其他角色原逻辑不变；原生游戏结束PlayAnimation(die)复用已验收战斗死亡12帧，停末帧。静态仅不可变资源，播放分别附着节点，无新随机流/存档字段。

资源生命周期与火堆修复：用户实测v0.13.39商店正常、火堆未替换。现装日志明确出现RitsuLib的CustomRestSiteAnimPath未解析为PackedScene/Texture2D及fallback ironclad；并非静态图无法播放动画，原版火堆本身使用三幕Spine循环。只读核对当前环境STS2-RitsuLib.Runtime.dll的CharacterRestSiteAnimPathPatch、NRestSiteCharacterCreateProceduralPatch、CharacterWorldScenePathFactoryHelper及GodotResourcePath：全局Create前缀直接调用ResourceLoader.Exists→Load并尝试回退，不走我们的AssetCache首次读取入口。原.39仅在GetAsset时懒构建Scene，路径验证发生时尚无内存资源，因此落回原生铁甲场景。这是与共存工厂的初始化顺序遗漏，该次正式Mod依赖为BaseLib3.4.7；现行适配最低3.4.8，不修改或要求新增RitsuLib。

v0.13.40的Entry.Initialize在注册自身补丁后调用PrepareScenes，先Scene(RestPath)/Scene(MerchantPath)，强引用缓存两PackedScene并TakeOverPath发布。之后直接Godot校验也能识别，既有AssetCache绕开Dispose/线程预加载仍保留；不全局拦截ResourceLoader，不改其他Mod、不替换已认可贴图或商店行为。Godot资源Exists确认缓存优先，不需要新增PCK或磁盘场景文件。BaseLib对目标类型正确的实例不重建，场景元数据/交互节点保持。用户已确认实际火堆修复通过；按独立回执after→Remove→cleanup完成清理，本体及其他Mod文件哈希与完整集合一致，保存v0.13.40验收。

验证：Release零警告零错误；NonCombatAnimationChecks44项检查内嵌哈希/12帧矩形/商店6FPS及火堆2.4FPS/三幕别名、2角色路径及专属缓存归属、4实际Harmony目标、编译后Initialize确实调用PrepareScenes、两路径提前发布及既有死亡序列；99模型/198描述/99升级预览及全部既有回归通过。test_general_noncombat_render.py在独立现装引擎检查24帧实际顺序及商店2秒/火堆5秒首尾循环、3幕别名、PackedScene元数据/8Unique交互节点、双次镜像恢复和节点清理；这部分用Node2D搭建生命周期夹具，未在独立项目运行完整原生C#房间，不能冒称实际房间/联机验收。商店已获用户本轮反馈正常；火堆v0.13.40已获用户反馈通过。test_rest_site_resource_resolution.py对照现装直接Exists→Load→实例化标记动画门槛，旧入口已运行失败（exists=false/generalBody=false/fallback=true），修复后成功（true/true/false）；伴随C#真实入口IL调用断言，避免只测图集或只看自定义路径值。该引擎夹具不运行完整第三方C#工厂，真实回退证据来自用户游戏日志，不能扩大成全量联机验收。47原生路径、介绍/事件正文、两文件包检查通过；新general-noncombat-baseline.py以v0.13.38清理后6本体/8其他Mod和完整集合作before，已临时部署且after核验6本体/8其他Mod及完整集合未改，用户已反馈通过并退出；rest-site-resolution-baseline.py after→Remove→cleanup核验清理，6本体/8其他Mod及完整集合一致，保存v0.13.40验收。


关卡内单位与动作准备：只读核对现装sts2.dll的CharacterModel、五角色AnimationStates、CreatureAnimator/AnimState及BaseLib3.4.7的SetupAnimationState。七种公共表现为普通待机、生命不高于25%的低血量待机、攻击、施法、受击、死亡、放松循环；PowerUp默认使用cast，并非第八种独立造型。攻击延迟0.15秒，施法通常0.25秒、死灵法师0.4秒，均不等于片段总时长。旧提供源码仅六种，BaseLib辅助方法亦无低血量分支/PowerUp别名，当前接入已显式映射；不将revive/stun常量当作所有角色必需片段。类型/程序集SHA256、状态及特殊触发见[动画证据](reference/general-character-animation-evidence.json)。控制器检查未逐条播放Spine二进制；原创逐帧素材及下述v0.13.36运行时已实现；不宣称原版Spine逐段实播验证。

原作画风参考由[scripts/extract_general_unit_references.py](../scripts/extract_general_unit_references.py)只读提取：四代Asra的plist图集与动画表、五代Raelyn的原DDS/图集表、六代Gerald的原明文EXO3部件/枢轴与UHD图集。共三张参考板、十二个姿势采样与两张独立待机图；原始输入哈希见[References-v03来源](art/general/game-unit/References-v03/sources.json)。四代早期旋转图集裁切尺寸错误已修正（先交换旋转纹理矩形宽高再旋转，核对spriteSize）；历史References/References-v02只保留作实际生成输入溯源，不继续使用其错误裁图。六代静态部件矩阵合成仅供造型参考，不冒称原生着色器/控制器完整播放。脚本不执行原作Lua、不修改安装文件。

人物基准与废稿边界：早期画风及抠图过程完整保存在[game-unit/sources.json](art/general/game-unit/sources.json)。用户最新明确“抠的不好，用这版”，已否决v15/v16抠图；新附件codex-clipboard-c005742e-008d-43f0-8bef-233cbc0342f0.png原样复制为[general-unit-approved.png](art/general/animations/Reference/general-unit-approved.png)，1536×1024、RGBA，SHA256 ee31f81f2720e32c21ed1fdfae9646aeac78f404c6c0f9f2f63303c8661e92ee。新基准不抠裁、不重画、不用旧文件替换，先前剧情立绘和选角海报同样保持原字节。

原创逐帧素材首版：内置image_gen分别为普通待机、低血量待机、攻击、施法/强化、受击、死亡和放松绘制4×3连续动作图集，每套12帧，共84张不同的独立透明PNG，另有7张透明图集及逐套APNG/GIF和总览。全部输出位于[animations](art/general/animations/README.md)，七次实际输入、完整提示词、生成原件路径/哈希见[provenance.json](art/general/animations/provenance.json)和[plan.json](art/general/animations/plan.json)。不是把七张关键姿势冒称逐帧动画，也不使用单张静图整体移动模拟动作。各帧是基于认可人物的新生成绘图，不能宣称与基准逐像素相同；用户已认可当前攻击v02并授权七套接入，随后v0.13.36实际游戏反馈“没有问题”，保留已认可造型与动作。

动作时序：普通待机12FPS/1秒、低血量10FPS/1.2秒、攻击20FPS/0.6秒、施法16FPS/0.75秒、受击24FPS/0.5秒、死亡10FPS/1.2秒、放松12FPS/1秒。攻击v02第7帧为0.30秒（已否决v01第4帧/0.15秒），施法第5帧0.25秒；将军运行时AttackAnimDelay已改0.30、CastAnimDelay为0.25，不再沿用原版0.15。普通/低血量/放松循环，攻击/施法/受击结束回当前HP对应待机，死亡保持末帧，PowerUp复用cast；全部已接入v0.13.36并获用户游戏反馈通过。这些为原创动画设定，非原作现成将军动画。

导出方法与修复证据：[export_general_character_animation.py](../scripts/export_general_character_animation.py)按Alpha前景连通轮廓提取完整人物，处理剑尖跨格，避免固定格裁图切断武器；逐帧登记到640×512画幅及脚底(320,464)；攻击v02整套固定缩放298/245，使低位起手人物身高与待机同为298像素，整套12帧使用同一比例，不做逐帧动态缩放或变形。首次攻击第2帧不能放入512宽画幅、且挥剑尖低于鞋底会误当基线，故扩为640宽并按下部棕色鞋面及邻接轮廓定位地面；死亡保留列相对水平位移与倒地基线。按原始Alpha保留轮廓，处理半透明像素中的白色底色污染，原Alpha254内部颜色保持不变，归一到255，并清空全透明RGB；不沿用被否决的阈值腐蚀抠图，也不再处理用户基准图本身。

攻击姿势修正：用户否决原攻击并要求右手从低到高举剑后下劈。只读解析六代Gerald原始EXO3/UHD图集并抽取attack_1的44帧和attack_2的32帧、30FPS参考；逐帧查看两套12姿势采样，attack_1为举高手臂→身体前压→向前下劈，attack_2为横扫，采用前者。参考在[OriginalAttacks](art/general/animations/Reference/OriginalAttacks/sources.json)，[extract_general_attack_reference.py](../scripts/extract_general_attack_reference.py)只读原件、不执行Lua，仅复原部件姿势供原创参考，不冒称原生控制器/着色器完整移植。原始解析一度误把read_atlas的字典解包为两项，修正为按字典及alias读取后，44/32帧提取通过。内置image_gen重画攻击v02，第一排为腰侧/胸前/脸旁/过顶，第二排为蓄势/起劈/下劈/低位随动，第三排收招；仅以原作借鉴运动，未套用杰拉尔德身体装备。旧v01原件/12帧/元数据已移入Revisions/attack-v01标记否决，当前12帧导出与可重复查看的GIF均更新；其余六套90个导出文件与修正前逐字节SHA256一致。参考提取/生成/统一缩放及--check通过，用户随后认可攻击v02，并要求按现装尖塔代码接入。

本地复核：导出及--check通过，七源图哈希与工具原件一致，认可附件哈希一致；84帧640×512、每套12个完整人物及12个不同像素帧、边界无裁断、登记锚点与解码像素可复现。全部七图集已逐页目视查看动作顺序/武器/卷轴及透明边缘；这是素材复核，不代替实际游戏验收；用户最新认可攻击v02。逐套GIF/APNG均解码12帧，总时长分别1000/1200/600/750/500/1200/1000毫秒，GIF用累计舍入分配时长，避免16FPS被统一60ms截短；一次动作只播放一次，待机循环。总览仅为比较统一10FPS循环，不用它冒充实际动作速度。原版DLL控制器证据保持，不以静态源码或像素哈希宣称连续播放体验已完全验证。

角色运行时接入（v0.13.36，v0.14.1补齐转向锚点）：继续只读反编译现装NCreature、Creature、AttackCommand、Cmd、BaseLib CustomCharacterVisuals/CustomAnimation/CustomAnimationPatch，补充类型/原件SHA256到[动画证据](reference/general-character-animation-evidence.json)。General.CreateCustomVisuals直接返回原生NCreatureVisuals和AnimatedSprite2D，7张2560×1536图集逐行取12个640×512帧，所有帧与导出PNG逐像素相同；只内嵌图集和精简sources.json，不内嵌原始生成图/预览/参考。import_general_character_animations.py负责字节/帧序/速度/锚点核验，固定显示0.9倍，脚底(320,464)，无逐帧重定位、额外缩放或静图补间替代。保留唯一Owner的Visuals/Bounds/CenterPos/IntentPos/OrbPos/TalkPos/FormVfx，边界360×285，地面原点为角色站位；原生HP/意图/跳字/选择继续生效。

所有会被原生转向的AnimatedSprite2D，Body节点Position必须保持脚底原点；图集登记使用未缩放的Offset，DisplayScale只通过Scale应用一次。原生SurroundedPower翻转Body.Scale，不加全局拦截、不移动角色节点或士兵阵型来补偿。维持Visuals名称、类型及唯一节点，保留BaseLib死亡/复活、原生血条/意图和神圣打击地面锚点；新增或调整单位须运行test_general_facing_render.py和真实死亡转向回归。 旧实现把(-320,-464)×0.9写入Body.Position，原生Scale.X翻负后画面脚底偏移-576；士兵同类问题。改Offset后未转向画面坐标等价，反向围绕脚底翻转。

GeneralCharacterAnimationState是节点专属表现状态：Idle按当前生命≤25%选低血量；Attack/Cast/PowerUp/Hit分别进入attack/cast/cast/hurt，完成后按当时HP回待机；受击/下一张牌允许打断，重打同动作Stop/Play回帧0；死亡保持die末帧，死者不响应攻击/受击/施法/放松。CurrentHpChanged/MaxHpChanged只刷新空闲时的待机，退出树时解除订阅；不是静态战斗状态或存档资源。原生OnCombatEnded存活者转relaxed_loop。仅将军角色及自建Visuals走桥接，士兵、敌人、原版角色不受影响。

结算时序：原AttackCommand.FromCard继续提供攻击触发和玩法结算，General.AttackAnimDelay=0.30与v02第7帧一致；Cast=0.25，PowerUp复用cast；Skill/Power每次首次结算在原Hook.BeforeCardPlayed完整await后走CreatureCmd.TriggerAnim，再执行牌效，自动打出同用，状态/诅咒不强制播放。原Cmd.CustomScaledWait的Fast分支减半等待，因此攻击/施法仅Fast模式2倍速；Normal按20/16FPS原速，Instant沿原生不等待规则。没有改99牌数值、伤害目标、随机流或动画驱动玩法逻辑。

死亡/复活：BaseLib真实AnimDie异步适配通过反射测试成功安装，等待General.DeathAnimTime=1.20，保留原生UI/取消/移除；将军无Spine分支补回死亡声音和FormVfx清理。BaseLib3.4.7的PlayCustomAnimation返回回调结果.HasValue，AnimatedSprite2D存在但没有revive也判已处理，导致原AnimTempRevive被吞；将军以Priority.First显式复现原生0.2秒淡出→回待机→0.2秒淡入，不编造第八套复活动作，原生复活UI流程保持。Trigger同样先于BaseLib泛用别名入口，避免重播/别名缺失。

验证证据：导入检查首次在未生成运行时图集时失败，导入后7图集84帧全部逐字节/逐像素一致；Release零警告零错误。162项角色专项覆盖实际内嵌PNG、84帧位置、状态阈值/受击打断/死亡/复活/放松、真实11处Harmony适配与BaseLib死亡异步适配、两处优先级，全部既有99牌回归通过。独立现装引擎探针实际观察84帧按序、待机/放松循环、一次动作末帧、快速0.15秒命中和节点销毁；截图已查看。计时探针先被同步截图GPU读回停顿污染，改为预热后不在计时中截图，观察攻击约0.616/施法0.767/受击0.517/死亡1.217秒（1渲染帧量级误差）；截图RGBA差异判定改RGB，避免Alpha相同误报。探针不加载游戏项目/Mod/存档，不代替实际C#完整战斗或联机/读档验收。三份文档及正式状态已同步；本轮用户确认“没有问题，保存版本，更新文档”。v0.13.36用户游戏反馈通过，确认无游戏进程后，general-character-animation-baseline.py after核验两部署文件归属/哈希，Deploy-General.ps1 -Mode Remove仅删除本轮DLL/清单及空目录，再以cleanup核对game-general-character-animation-before.json。receipt=removed、mods/KingdomGeneral不存在，6本体/8其他Mod SHA256及完整集合一致；源码与artifacts保留。保存本地v0.13.36验收，不补造v0.13.35标签，不修改既有标签。此次只维护验收/清理证据和文档，不重复构建、部署或游戏测试；现有联机/断线重连、全部低血量/复活/死亡组合、读档与宽高比专项仍保留。

用户追加选角海报需求：将军站在杰拉尔德爵士、迪纳斯国王、维兹南前方，率领圣骑士、黑暗屠杀者及兽人迎战全视之魔眼，并指定参考五代开始后/进入关卡前的加载海报。已只读提取安装包loading_images_desktop-1.png，核对图集loading_images_desktop.lua；screen_loading读取loading_images_desktop并给loading_bg.set_image绑定画面。参考其前景统帅、军阵纵深及暖色盟军/紫色威胁的层次，未把研究漫画合成当成加载海报。

内置image_gen先生成海报v01，按用户四项反馈分两次局部编辑：v02修正维兹南仅一双绿眼、将军凝重神情；v03补齐将军右手一拇指+四指，并把迪纳斯镰刀/斧状武器改为直刃长剑，黑暗屠杀者仍持原弯刃。用户已确认的选角海报定稿为[general-selection-poster-v03.png](art/general/general-selection-poster-v03.png)，v01/v02保留供溯源；已目视检查四处，不宣称编辑外区域逐像素不变。完整初始/编辑提示词、输入顺序及每版SHA256见[poster-sources.json](art/general/poster-sources.json)与[poster-iterations.json](art/general/poster-iterations.json)。首次8参考输入被工具上限5拒绝，无图生成；正式生成合并至5输入并说明卡图仅供兵种身份参考，画风仍取五代加载海报。

历史证据（v0.13.36人物阶段）：当时三份文档原条目与正式总状态同步，回读磁盘及git diff核验；4张原创成品与工具原件SHA256一致，5项海报参考和加载图集来源核验，99牌与兵种逐项不变，CSV导出无内容差异、部署目录不存在。人物v01保留开发参考；海报v03于v0.13.35接入、随v0.13.36获包级反馈；所有宽高比等专项不扩大认定，该阶段验收版本为v0.13.36；现行版本/部署见第10节。

选角定稿接入（初次v0.13.35，现行六入口见第4节）：用户明确“这版可以当选择角色时的海报”，锁定v03原PNG（1672×941，SHA256 d87a060bc2fbec74827d1749612f47a9d086bf50231495bb8f2b006036ff48ba），复制到Assets/CharacterArt/GeneralSelectionPoster.png并内嵌DLL；仅该定稿及sources.json入包，人物/参考/中间版本留docs/art/general。初次使用已有ilspycmd只读核对当时sts2.dll；旧OnLocalCharacterChangedForRandom已由v0.17.3的DoRandomCharacterChange替代。现装普通/极速选择会命名背景，随机及恐惧背景未命名，须按各自入口判定；_bgContainer仍为Control。BaseLib现有CustomCharacterSelectBg只提供场景路径，因此保留原生可预加载场景作后备，新增GeneralSelectionPoster后缀只替换当前将军背景，不复制原生UI/大厅逻辑、不改本体或PCK。TextureRect为FullRect、IgnoreSize、KeepAspectCovered、MouseFilter.Ignore；保持比例居中铺满，非原图比例窗口允许裁边，不拉伸。战斗角色现另由v0.13.36接入，其余3角色视觉接口继续占位。

历史验证（v0.13.35/36，现行10项＋16项见第9.2节）：Build-General.ps1及SmokeTests Release零警告零错误；当时新增7项检查从真实DLL读取PNG核对定稿SHA256/签名/尺寸/内嵌来源清单，并实际安装三个Harmony后缀，验证现装私有字段参数绑定，随后仅撤销测试补丁。99模型、198描述、卡牌/对白目录及既有全部回归通过，含5196特效检查；没有把无Godot的模型/补丁检查称为真实画面测试。初次构建缺Helpers命名空间、测试清理误用当前Harmony没有的UnpatchSelf及旧测试版本断言均已修正，最终重跑通过。verify_character_assets.py核对51资源路径、介绍/事件正文及仅DLL/清单包通过；三文档回读、4原创图/参考哈希、99牌与兵种不变及git diff --check通过。海报实现版本为0.13.35，现随0.13.36包获用户整体游戏反馈并已清理；仅DLL/清单，未改存档或本体，不补造v0.13.35游戏验收标签。宽高比/重复切换等专项仍可继续，用户定稿PNG不得自行重画。

历史证据（v0.13.34后的剧情讨论）：当时文档核验通过，从磁盘回读三份修改正文，核对6份本地化来源及71套漫画定义SHA256、175/462覆盖计数；已确认角色介绍、99牌逐项记录及兵种数据与验收提交相同。正式JSON仅同步过期的总状态，export_design_cards.py通过且CSV无内容差异；git diff --check通过，临时部署目录不存在。剧情讨论文档单独提交，不移动v0.13.34标签。

## 3. 当前玩法与实现范围

### 3.1 英雄

打击/防御新增2张imagegen原创卡图：人物以四代圣骑士及六代enemy_dark_slayer（本机译名黑暗屠夫）为参考，不用一代造型，也不将六代蓝金守卫骑士当圣骑士。风格直接参考现装尖塔二打击、防御、重锤的卡图，采用简洁色块、硬边明暗和动作轮廓；打击表现左侧黑暗屠杀者单手劈中右侧圣骑士盾牌，两人大小相近，防御表现银白圣骑士举盾接刀。用户已认可防御并附图确认打击定稿，逐像素核对打击与用户附图一致，保留两张定稿；基础/升级共用，不改变牌效。

SupplementalPortraits现为14张（此前12张＋本轮2张原创图）；98张目录牌均有指定插画，Beta和打击/防御借图均为0。GeneralStrike/GeneralDefend移除铁甲战士CustomPortraitPath覆盖，复用GeneralCard→GeneralSupplementalPortraits及唯一FitPortrait/不透明底层。extract_basic_card_references.py --check只读核对四/六代人物图集和三张尖塔二PCK卡图；参考输入、完整提示词、成品尺寸/SHA256记入来源清单。SourceImages仅开发归档，不内嵌DLL；原创图只验证保留成品，不冒称原作提取图或可确定性重建。

本轮补齐8张Beta卡图：再来一波！、双英雄模式、为了王国！、联合阵线分别原样复制下载目录再来一波.png、双英雄模式.png、为了王国.png、联合阵线.png；6元3士兵将同名1/2原作截图左右拼接，别再点羊了将同名1/2截图上下拼接；建设阵地使用一代弓兵/兵营/法师/炮塔四张I级完整百科演示图组成四宫格；启动资金使用二代《前线》商店金币袋彩色图标。金币袋严格按iap_data.shop_data.coins.item_idx=6→ShopItemView的inaps_Icons_%04i和本地INAPP_NAME_0006核对，裁切完整inaps_Icons_0006，不用空白boardDrawings或顶部金币计数图。三组成品由imagegen组合，归档原件与成品哈希，不冒称逐字节重建；4张下载直用PNG保持字节不变。用户补充双英雄模式为FL改版（用户署名贴吧“流辉一枪349”）截图拼接、别再点羊了为游戏截图拼接；其余5张（再来一波！、为了王国！、联合阵线、我的！、你能走到这里很了不起）用户推测为游戏图片，已目视分为2张游戏/UI截图与3张漫画画面，原始版本、帧绑定及是否二次改编未独立匹配。

本轮扩展既有SupplementalPortraits/sources.json至12牌，GeneralSupplementalPortraits按稳定DesignId自动路由，基础/升级共用，继续唯一FitPortrait/防透蓝底层；无新增布局补丁，不改牌效、Power图标或声音。建设阵地复用BasicTowerPortraits已核对的4张I级来源，import_supplemental_portraits.py --check复查下载原件/原作商店绑定与裁图、成品尺寸/哈希；SourceImages仅作开发归档，不内嵌DLL。已导入用户图片若原目录文件被移走，只可退回已入清单且SHA256一致的归档原件。

四张补充卡图：王国防空战为原作画面拼接，使用腐化云鹰（五代enemy_small_stalker）、火箭骑兵（一代enemy_rocketeer）、粉尘飞蛾（五代enemy_dust_cryptid）的完整百科演示图横向拼接，重复写出的火箭骑兵按一种处理。五代严格沿EncyclopediaRoomView.show_detail→GD.notifications[template_name].image定位0024/0042，不用列表位置15/42或info.enc_icon38/47猜大图；一代按敌人列表21及原格式定位0021。三张原始裁图与名称/UI/绑定/图集哈希保存在SupplementalPortraits/SourceImages及sources.json；拼图由imagegen组合，保留三幅场景，属于加工成品，不冒称与原图逐字节一致。天意宝石使用桌面天意宝石.jpg，解码为PNG且RGB像素一致；用户已补充该图片来自网上且不记得原帖，原作者、原始链接及再分发许可未知，不将其归为原创或原作提取图；你能走到这里很了不起、我的！分别原样复制桌面同名PNG，保留画面和文字。桌面原件与原作安装文件不修改。

GeneralSupplementalPortraits按4个DesignId路由内嵌PNG并缓存不可变纹理，基础/升级共用；接入GeneralCard.CustomPortrait和既有GeneralTechnologyPortraits唯一FitPortrait/GeneralPortraitBackdrop，等比居中、防透蓝、复用节点恢复，不加新布局钩子、不改Power图标/声音或牌效。import_supplemental_portraits.py --check核对三张原作裁图、桌面原件/PNG像素和成品SHA256；拼图只验证保留成品哈希，不声称可确定性重建。SourceImages仅作开发来源归档，不内嵌进DLL。

6张英雄技能来源牌均找到原作释放音效：冰刺取四代艾斯酷特eiskalt_ice_peaks.sound_start；鼓舞取六代杰拉尔德inspire_courage的sound；勇气旗帜取四代banner_courage的旗帜命中与恢复启动两层声音；黑曜庇护取五代HeroSpaceElfBlackAegis施法声；誓言守护者取三代hero_elves_denas_ultimate的两句召集语音，按原sequence轮换；背负宿命之人取六代HeroGeraldFatedSurvivorCast。共8个原始Ogg、304635字节，无转码。18张科技来源牌不增加音效；后续技能若无可核实的释放声音，保持静默，不借用升级语音或其他技能音。

GeneralHeroSkillAudio由GeneralActionCard、GeneralMultiplayerCard及独立GeneralGeneralEpic.OnPlay调用，仅IsFirstInSeries播放；多人指定队友牌须先通过目标校验，播放归施法者一次，不按受益玩家人数重复。基础/升级、手动/自动共用；重复结算、多段、Buff自然触发和描述预览不重播。独立AssetFile定位DLL原件，BaseLib SFX、原音量、非循环，声音异常不阻断牌效。展示进度弱附着PlayerCombatState、按玩家/DesignId隔离，本场保留、新战斗重置，不消耗玩法随机流。勇气旗帜两层同时播放，誓言守护者两句循环；出牌即播放，不复制背负宿命之人原动画1.2秒延时。extract_hero_skill_audio.py --check静态核对原实体/技能槽位animation/sound寄存器关系及plist路径、音频字节和哈希，不执行Lua、不改原作文件。

13种Power图标使用对应科技、英雄技能或法术PNG，智能瞄准新增原作科技图标，其余复用既有图片：科技10种为军团士兵、智能瞄准、精良护甲、强化魔力、黑曜石箭头、月铸剑刃、放血射击、附魔护甲、高效补货、建筑大师；英雄技能2种为黑曜庇护、背负宿命之人；法术1种为皇家号令。GeneralTurnTowerDamagePower按GENERAL_RUNE_SHIELD复用六代原作法术PNG，皇家号令与为了王国！共用这一个Power和图标，不新增图片。GeneralCardPowerIcons严格按实际Power类型/CardId路由至GeneralTechnologyPortraits或GeneralHeroSpellPortraits缓存，沿用GeneralHeroPortraits既有Icon/BigIcon及唯一NPower.Reload小图/闪光调用点，覆盖血条下图标与悬停大图/HoverTip。原版力量/活力等状态不替换，也不因技能牌有图而新建Power。宿命消耗后的隐藏标记保持隐藏；当前非英雄Power余2种用途缺图（流血/灼伤），联合阵线与诅咒已补。 163项图标专项及既有回归通过：真实基础/升级皇家号令出牌生成GeneralTurnTowerDamagePower，与该牌CustomPortrait为同一纹理；Icon/BigIcon、血条小图/闪光及HoverTip均路由同源图标，保持唯一Reload调用点。新增皇家测试夹具提供两张实际可抽牌，避免空牌库调用未载入的combat_messages思考气泡；不改游戏代码处理抽牌。v0.13.19原13种图标已有游戏反馈，皇家图标随后保留于已验收包；逐图专项仍单列；不扩大为联机/读档全部通过。

17名常规英雄＋杰拉尔德先古变体，共18种Power。先结算卡牌即时效果再驻场；默认一名，双英雄模式允许两名不同英雄，满额替换最早者，同名重打不叠加或刷新顺序。每回合计数切走切回不刷新。迪纳斯首次召集新兵+6最大/当前生命和原版3点力量，不修改基础攻击；力量正常叠加并用于士兵伤害和预览，已授予的力量不随英雄离场移除。电云即时为士兵回复3/4生命并给予1/2力量，首次直接攻击得7金币；波恩哈特只认将军直接攻击加毒，二者排除塔/士兵/持续伤害/自伤。天十通过原生History.CardPlaysFinished统计本回合全部完成的牌（回放仅末次计一次），第3张后力量/敏捷各1，创建自身的出牌不响应；维兹南法术与法师塔实际行动共用每回合一次13失血/击杀回1能量；马格纳斯首次法术全体18、艾瑞丹箭塔+4、阿什比特首次攻击全体3灼伤。完整即时数值见正式牌表。

18牌/18Power共用17PNG，先古杰拉尔德同Gerald。18张英雄牌共用17组原作语音，67个Ogg、69个轮换位置（去重音频但保留原组重复位置），基础/升级同源，先古杰拉尔德复用普通版资源、进度按具名英雄分别记录。实际获得英雄Power后播放选中语音；已有同名英雄时打出对应牌，按原组顺序播放下一句，播完循环。选中语音不推进轮换进度；每个原生CardPlay序列仅首次出牌可触发轮换，多段伤害及同次回放不重复。切走再切回播放选中语音，之后重打继续本场原进度；本人回合开始不重置，双英雄与队友分别计数，新战斗从首句开始。获得Buff的选中语音走原生AfterApplied，普通被动、预览/悬停不播放。四代阿斯拉/艾斯酷特/电云没有已核实的独立Select事件，继续以原taunt组首句代用；天十原组为含重复位置的随机组，本Mod按列出的5个位置顺序循环，其余原组按sequence/iterate原顺序。保留各播放用途的原音量系数、BaseLib ModAudio的SFX通道，非循环，无转码；选中和轮换可共用文件但有不同gain。来源、顺序、用途及SHA256见src/KingdomGeneral/Assets/HeroSelectionAudio/sources.json；正式牌表同步selection_audio_source/selection_audio_status/taunt_audio_sources/taunt_audio_status。v0.13.6已获用户本轮实际语音反馈通过，逐英雄逐句及联机专项仍不视为全覆盖。

18张技能来源卡图走GeneralTowerSkillPortraits→GeneralCard.CustomPortrait→BaseLib原生Portrait路由；与科技牌共用GeneralTechnologyPortraits.FitPortrait，避免多个布局钩子互相覆盖。来源清单记录18张牌、六代游戏、名称键、绑定路径、图集区域/旋转和哈希；基础/升级同源，知识之卷Power现复用该技能图标；其他Power保持。

14张英雄技能/法术来源牌已接入原作图标：天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击、冰刺、鼓舞、勇气旗帜、黑曜庇护、誓言守护者、背负宿命之人。8张法术来源＋6张英雄技能来源，基础/升级同源，保留透明和比例；其中冰刺不带法术词条，先古牌也计入卡图范围。冰刺按用户指定取四代艾斯酷特冰峰，鼓舞取六代杰拉尔德英勇鼓舞（牌名来源仍一代），背负宿命之人取六代同名技能；闪电取本机FL版收录的一代Flash lightning_0001，明确区分Steam原作来源与FL收录来源。其余分别核对原作按钮、英雄技能字段或研究表的名称与图片绑定。资源走GeneralHeroSpellPortraits→GeneralCard→BaseLib原生Portrait，沿用GeneralTechnologyPortraits唯一布局钩子及节点恢复。新增来源清单记录名称键、绑定/图集路径、裁切区域与SHA256；Lua仅解析字面常量或精确寄存器赋值，FL只解析指定帧数字和文件名，不执行原作脚本。各套非英雄卡图用例相互排除路由，避免无头测试调用真实Godot纹理创建。

12张四级塔牌使用原作百科大全的四级防御塔演示图：游侠匿所、神圣秩序、魔法师、特斯拉X104、火枪手要塞、蛮族大殿、咏剑士殿堂、T200型战斗机甲、自动钻地武器平台、炙热宝石、死灵墓、奥术弓手塔。一至三代按原tower_data表中的实体名、icon覆盖值或索引及encyclopedia_tower_fmt核对大图，三代奥术弓手为17、咏剑士为20，不能按列表位置直接取图；四代按encyclopedia_settings的level4实体和img_idx核对PC高清百科图。完整保留原演示画面和比例，不用缩略图或技能按钮；基础/升级共用，不改Power或牌效。 GeneralTowerPortraits读取12张内嵌PNG，按稳定DesignId接入GeneralCard.CustomPortrait/BaseLib原生Portrait；与其他非英雄卡图共用唯一FitPortrait钩子，节点复用恢复原布局。extract_tower_portraits.py只重建连续TNEW/TDUP/TSETB字面表、不执行Lua；sources.json记录名称键、实体、UI绑定、图集帧/区域/旋转/尺寸及SHA256，--check在内存重新提取并逐字节比对。现有三套卡图测试排除新增路由，避免无头进程创建Godot真实纹理。

四张普通建造牌（修筑箭塔、征召步兵、设立法师塔、架设炮塔）基础/升级均固定使用一代I级百科演示图。建设选择牌通过ConstructionChoiceLevel显示目标I—III级，共12张演示图；IV选项按ConstructionChoiceBranch复用现有分支图。普通牌升级不换成II级图，选择等级仅为展示元数据，不改建造结算。原图由一代tower_data实体、icon/索引、encyclopedia_tower_fmt与百科UI绑定定位，完整裁出高清图集画面并保持比例；不使用建造按钮或技能图标。资源/来源清单为Assets/BasicTowerPortraits，extract_basic_tower_portraits.py --check逐字节复核。GeneralBasicTowerPortraits优先接入CustomPortrait，复用唯一FitPortrait及不透明底层；不另加布局钩子、不改Power或牌效。新增4张目录卡图与8张仅菜单使用的等级变体，不增加卡牌数量。

共享卡图显示在GeneralTechnologyPortraits.FitPortrait中增加不透明底层：NeedsBackdrop识别98张已补图的牌，分别在%Portrait和%AncientPortrait创建命名GeneralPortraitBackdrop的ColorRect子节点，#2B2520FF、FullRect、ShowBehindParent=true、MouseFilter.Ignore。底层遮住透明像素及等比缩放留白，卡图仍为原PNG、原比例，Power头像不变；不改原版Highlight/可用提示Shader，也不全局删光效。底层受父插画原生显隐和CanvasGroup遮罩约束，反复刷新复用同节点，切换到未补图牌/其他角色时隐藏，避免污染池化NCard。原有非英雄等比布局恢复及先古英雄布局钩子保持。

阿尔里奇每个Power实例保存ResidenceSummons，成功召集计一次、上限3；同名重打返回原Power，真实重新驻场建立新额度。TurnLedger保持独立，切换不刷新本回合已使用次数。

### 3.2 塔

联合阵线为3→2费能力：每打出一张带防御塔词条的牌，完成自身效果后让本人对应塔额外行动1次；多层逐层触发。四张普通建造牌和12张IV牌按所属塔系；建设阵地按实际选择，建筑大师仅施法者自己的选塔触发本人联合阵线，队友没有打牌，不触发队友的联合阵线。固定塔系牌即使已满级仍可触发；未建塔、无有效目标按既有Act规则处理。额外行动推进四级行动计数，不推进回合计时；不由药水、遗物、自然塔行动或额外行动递归触发，不再奖励四塔行动后的能量/抽牌。

建筑大师保留原牌效与费用。每位受益玩家使用独立BranchingPlayerChoiceContext/异步任务，选择者和行动队列归属一致；在出牌时捕获原战斗，选择恢复后用玩家所属战斗校验，不依赖能力牌已离开PlayPile后的CombatState。原生分支上下文只能切换一次受益队列，不能跨全部队友复用。四玩家及本地身份1—4、延迟选择后牌离区16项回归通过；尚待真实双客户端联机验证。

炮塔平衡选择（2026-11-01）：用户选择保留群攻体系并提高至4/8/12；追加调整为建造/升级群伤不受自身群体攻击牌增伤。此前A/B/C互斥草案均未采用；不新增单体自然触发或2能量自动炮击。III级完美风暴5段现在额外60；四级分支特斯拉全体6、T200随机14×2、钻地8＋3灼伤保持。

21张不同牌接入原作特效：动脉打击、揭示弱点、远古橡木矛、偷袭、霰弹射击、弹幕、熔炉爆裂、剑刃乱舞、守护圣域、烈焰火柱、完美风暴、终结一钉、狂袭箭矢、群簇轰炸、天降火雨、闪电、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击。14张主动塔技能来源牌与9张法术有2张重合，按21张统计；呼叫援军除外。

用户指定纯被动不加特效；兵营仅主动攻击技能显示血花/命中等攻击特效，不新增兵营或士兵本体。多重战斧、驯鹰者、知识之卷、完美闪避保持无新增特效；呼叫援军不加法术特效。圣骑士本人神圣打击继续既有原作动画与地面冲击，不受这次卡牌筛选影响。

灵魂冲击使用独立GeneralSoulImpactEffects控制器，GeneralCombatEffects.PlayCard只进入一次该路由，不再用通用soulHoming路径。Plan按原作安排4主冲击（0/0.8/1.6/2.4秒）和2单次风暴（0.8/1.2秒），每次独立25%产生1秒后的同点回响；每条光束的射线本体与7段run粒子和原爆炸同时出现，0.566秒后向最多4名不同的已有敌人释放幽魂。原生0.5秒衰减冲量、45度向上分散、5速度上限、120力上限及10追踪倍率逐步积分，原单帧尾迹每0.03秒生成、0.25秒缩小淡出；不再固定0.22秒到达或0.04秒折线转向。HD贴图统一2倍/原生世界坐标4倍，运动固定60Hz子步、原图30FPS；沿用已确认的SoulHit原画布(.5,.5)轴心。每次施法可变状态附着唯一房间节点/补间，房间退出取消，全部层播放完提前清理，幽魂6秒异常寿命上限；玩法随机流、伤害、状态、冷却和存档不变。皇家无纸花/法术Buff图标和火雨0.3秒下落保持。 其他20条路由按原控制器复核，其中15套表现程序修正。揭示弱点换成58帧鹰＋第28帧后标记start/idle/fade；霰弹同时六发、飞行4—8帧；弹幕采用600单位/秒直线与3帧间隔；远古橡木矛使用真正飞行帧、14帧抛物线。烈焰火柱每2帧铺一段、六段后第12帧升柱；终结一钉改射线，hit_time/hit_delay/ray_duration共用同一ts，命中第3帧而非把等待相加；群簇七枚碎片各按10/30+i/30×整数1或2飞行。守护圣域第6帧插入地印/护盾/治疗；凛冬补艾罗拉和雾气、六轮18冰刺，按最长一循环共享退场时点；传送粒子直接idle，先完成粒子out再关符印，传送两闪间隔0.44秒。四代风暴云原生cooldown/action_time均为0，立即shoot/发射，再回travel，恢复65地面高度、±3晃动及0.3/0.5秒渐显隐。狂袭箭矢按fixed_height=35计算飞行与0.3秒间隔；闪电每次已选目标只显示一道原作射线和一轮20滴雨。静态路径映射、确定性散布、持续场一循环后保持末帧及有限环境粒子为明确适配；不导入原作伤害、不改变现行98牌效果。

本轮逐条追踪20张非灵魂冲击主动牌的模板、控制函数和图集，docs/reference/kr-effect-controllers.json记录16份原始文件、32段Lua函数及6段KRCOFollowTarget原生RVA/SHA256；check_effect_controller_sources.py从现装原作ZIP/EXE只读核对，不执行Lua。可读反编译只作辅助，复杂函数按原始字节码追踪。灵魂冲击既有12段原生代码证据与专用控制器保持；未恢复完整C++引擎、不把局部哈希锁定视为完整程序语义证明。当前99图集/2177帧/19642770字节；新增鹰标记、艾罗拉/雾气、霰弹烟气与熔岩变体，远古橡木矛改用真正飞行图，其余旧原图保留供来源审计，未引用的旧片段不再填充播放。

18张防御塔技能来源牌按TowerSkillPortraits清单接入原作技能升级音效，共18个原始Ogg、403968字节，无转码。其中17张按原建造菜单的upgrade_power与技能名称/图片绑定核对；狂袭箭矢是六代研究终极技能，无战斗菜单升级语音，使用原研究购买的GUIBuyUpgrade通用升级声，来源清单明确区分。四代完美风暴核对deep_devils_storm_upgrade与技能upgrade_sound，不使用攻击声。

GeneralTowerSkillAudio从GeneralActionCard及独立GeneralSwordThrust.OnPlay调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，同次重复结算、多段、塔行动和预览不额外播放。以独立AssetFile读取DLL内嵌原件，经BaseLib SFX保留原音量、非循环；声音异常不阻断牌效。展示进度弱附着PlayerCombatState，按玩家/DesignId隔离，本场保留、新战斗重置，不占玩法随机流或存档。本轮各组均为单音。extract_tower_skill_audio.py --check只静态解析原作菜单字面表、研究购买queue调用和plist，复核绑定/哈希，不执行Lua、不修改原作文件。

这18张牌中只有知识之卷为能力牌：GeneralTowerSkillPortraits按GeneralPassivePower.CardId复用现有GENERAL_ROYAL_ARSENAL技能PNG及纹理缓存，不新增图片。血条下小图、闪光、悬停大图和HoverTip共用技能图标；接入既有GeneralHeroPortraits图标入口及唯一NPower.Reload调用点，不添加第二套Reload补丁。其他技能牌不新增Power；当前非英雄Power共40种显示用途，38种已接专属图，流血/灼伤2种待补。

防御塔Buff使用16张原作建造菜单图标：I—III四系分别共用一代Archers/Barracks/Mages/Artillery图，达到IV后按ActiveBranch换12个分支图，未到IV保持基础图；四个上限解锁Power复用基础塔图。一至三代按tower_menus_data的tw_upgrade/action_arg/tt_title→image核对，四代按metagame_settings的tower_groups.quickmenu.main_level→main_icon核对（炙热宝石/死灵墓为塔组各等级共用的建造按钮），不用百科演示图、技能图或通用升级箭头。来源Assets/TowerPowerIcons/sources.json，extract_tower_power_icons.py --check逐字节复现；保留原比例、透明和原按钮边框。GeneralTowerIcons仅缓存不可变纹理，按实时Power等级/分支路由Icon/BigIcon；沿用既有NPower.Reload的英雄/塔共享CombatIcon与CombatFlashIcon调用点，不增加第二个Reload转译补丁。原生OnDisplayAmountChanged前为塔/解锁Power调用Reload，确保升级及同级替换时图像先于闪光刷新；不改变等级数字、玩法、英雄头像、卡图或其他Power图标。 v0.13.16已获用户游戏反馈通过；本轮不改图标或玩法，未据此认定所有读档、联机与遮罩组合均已验收。

基础塔音效为四组13个原作Ogg（222584字节），来源Assets/BasicTowerAudio/sources.json及extract_basic_tower_audio.py --check。原kr1/game_templates.lua的tower_archer_1/barrack_1/mage_1/engineer_1分别绑定ArcherTaunt/BarrackTaunt/MageTaunt/EngineerTaunt；II/III直接继承I，无insert覆盖，按原sounds.lua完整sequence顺序循环（箭3/兵4/法3/炮3）、gain=0.6、非循环、无转码。GeneralBasicTowerAudio复用已验证的BaseLib ModSound/SFX模式，以独立AssetFile读取DLL；进度弱附着PlayerCombatState、按玩家/塔系隔离，普通牌和确认选择共用，本场跨回合保留、新战斗重置，不占玩法随机流或存档。GeneralTowerCmd.BuildWithAudio先await原Build，再核实等级实际增加才播放；普通四牌仅IsFirstInSeries走此包装，重复结算继续原Build。建设阵地、两种初始遗物及建筑大师的真实选择确认共用包装，不在选择卡OnPlay或预览时播放；不改原Build签名或牌效。普通牌升已解锁IV仍播放本牌基础塔组；IV能力牌继续既有GeneralTowerAudio，不重复基础音效。腐化药剂等直接Build及塔行动保持静默。

12张IV塔牌的建造音效由GeneralTowerCard.OnPlay在IsFirstInSeries时调用GeneralTowerAudio.PlayBuild，先请求音频再执行既有SelectBranch；基础/升级及自动打出一致，不以达到IV为播放前提。直接Build/SelectBranch、塔行动、普通建造牌、遗物与药水不触发此卡牌语音。六个原sequence事件保留全部原文件顺序并循环，按PlayerCombatState弱附着的玩家/分支索引独立记录，本场不中途重置，新战斗重置，不占玩法存档或随机流。T200的sound_events.insert数组同时播放MechTauntReady和MechSpawn；四代炙热宝石/死灵墓严格取level4.build_taunt_4。共12分支、27轮换位置、28 Ogg（555193字节），保留原gain/volume、非循环，经BaseLib SFX管理音量与生命周期。TowerSound使用独立AssetFile读取DLL，捕获播放异常避免中断建设；不复用继承的ModSound.File。extract_tower_build_audio.py只解析LuaJIT中原实体定义的局部sound_events.insert字面赋值及KR4 plist，不执行原作脚本、不转码；sources.json含实体/事件、绑定/音频哈希及codec/时长，--check重读原作逐字节核对。

四固定塔位、I—IV成长、12种IV分支均实现。默认上限III；IV牌先保存分支/解锁IV再升一级，到IV才生效。同系互换、不同系共存，重合行动强化合并一次。非炮IV1→0费，炮系2→1费。

炮塔I/II/III的群体攻击牌每段增伤为4/8/12，IV保留12；建造、实际升级及卡牌命令触发时的基础群伤为4/8/12/12，不叠加自身炮塔的群体攻击牌增伤，未受其他修正时实际4/8/12/12。易伤、通用塔增伤与知识之卷照常结算；通用塔增伤只加一次；不吃力量或虚弱。IV命令行动不触发特斯拉/导弹/熔炉自然附伤，不消耗首次群攻额度，同级换分支不算升级。 兵营命令召集当前兵种，保留自然补兵进度；为了王国按箭/兵/法/炮循环2轮。

箭塔单体攻击牌后随机2/3/4；法师第2技能后随机4/6/8穿透并使同目标失去1敏捷；炮塔群体攻击穿透并每段+4/8/12。升级含0→I立即召集当前兵种且保留进度；所有非蛮族兵营每3本人回合、蛮族每2回合补兵，不绑定法术。IV游侠周期-1力量、火枪手3次全体18、钻地首次群体牌8伤害/3灼伤。

额外“触发N次”执行当前分支基础行动/状态并推进相应行动计数，不推进回合周期，不刷新自然触发机会。通用塔增伤覆盖箭/炮/法师的所有行动及分支附伤、炮塔对群体牌的增量；建筑大师持续增伤与本回合塔增伤均加本人全部士兵逐段伤害，也不重复放大全牌伤害。知识之卷另为不可叠加的本人全部对敌50%/100%倍率，含持续伤害但排除自伤/生命支付。

### 3.3 士兵

每玩家独立最多3名GeneralSoldier，原生奥斯蒂不占名额；满员自动退最早存活者、不算死亡。自然回合末攻击及卡牌命令已实现，实际伤害由士兵作为来源，忽略虚弱、受自身力量和目标易伤。

8种实体：民兵3/1、步兵4/2、骑士5/3、圣骑士8/3、蛮族6/4、沙漠勇士4/1、咏剑士6/2×2、守墓石像鬼5/2（生命/攻击）。圣骑士自疗3、单体3/全体4交替；蛮族附带其他敌人2伤害，咏剑士同目标双段。民兵/步兵/骑士额外特性与沙躯仍为未启用候选。

主人受敌方攻击先扣本人格挡，再由最早士兵代挡；普通溢出直达主人，咏剑士整次承担无溢出；反伤扣攻击士兵自身格挡/生命。士兵攻击正常触发原生人体蜂巢和荆棘。SoldierPersonalHiveRecipient仅把原生PersonalHivePower.AfterDamageReceived的局部dealer参数映射到士兵所属玩家以生成Dazed；不改真实伤害来源、PetOwner、原生塞牌流程或时序。包括多段、群攻、完全格挡、反伤致死及队友士兵；状态牌归该士兵持有者，荆棘仍由实际攻击士兵承担。

v0.14.1士兵Sprite工厂将未缩放画布锚点写入Offset，Body.Position保持零；8兵种与神圣打击共用，原生转向不移动阵型槽位。角色/士兵攻击、死亡等待和资源均保持。

独立原生血条、跳字、固定间距、头顶攻击意图图标均已有代码，三基础兵种显示获用户反馈；v0.16.1预览加入本回合塔增伤并继续计算自身力量/知识之卷，目标易伤按用户确认不显示，实际伤害仍照常受其影响；圣骑士圣击悬停改用动态数值。8种士兵本体已替换为原作逐帧图：民兵/步兵/骑士使用一代I—III兵营单位，圣骑士/蛮族使用一代各自四级兵营单位，咏剑士使用三代soldier_blade，沙漠勇士使用二代soldier_sand_warrior，守墓石像鬼使用四代fallen_ones_gargoyle。每种均有待机、普通攻击和死亡动作；圣骑士额外使用一代soldier_paladin_holystrike（31—59帧）及decal_paladin_holystrike（1—12帧），自然第二次攻击的全体4伤害由本人发动，卡牌命令仍为普通攻击、不推进圣击周期。现有动画素材与时序保持，玩法按v0.14.0当前数值及蜂巢规则。

GeneralSoldierAnimations通过BaseLib CreateCustomVisuals创建原生NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，不新增PCK或Spine依赖；按真实兵种选择图片，攻击非循环、结束回待机，死亡保持末帧并沿原生死亡等待/淡出。保留%Visuals/%Bounds/%IntentPos/%CenterPos/%OrbPos/%TalkPos唯一节点、原生血条/跳字/意图及固定阵型；AssetPaths剔除未存在的默认场景，仅保留原生意图资源，不再预加载铁甲场景。图片/帧数据仅缓存不可变资源，播放与普通攻击轮换存于各自节点；不占玩法随机流、不新增战斗存档资源。将军/原版奥斯蒂与事件敌人不走士兵动画入口。

extract_soldier_animations.py从现装原件只读提取9张图集、316帧、30段动作（PNG共895529字节）；一至三代静态核对动画表、render prefix字面量赋值和FPS=30，解析alias并还原trim；四代核对单位animations_file、anchor、action_time及plist帧，还原trim/rotation。统一未裁切透明画布保留脚底和挥刀偏移，显示等比缩放到可读兵种尺寸。源绑定、动作范围、各帧区域/偏移、源件及成品SHA256见Assets/SoldierAnimations/sources.json，--check逐字节复现，不执行Lua、不修改原作；咏剑士命中显示时点第6帧明确为本Mod适配，不冒称原作时序。

月铸剑刃1费，士兵每段实际对敌造成正生命伤害后追加3/4穿透伤害；咏剑士两段分别触发，圣击及蛮族群伤逐目标触发，自身附伤不递归。完全格挡、对友方伤害和将军自伤不触发。

强化魔力2→1费，法术牌直接伤害与法师塔I—IV所有行动每段+8；纽维斯对应每段+6，可相加且各计一次，不增灼伤/流血/中毒层数或持续失血。

精良护甲1费，Power.Amount为实际3/4加成，未来士兵最大/当前生命+3/4、每本人回合开始全体3/4格挡；不再以旧升级等级乘2。

### 3.4 法术、持续伤害与降费

尼鲁即时10/12格挡、抽1/2牌；每回合首次法术后冷却-1最低1，并对同一副本AddUntilPlayed(-1)，可累加、最低0。若选当前正在施放的副本，新优惠通过一次性Played回调在CardModel.EnergyCost.AfterCardPlayedCleanup后安装；其他冷却副本立即安装。下次打出原生清理移除全部旧优惠；跨回合/冷却不移除，不重建卡。侏儒技术仅遍历抽牌堆、弃牌堆、冷却区真实法术副本，回手并AddThisTurn(-1/-2)，不回收消耗堆或修改现有手牌。

8张原作法术来源牌（天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击）使用对应原作攻击/施法音效，共14 Ogg＋1 WAV、707365字节。火雨取FireballHit命中声；闪电取本机FL收录的一代PowerLightning原WAV；援军取ReinforcementTaunt；凛冬取基础施法声；灵魂冲击取爆炸组；皇家号令取一级皇家诏令施法；传送符印取传送进出声；闪电箭打击取CommonLightning。援军4、灵魂冲击3、闪电箭打击3变体按原表顺序轮换，其余单音；原组随机/无顺序时也使用列出顺序，不占玩法随机流。

GeneralSpellAudio由GeneralActionCard和独立GeneralRainOfFire的OnPlay入口调用，仅CardPlay.IsFirstInSeries播放；基础/升级、手动/自动共用，重复结算、多段伤害、冷却进入/返回、描述预览和持续伤害不额外播放。进度弱附着PlayerCombatState，按玩家和DesignId隔离，同名副本共享本场顺序、回合不重置、新战斗重置。独立AssetFile读取DLL内嵌原件，Ogg走AudioStreamOggVorbis、WAV走AudioStreamWav，保留原音量、非循环及BaseLib SFX；播放异常不阻断牌效。烈焰火柱/完美风暴是塔技能来源、冰刺是英雄技能，本次不因法术词条扩大音效范围。来源Assets/SpellAudio/sources.json，extract_spell_audio.py --check复核原作绑定与音频字节；不执行Lua、不改原作文件、不新增PCK。

本轮冷却：天降火雨/灵魂冲击/传送符印/闪电箭打击3，闪电2，完美风暴4（基础与升级均3费）。GeneralSpellKeywords新增Cooldown4注册与中文说明，沿用同一副本/抽牌前计时。

10张法术：天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击、烈焰火柱、完美风暴。BaseLib CustomPile挂各自PlayerCombatState，每副本独立冷却，BeforeHandDraw减1，归零随机插抽牌堆；消耗/临时副本原版移除优先。加速施法/尼鲁最低冷却1，侏儒技术取回抽牌堆、弃牌堆和冷却区法术（排除消耗堆）并在本回合减费1/2；玄奥研究1→0费、保留/消耗，所选真实手牌法术本战0费并持续冷却-1，可叠加最低1、同步冷却词条；高效补货逐次减费已实现，临时/本战费用持续期沿用原版。

流血在持有者方回合末按层数失血、不衰减；存活且≥12层在AfterSideTurnEndLate加1易伤。灼伤在敌方AfterSideTurnStart、清空格挡后行动前失血两次、不衰减；叠层整体刷新2，人工制品挡住不刷新。诅咒同阶段失血4、回合末减持续时间，40%倍率不叠、重复只加时间。保留0.11.2致死不阻断其余敌人行动修复。

魔眼强化特效保持已验收的五代毁灭射线、命中与地面冲击。卡牌原图整体放大1.5倍、灵魂冲击2倍，火柱/熔岩/冰刺落在脚下；原作重力900的抛物线按真实飞行时长计算，弹幕直线600单位/秒按距离计算；灵魂冲击原射线与爆炸同时出现。单体/群体跟随牌面目标，闪电箭打击在原生随机选敌后逐段显示，不另选目标。

### 3.5 物品、事件、对白与额外牌

六件遗物、三瓶药水已实现并获对应轮次用户反馈；自有池与五原版角色正常专属池互不串池。仅远古战锤显示3攻击计数，烈阳宝石每回合首次真实升级回1能量。初始遗物升级由欧洛巴斯之触替换；三瓶药水分别召集步兵、全体2虚弱/8格挡、四塔各建/升一级后自损2。用户已确认9张物品图并授权接入；v0.13.42以27张原生尺寸PNG替换小图/轮廓/大图占位，位于Assets/ItemArt。取材仍按六代原始本地化、漫画及实际人物/武器逐件核对，母版位于art/general/items；当前状态为已确认/已接入/游戏显示已获v0.13.42包级反馈通过。

物品美术方法：先查剧情来源，再对照实际人物单位和独立部件。蓝/红艾纳妮之泪取三代漫画4/6；圣剑取六代Gerald实际剑部件和单位；战锤改采四代马利克持械图，中文百科“时代之锤”及英文Hammer of Ages直接确证其身份，二代Stage1_Hammer仅早期对照；阿努瑞取四代漫画7水下中央绿色晶簇；烈阳取六代Rhodes胸口gem/chest_crystal部件；药酒看五代酿酒战熊/Haldan；冰冻药水取一代商店0004；腐化药剂看六代漫画10、女巫/药锅及Blackburn实际单位。神奇药酒的桶箍琥珀瓶、腐化药剂的紫瓶绿液为Mod瓶型设计，不能冒称原作固定库存道具。人物静态EXO3按原部件/枢轴/变换合成作造型参考，不冒称完整原生控制器播放。

9次内置image_gen生成的母版原样复制为Candidates/*-v01.png，均1254×1254 RGBA，实际Alpha0—255，alpha≥32主体边界不裁切；母版少量低Alpha外缘像素原样保留；导出副本统一清除Alpha<32、透明RGB清零，不手工重画母版。generation-v01.json存完整提示词/有序输入，sources.json存母版及输入哈希、用户确认与v0.13.42接入状态，References/sources.json存24视觉参考及原始输入哈希，lore-evidence.json区分原作文本与改编。verify_general_item_art.py完成189项检查：原图裁切可重建处独立重建、原始图集/EXO3/本地化输入复核、漫画静态组图保留哈希、候选Alpha与完整主体核对；生成图片只验证保存原件，不声称可确定重建。所有游戏原件只读；当前27张派生PNG及来源JSON内嵌DLL，9个物品主题已补齐，两张事件主图已在v0.13.43补齐，静态11主题均已接入。

v0.13.42物品接入：只读复查现装RelicModel/PotionModel与BaseLib的三个药水路径补丁。遗物Icon/Outline和药水Image/Outline均直接ResourceLoader.Load，遗物ResolvedBigIconPath与药水LargeImage还会先Exists判定；因此不能只在图鉴节点临时换Texture。原PCK图集的region+margin得到遗物85×85、药水80×80，原生CTEX头得到两类大图256×256。import_general_item_art.py整画布等比LANCZOS导出27张，轮廓用白色Alpha膨胀1px；母版不裁切/重画，导出副本清除低Alpha杂点与透明RGB。GeneralItemArt.PathFor将6遗物/3药水DesignId固定映射小/轮廓/大图；Relic原生三个路径、Potion的BaseLib三个Custom路径分别接入。Initialize在GeneralUI补丁后立即Register27个ImageTexture/TakeOverPath，提前满足原生Exists门槛；仅缓存不可变纹理，不保存玩家/战斗状态。既有GeneralUIAssets唯一GetAsset与CreateSession归属入口扩展到精确27路径，避免原生AssetCache跨菜单Dispose或线程预载；不新增NRelic/NPotion补丁，不影响其他角色、状态灰置、物品池或远古战锤计数。

验证：Release零警告零错误；ItemArtChecks140项检查实际编译入口提前注册、27内嵌哈希/尺寸/白名单、6遗物3药水canonical/mutable模型三类路径、BaseLib真实药水getter、线程预载只过滤自有路径、通用原版物品隔离；测试显式安装/清理BaseLib路径补丁，不能依赖此前药水测试已清理的Harmony。全部既有回归通过。test_general_item_art_render.py使用现装引擎独立最小PCK，27纹理RGBA实际解码→TakeOverPath→Exists/Load同资源检查，并绘制9组42px小图/白轮廓及128px大图，已目视截图；不是运行完整原生C#图鉴/HUD；v0.13.42已获包级反馈，不扩大为逐界面专项。runtime-evidence.json存现装DLL/BaseLib哈希、尺寸、140专项与独立探针范围，Previews/native-layout.png保留截图。verify_character_assets.py通过45原生路径/2文件包/介绍及事件正文检查；189来源和27派生导出可复核。
v0.13.41只改变非战斗配置中的火堆fps=2.4，12帧/5秒；商店fps=6仍2秒。export/import脚本同步GIF/APNG和运行时JSON，24帧与2图集字节保持；Smoke44专项改为分支帧率断言，独立原生夹具等待5.12秒验证火堆0→11→0完整轮回/三幕别名及商店2秒循环、镜像/节点清理。Release零警告零错误，既有全部回归通过；.41未单独部署；5秒循环现随.42物品美术包进入用户复测，当前已获.42包级反馈且清理保存；.41不补独立验收标签。

事件插画v0.13.43：两张v01经用户确认后原样接入。先按现行初始正文确定尚未作出选择的场面，再查二代LEVEL_15_HISTORY/安布拉与暗影元素百科、comic04/Stage15/finalBoss_0001，五代LEVEL_8/11/12/16_HISTORY/教徒百科、comic04—05/Stage11及魔眼、教徒单位。共10张身份/环境/画风参考；原始文本字节与精确图集裁切只读核对，漫画使用既有可见层静态组图，不冒称完整原生播放。安布拉保持原实体青色眼睛；封印裂隙、将军再遇魔眼与军队布阵为Mod叙述加工。generation-v01.json保存完整提示词、有序输入角色与用户批准；sources.json保存母版SHA256、初始正文快照和接入状态。两张1774×887 RGB无透明边、不重画不裁切；import_general_event_art.py原样复制为Assets/EventArt的两PNG及来源JSON，--check共54项核对原作文本/绑定/图集像素、全部输入及运行时字节。

当时实现路径：只读反编译BaseLib3.4.7 CustomEventModel/InitialPortraitPath与sts2v0.111.0 EventModel/NEventLayout/NEventRoom。GeneralEvent.CustomInitialPortraitPath按稳定DesignId指向GeneralEventArt精确两路径；Entry.Initialize提前ImageTexture/TakeOverPath发布，沿用GeneralUIAssets唯一GetAsset与CreateSession过滤自有路径，防止AssetCache跨菜单释放/线程预载。原生CreateInitialPortrait返回Texture2D，不需类型替换或NEvent布局补丁。现装default_event_layout.tscn Portrait为2560×1200、scale1.04、expand1/stretch5，保持原生等比居中完整显示；SetEventFinished/RefreshEventState只改文字/选项，六结局保留主图；魔眼战斗返回EventRoom.Resume重建布局，重新走同一路由。无新状态/存档字段、玩法随机、奖励或事件出现限制修改。

验证证据：EventArtChecks23项覆盖实际编译入口、两内嵌SHA/尺寸/所有权、BaseLib真实canonical/mutable路径、六结局、原生预载/初始化/刷新调用及其他事件隔离。既有144事件、140物品美术及99牌/198描述等全部回归通过，Release零警告零错误。test_general_event_art_render.py只读验证现装场景参数，在独立最小PCK实际解码两PNG、TakeOverPath→Exists/Load同纹理并按原生宽高比绘制，已查看Previews/native-layout.png；这是独立引擎显示；随后用户确认v0.13.43包没有问题，仍不扩大为每个结局/完整读档点专项验收。runtime-evidence.json保存范围/结果/反编译文本SHA及布局SHA；参考输入与开发记录不内嵌，运行时只含两定稿及来源配置。已建event-art独立基线，Install前确认游戏退出；指定mods/KingdomGeneral仅DLL/清单，before/after核对6本体/8其他Mod哈希及完整集合一致，当时event-art验收receipt已变为removed，目录已清理；当前v0.16.0部署另见第10节。本轮用户反馈通过且游戏已退出，event-art after→Remove→cleanup完成；6本体/8其他Mod及完整集合一致。当时完成三文档核验后已保存v0.13.43验收提交与附注标签，不移动旧标签。

21段57句对白覆盖8先古之民与建筑师，保留原生首遇/访问/胜利/通关流程，用户已确认能正常通关。两事件与魔眼/仆从/触手已实现：魔眼仅第一幕未知房，封印第二幕以后，各局至多一次；事件当前为单人将军范围。

恐惧事件核查（2026-11-23，v0.17.8运行时未改）：GeneralEvent.IsAllowed不排除GameMode.Dread，BaseLib CustomSharedEvents并入ModelDb.AllSharedEvents，ActModel.GenerateRooms对Dread不另行过滤；仍须单人将军、对应幕数和每局未访问。安布拉没有战斗，只保留剧情选择。魔眼由EventModel.EnterCombatWithoutExitingEvent转入原生CombatRoom，构造函数将runState.Dominion交给CombatState；RunManager进入子房间执行Hook.BeforeRoomEntered，CombatRoom.StartCombat执行Hook.AfterRoomEntered。DreadRunModel只在进入本幕实际Boss/第二Boss且RoomType.Boss时移除支配，故魔眼的Monster类型保留并执行本幕支配；Boss稀有牌奖励不改变房间类型，也不产生魔眼专属支配。

全视之魔眼、邪教仆从、仆从触手现使用五代原作本体和动画：魔眼使用overseerDef与overseer_backDef主体/背部触须两层，按原偏移(20,620)和部件旋转、缩放、透明度离线合成；仆从使用acolyte_enemy逐帧图，触手使用acolyte_tentacle逐帧图。3种本体、8张透明PNG图集、769帧、14段动作，共28211191字节；不再借用TwigSlimeS。

魔眼待机idle2、凝视marktower2、连击marktower3、召唤swaptowers1、死亡death，是原作动作到Mod回合行动的展示映射，不新增攻击次数。仆从普通攻击后按原sacrifice献祭动作退场，再由触手播放raise钻出；触手两种原攻击按自身节点顺序轮换。动作结束返回待机，献祭/死亡保持末帧；死亡使用原生等待和淡出，背部触须在魔眼死亡期间渐隐。保留160/18/18生命、16/8×2/6/9伤害、2虚弱、召唤槽位/新怪下回合行动及全部事件奖励。

GeneralEventMonsterAnimations沿BaseLib CreateCustomVisuals创建NCreatureVisuals＋AnimatedSprite2D/SpriteFrames，补齐唯一Owner的%Visuals/%Bounds/%IntentPos/%CenterPos/%OrbPos/%TalkPos；原生血条、意图和跳字保持，按三种本体分别设边界及地面基点。AssetPaths排除不存在的默认场景，死亡前缀仅处理GeneralEventMonster；将军/士兵/原版敌人不走此入口。攻击在源动作内等待展示命中点，再调用原DamageCmd；等待按有限时长执行，不依赖必须收到的动画完成信号，节点销毁/死亡及TestMode下安全退出。只缓存不可变帧资源，触手轮换在节点上，不占玩法随机流或新增存档资源；没有新增PCK或游戏本体改动。

extract_event_monster_animations.py只读现装五代原件；kr_literal_tables.py仅接受单根纯字面量表的白名单指令，拒绝函数调用/全局/控制流，不执行Lua。核对templates_game实体、render.prefix与背层V(20,620)字节码；DDS按trim/alias还原，小怪地面基点适配独立战斗站位；魔眼按render_utils的部件pivot、ref_scale和仿射变换逐帧转换为最大4096边长PNG页，按原控制器隐藏hurt1/hurt2替代受伤皮肤、保留默认hurt0；按LÖVE R×Scale×Skew顺序还原不等比缩放和斜切，保留30 FPS、共同画布和原动作长度，避免逐帧重新居中。源绑定、动作索引、图集区域/偏移、原件/成品SHA256在Assets/EventMonsterAnimations/sources.json，--check可逐字节复现。仿射顺序另核对[LÖVE 11.5 Matrix.cpp](https://github.com/love2d/love/blob/11.5/src/common/Matrix.cpp)；初版斜切与不等比缩放次序、默认受伤皮肤遮罩在本地核对时已纠正并重新提取/验证，未部署初版。

魔眼居于敌方阵型中央，小怪分列两侧：逻辑first仍为魔眼，标记位置(1400,720)；second/third仍为召唤槽，位置(1040,760)/(1770,760)。仅对GeneralOverseerEncounter的原生CreateScene结果调整Marker2D，不改敌人列表顺序、目标排序或召唤判定。魔眼待机可见高度由280提高至392（放大40%），显示比例1.451852，边界560×400，意图/悬浮/伤害中心随之调整；PNG帧、原始轴心和两种小怪大小不变。

进入魔眼事件战斗时播放五代第16关全视魔眼Boss战MusicBossFight_16（kr5_bgmusic_t3_boss2_v1.ogg），原始双声道44100Hz、96.350363秒、2115095字节，gain=0.4，无转码、循环播放。原level16_data.required_sounds→music_stage16→事件→文件绑定与SHA256见Assets/OverseerMusic/sources.json，extract_overseer_music.py --check只读复核；不是普通地形音乐。GeneralOverseerEncounter.CustomBgm通过原生战斗入口请求专属标识，GeneralOverseerPresentation只拦截该标识，以独立资源名读取DLL并走BaseLib Music，遵循音乐/主音量和实时设置；停止原FMOD音乐但保留当前章节曲目状态。音乐播放器归本战房间，弱附着控制器记录展示会话、防止重复启动；原生UpdateTrack判定战斗结束、房间退出或StopCustomMusic/StopMusic均停止并移除本曲，恢复原生章节/事件音乐流程，读档/重复进入重新开始。无玩法随机流、新增存档或本体/PCK改动。

两张先古牌分别经古老牙齿转化杰拉尔德、尘封魔典给予升级宿命牌，已接原版入口；宿命每战仅一次、不可叠加，与圣剑同击只用一项。五张多人牌为鼓舞/黑曜庇护/勇气旗帜/誓言守护者/建筑大师，100项专项及用户反馈通过，士兵容量、选择者、增伤归属按受益玩家隔离。

### 原作控制器移植工作流程

原作动画移植必须先追踪技能/科技/等级→实体模板→释放控制器→子弹/命中/残留控制器→动画表/图集，核实回调、图层、锚点、运动和升级是替换还是追加；Lua可读副本对照原始字节码，四代原生C++用RTTI/.pdata/RIP引用定位并锁定RVA及代码SHA256。先建立能识别缺层/错时序的失败回归，再移植控制逻辑；只接表现、不引入原作伤害或消耗玩法随机流。保留用户确认的落点和明确例外（皇家无纸花、火雨0.3秒），持续场只展示一个完整循环。先检查完整时间线/清理及截图，再构建/牌效回归/临时部署/用户反馈/退出清理/原基线核验，最后保存Git。不能用单个clip、30FPS、局部探针或语法通过替代控制器还原证据；原速优先于统一2秒，未核实部分必须标注。

灵魂冲击本次先用回归确认缺少SoulRay，再查本机EXE的3个RTTI类、12段代码及plist；发现满级4主＋2追加、独立回响、射线/7粒子段和衰减冲量，替换旧折线路径。C#轨迹检查4668项特效专项、444节点独立灵魂探针、522节点其他20路由探针分别通过，用户游戏确认后按原基线清理。其他20技能已依此核对：32段Lua函数与6段云原生区域固定证据，先用鹰标记失败回归识别错技能，再移植15套表现。终结一钉再次对照代码发现hit_time/hit_delay共用同一ts，不能把等待相加；狂袭箭矢由fixed_height动态算飞行，弹幕按距离/速度算到达；传送的粒子out回调结束后才能开始符印out。新增资源逐字节重建，独立探针检查8时点及607节点清理；原作路径/散布/持续时间适配独立标注，游戏反馈通过前不创建验收标签。

## 4. 已实现的关键结算与版本适配

v0.115.0现行适配：新版 GetDamageResults 末参由 CardPlay 改为 DamagePreviewTiming。将军仍只在原生计算中替换一次士兵格挡归属读取。承伤、咏剑士整次代挡及两种致命保护按新钩子保留，伤害预览可计算格挡与免死结果，但不登记待扣格挡或触发免死。直接击打士兵不复用此前预览留下的重定向标记。

v0.114.0历史迁移：CreatureCmd将伤害分为GetDamageResults纯计算与ApplyDamageResults应用；GeneralSoldierDamagePatches改接8参数GetDamageResults，只替换其中唯一PetOwner格挡归属读取，保留真实归属、奥斯蒂及全部原生伤害钩子。GeneralSoldier.ModifyHpLostAfterOsty只在target为本士兵时重置待扣格挡，避免随后计算主人溢出结果时清空。实际扣格挡仍在AfterModifyingHpLostAfterOsty，伤害预览不扣生命/格挡。按当前DLL重编译UpgradeInternal(bool silent=false)、DamageBlockInternal(...,bool dryRun=false)调用；测试反射传false，LoseHpInternal移除旧ValueProp参数。炮塔穿透仍用原生Damage入口，不重写总伤害流程。

v0.113系列适配（历史迁移、其余规则沿用）：死亡回调AfterDeath增加CardModel? source；炮塔穿透沿用CreatureCmd.Damage的IEnumerable<DamageTargetData>＋ModifyDamageHookType入口；士兵独立格挡在v0.114已迁至GetDamageResults，仍只替换唯一PetOwner格挡归属读取；士兵显示改接SetIsInteractableInternal，重排使用SetIsInteractable(true, true)。建筑大师的BranchingPlayerChoiceContext改为三参数，从原上下文继承GameActionType，每位队友仍独立排队。魔眼事件直接覆盖原生ScenePath，不再覆盖BaseLib已废弃的CustomScenePath。选角海报分别接收新版SelectCharacter的按钮参数、DoRandomCharacterChange的实际玩家及联机读档入口；随机背景在原生首次等待前替换，保持将军以外角色的流程。 模式选角修复：v0.17.4沿用已认可v03海报与头像，不生成新图。GeneralSelectionPoster共六个入口：普通SelectCharacter／DoRandomCharacterChange、联机AfterMultiplayerStarted、极速NBlitzScreen.SelectCharacter／DoRandomCharacterChange、恐惧NDreadScreen.SetSelectedCharacterVisuals。恐惧按临时显示覆盖→当前轮换角色→传入角色解析真实画面，保持原生名称横幅、灰度层及轮换/大厅流程；其背景未命名，使用不要求名称的替换。characters新增shortTitle=将军，由BaseLib原生模型本地化注册；极速沿用已有title=将军，不覆盖其他角色或原生模式标题。

BaseLib关联：正式直接前置为BaseLib≥3.4.8；该版本自己的BaseLibCompatibilityHelper也必须完整安装，保留BaseLib的DLL/PCK/JSON及助手DLL/JSON共5个文件。助手属于BaseLib的依赖，不内嵌、不复制进将军包；不新增RitsuLib或CrossVersionCompat依赖，也不靠它们修复将军。依据现装清单与[BaseLib v3.4.8官方说明](https://github.com/Alchyr/BaseLib-StS2/releases/tag/v3.4.8)。

本轮源码不新增存档字段，不改变伤害数值、召集限制、冷却及随机流；新版原生命令新增的伤害修正类型保持原生默认All。测试选牌迁移至CardSelectorStack.SetTestSelector；联机测试的原始上下文显式携带Combat类型。模型集合包含新增原生模型，先古映射按原生集合完整保留再增加杰拉尔德核对，不依赖旧数量。无头测试只替换引擎资源存在探测和抽牌的调试音频请求，牌效及抽牌命令仍走真实实现。

v0.16.3延迟格挡：已从现装sts2.dll核对DodgeAndRoll.OnPlay与BlockNextTurnPower.AfterBlockCleared，来源/程序集哈希见reference/native-delayed-block-v0.16.3.json。原版将GainBlock返回值存入Power.Amount，清除旧格挡后用Unpowered/null发放。军团士兵即时/延迟基础值不同，故在即时GainBlock前用同一CardPlay和Hook.ModifyBlock计算6/8延迟值，避免即时格挡的历史记录或次数消耗影响同张牌的第二个基础值；即时10/14仍由真实GainBlock处理加成及次数。专用NextTurnBlock BlockVar负责手牌预览及升级局部着色，升级只把该变量6改8。GeneralNextTurnBlockPower只存已修正的Amount，复用原版AfterBlockCleared→GainBlock(Unpowered,null)→Remove。已移除GeneralNextTurnBlockDisplay及其NPower生命周期补丁、动态Hook预览和_pending CardPlay队列；图标仍复用军团士兵科技图。坚定不移只在打出时计入卡牌格挡，延迟发放不占下一回合额度；融入黑暗原版对Unpowered仍生效，保留该行为。

军团士兵立即获得10/14格挡，下回合基础获得6/8格挡，费用仍1。参照原版闪躲翻滚，打出时按敏捷、脆弱、坚定不移及适用遗物计算并锁定延迟值；例如打出时无加成锁定6，之后才获得脆弱，下回合仍为6，打出时已有脆弱则锁定4，即使之后移除脆弱仍为4。Buff数字和悬停显示锁定值，后续敏捷/脆弱变化不改数字。下回合沿原版AfterBlockCleared清除旧格挡后，以Unpowered及无CardPlay来源发放合计值，不再次计入敏捷/脆弱/坚定不移或消耗卡牌次数。融入黑暗的原版倍率不检查Move，若发放时仍存在，也会修正这次非卡牌格挡；此例外严格沿用原版。多张牌各在打出时计算后累加到Power.Amount，不保留真实CardPlay队列、不做未来动态预览。 不新增静态战斗状态；完整保存恢复仍须游戏验证。

- 机制数据属于玩家/战斗/副本，不存到UI或静态队列；伤害命令逐步await，目标死亡、来源死亡或战斗结束及时停止。
- 兵营补当前等级/分支兵种，升级不清计时，同级分支切换不赠兵；已召集单位保留原能力。
- GeneralSoldierDamagePatches只修正原生GetDamageResults中GeneralSoldier的格挡归属，不改PetOwner；匹配数量须为1。GeneralCombatPatches.SoldierPersonalHiveRecipient仅把蜂房回调的局部dealer映射为士兵所属玩家，使原版眩晕塞牌正常结算；真实攻击/反伤来源仍是士兵，不再跳过蜂房。
- 箭塔全等级与IV分支全部伤害受目标易伤影响，不受本人力量或虚弱影响；士兵不吃虚弱但吃易伤与自身力量；英雄追加伤害通过独立标记排除力量/虚弱；各牌直接攻击继续原版修正。不要以统一增伤补丁改变已定归属。
- 实际模型Id.Entry决定本地化键；BaseLib会增加KINGDOMGENERAL-前缀。升级预览检查真实原版格式化路径，不能用普通描述代替。
- 三基础兵种候选特性、沙躯与黑暗骑士不启用；完整战斗读档和断线重连属于尚未全面验收的兼容范围。

## 5. 技术路线与资料依据

### 5.1 当前环境

- 工作目录`C:/Users/Lenovo/Desktop/codex/sts2王国保卫战将军mod`，已有本地Git仓库，首个验收基线v0.2.1，最新用户验收版本v0.19.2（本地部署已清理），标签及发布状态见第10节；不补造更早历史。
- 项目`src/KingdomGeneral/KingdomGeneral.csproj`，C#/.NET9；已核查SDK9.0.316与PowerShell。Mod ID为KingdomGeneral，独立角色模型，Placeholder仅复用视觉。
- 游戏目录为 D:/steam/steamapps/common/Slay the Spire 2。v0.19.2 已适配 v0.115.0 public-beta（5b7e59a8，Steam Build 27301894），实际测试 BaseLib 3.4.9 和兼容助手 0.0.0；清单仍要求 BaseLib ≥3.4.8，未用 3.4.8 单独实测本版。 0.114.0/26909018 是 v0.19.1 历史验收环境，之前的 0.113 和 0.111 同理。
- 用户提供sts2.beta与BaseLib3.4.5反编译、其他Mod及旧AI项目为只读参考，现装程序集优先。[接口准备](reference/2026-10-04-source-readiness.md)及[原版统计](reference/sts2-v0.111.0-card-pools.md)保存原核查依据。
- 产物仅KingdomGeneral.dll/KingdomGeneral.json，has_pck=false；PNG/Ogg及简体/繁体/英语36份文本表内嵌。当前不需要为此安装导出工具、复制游戏依赖或改PCK。

### 5.2 王国保卫战本机参考档案

用户指定输出为`C:/Users/Lenovo/Desktop/王国保卫战反编译文件`内现有王国保卫战1—6文件夹。输入分别是Steam common下Kingdom Rush、Frontiers、Origins、Vengeance、Alliance和Genesis。1/2/3/5/6代从EXE内嵌ZIP读取资源，4代复制散装资源；五个ZIP加密标志均为0。检测到4872份标准LuaJIT字节码（1/2/3/5为v1，6为v2）；本机4代424 PNG、2256 XML plist、950 Ogg文件头标准，中文本地化为明文，不依据记事本乱码就断言加密。

原始提取共18773文件，媒体含2948 PNG、1476 DDS、5621 Ogg和57 MP3；动画/图集配置含934 EXO3及2256 XML plist，另有Lua图集/动作表。用户最新范围以图片、动画和音频为主，Lua恢复仅辅助查询资源绑定。原PNG与音频不转码，DDS生成同尺寸RGBA PNG；保留原始透明和图集结构，未逐帧拆分或制作GIF。每代素材导航/媒体索引按类别列出原路径、大小、哈希，图片另记尺寸和DDS浏览副本路径；动画候选含静态图集配置，不把候选数当作完整动作数。

脚本scripts/export_kingdom_rush_reference.py按extract→derive→retry→verify→finalize执行：extract拒绝覆盖非空目标、检查路径穿越和Windows同名冲突，解包读取同时校验ZIP CRC；derive使用开源Aussiemon/ljd（2ed0381b2e563531b0fe8de0a574cea8e6a04478）严格反编译，失败后容错尝试，容错/语法失败项归不完整目录，并保留原字节码和反汇编。采用现装Genesis的64位lua51.dll仅luaL_loadbuffer解析生成Lua，不调用lua_call/lua_pcall或执行游戏脚本；语法正确不保证语义等同原作者源码。每个脚本有独立子进程及超时，不让大型坏输入拖死全部处理；初次90秒，retry可复用已有成功结果并为超时项另给较长预算，原失败证据保留。DDS转PNG副本，原PNG/Ogg/MP3不改；EXO3明文表另存.lua、4代无扩展本地化另存.txt。4代C++机器码和编译后着色器保留原格式，不宣称完整源码还原。

每代提取清单保存输入来源/大小/SHA256，处理报告逐文件标明decompiled/partial/failed及语法结果；source-before/after.json用于核对六代整个安装目录哈希和完整集合，verify另核对全部原始输出、衍生文件及标准文件头。工具源码/许可证与README随桌面档案保存，公开工具来源https://github.com/Aussiemon/ljd；下载和失败记录不伪称来自游戏本身。此参考任务不补卡图、不修改正式牌表、不构建或部署、不新增游戏验收标签。

本次核验：18773份原始输出、全部Lua/图片衍生哈希及标准文件头通过，六代安装目录3805个文件的完整集合与SHA256前后一致。1476 DDS全部转PNG、0失败；兵营图集抽样比对完整RGBA像素一致。4744份Lua严格恢复且语法通过，117份不完整、11份未恢复，均与原件/日志对应；二代game_templates严格重试135.2秒成功后以recovered-only合并，不再为辅助脚本扩大耗时恢复。934份EXO3与44份四代明文本地化生成逐字节相同的阅读副本；5062份动画/图集配置候选仅为检索条目数。媒体索引引用、全部转换PNG尺寸/结构、导航链接及工具副本核验通过；五代445份、六代417份图片/图集Lua表与一至三代677份同类表均严格恢复。Python语法、路径穿越拒绝、仅解析Lua的正反例、DDS匹配副本复用/拒绝覆盖不同图片测试通过；99牌目录与21段57句对白一致性检查通过，正式JSON/CSV及总览牌表/兵种生成段保持原样。三文档已从磁盘回读并核对差异；测试部署receipt仍为removed，临时Mod目录不存在。

### 5.2.1 简体、繁体与英语本地化

多语言本地化：正式设计仍以简体牌表为准，运行时zhs/zht/eng各12份JSON，共36表；只翻译显示文字，不改变ID、费用、数值、枚举、原作音频或玩法。原作卡名及Power名须查六代英文原件的实际键；保留拼写与大小写，只允许记录过的去技能等级、截取物品名或单复数改编，不能将Mod自创名冒称原作原名。出处见docs/localization/english-name-sources.json，原件只读核验用audit_english_name_sources.py。英文效果参考现装尖塔Deal/Gain/Apply/ALL enemies等格式，保留diff()/IfUpgraded、能量图标和自动关键词；英文语法可使用原生plural格式器，但只允许现有变量的纯文字单复数分支。GeneralLocalization按目标语言选择文本；未翻译语言仍回退zhs。BaseLib启动注册后缓存三套不可变模型词条，LocManager.SetLanguageInternal原生回调前注入；对白按LoadTable路径语言选择。悬浮判词仅将繁体/英语术语及兵种单复数映射回源规则，英语按整词最长匹配、一次替换，不改可见文字或战斗状态。语言切换只移除本Mod七种关键词及自有药水的已格式化悬浮缓存，不清其他角色/Mod缓存。未来修改正文须同步三语对应原条目，运行audit_localizations.py、实际基础/升级/完成升级再预览与悬浮回归。

繁体首版v0.18.0由OpenCC s2t生成并复核原生格擋/易傷/虛弱术语、医疗回復及将军既有专名；工具仅开发期使用，不是运行依赖。2026-11-29用户已确认繁体测试通过，709项原记录见reference/localization-zht-v0.18.0.json，提交及标签为f9cd35d/v0.18.0；不推定每项热切换或全部联机组合已验收。

英语原名：逐字只读核对六代本机英文表，保存来源文件SHA256、游戏代数、键名、原值及允许的截取/去等级说明；95条原名、98张牌名和177条总名称/引用记录可回查。例如Esprit de Corps、DWAARP、Ice Peaks（去掉原技能等级I）、Vez'nan、Ten'Shí；通用机制及用户自创梗卡另标Mod译名，不用字面对译覆盖原名。英文98牌的description/baseText/upgradedText与非文本元数据逐一核对；12表共1460字符串字段中762处文字变化，含196份基础/升级文本，并非1460条新译文。原生英文格式来源为现装PCK localization/eng/cards.json，保留Deal … damage./Gain … Block./Apply … Weak及ALL enemies，Draw按原生plural处理card/cards；Power、物品、事件、士兵意图、选角title/shortTitle及57句对白一并英文化，不改原图内文字和原语音。

缓存验证：实际现装HoverTipFactory将关键词和药水缓存为已格式化字符串，切换语言时仍会保留旧文本。已有失败回归复现英雄共用说明残留中文；修复沿用现有语言切换补丁，只移除将军7个关键词及命名空间所属药水条目，不清原版或其他Mod缓存。英语词语用整词最长匹配并支持Footmen等不规则复数。原版自己的Exhaust等缓存同样可能残留，属于原生边界；英文无头回归在新启动等价的空原生关键词缓存下验证，并单独检查本Mod缓存跨语刷新及原版缓存保留。用户游戏界面测试应切换英语后重新启动；不能将无头格式化等同所有窗口布局、全部战斗中热切换或联网读档验收。

2134项英语专项在真实模型与原生格式器上覆盖两次英语切入、eng→zht→eng→zhs、98牌全量名称/模板和196正文精确比较、刚升级及完成升级再预览、易伤/次数/军团士兵标绿、card/cards单复数、所有本Mod模型词条、47种Power原型与实例、70%宿命值、兵种提示、选塔和对白。709项繁体专项与完整既有回归通过；98牌196份简体实际正文、98升级预览、896卡面、188 Power说明、95版本/补丁检查保持。Release零警告零错误。证据见reference/localization-eng-v0.19.0.json、localization/english-name-sources.json及.work/update-0190-smoke.log；已临时部署、未游戏验收、未发布。

GENERAL-INSPECT-PORTRAIT-001已在v0.19.1修复并获用户本轮游戏反馈通过：列表使用BaseLib CustomPortrait，而详情在UpdateVisuals后另取BigPortrait，旧路径把内嵌图替换为beta.tres。本轮在既有卡图注册入口为GeneralCard接入BigPortrait，直接复用当前完整纹理；原版/其他Mod卡继续原流程。98牌基础/升级与建塔I—IV变体共660个三语组合、1986项通过，已加入默认SmokeTests。此问题不限定英语，也不要求切换语言才出现。 证据见[问题记录](reference/known-issue-inspect-portrait.json)和[本轮回归](reference/inspect-portrait-v0.19.1.json)。

图鉴详情修复：用户先要求暂缓，后已明确恢复修复。Test-GeneralInspectPortrait.ps1在旧v0.19.0实际getter/设置流程复现GENERAL_AIR_FIRST/zhs/base丢图，加载beta.tres；原生NInspectCardScreen最终调用SetPortraitTexture(cardModel.BigPortrait)，BaseLib只用CustomPortrait覆盖普通Portrait，PNG路径补丁却返回将军的MissingPortraitPath，因此详情覆盖了正确小图。GeneralTechnologyPortraits.Register沿用原注册生命周期，追加BigPortrait前缀，仅对非空GeneralCard.CustomPortrait返回既有完整PNG纹理；不伪造资源路径、不重绘图片、不拦截其他角色或Mod。旧暂缓试验及回退事实留在问题结构化记录，不能作为当前状态。InspectPortraitChecks已纳入默认回归并保留独立脚本入口，覆盖98牌基础/升级、I—III选择及12个IV分支、三种语言、古老牌和普通牌复用同一NCard，另外检查原版独立PNG入口未改变。1986项、660组合及完整回归通过；原生资源加载/Shader边界使用无头替身，未冒称完整游戏渲染或已消除所有偶发现象。用户已确认本轮v0.19.1测试无问题，本地部署已清理；不据此推定全部联机/读档或每个偶发原因均已专项验收。 回归先检查正常注册流程已安装BigPortrait补丁，测试自身不安装修复；原生缓存替身落在非泛型AssetCache.GetAsset，避免GetTexture2D预先内联绕过无头边界。

### 5.3 API核对

按已有实现与同类原版模型查生命周期/命令/存档/选择接口。实际DLL与旧反编译不同，以匹配安装的实现为准，记录差异；不得编造签名或套用一代Java API。社区资料链接保留于历史记录，本文现状依据本地源码与程序集，不以旧网页内容证明新版本接口。

## 6. 代码组织与定位

- `Mechanics/GeneralCombatEffects.cs`：21牌及魔眼原作攻击特效；共享GeneralActionCard及独立动脉打击/天降火雨入口，随机闪电在原生选敌后播放。`scripts/extract_combat_effects.py`＋`kr_plain_literal.py`负责只读提取，`combat_effect_sequences.py`维护阶段时间线，`check_combat_effect_completeness.py`锁定缺阶段回归，`check_combat_effect_presentation.py`锁定尺寸/时长反馈；`test_combat_effect_render.py`及--timeline以两种独立原生探针验证单素材与组合序列、清理。

- `GeneralCharacterAnimations`、`GeneralSelectionPoster`：7套84帧战斗动画及普通/极速/恐惧/联机读档六入口选角海报；`GeneralUIAssets`：头像/能量8PNG及唯一资源缓存归属补丁；`GeneralNonCombatAnimations`：商店2秒/火堆5秒、两PackedScene提前发布；`GeneralMechanismPowerIcons`：冷却/双英雄/联合阵线图标；`GeneralHandAssets`：4张宝箱手势和原生纹理getter。
- `GeneralItemArt`与`GeneralEventArt`：27件物品尺寸纹理和2张事件插画，稳定DesignId→精确虚拟路径→提前TakeOverPath；仅扩展既有缓存白名单，不修改原生全局图片或游戏PCK。开发母版、提示词、来源与技术证据分别位于docs/art/general的items/events等子目录，参考原件不内嵌。
- `Entry.cs`、`Characters/General.cs`与CardPools/RelicPools/PotionPools：注册、角色起始配置和独立内容池。
- `Cards/Models`：98个卡牌模型；`GeneralCard`/`GeneralHeroCard`/`GeneralSpellCard`负责共享描述、头像、英雄语音及冷却入口；`GeneralTowerCard`/`GeneralTowerAudio`负责IV牌建造音效；`GeneralSpellAudio`从`GeneralActionCard`与独立`GeneralRainOfFire`入口播放原作法术音效；`GeneralTowerSkillAudio`从`GeneralActionCard`与独立`GeneralSwordThrust`播放技能升级声；`GeneralTowerSkillPortraits`复用知识之卷Power图标；`GeneralHeroSkillAudio`负责6种技能声音，`GeneralCardPowerIcons`复用13种科技/英雄技能/法术Power图标。
- `Powers`：英雄、塔、解锁、状态、科技、多人增伤/庇护与宿命；隐藏已用标记不要求美术。
- `Mechanics/GeneralTowerCmd.cs`、`GeneralTowerDamage.cs`、`GeneralHeroCmd.cs`、`GeneralSoldierCmd.cs`、`GeneralCooldownPile.cs`：共享机制。
- `Mechanics/GeneralCombatPatches.cs`、`GeneralSoldierDamagePatches.cs`、`GeneralSoldierPresentation.cs`、`GeneralDialoguePatches.cs`：实际版本适配，不向UI转移唯一机制状态。
- Soldiers/Relics/Potions/Events/Monsters：对应实体内容；Localization/zhs、Localization/zht及Localization/eng分别为简体/繁体/英语文本（各12表，共36表）；Assets为英雄头像、科技/塔技能/英雄技能法术PNG、英雄/塔建造/法术/塔技能升级/英雄技能释放Ogg、闪电WAV及出处。
- `scripts`：正式数据同步、构建、资源核验、部署清理；`tests/KingdomGeneral.SmokeTests`：真实程序集的独立进程检查。

## 7. 内容与卡牌描述维护

卡牌悬浮词条：GeneralCardHoverTips仅合并将军牌的原生HoverTips，按当前基础/升级正文补齐力量、敏捷、活力、易伤、虚弱、中毒、流血、灼伤、诅咒、击晕、法术/冷却、英雄及四塔说明，保留已有具名英雄和分支介绍并按Id去重。没有获得或给予格挡效果的牌移除零值BlockVar引起的自动格挡说明；无视/检查格挡不算获得格挡。真实自身、队友或士兵格挡仍保留说明，附魔/负面附魔明确提供的格挡词条保留。不修改GainsBlock、附魔资格、牌效、费用、正文、关键词或原版角色。

士兵悬浮词条：8种已启用兵种在相关卡牌及实体悬停中都有介绍，记录基础生命/每段攻击及已实现特性；实体另显示当前生命，当前伤害仍看头顶意图，不预选随机敌人。通用士兵牌只显示召集共用规则，具名召集牌显示实际兵种；6元3士兵基础/升级分别介绍民兵/步兵，圣骑士不误匹配为骑士，黑暗骑士仍未启用。民兵3/1、步兵4/2、骑士5/3、沙漠勇士4/1、圣骑士8/3、蛮族6/4、咏剑士6/2×2、守墓石像鬼5/2及特殊能力不变。

技术入口：CardModel.HoverTips后缀仅处理GeneralCard，读取不可变正式文本的当前面，不递归调用牌面渲染；保留原ExtraHoverTips/附魔/负面附魔/自动关键词，再补齐并去重。Creature.HoverTips后缀仅在战斗中给GeneralSoldier附加兵种及共用召集说明，动态生命每次读取，不缓存实体数据。词条本地化位于keywords.json、monsters.json和兵营summon.description。

1. 先合并用户在总览的手改，更新原章节和JSON正式条目；角色/机制/物品/事件/对白同理。不把未确认建议当作实现。
2. 卡牌记录稳定ID、池/稀有度/类型/费用/目标/关键词、基础/升级完整规则与独立牌面card_text/upgraded_card_text；数值与逻辑一起核对。
3. 先只读对照现装中文卡牌本地化：SWORD_BOOMERANG使用“随机对敌人造成{Damage:diff()}点伤害{HitCount:diff()}次”，固定多段次数写2次/3次等阿拉伯数字；治疗使用“回复…点生命”，能量采用energyIcons并按效果分行。逐次选敌、顺序不限等判定留机制文档。英雄治疗的动态变量生成同时识别“恢复/回复”，避免升级数值仍显示基础治疗。自身费用不写正文，标准消耗/保留/固有/虚无由CardKeyword追加；伤害/格挡动态变量用diff()，静态变化只局部IfUpgraded:show，共同文字放在分支外；仅降费正文不变绿。
4. 运行`python scripts/export_design_cards.py --runtime .work/card-runtime-0150.json`逐项验证真实模型后同步总览卡牌/兵种标记段及CSV，再`python scripts/generate_card_catalog.py`同步嵌入牌面。生成器只创建缺失模型，不覆盖已有逻辑。
5. 专属对话改总览原段后运行`python scripts/sync_dialogue_catalog.py`；保留用户指定原话及原生WinRun/Both收尾。
6. 修改资源记录来源、文件、用途、占位/正式状态和哈希；美术缺口只维护总览原清单。每轮核对三个入口正文、待办、数量和引用，不能只更新页首版本号。

### 7.1 三份文档同步与完成核验

当前逐牌核验命令：先运行SmokeTests生成`.work/card-runtime-0150.json`（98模型、196份实际描述及费用/目标/类型/稀有度），再执行`python scripts/audit_card_documents.py --write`记录原版PCK描述格式、正式牌表/CSV/源码哈希、总览98原条目及三文档链接；最后不带--write重跑确认。中文可读能量与游戏能量图标按同一数量核对，自动词条另计，升级名称自动+不算改名。审计不代替实际游戏效果、读档或联机验收。

全文核查另执行`python scripts/audit_project_documents.py --write`，随后不带--write复核；[本轮全文证据](reference/documentation-audit-v0.16.3.json)逐章列出三份完整文件的标题、行号和SHA256，核对98牌、8种启用士兵、47种具体Power、图片/声音清单、物品、当前部署及历史边界。历史正文与e773ed9逐字节比较，保留当时数值，不将旧验收或旧目录状态作为现状。原条目正文用独立基础/升级引用块展示，审计精确比对每块全文，同时检查费用、类型、稀有度、目标、词条、冷却、用途和出处，拒绝只有页首改动或宽松包含检查。本轮重新构建v0.16.3并导出实际98模型/196描述，完成30项原版对照及修订后的14/32项旧专项和46项平衡检查及全部牌效回归后导出正式牌表；未由代理启动游戏；已延续测试替换为v0.16.3临时部署，未重打ZIP。当前来源哈希包含Soldiers源码和monsters本地化，覆盖头顶预览及神圣打击悬停变更。


文档同步属于任务交付，不是后续可选工作。三份文件各有用途，不能用同一句“本轮已更新”替代正文维护：

0. “更新文档”固定指AGENTS.md、docs/DEVELOPMENT.md、docs/将军角色设计总览.md三份全文。每次变更先列出变更内容，再从头至尾搜索三份文件中所有对应原条目及交叉摘要，覆盖完整卡牌、机制、举例、素材数量、实现/验证、部署和待办；逐处修改后回读、核对差异并保存。只改日期、页首、状态或导出区不算完成。历史记录保留当时事实，不能作为现行规则；最终提供变更到三文档具体章节/行号的核对清单。

1. 修改前核对用户最新要求、现有原条目和源码/正式数据，保留用户手改。AGENTS维护持久约束、当前入口及交接；本文维护实现决策、验证范围和下一步；总览维护当前设计、牌表及素材缺口。
2. 实际写入三份文件中本轮涉及的原章节。牌效修改同步JSON并运行导出；对白、素材变更按各自同步脚本处理。核对全文中仍作为“当前”使用的旧数量、旧版本和旧待办，不擅改第12节的历史事实。
3. 保存后从磁盘重新读取三份文件的修改段，逐份检查`git diff -- AGENTS.md docs/DEVELOPMENT.md docs/将军角色设计总览.md`。确认有对应正文差异，而非只改日期/页首；执行`git diff --check`，检查本地链接及相关生成内容一致性。只运行与本轮变更相关的检查，文档修改不触发构建或部署。
4. 未写入、回读或检查失败时，不得报告“文档已更新”。无须改动的文件明确写“已核对，无需改动”；用户明确要求三份更新时，必须落实三份的实际编辑。无法完成则说明具体缺项。
5. 核验完成后才提交本轮文件；最终回复列出三份绝对路径链接、修改位置和实际改动，Git成功后才报提交号。纯文档维护独立提交，不新增游戏验收版本或移动旧标签。

## 8. 开发阶段与完成情况

- 角色可选、开局、战斗和通关已获用户对应轮次反馈。98牌效（87常规/4基础/5多人/2先古）、18英雄Power、四基础塔/12分支/8士兵/10法术和持续状态均已实现；六遗物、三药水、两事件与21段57句对白已接入。
- 98张卡图已全部指定，Beta/铁甲卡图借用为0；菜单等级变体另计。8士兵及3事件敌人原作动画、21牌/99组2177帧战斗特效已接入并保留对应反馈。
- 将军定稿海报、7套84帧战斗动画、头像/能量UI、冷却/双英雄/联合阵线图标、四联机手势、商店2秒/火堆5秒均已接入；角色17接口已接14、余3。六遗物/三药水27PNG与两事件插画均已接入，物品/事件静态主题共11、缺图0。 2026-11-16只读核查极速商店：NBlitzMerchantRoom._Ready调用NMerchantRoom._Ready，后者AfterRoomIsLoaded仍读取本人Character.MerchantAnimPath；BaseLib将其映射至将军CustomMerchantAnimPath，因此现有查看卷轴relaxed_loop（12帧、6FPS、2秒循环）已覆盖该入口，无需另一个极速专属片段。顶部NBlitzTopBarMap只画地图点/路径，不加载角色模型；NBlitzMerchantVfx属于商人特效。此结论来自现装代码及已测DLL内嵌资源核对，尚无本轮进入极速商店的专门画面验收；未改代码、构建或部署。 证据见reference/blitz-merchant-animation-audit.json。
- 既有v0.17.8已完成动态卡面、升级局部着色、宿命说明、诅咒/建筑大师范围及艾瑞莉雅12群伤，用户确认保存发布；其余工作重点为3个角色视觉接口、2种非英雄Power图标、兼容与读档联机验证、长期平衡。候选兵种特性/沙躯/黑暗骑士未启用。

### 专属地图设计准备

用户确定取材《王国保卫战》一代主线与支线。第一幕利尼维亚、第二幕雪山、第三幕瓦拉杜勒→黑暗之塔→万魔殿。只读核对一代 Steam 档案 `_assets/kr1-desktop/strings/{zh-Hans,en}.lua` 的 `LEVEL_1–12_TITLE/HISTORY`、`LEVEL_16–21_TITLE/HISTORY`。第1–6关由南港遇袭发展到首都南门防御，第7–9关受国王委托打通山路并保护暴云寺院术士开往瓦拉杜勒的传送门，第10–12关由废弃之地、凄凉山谷推进至黑暗之塔。第18–19关为冰川高地和哈克拉吉高原支线，第20关火焰之坑承接黑暗之塔驻军遇袭，第21关进入摩洛克所在的万魔殿。[Ironhide 的 Steam 支线公告](https://www.ironhidegames.com/News/Details/88)

首领按实际战役配置核对。`kr1/data/waves/level06_waves_campaign.lua` 的 `eb_juggernaut` 对应毁灭者，`level09_waves_campaign.lua` 的 `eb_jt` 对应大雪怪，`level19_waves_campaign.lua` 的 `eb_ulgukhai` 对应阿古克汗。`kr1/data/levels/level12.lua` 与 `level21.lua` 的控制器分别登记 `eb_veznan` 和 `eb_moloch`。英文游戏表将万魔殿写作 `Pandaemonium`。以上只用于地名、剧情与首领归属核验。尖塔房间图、事件选择和回合制遭遇由 Mod 设计。

第一幕取材统计读取本机一代 `kr1/data/waves/level{01,02,03,04,05,06,14,16,17}_waves_campaign.lua` 的 `creep`，按模板 ID 对每关和每组分别去重。名称经 `kr1/game_templates.lua` 的 `tt.info.i18n_key` 对到一代 `strings/zh-Hans.lua` 与 `en.lua` 的 `*_NAME`。三组直接登场分别为 15、12、11 种，九关去重 23 种，包含 `eb_juggernaut` 毁灭者、`eb_gulthak` 古拉克（Gul'Thak）、`eb_kingpin` 金井（The Kingpin，Mod 方案沿用用户称呼「金并」）。阿卡洛斯遗迹的关卡文本将古拉克描述为趁维兹南倒台崛起的兽人军阀。波次统计只覆盖战役档。模板另查出 `enemy_spider_egg` 孵出 `enemy_spider_tiny`，`bomb_juggernaut` 的 `juggernaut_bomb_spawner` 生成 `enemy_golem_head`，以及 `enemy_orc_rider` 阵亡后生成已计入波次的 `enemy_orc_armored`。两种额外类型计入后，共有 25 种可查单位。逐关表见[第一幕取材清单](将军角色设计总览.md#一代敌人取材清单)。

第一幕 25 种面板按 `kr1/game_templates.lua` 的 `health.hp_max`、`armor`、`magic_armor`、`dodge`、近战/远程伤害、光环、死亡生成和 `timed_attacks` 核对。原作塔防数值按相对耐久、攻击窗口和编队压力压缩。已有八个单位均提高基础与进阶生命和直接攻击，护甲、闪避用可预期格挡。抗魔只减每玩家回合首段来自法术牌或法师塔的正伤害，蜘蛛原作毒免改为首个中毒减 1 层。金并保留范围伤害、一次自疗与重复治疗队友，古拉克保留治疗队友，毁灭者保留导弹与傀儡头载具，原有连击移到重拳。现按用户要求提出精英候选与全套编队，名单仍待定案。数值及推荐护卫见[单位面板](将军角色设计总览.md#单位数值与遭遇草案)。

攻击动画核查从模板的 `render.sprites[1].prefix` 对应 `kr1/data/game_animations.lua`。25 种里 23 种有近战 `attack`，暗影弓手、哥布林破坏者、侵袭者、毁灭者另有 `shoot` 与弹体。蜘蛛主母有近战，产卵核对蛋实体的 `start/idle`，没有单独远程攻击段。萨满和古拉克有相应 `heal`，金并有 `eat/heal`，模板的范围攻击／光环没有动画表中独立 `attack` 段。石像鬼使用 `enemy_passive`，有飞行片段而没有攻击段。座狼骑兵下马走死亡生成，未发现专用下马段。本轮核到模板和动画键，逐帧美术、实际命中点与游戏验收属于接入工作。

按 2026-12-03 调查时的 v0.114.0 章节模型、`ActModel` 和 `StandardActMap` 取数。第一幕 `Overgrowth`／`Underdocks` 的单一路线有 15 个中间位置，第二幕 `Hive` 有 14 个，第三幕 `Glory` 有 13 个。每幕另加开幕先古之民和 Boss，单人三幕合计 48 个路线位置；全图分岔的可见节点另计。联机每幕基准少 1 个中间位置，双 Boss 规则另计。

原版遭遇编队池按选定的章节计算，第一幕 `Overgrowth` 22 套／`Underdocks` 20 套，第二幕 20 套，第三幕 18 套。四个章节各有 3 套 Boss，本幕事件分别为 13／12、10、9 个，另可混入共享事件。原生单人依次预填前三／两／两场普通战为弱遭遇，首次战斗节点、幕中宝箱和 Boss 前休息点均有原生规则。`GenerateRooms` 会补充抽空的普通和精英编队袋。首轮小池子可用于内部试玩，扩大之前要按不同种子实测重复率；每幕只有一套精英时，允许走多个精英节点会遇到同一编队。

进阶门槛核对现装 `AscensionLevel`、`AscensionHelper` 及原版 `Nibbit`、`Byrdonis`、`Vantom`。进阶 8 `ToughEnemies` 提高生命与指定防御或恢复值，进阶 9 `DeadlyEnemies` 累加指定动作伤害。`RunManager` 的 `DoubleBoss` 只应用于最后一幕。实装时拟沿用 `GetValueIfAscension`，分别校验 A0/A7、A8、A9/A10 的实际意图，用将军起始牌组检查三套入门压力。萨满验证同量缺血、满血与单独存活分支。抗魔验证计算预览不消耗次数、零伤与持续伤害不触发。越墙、扫击与死亡爆炸验证格挡归属、士兵被击倒后的目标与战斗结束顺序。下马及两种召唤验证空位、死亡钩子、首次行动和奖励。毁灭者正常破盾刷新意图，格挡自然清除与穿透不得误触发。金并跨半血须立即更新意图，进食一次后恢复循环。数值见[第一幕利尼维亚敌人](将军角色设计总览.md#第一幕利尼维亚敌人)。

第一幕编队草案分 3 套入门、9 套常规、3 套首测精英和 3 套关底，另备 1 套精英。成员复用上文面板，A8 仅改变指定生命/防御/治疗等，A9 再加攻击。三场弱遭遇按实际普通战顺序，精英和事件不占名额。用[编队表](将军角色设计总览.md#第一幕遭遇编队)的逐回合主击和成员分项检查开场意图；测试须分别核对无减员基准、提前击倒关键单位、扫击独立溅射、召唤占位和胜利判定。蛛巢以幼蛛第 2 回合首次行动推算 A9 第 2 回合 37；黑甲卫第 3 回合 37；双重装候补第 1／3 回合 26／40 且 A9 初始生命 151–164，先不进入首轮抽取。Boss 核对破盾导弹分支、半血进食打断、护卫清空及治疗不会复活敌人。按无升级起始牌组和早／中段牌组分别试玩入门与高压战，再用种子记录路线和重复率；表内是设计推算，尚无运行验证，不推导掉血量或胜率。

现装 BaseLib 3.4.8 的 `CustomActModel` 提供章节注册、地图创建和背景接口。其注册补丁会把自定义章节加入全局列表，原版按幕次和解锁状态抽取，抽取接口没有角色参数。第一个实现切片先验证单人将军入口在房间生成前选定三幕，其他角色仍按各自原生入口抽取。验证同种子复现路线和遇敌顺序、第一至第二幕和第二至第三幕交接、各幕存档恢复、第三幕结算和进阶解锁。第三幕正式支持进阶双 Boss 前至少要有两名不同的首领候选，同时实测第二首领的选取。联机、恐惧、极速各自核对入口。

两件现有事件属于跨代内容。一代战役的 6 个专属事件名额先按一代取材，普通将军的现有两个事件仍按原实现记录。将来若决定混入战役，另验幕次、同一冒险已访问限制、奖励和存档。黑暗之塔若为必经战斗，需单列胜负、奖励、读档与第三幕续行，实际通关由万魔殿关底结算。三幕预算见[设计清单](将军角色设计总览.md#将军专属地图)。现阶段只有设计和只读调查，无新章节接入或游戏验收。

## 9. 验证与问题处理

### v0.115.0加载与伤害流程适配

2026-12-11 游戏日志及旧 v0.19.1 DLL 的隔离 SmokeTests 均复现 `CreatureCmd.GetDamageResults v0.114 signature changed.`。BaseLib 3.4.9 与助手先正常初始化，异常发生于将军注册士兵补丁。现装 DLL 核对实战与预览共用新计算入口，保留原生重算、应用次序和其它修正。无头测试仅替换新版原生能量悬停的纹理读取，真实使用 PCK 的原版牌正文和原生提示工厂。

Release 构建 0 警告 0 错误；完整 SmokeTests 和 96 项新版专项通过。检查真实补丁安装、反复预览、原生挡块与士兵溢出、预览后直接击打士兵、咏剑士代挡和致命保护；保留 89 项士兵反伤、112 项蜂房、150 项事件、79 项恐惧事件、16 项模式选角、1986 项卡图详情及 98 牌 196 正文。隔离测试不等于本轮游戏验收，证据见[兼容报告](reference/beta-compatibility-v0.19.2.json)。

### v0.114.0加载与伤害流程适配（历史）

2026-11-25用户日志和旧v0.17.8独立测试均复现Native damage pet-block lookup changed：旧Damage.MoveNext不再包含PetOwner读取；GetDamageResults保留唯一读取。源代码对现装DLL初次编译虽成功，不能据此认为初始化正常；迁移后实装全部54个将军Harmony补丁类通过。旧测试DLL另外复现UpgradeInternal()缺失，按新增silent参数重新编译；不把可选参数误当作二进制兼容。

第二处实际失败来自原287项单人回归：将军格挡后士兵格挡未扣。新原版先计算士兵与主人的全部结果，再执行AfterModifyingHpLostAfterOsty；旧GeneralSoldier在每个目标计算时清零_pendingBlock，导致主人计算覆盖士兵数据。现仅本士兵目标清零；不改数值、代挡顺序或溢出规则。

新增Beta114Checks共93项：54补丁类实际安装/核查＋39项API与实际伤害/预览。覆盖6种主人/士兵格挡组合的重复预览与实结算、咏剑士整次承伤、致命预览不触发宿命及随后非致命/致命攻击；既有89反伤、112蜂房、56先古、22持续伤害致死后敌人行动、238英雄、45基础/160四级塔、896卡面、16模式选角和79恐惧事件全部通过。日志.work/update-0179-smoke.log，根因/源文件/程序集SHA256及边界见reference/beta-compatibility-v0.17.9.json。原生40资源路径、7套84帧动画及162转向检查通过；只运行隔离引擎项目，不启动玩家存档。

BaseLib仍为原安装3.4.8及自带助手，5文件未改；没有新增CVC/RitsuLib依赖，测试未加载CVC。日志中的其他Mod兼容重写不作为将军适配证据；本地回归不等于整个BaseLib设置UI或全部第三方Mod组合已验证。此包最低游戏0.114.0，旧版包原字节保存；用户本轮确认测试无问题并授权发布；已清理手动部署，按验收记录复用已测字节，发布核验见第10节，不扩大游戏反馈范围。

### 卡牌动态数值、升级着色与艾瑞莉雅的当前修复

已验收v0.17.9基线于2026-11-25获用户游戏反馈并授权保存发布（以下为该轮记录）。游戏已退出，按本轮回执核验99,226,624字节DLL及459字节清单后，仅删除两文件及空目录。6本体/0其他手动Mod/321工坊文件/225项游戏集合与清理前及原测试基线一致；BaseLib3.4.8及助手5文件保持。该次复用v0.17.9已测两文件，未重建或更新ZIP；该段记录时artifacts另为未验收v0.18.0翻译候选（随后已验收并另存原字节；本轮产物为v0.19.1详情修复候选），不改工坊下载和存档；2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。原v0.17.8字节、标签与历史记录保持。记录见reference/acceptance-v0.17.9.json和reference/deployment-v0.17.9.json。

防御姿态费用1→0、每段3格挡及1＋存活士兵数的独立结算不变。问题源于generate_card_catalog.py只替换首个格挡数字，第二行仍写死3；原生Nimble.EnchantBlockAdditive已正确进入实际GainBlock结算。现使第二行也引用同一{Block:diff()}，保持原生附魔、敏捷、脆弱和其余格挡修正，不手算或重复附魔。DefensiveStanceChecks在已测v0.17.4先复现“首行5、追加3”失败，再对v0.17.6检查基础/升级×0—3士兵×无附魔/灵巧2/灵巧＋敏捷2/再加脆弱，预览与实际每段分别为3/5/7/5，共64项通过。KG_STANCE_ONLY=1可单独运行该回归。

艾瑞莉雅：即时9/12伤害保持，被动全体6→12；卡牌基础/升级正文、英雄Power本地化、GeneralHeroPower及英雄实战断言一并同步。238项英雄检查保留每回合一次、切换不刷新额度、力量/虚弱排除和敌人易伤/格挡结算；完整SmokeTests及98牌196正文/98升级预览通过，日志.work/update-0176-smoke.log。该阶段未单独验收；本轮v0.17.8已获用户包级确认。已测v0.17.4 DLL/清单另存.work/accepted-v0.17.4-before-0175，artifacts为已测v0.17.8；本轮已获用户确认并清理临时部署，按授权同步GitHub/工坊，旧验收与ZIP保持。

图鉴升级着色补查（2026-11-23）：用户明确举例军团士兵。旧98项升级检查只用UpgradeInternal后未Finalize的副本，未覆盖已升级副本再进入详情页。现装NInspectCardScreen.UpdateCardDisplay对已升级输入只MutableClone，不再次升级；DynamicVar的diff着色读取WasJustUpgraded，而FinalizeUpgradeInternal清除该标记。按该模型顺序复现军团士兵14/8均不绿，共48张动态数字升级牌在这一输入条件下遗漏；这不是已确认用户界面的完整现场回放，也不排除其他Mod影响。

GeneralUpgradePreview仅拦截将军GetDescriptionForUpgradePreview，按当前BaseValue与CanonicalInstance原型对应变量比较，为尚未标记的升级差值临时UpgradeValueBy(0)。该原生方法会清预览，故显式保存/还原PreviewValue与EnchantedValue，防止抹掉力量、敏捷、附魔等已有预览；Harmony Finalizer在成功和异常退出时恢复本次补标变量。普通描述、牌效、费用、卡面数字、原型及其他角色不变；无战斗可变静态状态。补丁通过GeneralCombatPatches现有注册入口安装，不修改原版DLL。

前轮v0.17.5的CardPresentationChecks共798项（以下为当时范围，未覆盖普通刷新）：98张刚升级预览、98张完成升级再预览、98项标记恢复，以及500项基础/升级直接伤害/自身格挡的零修正、正负力量/敏捷、虚弱/脆弱、本能/灵巧与4项队友格挡预览/实结算。队友牌格挡按原生DexterityPower取出牌者敏捷，不能误用受益者敏捷。红绿日志为.work/presentation-library-red.log与.work/presentation-library-green.log；KG_PRESENTATION_ONLY=1独立运行，当时完整回归同样执行并输出cardPresentationCases=798。偷袭追加6/8是同一段伤害的条件基数，不单独再加一次力量；冰刺百分比参数不随力量变化，实际伤害加成仍由既有实结算组合回归验证。静态塔、士兵、英雄被动及状态层数不误套玩家力量/敏捷。源码与命令/格式化检查不等于完整Godot图鉴画面验收；仍待用户确认，本轮已按用户要求临时部署，不发布或另建标签。逐牌预览记录见reference/card-presentation-v0.17.6.json。

v0.17.6补齐图鉴刷新路径：用户反馈易伤层数和伤害次数仍漏绿，不能把v0.17.5的798项当作问题已完全修复。现装NCard.SetPreviewTarget会调用UpdateVisuals(..., Normal)，ShowIfUpgradedFormatter在Upgraded分支仅输出文字，只有UpgradePreview分支加绿；所以刚升级副本的Damage/Block仍依靠WasJustUpgraded标绿，而IfUpgraded编写的层数/次数在普通刷新后失色。红测重现30张：揭示弱点10伤害绿但3易伤不绿，弹幕6次不绿，闪电箭9伤害绿但4次不绿。对应日志.work/presentation-refresh-red.log。

GeneralCard新增仅用于显示的IsTextUpgradePending，在基类OnUpgrade设置，原生FinalizeUpgradeInternal的将军专用后缀清除。GeneralUpgradePreview.RefreshText仅适配CardModel私有GetDescriptionForPile内唯一IfUpgradedVar构造：对将军、None牌堆、待完成升级副本，将普通Upgraded显示模式改为UpgradePreview。其他角色、手牌、已Finalize的普通卡面均保留原生行为；卡牌伤害、费用、升级数值、关键词与存档不变。匹配数必须为1，失败明确报错；不手工替换最终字符串或给整段染色。此前动态变量的临时补标/Finalizer继续保留。

卡面专项由798增至896（新增98张普通刷新），全部通过；其中弹幕仍只标6，不染绿未变化的2伤害，揭示弱点标10和3，闪电箭打击标9和4。完整98牌/196正文、98原预览和其余回归通过；证据reference/card-presentation-v0.17.6.json及.work/update-0176-smoke.log。三文档现行状态与正式98原条目重新核对；牌效/正式数值无新增变更。v0.17.5收到未通过反馈，已按原回执删除并以v0.17.6两文件替换；6本体/0其他手动Mod/322工坊文件/225项游戏集合前后一致。尚待图鉴真实画面反馈，不创建验收标签或发布。

v0.17.7宿命与Power补查（以下为该轮证据，修复保留至v0.17.8）：截图问题已在v0.17.6旧DLL复现，图鉴与战斗卡牌悬停均显示1%。GeneralGeneralEpic.ExtraHoverTips此前调用FromPower<GeneralFatePower>()未提供amountOverride；现装PowerModel.AddDumbVariablesToDescription对原型默认Amount=1。现显式传入DynamicVars["HealPercent"].IntValue，基础50%、升级70%；实际Power实例本来就是50/70，致命保护与恢复计算不改。新增6项检查覆盖基础/升级的图鉴牌悬停、战斗牌悬停与实际Buff悬停；AncientCardChecks由50增至56，真实致命伤害仍恢复37/52（最大生命75），一次保护及不叠加保留。红绿日志.work/fate-hover-red.log、.work/fate-hover-green.log，证据reference/fate-hover-v0.17.7.json。

同时从源文件逐项核对47种具体Power，新增PowerDescriptionChecks：每种核对原型与两个参数实例，共188项验证所有可见说明无未解析占位，并逐类核对Amount/Bonus/伤害/百分比。直接实例使用真实PowerCmd.Apply后从目标Power列表取实际实例；渲染检查的applier为null以避开无头进程的平台玩家名依赖，真实来源归属由既有行为回归覆盖。源文件哈希、94行实例说明及各行为测试组映射见reference/power-audit-v0.17.7.json；KG_POWER_ONLY=1可单独运行。英雄238、塔/IV塔45/160、单人牌287、多人100、流血17、法术41及延迟格挡30等全部回归通过。此次也将威尔伯说明的“四次”改为“4次”，伊罗拉/波恩哈特补齐虚弱/中毒层数及“点伤害”用语，不改变效果。

v0.17.8范围修复：前轮真实命令复现III箭塔对诅咒敌人仍4、1攻击民兵在2层建筑大师下仍1；用户已确认按说明修正。GeneralCursePower移除FixedArrow排除，并在直接失血保护条件中识别FixedArrow，确保奥术弓手Unpowered＋Unblockable的穿透攻击与分支群伤也吃40%，不误增流血/中毒/灼伤/诅咒自身失血。GeneralArchitectPower新增仅对本人同战斗士兵的原生ModifyDamageAdditive，每段加Amount；箭/炮/法师仍走GeneralTowerDamage.Flat，不重复加成。AfterApplied刷新士兵意图，GeneralSoldier.PreviewAttackDamage加入持续增伤并在知识之卷倍率前相加；不改变易伤不进随机目标预览的既有规则。Power和建筑大师牌面明确“防御塔行动和士兵”。

PowerScopeChecks共85项：真实CreatureCmd/塔Act/士兵Attack覆盖8兵种、2/3持续增伤、叠加＋1、力量/临时塔增伤/知识之卷组合、咏剑士两段、圣骑士普通/神圣打击、蛮族群伤、队友/其他战斗隔离及将军直攻排除；三种IV箭塔含穿透与奥术额外群伤的诅咒/易伤乘算、直接失血不放大。红测.work/power-scope-red.log明确4应5、1应3，KG_SCOPE_ONLY=1可复跑。第四级既有回归改为游侠4×1.5×1.4取整8，移除目标诅咒后继续原分支计数测试；未用旧例外断言掩盖新范围。完整98牌196正文/98升级、896卡面、188说明、85范围、56先古等通过；日志.work/update-0178-smoke.log及reference/power-scope-v0.17.8.json。独立引擎/完整图鉴与双客户端组合仍需用户验证。

恐惧事件专项：DreadEventChecks新增79项，KG_DREAD_EVENTS_ONLY=1同时运行原150项GeneralEventChecks。以真实Dread RunState/事件房序列化、CombatRoom构造、Hook.BeforeRoomEntered/AfterRoomEntered验证12种原版Dominion保留与实际施加：仪式1、实验体力量3、帝王蟹覆甲7、三敌人爆炸3、滑溜1，以及对应玩家Debuff；灵魂鱼另执行BeforeCombatStart确认真实抽牌堆加入Beckon且不重复，知识恶魔执行首轮BeforeHandDraw并真实选择Sloth获得3层。新测试所需原生Dominion/Power补入隔离ModelDb，标准事件夹具默认模式不变。完整SmokeTests仍98牌/196正文并新增dreadEventCases=79；证据reference/dread-events-v0.17.8.json与.work/dread-event-full-smoke.log。两事件加载与房间存续在本地通过，但未运行Godot完整房间、真实随机遇见或本轮玩家画面验收；12支配为逐一强制测试，不意味着第一幕会自然出现全部12种。存档完整重建与新增敌人支配继承未在本专项模拟，只追踪原生入口。本次只构建测试程序，不构建/部署Mod，不改安装目录、工坊、存档或现有验收标签。

### 间歇卡顿的当前调查

2026-10-21用户报告Buff悬停和出牌/士兵/回合均可能卡顿。新增[只读证据采集](../scripts/collect_performance_evidence.py)与[进程采样](../scripts/Watch-GeneralPerformance.ps1)，保留日志摘要/存档前后哈希、PNG预算和现场CPU/内存/窗口响应；原始诊断留.work/performance，结论与边界见[调查记录](reference/performance-investigation-2026-10-21.md)。存档均不足1MB，缓存内JSON解析约6.8ms，不等于游戏保存或Steam耗时；英雄/塔/机制图标已有纹理缓存。现场启动时系统可用物理内存一度不足1GB、提交使用率95%且有换页，但未取得用户严重卡顿同时的证据。原版悬停在战斗状态变化时重建说明节点，尚需真实UI采样，不能仅据Buff数量推断。

旧日志Canceled异常之后仍然战斗胜利，其他Mod出牌也有同类记录；退出资源警告不能单独证明运行时泄漏。目前未复现严重卡顿，不能报告已修复或已确认根因；后续先对时、区分主线程渲染停顿/动作等待/系统换页，再建立能失败的回归。本轮用户完成整局，仅第一幕1次轻微卡顿；后续1,315条进程采样窗口均响应，游戏专用内存主要3.4—3.7GiB、峰值3,818MiB且有回落，不能据此确认或排除泄漏。本局日志无Canceled执行提示、三幕Boss胜利并正常退出，进度仅增加110字节。缺少轻微卡顿的准确操作/时间，仍不能归因首次加载。此次不构建、不更换现装两文件、不动玩家存档/其他Mod，不重打ZIP或创建游戏验收版本；保留用户指定v0.16.0部署。

### 9.1 常用命令

v0.16.3证据：.work/fix0163-red.log在旧DLL的later buffs/debuffs cannot change the locked amount断言失败；.work/fix0163-build.log零警告零错误，.work/update-0163-smoke.log新增30项原版差分对照及全部回归通过。对照基础/升级的打出前后脆弱、敏捷、融入黑暗、坚定不移变化，检查锁定值、后续数字和AfterBlockCleared实际发放。原32/14项检查已按用户新规则修订断言，不沿用已否决的未来动态预览判定。卡面196正文和98升级着色也已重新导出核对；用户于2026-10-22反馈本轮游戏无问题，之后已按新要求清理手动版供工坊订阅测试，完整读档和全部联机组合仍另验。

v0.16.1本地证据：.work/fix0161-red.log使用旧DLL在“soldier intent includes temporary tower bonus and own Strength”断言失败；修正后.work/fix0161-build.log零警告零错误，.work/update-0161-smoke.log的Fix0161Checks32项及全部既有回归通过。覆盖士兵/咏剑士/圣击预览与易伤排除、真实攻击易伤、塔增伤到期、玄奥保留/消耗与重复减冷却/原副本回抽牌堆/兄弟副本隔离、与阿努瑞水晶的冷却最低1及次数保留，军团基础/升级的敏捷+脆弱+坚定不移+融入黑暗、Vambrace来源及多次出牌的翻倍额度。上述仅为v0.16.1当时的证据；v0.16.2只补动态显示，后被用户要求对齐闪躲翻滚。本轮v0.16.3已将未来重算改为打出时锁定，并修订旧专项断言；完整读档仍待验收，原v0.16.0 ZIP未替换。

在项目根目录执行，构建不自动安装：

```powershell
python scripts/generate_card_catalog.py --check
python scripts/sync_dialogue_catalog.py --check
./scripts/Build-General.ps1
python scripts/verify_character_assets.py
python scripts/extract_technology_portraits.py --check
python scripts/extract_tower_skill_portraits.py --check
python scripts/extract_hero_spell_portraits.py --check
python scripts/extract_tower_portraits.py --check
python scripts/extract_basic_tower_portraits.py --check
python scripts/extract_basic_tower_audio.py --check
python scripts/extract_spell_audio.py --check
python scripts/extract_tower_skill_audio.py --check
python scripts/extract_hero_skill_audio.py --check
python scripts/import_supplemental_portraits.py --check
python scripts/import_general_character_animations.py --check
python scripts/import_general_ui_art.py --check
python scripts/import_mechanism_power_icons.py --check
python scripts/import_general_noncombat_animations.py --check
python scripts/verify_general_item_art.py
python scripts/import_general_item_art.py --check
python scripts/import_general_event_art.py --check
python scripts/extract_tower_build_audio.py --check
python scripts/test_portrait_backdrop_render.py
python scripts/extract_event_monster_animations.py --check
python scripts/extract_overseer_music.py --check
python scripts/test_event_monster_animation_render.py
dotnet run --project tests/KingdomGeneral.SmokeTests -c Release -p:MSBuildEnableWorkloadResolver=false -p:NuGetAudit=false -- artifacts/KingdomGeneral/KingdomGeneral.dll "D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64" "D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib"
```

文档整理仅执行对应一致性/链接/数据导出检查，不无故重新构建、测试机制或部署。源码机制修改则跑相关逻辑及所需回归；资源修改核对实际内嵌/路径。记录实际命令与结果，编译、本地逻辑、原生显示和用户反馈分别报告。

### 9.2 最近已有验证证据

本轮红绿证据：KG_MODE_SELECTION_ONLY=1运行SmokeTests旧v0.17.3包，复现极速/恐惧未请求海报以及KINGDOMGENERAL-GENERAL.shortTitle缺失（.work/mode-selection-20261116/red.log）；修复后16项通过，完整SmokeTests在.work/update-0174-smoke.log。名称复用原生NDreadNameText和BaseLib模型注册，不手写另一套顶部标签。局部绘制拦截仅限测试；原生布局探针另运行python scripts/test_mode_selection_poster_render.py，4组截图已目视检查。详细边界和源码/程序集哈希见reference/mode-selection-v0.17.4.json。

v0.17.4适配验证（沿用该轮证据）：在v0.113.1／BaseLib3.4.8完整SmokeTests通过：98牌196份实际正文、98份升级预览、888项悬浮、16项联机选塔、89项士兵反伤、112项蜂房、162项角色动画、30项延迟格挡均保留。新增16项模式选角回归执行实际Harmony屏幕包装器（仅拦截原生绘制/大厅主体及最终纹理请求）和原生恐惧名称方法；海报检查由7项增至10项，安装全部六处后缀。独立引擎按现装极速/恐惧AnimatedBg变换在1280×720、1024×768共4组核对原图、铺满、父变换与鼠标穿透；不代表完整选角画面或真实轮换/联机验收。v0.17.3的40条资源、8张UI、84战斗帧及24非战斗帧原生检查保留为前版证据；2026-11-16用户确认本轮包测试无问题，本地部署已清理；包级反馈与上述局部探针分别记录，不外推完整联机/轮换组合。

前版v0.17.3红灯证据位于.work/compat-20261113：初次构建5处接口错误；修正首批后再出现LoseMaxHp、分支上下文及旧士兵交互调用3处错误；加载回归进一步捕获炮塔伤害目标为空和随机选角旧方法不存在。修复后正式构建及完整回归通过。归档[兼容记录](reference/beta-compatibility-v0.17.3.json)保存当时依赖SHA256、接口变化及验证边界；原版能量格式阈值改为1—4图标、≥5数字加图标，同步运行时文本核验。

v0.17.2：先在原v0.17.1 DLL上直接读取偷袭.HoverTips，复现“无格挡效果却显示格挡”的失败；确认BaseLib.GainsBlock仅检查是否存在BlockVar，零值也触发。修复只过滤显示，不改GainsBlock与附魔资格。GeneralHoverTipChecks通过888项，覆盖98牌×基础/升级196面、21种真实格挡牌、状态与自动关键词/具名英雄保留、8兵种与当前生命、民兵/步兵升级区别和原版隔离。完整SmokeTests通过，Release零警告零错误；4图80项与独立引擎12规格预览通过。98卡196正文/元数据和升级高亮保持不变。实现阶段独立0172基线核验旧v0.17.1归属，再Remove→cleanup→Install→after，只替换授权mods/KingdomGeneral两文件；6本体/0其他手动Mod/298工坊文件及221项游戏文件集合一致。2026-11-03用户本轮反馈通过；现已清理部署并更新工坊，GitHub及标签已同步，ZIP未更新。见reference/update-v0.17.2.json与reference/deployment-v0.17.2.json。

v0.17.1实现阶段验证（历史）：先修改已有炮塔真实命令回归的期望值，在原v0.17.0 DLL上得到失败（本体1级群伤应为4，旧实现叠加成8）；再移除Act内的第二份EffectAmount。Release零警告零错误，46项平衡检查覆盖I—III实际升级、3个IV命令、易伤与通用塔增伤/知识之卷，全部SmokeTests通过。群体攻击牌与智能瞄准仍每段+4/8/12。98卡/196份实际文本/98升级预览逐条核对；卡面删除“受炮塔增伤影响”，机制悬停明确排除自身群攻牌加成。已核验旧包归属并after→Remove→cleanup→Install→after，独立0171前后6本体/0其他手动Mod/298工坊文件及221项游戏文件集合一致。原图与手势未改，不重复美术渲染测试；新包游戏反馈待用户提供，记录见reference/update-v0.17.1.json及reference/deployment-v0.17.1.json。

上述v0.17.1历史任务含平衡调整和部署，曾按炮塔新要求构建v0.17.1，重跑全部牌效与描述检查后替换本地包。两文件安装后逐项SHA256一致；部署前后6本体/0其他手动Mod/298工坊文件与221项游戏文件集合一致。只读反编译现装ModManager确认同ID较高版本优先，因此无需改工坊下载或订阅；游戏反馈仍待用户提供。


v0.17.0实现阶段验证（历史）：Release零警告零错误；建筑大师原代码复现队列(1,1),(2,2),(2,3),(2,4)，修复后四玩家各本地身份及延迟续行16项全部通过；手势17项、机制图标72项、单人287项及全部既有回归通过。独立引擎载入4张422×1200手势与256×256图标并截图核对。98模型/196份实际文本/98升级预览导出核对，三文档审计另记录原章节与SHA256。证据见reference/update-v0.17.0.json；现已按用户新指令完成本地部署，未进行真实联机、完整房间游戏测试或发布，不创建游戏验收标签。

最新v0.16.0 Release与SmokeTests用于本轮22牌及塔机制验证；新增46项Balance0160Checks已通过，覆盖尼鲁原生清理/费用续存与消费、侏儒真实副本回收、天十跨驻场计数、炮塔I—IV建设/命令伤害和士兵临时增伤。实际运行时逐牌输出.work/card-runtime-0150.json；98模型/196正文/98升级颜色及完整既有回归分别核对。全部既有回归通过，本地模型/命令验证不代替新包游戏实测，具体结果见当前牌表审计。

[v0.13.43验收时全面核对证据](reference/current-document-audit.json)记录正式数据/实体/资源清单、三文档链接、历史保留及部署原基线。

本轮是玩法实现任务，已重新构建并运行完整SmokeTests及新增BalanceCombatChecks，覆盖驻场额度、逐段附伤、法术/法师增伤叠加、冷却4；更新旧独立数值期望，不删减旧功能/音画断言。三文档保存后回读并核对差异及正式导出。

以下为对应实现阶段的验证细节，数字/待测说明限定当时版本，不作为当前待办；当前范围见以上摘要和第11节。

v0.13.34 Release/SmokeTests零警告零错误，5196项特效专项及全部99牌既有回归通过。check_effect_controller_ports.py先因揭示弱点误用激光失败，修正后通过六发霰弹、地面六段火迹、射线命中同一时钟、七片不同飞行时间、鹰标记、凛冬18冰刺/艾罗拉/雾气、粒子先退场和云立即发射检查。16源文件/32 Lua函数/6云代码区域及既有12段灵魂代码哈希复核通过；99图集2177帧提取--check通过。独立原生引擎20路由607节点全部清理，8时点截图检查，火雨10颗/10命中保持。独立探针与测试模式不是实际C#游戏显示验收；v0.13.33灵魂冲击已获用户确认，用户本轮确认v0.13.34法术和塔技能动画没有问题，联机/读档和全部原生引擎等价未扩大认定。

v0.13.25 Release零警告零错误；17项OverseerPresentationChecks验证中央站位、两侧间距、40%缩放、原曲内嵌字节/哈希、实际ModSound构造到解码入口、Music分类及5个真实生命周期补丁注册。834项动画、144项事件与全部既有回归通过，99牌/198描述/99升级预览、448士兵动画等保持；51原生资源路径和两文件包检查通过。原作动画/音乐提取--check通过。独立最小PCK使用Dummy音频驱动验证96.350365秒Vorbis解码、播放推进、循环绕回及停止，3种本体11段非待机动作共1601次帧推进/11次结束通过，已查看居中放大待机截图。该探针不加载游戏工程/存档/Mod；真实游戏显示及音乐已获v0.13.25用户反馈通过并清理，完整读档/联机仍另行验证。

v0.13.23 Release零警告零错误，448项SoldierAnimationChecks覆盖8种实际召集/攻击、9份PNG及SHA256、316帧边界、30段动作、普通攻击轮换、原生预加载过滤和死亡时长；所有既有回归通过，包括89项反伤、112项蜂房、158项IV塔、37项士兵显示、100项多人、99模型/198描述/99升级。独立最小PCK引擎探针播放8种本体及神圣打击地面特效，验证帧推进、9次动画完成、返回待机、%Visuals唯一Owner路径以及播放中销毁；生成待机/攻击/圣击截图并人工核对。该探针不加载游戏工程/存档/Mod，不等于完整NCreature游戏显示验收。52原生资源路径/两文件包及原作逐字节提取检查通过。

v0.13.22 Release零警告零错误；273项SupplementalPortraitChecks覆盖14张补充/原创图的PNG签名、尺寸、SHA256、基础/升级CustomPortrait→BaseLib原生Portrait路由及其余85牌隔离，新增打击/防御借图路径移除检查。423项PortraitBackdropChecks覆盖99牌两版本/两节点及复用；99牌全部走既有等比布局/防透蓝底层。完整SmokeTests含99模型、198描述、99升级和8项原版打击/防御词条加成通过。import_supplemental_portraits.py --check核对14成品；extract_basic_card_references.py --check逐字节重读四/六代人物2图与尖塔二原卡3图，打击与用户附图RGBA逐像素一致，防御保持已选版哈希。53原生路径/两文件包、卡目录/对白一致性通过。nativeRenderingTested=false，两张插画选材已获用户确认，游戏手牌/图鉴显示已获v0.13.22用户反馈通过。 三文档及正式牌表同步，282份既有PNG/Ogg/WAV与之前12条素材出处保持。首轮无头英雄夹具仍以打击无图片为假设，导致原生PNG构造进入无引擎进程；已移除过时假设，将打击/防御加载验证放入带纹理桩的Supplemental夹具，修正后完整回归通过。

v0.13.21 Release零警告零错误；SupplementalPortraitChecks扩展至259项，12张补充图的签名/尺寸/SHA256、基础/升级CustomPortrait→BaseLib原生Portrait路由与其他87牌隔离通过；SourceImages未内嵌DLL。PortraitBackdropChecks 423项覆盖99牌两版本/两节点、97张需底层及复用隐藏；全部既有SmokeTests、99模型/198描述/99升级检查通过。import_supplemental_portraits.py --check验证12成品、8下载原件、前线coins→item_idx6→inaps_Icons_0006绑定与原始裁图、三组成品哈希；四种I级塔来源另经extract_basic_tower_portraits.py --check逐字节核对。55原生资源路径/两文件包和卡目录/对白一致性通过。nativeRenderingTested=false，新增8图及上版4图的实际排版待用户反馈；打击/防御两借图未擅自选材。 三文档对应正文已保存回读并核对Git差异；78个本地链接、8牌新增素材字段之外正式数据/玩法不变、266份既有PNG/Ogg/WAV及上版4牌出处不变、99牌/9兵种CSV和总览导出幂等检查通过。

v0.13.20 Release构建零警告零错误；SupplementalPortraitChecks 219项、PortraitBackdropChecks 423项及全部既有SmokeTests通过。99模型/198描述/99升级预览不变；4张资源签名/尺寸/SHA256、基础/升级CustomPortrait与BaseLib原生Portrait路由、其余95牌隔离及唯一布局钩子通过，底层覆盖89张卡图。import_supplemental_portraits.py --check核对3张原作绑定/裁图、3份桌面原件与PNG解码像素及成品哈希；55原生资源路径/两文件包、卡目录/对白一致性通过。无头测试nativeRenderingTested=false，四张新卡图的实际排版仍待用户复测。 三文档对应正文已实际保存回读并核对差异；77个本地文档链接、正式数据仅4牌素材字段及新规则变化、257份既有PNG/Ogg/WAV哈希不变、99牌/9兵种CSV与总览导出幂等均通过。

v0.13.19 Release零警告零错误；HeroSkillAudioChecks 251项、CardPowerIconChecks 155项通过，全部既有SmokeTests通过。真实6牌基础/升级、手动/自动OnPlay验证音效请求、原作两句轮换/两层同播、玩家隔离/新战斗重置、死亡静默、重复结算抑制和原牌效；18科技牌在英雄技能声音入口均静默。实际ModSound构造及独立资源读取验证8份SHA256、Ogg头与原音量到解码入口。13种Power逐一实际基础/升级出牌，核对与卡面共用纹理、小图/闪光/悬停/HoverTip及队友建筑大师图标；48种Power白名单排除原版状态、英雄/塔图及隐藏宿命标记，复用现有Reload调用点。无头替身截获音频解码/播放和纹理请求，nativeRenderingTested=false，真实听感/渲染与联机组合待反馈。原技能槽位animation/sound绑定及plist路径、8原件/304635字节--check通过，18科技/14英雄技能法术卡图裁切复现和55原资源路径/两文件包检查通过。99模型/198描述/99升级、251/155新增检查以及354法术音效、657塔技能音效、60知识之卷图标、1129英雄语音、747 IV塔音效、240基础塔音效、581塔图标、423布局等回归均保持。 三文档已实际保存、从磁盘回读并核对Git差异，75个本地链接通过；正式JSON新增6牌音效/13种Power图标出处与规则，并标记18科技牌静默。99牌玩法及其他正式数据与上版一致，249份既有PNG/Ogg/WAV哈希不变；99牌/9兵种CSV和生成段幂等，卡目录、对白及git diff --check通过。

v0.13.19已获用户“这些都没有问题”反馈，覆盖本批英雄技能释放音效与科技/英雄技能Buff图标，以及随包保留的法术/塔技能音画。确认游戏退出后已按hero-skill-media原before核验归属、Remove及cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256和完整集合一致。保存v0.13.19验收，不补造v0.13.17/18标签，不扩大为逐句语音、联机或读档全部通过。

v0.13.20四张补充卡图旧包尚未单独验收；确认无游戏进程，supplemental-portraits-baseline.py after核验归属后按receipt Remove及cleanup，临时目录已删除，6本体/8其他Mod SHA256和完整集合与原before一致。四张卡图随v0.13.21保留，不创建v0.13.20标签。

v0.13.21临时包已在确认无游戏进程后核验receipt，执行remaining-card-art-baseline.py after→Remove→cleanup，所属两文件和空目录已删除，6本体/8其他Mod的SHA256与完整集合对照原before一致；此前12张补图保留。未创建v0.13.21验收标签。

v0.13.18 Release零警告零错误；新增TowerSkillAudioChecks 657项与TowerSkillIconChecks 60项通过。18张牌真实基础/升级、手动/自动OnPlay覆盖一次声音请求、重复结算抑制、按玩家隔离/新战斗重置、死亡静默，攻击/流血/士兵及能力效果保持；真实ModSound构造、独立AssetFile、内嵌资源SHA256/原音量验证至Ogg解码入口。知识之卷实际打出基础50%/升级100%、重复不叠加，小图/闪光/大图/HoverTip共用技能纹理，48种Power仅该来源匹配，沿用唯一Reload转译调用点。无头替身截获解码/播放和纹理请求，nativeRenderingTested=false，不视作真实解码、听感、渲染或联机验收。首次夹具缺IsAutoPlay与直接构造Power导致模型ID异常，已按原生CardPlay必填字段和ModelDb注册模型修复测试夹具，未放宽生产逻辑。完整SmokeTests通过，99模型/198描述/99升级、354法术音效、1129英雄语音、747 IV塔音效、240基础塔音效、581塔图标、423布局及全部既有回归保持。extract_tower_skill_audio.py --check逐字节复现18 Ogg/403968字节和原作绑定；技能卡图--check复核18图、55资源路径/两文件包检查通过。 三文档对应正文已实际保存、从磁盘回读并核对Git差异，71个本地链接通过；正式JSON仅新增18牌音效/知识之卷图标出处与规则、更新待验收状态，99牌玩法和其他数据与HEAD一致。231个既有PNG/Ogg/WAV对象哈希不变，99牌/9兵种导出与CSV幂等、生成牌表/兵种段不变；卡目录、21段57句对白及git diff --check通过。

v0.13.17/18旧临时包已分别核验清理；法术/塔技能音画随v0.13.19获本批用户反馈，不补造旧版本标签，逐句/联机/读档专项另行核验。

v0.13.17 Release零警告零错误；新增SpellAudioChecks 354项通过，实际调用8张牌基础/升级、手动/自动OnPlay，验证一次声音请求、重复结算抑制、原作组轮换、每玩家隔离/新战斗重置、死亡静默及伤害/召集照常执行。真实ModSound构造、独立资源名和内嵌读取到Ogg/WAV解码入口验证15份SHA256、签名与原音量；无头替身截获解码器/播放请求，没有声称实际解码、播放或听感已通过。天降火雨冷却开始/归零插抽牌堆静默，再次施放重新播放；非原作法术来源牌不误播。首次新战斗夹具重置PlayerCombatState后仍使用旧牌堆的牌，生产guard正确拒绝播放；已改为创建并加入新战斗牌堆的实例，未放宽生产条件。完整SmokeTests通过：99模型/198描述/99升级预览、40法术机制、1129英雄语音、747 IV塔音效、240基础塔音效、581塔图标、423卡图布局及全部既有回归保持。extract_spell_audio.py --check重新读取Steam原包与FL指定WAV，8来源/15原件/707365字节逐字节复现；55资源路径/两文件包、99卡目录及21段57句对白检查通过。 三文档修改段已从磁盘回读并核对Git差异，68个本地文件链接通过；正式JSON仅新增8牌音效出处及全局音效规则/状态，99牌玩法和其他数据与HEAD一致，216个既有PNG/Ogg等媒体对象哈希不变。设计导出99牌/9兵种、生成牌表/兵种段及CSV一致，git diff --check通过。

v0.13.17未收到游戏验收反馈，不创建验收标签。确认游戏退出后，spell-audio-baseline.py after核验归属，Remove仅删除旧DLL/清单及空目录，cleanup确认6本体/8其他Mod的SHA256和完整集合与原before一致；旧包已清理。8张法术音效内容保留在v0.13.18，可随新版试听，仍独立待确认。

v0.13.16 Release零警告零错误；TowerIconChecks新增581项及全部既有回归通过：16PNG内嵌/签名/尺寸/SHA256、原作建造绑定、四塔I—III、12分支未到IV/达IV/同级替换、实际Icon/BigIcon/战斗/闪光/悬停路由、解锁复用及玩家隔离。真实NPower.Reload调用点和OnDisplayAmountChanged刷新注册均检查；无头测试使用纹理身份替身，nativeRenderingTested=false；该无头测试不作为原生渲染证据，真实游戏显示另由本轮用户“没有问题”反馈确认，不扩大为全部显示组合专项。提取--check逐字节复现原图与清单，联系表已人工查看。首次用例枚举分支HoverTips时触及原生中毒图标加载，已仅为非塔/非英雄图标加夹具兜底，生产逻辑未因此变更。启动日志改读DLL内嵌清单version并验证0.13.16，避免旧硬编码误报。

v0.13.16塔Buff图标已获用户“没有问题，保存版本，更新文档”反馈，实现提交d1379a9。Get-Process确认无SlayTheSpire2进程，执行python .work/tower-power-icons-baseline.py after核验已安装两文件的归属与哈希，再执行Deploy-General.ps1 -Mode Remove及cleanup；receipt=removed、mods/KingdomGeneral不存在。game-tower-power-icons-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致，仅删本轮DLL/清单和空目录，源码与artifacts保留。本轮只同步三文档原章节及JSON素材验收状态，磁盘回读、Git差异和本地链接核对后执行设计导出、卡牌/对白目录与git diff --check；99牌/9兵种设计、CSV及素材均不改，不重复构建或机制测试。保存本地验收提交及v0.13.16附注标签，不推送远程。此前581图标专项、全部既有回归、16原图复现、原有200个PNG/Ogg对象哈希及55资源路径/两文件包检查证据保留；本次用户反馈不扩大为所有语音、读档、联机或其他未单项验收的美术专项。

魔眼旧数值复核（2026-10-11）：godot.log记录v0.13.15及授权目录加载；只读核对本轮兼容副本KingdomGeneral_53266B87367F398C372D35B6015EF7FAF2F42164DF61514643FA70452E0D9509_527806bccebf4e8980c98cdcc1ed2294/KingdomGeneral.dll，SHA256=5AF03A38B5049FBEB9393B6FB2AC283FECEB1EFDAB7648C4BD9F09C7642DDB13。原包SHA256=825952197DFBF1A7334E42F8884E133973EECB2930C16CC855925718543C8438，与本轮receipt一致。SmokeTests新增可选第四个兼容依赖目录参数，分别实际加载上述兼容副本与artifacts原包，两次完整回归均通过，事件检查133→138：无虚弱16/8×2及真实伤害、仆从6/触手9、召唤2虚弱保持；设置LocalContext.NetId后施加原生Weak显示12/6×2，移除即恢复。首轮夹具未设置本地玩家导致预览不应用修正，已修正测试上下文；首次兼容副本运行缺CrossVersionCompat依赖，已通过可选目录加载真实依赖解决。命令：dotnet run --project tests/KingdomGeneral.SmokeTests -c Release -p:NuGetAudit=false -- <兼容副本DLL> <游戏程序集目录> <BaseLib目录> <CrossVersionCompat目录>。原包使用既有三个参数入口。日志中有烈焰火柱出牌，但退出后的存档未保存当时敌人状态；用户不确定是否有虚弱，因此仅确认加强保留，不能认定该次显示原因或问题已解决。未修改玩法、游戏存档或其他Mod，不重新构建/部署游戏包。该次Entry仍硬编码旧启动日志0.13.13；已在v0.13.16改读内嵌清单并验证，实际包版本仍应结合清单/哈希核对。

v0.13.15 Release零警告零错误；新增BasicTowerAudioChecks 240项通过，覆盖13资源真实ModSound构造→内嵌读取→Vorbis解码入口、SHA256、原音量、四普通牌基础/升级/自动打出及I—III逐级建设、满级无误播、重复结算不重复声音但照常升级、菜单与普通牌共享轮换、真实建设阵地I—III菜单与初始遗物确认、普通牌升解锁IV、玩家隔离/新战斗重置/死亡静默。完整SmokeTests通过，99模型/198描述/99升级预览、747 IV塔音效、1129英雄音效、95基础塔卡图、423布局及全部既有机制回归保持。提取--check逐字节复现13音频及继承绑定，55资源路径/两文件包通过；无头测试nativeRenderingTested=false，实际基础塔音效已获用户反馈通过；不扩大为逐句及联机专项验收。

v0.13.15基础塔建造音效已获用户“没有问题”反馈，游戏进程已退出；按本轮receipt核验两文件后执行Remove及basic-tower-audio-baseline.py cleanup。临时目录已删除，receipt=removed，6本体/8其他Mod的SHA256及完整集合与原before一致。实现提交fcc2908，保存v0.13.15验收；本次反馈不扩大为全部语音、读档或联机专项通过。

v0.13.14 Release零警告零错误；完整SmokeTests通过，新增95项BasicTowerPortraitChecks覆盖12PNG内嵌/尺寸/哈希、四普通牌基础与升级I级路由、真实GeneralTowerCmd.Choices和Build逐级I—III、III上限及全部12个IV分支复用。PortraitBackdropChecks从399扩展至423项，覆盖等级选择、普通/先古节点与复用隐藏；55资源路径、99模型/198描述/99升级预览及既有回归通过。extract_basic_tower_portraits.py --check重新读取原安装包，12张PNG及sources.json逐字节一致；12图接触表已人工查看。全部99牌玩法字段、既有PNG/Ogg保持不变。nativeRenderingTested=false，本轮未重跑已有局部渲染探针，不据无头检查宣称游戏UI验收。

v0.13.14基础塔百科卡图已获用户“没有问题”反馈，游戏进程已退出；按本轮receipt核验两文件后执行Remove及basic-tower-art-baseline.py cleanup。临时目录已删除，receipt=removed，6本体/8其他Mod的SHA256及完整集合与原before一致。实现提交f4ed013，保存v0.13.14验收；此前未单项验收的音效、读档与联机专项不扩大认定。

用户反馈“没有问题，保存版本，更新文档”，据此确认v0.13.13卡图透蓝修复通过（实现5e6b7dd）。当次验收保存未改源码或原图，不重复构建/机制测试；清理及6本体/8其他Mod原基线复核通过，再同步三文档和正式数据、保存验收提交及v0.13.13附注标签。未获得逐塔音效/逐图/全部先古遮罩的单项反馈，不扩大验收范围。

v0.13.13 Release零警告零错误，SmokeTests新增399项通过：调用真实FitPortrait托管钩子，覆盖99牌基础/升级、81张需底层、普通/先古两节点及复用到原版铁甲打击时隐藏；仅以替身截获原生NodePath/节点/布局属性及底层请求。全部既有回归通过，含259塔百科、1129英雄语音、747塔建造音效、99模型/198描述/99升级预览。55资源路径/两文件包与正式数据导出一致性通过，全部原始PNG/Ogg和99牌玩法字段与7aae0dc一致。

原生局部复现命令为python scripts/test_portrait_backdrop_render.py：读取现装PCK的card.tscn校验Highlight→PortraitCanvasGroup→Portrait层次和青蓝颜色，在项目内最小PCK重建CanvasGroup/TextureRect及生产底层配置，用现装引擎隐藏窗口渲染。军粮透明角落修复前(0.0039,0.9451,0.9765,1)、cyan_leak=true/退出1；加底层后(0.1686,0.1451,0.1255,1)、false/退出0；外沿提示像素不变，重复创建/隐藏检查通过。--before-only可单独返回失败。结果/图片保存在.work/portrait-backdrop-render-check，探针超时会终止自己，不加载正常游戏项目、其他Mod或玩家存档。此为局部原生渲染证据；SmokeTests的nativeRenderingTested=false保持，不能据此宣称完整NCard/手牌、模糊遮罩或全部先古卡图已验收。

此前0.13.8实现阶段Release和SmokeTests构建零警告零错误；238英雄机制通过，新增验证迪纳斯真实StrengthPower、基础攻击保持、攻击/意图单次增益、与其他力量叠加、切换/每回合/满员替换/不同玩家及战斗隔离。294科技卡图、134头像、1129语音及全部既有回归通过；99模型/198描述/99升级预览保持。55资源路径/两文件包与设计导出/目录一致性检查通过。无头测试nativeRenderingTested=false；随后用户确认迪纳斯力量修正无问题，本轮保存仅执行一致性检查，不重复构建/机制测试。逐图、完整读档和全联机专项仍分别验证，0.13.7不补验收标签。

人体蜂巢已恢复原生状态牌触发：真实PersonalHivePower＋8兵种/层数/多段/群攻/完全格挡/致死荆棘/队友归属及后续两名敌人TakeTurn回归；仅局部适配塞牌玩家，原生荆棘与宠物归属保持。

月铸剑刃迁到AfterDamageGiven逐段回调，使用UnblockedDamage>0，独立标记防自递归；原生荆棘在BeforeDamageReceived可能先杀死士兵，已造成伤害的月铸附伤由将军Power为来源结算，保留知识倍率、不触发第二轮荆棘/蜂巢。已有失败回归确认问题后修复，42专项覆盖双段、群攻、圣击、完全格挡、致死反伤、法术/法师+6/+4、持续失血排除、阿尔里奇限额/重置、冷却4及阿斯拉4中毒悬停。

### 9.3 后续修复方法

先保存最小复现、实际游戏/依赖版本与日志，确认加载/文本/资源/机制/生命周期哪一环出错；先复现再最小修复。边界覆盖来源/目标死亡、无目标、战斗结束、满员替换、多段、格挡归属、状态致死与下一回合，不能用仅镜像实现的断言代替实际命令。完整读档与联机同步必须另有游戏证据。

## 10. 临时部署、清理与Git保存

GitHub 公开范围（2026-12-22）：用户指定直接使用[原仓库](https://github.com/zym-1129/KingdomGeneral)及其提交历史，不创建独立仓库。主分支的原创代码、脚本、测试及原创文档改用 [MIT](../LICENSE)，第三方内容与媒体范围见 [NOTICE](../NOTICE.md)。发布前在 a5ae595 检查 185 个提交、3537 个文件对象，其中 2809 个 UTF-8 文本对象、提交元数据和两份 ZIP 中符合条件的文本均未命中 7 类凭据规则。历史包含一个非隐私提交邮箱和本机路径，未重写。扫描不覆盖图像或任意二进制。另存的 364 文件[源码候选](reference/mit-public-candidate-2026-12-22.json)只作本地备查。

2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 见[部署回执](reference/deployment-v0.19.2.json)。

发布与验收状态：2026-12-11 用户确认 v0.19.2 测试通过。适配 v0.115.0 public-beta（Build 27301894），实测 BaseLib 3.4.9 与助手，96 项适配检查及完整回归通过。复用已测字节，本地部署已清理，6 项本体、0 份其他手动 Mod、400 份工坊文件、225 项游戏目录文件集合与部署前一致。 GitHub 原仓库仅公开最新版 [v0.19.2 试玩包](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.2)。 Steam 工坊原条目 3824434334 的新版元数据、文件大小及完整改动说明已回读核验；官方工具最终回执超时，主页新版介绍刷新未独立确认。 见[验收记录](reference/acceptance-v0.19.2.json)。

2026-11-29用户确认v0.18.0繁体测试无问题。已核验已测99,360,256字节DLL及437字节清单，仅清理归属一致的两文件与空目录；6本体/0其他手动Mod/330工坊文件/225项游戏集合与清理前及原部署基线一致。未重建、未上传、不移动旧标签或更新ZIP；已测字节另存.work/english-0190/accepted-v0.18.0。繁体709项专项及完整回归保留，不外推全部联机/读档/热切换组合。该验收阶段未重建v0.18.0；随后已另行构建v0.19.0英语候选，原已测字节保持。验收见reference/acceptance-v0.18.0.json及reference/deployment-v0.18.0.json。

本轮工坊重传核查（2026-11-28）：用户明确授权复用已验收v0.17.9再次上传一次。content四文件、封面、介绍、改动说明、原条目ID和BaseLib依赖逐项核对后，使用原官方工具重传1次；未构建、部署或改变订阅。工具再次返回k_EResultTimeout、退出1；随后API仍显示原11月25日17:08:16时间戳、v0.17.9介绍及99,233,758字节，主页面HTTP500、变更页Steam错误，未能确认这次提交正式完成或审核通过。原published=true仅依据元数据，现已纠正为完整发布未确认；原始上传事实和日志不改。记录见reference/steam-workshop-retry-v0.17.9-2026-11-28.json；保留验收标签和旧ZIP，本轮仅同步本地文档，不自动进行第二次重传或推送。

已验收v0.17.9基线于2026-11-25获用户游戏反馈并授权保存发布（以下为该轮记录）。游戏已退出，按本轮回执核验99,226,624字节DLL及459字节清单后，仅删除两文件及空目录。6本体/0其他手动Mod/321工坊文件/225项游戏集合与清理前及原测试基线一致；BaseLib3.4.8及助手5文件保持。该次复用v0.17.9已测两文件，未重建或更新ZIP；该段记录时artifacts另为未验收v0.18.0翻译候选（随后已验收并另存原字节；本轮产物为v0.19.1详情修复候选），不改工坊下载和存档；2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。原v0.17.8字节、标签与历史记录保持。记录见reference/acceptance-v0.17.9.json和reference/deployment-v0.17.9.json。

已验收基线的发布记录（v0.17.9）：2026-11-25用户确认v0.17.9测试无问题，授权保存版本、更新三文档、GitHub及Steam工坊（含改动说明）。2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。手动部署已清理；最低游戏0.114.0，直接前置BaseLib≥3.4.8及其助手。GitHub继续私有、工坊原条目与AI/非盈利/素材来源声明保持，不发布旧Release草稿或改历史ZIP和标签。记录见reference/acceptance-v0.17.9.json；完整联机、读档与其他Mod组合仍按专项验证。

2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

GitHub文件准备与首次私有上传：新增根README、NOTICE、CONTRIBUTING、CHANGELOG、Issue/PR模板、docs/GITHUB_PUBLISHING.md及docs/releases/GITHUB_v0.16.3.md；补充忽略本机凭据与IDE目录，保留全部正式Python脚本。只读参考本机Takanashi Hoshino/StS2Hoshino的README、.gitignore、工程和跟踪清单，其源码/资源入库、DLL/PCK与缓存排除、Releases分发模式已体现在指南；不沿用其*.py排除或改变本项目打包结构。准备记录见reference/github-preparation-2026-10-22.json：开始时1,245跟踪文件/339,591,753字节、483资源文件，可达历史2,732 blob/463,497,326未压缩字节，无超过100MiB的blob；两份历史动画草稿ZIP超过25MiB，需与原作素材一起确定公开范围。未做完整历史敏感信息审计或素材许可认定，用户计划整理后公开，该首次上传阶段的代码许可曾按用户当时选择采用MIT，原文只填写年份及KingdomGeneral contributors署名，当时未附加非商业限制（这是历史快照；当前已改为PolyForm Noncommercial 1.0.0，见下一段），NOTICE将第三方内容排除在原创代码许可之外；来源及SHA256见reference/license-selection-2026-10-22.json，已按用户提供地址配置origin=https://github.com/zym-1129/KingdomGeneral.git并核实私有、初始空库与推送权限。系统Git Credential Manager完成登录后，git push -u origin main及git push origin v0.16.3均成功；ls-remote核对首次远程main=10789f2a3d52fc91e25a965947f5e15ce85a8970、附注标签对象=29c4c33a14feb607fc0f774af18fb3daf4da9340、解引用目标=a2460b2b9e5b7c259c52c925ad2f51d5d0b2b7bb。通过GitHub REST创建私有v0.16.3预发布草稿（ID420333643，draft=true）。最终GET发现编辑正文后标签名变为临时untagged，已显式PATCH tag_name=v0.16.3并GET回读确认tag_name、target_commitish和draft；草稿链接随之更新，以上传记录中的新链接为准。以后编辑草稿应显式携带所选tag_name并回读核验。4附件为原已测ZIP、同名SHA256、MIT LICENSE及NOTICE，逐件核对uploaded状态、字节数和服务端SHA256；ZIP仍为93,215,788字节及dcd4eff0ddaf081571696bbdf8c3c66b127eb3adeced577256820222fd5cc100。GitHub会剔除中文附件名，故仅将远程ZIP元数据改为KingdomGeneral-v0.16.3-playtest.zip，配套生成指向该名称的远程SHA256文件；本地中文ZIP及校验文件不动，ZIP内容和哈希不变。结果、草稿链接及附件摘要见reference/github-upload-2026-10-22.json；后续文档证据另作提交并同步main，首次远程SHA只记录上传时点。未发布草稿、未改公开可见性、未重写历史；凭据只在系统管理器和请求内存中使用，不落入脚本或记录。首次私有上传阶段只运行远程引用、API、哈希、链接和文档核验，不构建、部署或修改v0.16.3 ZIP/标签。

2026-10-22 历史记录（本段的“当前”仅指当时，许可及公开决策已由 2026-12-22 的要求取代）。公开范围准备以c535ff7为基线（下列c1748b5/f5215e9及两ZIP为已被新许可候选替代的历史整理快照，不是当前发布输入）：scripts/prepare_public_source.py读取全部可达ref的144提交/2790 blob，对2082个UTF-8文本、提交元数据及两ZIP内不超过2MiB的文本成员执行7类凭据规则扫描，无匹配；不等于OCR/二进制/专业熵检测或完整秘密保证。历史含1个非GitHub隐私邮箱，只记录数量。817份素材/来源文件按原作参考、生成/编辑、混合拼图、元数据和草稿分组，逐文件记录大小、SHA256及是否实际嵌入；用户补充6元3士兵/王国防空战为原作画面拼接，天意宝石来自网上、作者链接及许可未知。完整私有bundle为267971755字节、44引用，git bundle verify确认无外部先决提交；原main/标签未改写。另在artifacts/public-source/KingdomGeneral-candidate-v3建立独立codex/public-preparation仓库，1提交c1748b56db786e67bf1efe955282c63728672332，使用账号ID核实的GitHub隐私署名，不连接远程、不创建验收标签。319文件/2208632字节的源码候选保留216份C#原字节、98牌全文及21段对白；排除全部媒体/参考图/旧稿/个人主目录路径，asset-manifest.json列461份私有运行输入，构建前校验、隔离目录恢复及拒绝覆盖/越界验证通过。10项候选检查、ZIP CRC及319文件集合通过，ZIP=645611字节/SHA256 a451fd867db49fe62ce846264296da5cc9f2e601df934d64744c5a082a7f99a3。远端只读确认仍私有、1草稿4附件、Actions运行/Artifacts均0；没有重建、部署、清理或公开原试玩DLL。完整结果见[公开范围审阅](PUBLIC_PREPARATION.md)、reference/public-preparation-2026-10-22.json及reference/public-candidate-files-2026-10-22.json。上述无媒体候选仅为第一阶段备用。用户随后明确选择公开完整Mod与素材、先继续核对范围；已另在artifacts/public-source/KingdomGeneral-full-candidate整理461份实际运行输入和216份原字节C#等782文件，不含22份未嵌入SourceImages、参考漫画、废弃稿或旧历史。全部461资源哈希匹配，实际Build-General.ps1 Release成功且0警告0错误，新DLL仅在候选被忽略输出中，原项目与已测试玩包未重建替换；后续仅按用户要求清理手动部署。完整候选单提交f5215e9aff0a0eef38567e9d2848d6e0a775e9a2，ZIP=94343154字节/SHA256 8e83d54f02e203871dfaa55e1d68e812d293d76393230d307b6ca18096f3faa8；CRC、782文件及全部资源逐项哈希通过，详见reference/public-full-candidate-files-2026-10-22.json。audit_public_assets.py沿7类现有卡图路由覆盖98牌，85原作提取/4原作画面拼图/1 FL改版拼图/2游戏或UI截图/3漫画画面/2生成插画/1网上图；用户明确天意宝石不记得原帖，其他5张用户图片经目视分格式但原始版本/帧尚未独立匹配，FL具体本机版本、上游贡献及新增媒体许可仍未建立，用户现已署名作者为贴吧“流辉一枪349”。后续已找到Ironhide官网Presskit可用于粉丝网站和论坛等正面说明，但尚未建立当前安装文件提取素材跨游戏再分发的适用范围；不把活动或宿主Mod支持当作第三方授权，不作全面法律结论，未发送任何联系消息。当时等待进一步确认媒体范围及原地址历史迁移方式，仓库当时私有、草稿不发布。 可复用整理入口为prepare_public_source.py --output 新目录、audit_public_assets.py及prepare_full_candidate.py --output 新目录；两个导出入口都只接受artifacts/public-source下不存在的目标，不覆盖既有候选、不配置远程、不发布、不部署。完整候选的后续构建和单提交打包另行验证并记录，不能把导出成功当成验收。 当时用户明确要求改为非商业版本。当时维护者有权许可的原创代码、脚本、测试及原创文档采用PolyForm Noncommercial License 1.0.0；本项目不用于商业盈利，适用的修改版和二次创作也不得用于商业盈利，分发须附条款与Required Notice。第三方媒体不纳入代码许可，非商业声明不代替其授权；旧版已授出的MIT权利不追溯撤销。 LICENSE逐字节采用PolyForm官方仓库1.0.0原文，SHA256 c0ea4a896d2c8c394b29f9427589996db826cd501c512279ff0ed3ef48fabbe5；Required Notice留在NOTICE，来源记录为reference/license-noncommercial-2026-10-22.json。当时公开准备改用非商业许可候选：artifacts/public-source/KingdomGeneral-full-noncommercial-candidate及无媒体备用KingdomGeneral-source-noncommercial-candidate，均不连接远程，历史不导入旧MIT候选提交。原MIT候选仅作本机历史档案；原私有main历史、v0.16.3标签和已测试玩包保留。新候选的216份C#及461份运行输入与已验证候选逐项比较；本轮许可/文档变化不重新构建或部署游戏。目录、提交、文件数及ZIP哈希以docs/reference/public-preparation-2026-10-22.json现行candidate/fullCandidate为准。 用户已将FL改版来源署名为贴吧“流辉一枪349”，作者视频检索正文及早期原帖链接可佐证身份，具体本机版本、上游贡献和媒体许可未确认。铁皮二/四/六代官网确有Presskit用于媒体、粉丝网站、论坛等说明；六代具体包另限新闻用途，尚未核对官方包与461输入的文件对应，未建立安装文件提取图集/动画/音频嵌入跨游戏Mod公开分发的完整范围。证据见docs/IRONHIDE_MEDIA_POLICY.md，不把来源或非盈利许可当作第三方授权。 新候选逐项比较305份构建源码/工具、216份C#、98牌全文及461资源通过；两份ZIP CRC、文件集合和逐项哈希通过。私有草稿LICENSE/NOTICE已替换，GitHub服务端SHA256与当时本地文件一致，原ZIP及SHA256附件保持；执行记录见reference/github-license-update-2026-10-22.json。三文档全文核查沿用既有审计，保留第12节历史原文；新候选只承接此前同字节代码和素材的构建证据，不冒称重新构建。 2026-10-22用户随后明确授权上传Steam创意工坊，介绍须声明大部分内容由AI辅助生成制作、项目免费且非盈利；原作素材不冒称AI原创。已按官方ModUploader v0.2.0整理独立工作目录（已测DLL/原清单/新LICENSE/工坊NOTICE共4文件），封面复用917449字节已认可头像，Character标签、BaseLib必需前置3737335127、已测public-beta分支。官方工具已成功上传，条目3824434334已设为public，匿名API核对标题/介绍全文、Character标签、预览及未封禁状态通过，BaseLib前置添加成功；HTML页面抓取返回HTTP错误，未冒称网页截图或订阅游戏验收。 以docs/reference/steam-workshop-v0.16.3.json及工坊发布指南为准。此请求不授权公开GitHub，不修改原部署、验收标签或已测ZIP；不把非盈利声明当作第三方授权。 随后用户曾要求删除v0.16.3手动部署以测试订阅版，已按原回执完成after→Remove→cleanup；2026-11-01再次授权本地测试，11月2日曾部署v0.17.2，11月3日用户反馈通过后已清理手动目录并更新工坊，证据见reference/manual-deployment-cleanup-v0.16.3.json。 当前部署另见reference/deployment-v0.17.2.json。

历史v0.16.3手动版曾于2026-10-22为工坊测试清理，其记录保留；2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

前序部署任务复用fce8036已验证v0.16.1构建，当时不重复构建或牌效回归；旧v0.16.0原before清理/归档、新v0.16.1独立before/after均完成。该包随后收到显示缺陷反馈，已清理归档。未生成新试玩ZIP，原v0.16.0 ZIP仍可回退；精确哈希和范围见[部署记录](reference/deployment-v0.16.1.json)。

v0.16.0用户验收提交1e3aedb及附注标签v0.16.0已实际创建；按用户明确要求保留现装两文件。该保留要求已被本轮替换测试指令更新；旧部署已按原before核验清理，不移动已创建标签、不重打包已测ZIP。

历史v0.16.3手动版曾于2026-10-22为工坊测试清理，其记录保留；2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

唯一授权手动目录为`D:/steam/steamapps/common/Slay the Spire 2/mods/KingdomGeneral`。2026-11-02曾部署v0.17.2供测试；2026-11-03用户反馈通过并要求清理，现已核验回执与已测99,219,968字节DLL/455字节清单后删除两文件和空目录。6个本体文件、0份其他手动Mod文件、298份工坊文件及221项游戏文件集合与本轮清理前快照一致；两个其他工坊Mod相对原测试基线的6处外部更新已单列记录，不回滚未知内容。工坊已更新v0.17.2及改动说明，GitHub私有仓库已同步；不重建或更新旧ZIP。

验收默认顺序：用户反馈通过→确认退出→after/Remove/cleanup→同步三文档及正式状态→回读/差异/一致性核验→本地提交→创建新版本附注标签。用户明确保留部署时，after只读核验后跳过Remove/cleanup，记录保留指令与原基线，仍可保存验收提交/标签；本轮v0.16.0采用此例外。历史v0.14.1实现提交98fc926；文档核验后已保存验收提交69e0172及附注标签v0.14.1，再按已测字节生成正式包并保存发行记录。git show v0.14.1可复核真实提交，打包记录另作后续提交，不移动验收标签。旧v0.13.43验收提交2b21b05及标签保持，不移动旧标签，不补造.14.0失败版标签。

已发布v0.17.8当时复用已测DLL及清单（历史发布过程），用户本轮确认后已清理手动部署并更新Steam工坊及完整改动说明；GitHub私有main和v0.17.8附注标签已同步。不新建试玩ZIP、不移动旧标签，历史Release草稿保留。

### 10.1 公开试玩压缩包

现行 `KingdomGeneral-v0.19.2-playtest.zip`（94,717,842 字节），SHA256 为 `1bd5b24358b4213269779b8eb80559cfb210c882f0be75b0cdf7197ce0caa135`。复用 v0.19.2 已验收 DLL 和清单，另含中文说明、校验表、LICENSE 和 NOTICE。CRC、实际解压和哈希通过，原有试玩 ZIP 保持；见[打包记录](releases/v0.19.2-playtest.json)。

发布流程：为每个已验收版本准备发行规格与说明，执行 `python scripts/Package-General.py --spec docs/releases/v0.19.2-playtest.json`（未来换为对应版本的规格）。取验收标签与哈希核对已验证二进制；将 ZIP 与同名 .sha256 上传为对应 GitHub Release 附件，同步仓库首页、Release 正文与随包说明中的版本、兼容性、前置与安装位置。回读现有标签目标、附件状态、大小、SHA256、下载地址及公开可见性。匿名下载校验通过后，将上版 Release 改为草稿，只保留最新版公开，复查旧附件、标签及草稿状态。源码 ZIP 不作安装包。旧标签、附件与历史验收证据不覆盖；开发快照不是新验收版本。

v0.19.1 转回草稿并保留两个附件，v0.16.3 原草稿四个附件保持。v0.19.2 为唯一公开试玩包，包内仍附原版 PolyForm Noncommercial 1.0.0。切换主分支许可未重新编译或打包。见[发布范围](PUBLIC_PREPARATION.md)和[历史发行记录](releases/v0.16.3.json)。

历史v0.14.1记录（仅描述当时）：.14.0临时包已按game-balance-before原基线清理；.14.1另按.work/deployment/game-crab-facing-before.json完成after→Remove→cleanup，两轮各自6本体/8其他Mod哈希与集合不变。验收轮receipt=removed、目标目录已清理；随后用户要求重新部署供游玩，当前安装和独立基线见第10节。正式包保留本轮已测两文件，正式ZIP为93,218,754字节，SHA256=26dd26951841d388653d2350c4eca9c601befc6bfc26f836ddc866fb31cda7e6；CRC/实际解压/逐文件哈希/UTF-8 BOM及CRLF全部通过，详细证据见发行JSON；旧验收包、失败包及待测包均保持原字节。

## 11. 当前决策、待办与下一步

宣传片：已对铁皮五代《联盟》与六代《Genesis》官方 Steam 商店视频抽帧，分别核对剧情引入、实机字卡和 Boss 镜头的顺序。详见[90秒分镜与录制清单](TRAILER_STORYBOARD.md)。参考画面留在本机 .work 供研究；成片用已有定稿美术和 v0.19.1 实机，技能镜头不加速，收尾标注工坊、BaseLib、非盈利和 AI 辅助制作。项目中未找到实机录像，下一步采集选角、英雄、建塔、士兵、法术与魔眼事件的镜头，核对片尾与手机尺寸字幕；现为分镜稿，没有成片或上传。

### 已执行的决策

- 核心、容量、IV解锁和强化合并规则以总览原机制章节为准，逐牌效果以正式JSON/总览牌表为准；删除的牌ID不复用，不因历史草案恢复退役模型。
- 正常遗物/药水仅本人专属＋通用池；控制台显式授予例外。遗物解锁集合与Starter奖励过滤分开，不为修复图鉴而放宽自然掉落。
- 自伤不触发对敌攻击收益；塔行动增伤与知识之卷全伤倍率分开，防止重复加伤或误增状态层数。
- 已用最小适配修复士兵反伤格挡归属、蜂房塞牌空引用及灼伤/诅咒致死回合中断，不替换整套原生战斗流程。
- 文档同步优先作为任务完成条件，必须实际写入、回读并核对差异后才能报告完成；正式文档直接更新原条目，历史执行留本文第12节与Git，不再复制到AGENTS/总览的当前正文。

### 已完成

- [x] v0.16.0此前验收及标签保持；后续测试已推进至v0.16.3，旧包核验移除，新before/after及仅两文件安装完成，当前已获用户本轮反馈通过；手动部署已清理，待工坊订阅测试。

- [x] 全部98牌效与98卡图、四系I—III/12 IV塔、18英雄Power、8士兵、10冷却法术及流血/灼伤/诅咒。
- [x] 六遗物、三药水、两专属事件/三敌人、21段57句对白、5多人牌与2先古取得入口；正常专属池隔离、原版标签/选择/奖励入口保持。
- [x] 17英雄头像、选中与驻场轮换语音；科技/塔技能/英雄技能/法术卡图及已核实音效、16塔图标、38非英雄Power显示用途。
- [x] 8士兵/3事件敌人原作动画、魔眼居中放大/BGM、21牌99组2177帧特效；原作控制器流程及用户明确例外已记录。
- [x] 将军剧情取材和认可造型、海报v03、7套84帧战斗动画、5项头像/能量美术、4机制图标、四种联机手势、商店/火堆24帧及资源入口修复；火堆5秒/商店2秒。
- [x] 六遗物/三药水美术v0.13.42、两事件插画v0.13.43与v0.14.1转向修复均保留各自用户反馈和清理证据；当前本地v0.18.0增加繁体中文，98牌/196实际描述的玩法数值保持，最近用户游戏验收已更新为v0.18.0；临时部署已清理、未发布。繁体已获本轮包级反馈，后续英文与额外组合另行测试，历史工坊重传记录不能当作本候选验收。
- [x] 六代参考素材归档、媒体/图集导航与原始哈希证据；Lua严格/不完整/失败状态分离，四代原生C++未冒称完整恢复。
- [x] 三文档当前章节、正式卡牌/兵种导出、素材/实现数量、版本及待办全面核对；历史事实保留在第12节和Git，不再占据AGENTS/总览现状区。

### 真正待办

- [ ] 一代取材的将军专属战役。第一幕 25 张单位面板、三个 Boss 草案与动画来源已整理。3 套入门、9 套常规、3 套首测精英与 1 套候补、3 套 Boss 编队已有草案。先确认编队与伤害窗口，再排路线及事件，按整幕压力复核。后续再定第二幕雪山支线、第三幕黑暗之塔节点类型和三幕专属入口。见[专属地图设计准备](#专属地图设计准备)。

已验收v0.17.9基线于2026-11-25获用户游戏反馈并授权保存发布（以下为该轮记录）。游戏已退出，按本轮回执核验99,226,624字节DLL及459字节清单后，仅删除两文件及空目录。6本体/0其他手动Mod/321工坊文件/225项游戏集合与清理前及原测试基线一致；BaseLib3.4.8及助手5文件保持。该次复用v0.17.9已测两文件，未重建或更新ZIP；该段记录时artifacts另为未验收v0.18.0翻译候选（随后已验收并另存原字节；本轮产物为v0.19.1详情修复候选），不改工坊下载和存档；2026-11-28按用户要求向Steam原条目3824434334同字节重传1次并保留改动说明，最终回执再次超时；接口正文与大小匹配，但服务器时间戳仍为11月25日17:08:16，页面仍报错，完整发布及审核通过未确认；GitHub代码与v0.17.9附注标签已于2026-11-25同步（本轮重传记录仅保存本地）；附注标签v0.17.9已创建，指向b6bf466。原v0.17.8字节、标签与历史记录保持。记录见reference/acceptance-v0.17.9.json和reference/deployment-v0.17.9.json。

- [x] v0.17.3新版beta整包已获2026-11-13用户反馈通过，临时部署已清理，并获授权发布；旧存档迁移、所有双端联机及逐场景专项仍需单列证据，不由整包反馈自动完成。

- [x] v0.16.3锁定延迟格挡及本轮包级游戏反馈通过，用户验收时曾保留本地部署并已完成同源ZIP更新及v0.16.3附注标签；该次为工坊订阅测试清理手动部署并核对归属；2026-11-02安装v0.17.2测试后，2026-11-03用户反馈通过，现已清理手动部署并更新工坊；v0.17.2发布时不重建、不打包。完整读档及联机仍单列，不扩展用户反馈范围。

- [ ] 间歇卡顿：取得用户现场操作/时刻并关联只读进程采样；建立Buff悬停或战斗等待的真实复现反馈环。当前日志/文件核对不能替代游戏内性能测试，详见第9节性能调查。

- [x] v0.17.2本轮用户反馈通过，98牌/196文本、888项悬浮说明及80项图标检查保留；本地部署已清理，Steam更新与改动说明已核对。GitHub私有main/标签已同步；完整读档及全部联机组合仍是独立专项，不扩大验收范围。

- [ ] 补齐3个角色视觉接口：地图标记、卡牌轨迹、选角转场。
- [ ] 补齐2种非英雄Power图标：流血、灼伤。其余38用途已接；不把隐藏宿命标记计作缺图。 诅咒v01已获认可、接入并随v0.17.2用户本轮包级反馈通过。
- [ ] 按用户优先级制作将军5个声音入口、士兵攻击/事件敌人死亡音、对白配音；现有沿用音效与无配音状态明确记录，不挪作已认可原创素材。
- [ ] 验证宽高比、随机/重复选角、费用/X角标及小图灰置；低血量/死亡/复活组合和全部动作打断。
- [ ] 完整战斗与事件各保存节点的继续游戏、冷却副本/计数/召集实体恢复；局部序列化用例不代替真实读档。
- [ ] 不同原版角色/多个将军、队友召集与选塔、宠物共存、断线重连和特殊取牌/伤害Mod组合的双端实测。
- [ ] 逐英雄逐句/逐塔建造与升级声音、各图/先古遮罩及特效组合专项；包级反馈与独立原生探针保持分开。
- [ ] 长期试玩评估75生命、98牌循环、兵营持续收益、穿透/多段/降费、知识之卷倍率与事件奖励。基础兵种候选特性、沙躯和黑暗骑士须另获确认后再实施。
## 12. 工作记录

2026-10-20 v0.16.0用户回复“没有问题，不要取消部署，保存版本”：本轮确认包级游戏反馈通过，按最新指令保留现装两文件，不执行Remove/cleanup，不重建、不重新部署或重复牌效测试。只读复核原game-balance-0160-before与after，6本体/8其他Mod及完整集合一致；现装和ZIP已测字节保持。核验三文档/98牌原条目后保存本地验收并创建附注标签，完整读档/联机与长期平衡仍单列。


本节既有历史原字节保留；2026-10-20起现行规则见前文及v0.16.0正式牌表。尼鲁采用原生AddUntilPlayed并在本次Played事件（费用清理后）安装新优惠；额外塔行动复用各系Act，兵营不刷新自然进度，炮塔主动独立于群攻牌被动。以上仅描述0bea56a本地实现阶段；本次v0.16.0打包/部署记录与当前清理责任见前文第10节，待游戏反馈，不创建验收标签。


本节从头至尾保留历史执行证据。各条标题中的“待测试”“当前”“本轮”及牌数/数值只描述当时版本，不能据此覆盖第1—11节、总览完整牌表或现行源码。历史未单独验收的版本不补造标签；实际当前构建v0.15.2、部署和验收边界见第9—11节。

### 0.13.13透明卡图透蓝修复（用户确认通过，临时包已清理）

实现提交5e6b7dd；本轮用户确认透蓝修复无问题。确认游戏退出→本轮receipt文件归属核验→Remove→cleanup对照原before，全部通过；只删除所属DLL/清单及空目录，不改本体、其他Mod和存档。三份文档原章节及正式数据验收状态实际更新、磁盘回读和差异核对后保存验收提交及同名附注标签，不补建0.13.11/12标签。

共享卡图显示在GeneralTechnologyPortraits.FitPortrait中增加不透明底层：NeedsBackdrop识别81张已接入原作图的牌，分别在%Portrait和%AncientPortrait创建命名GeneralPortraitBackdrop的ColorRect子节点，#2B2520FF、FullRect、ShowBehindParent=true、MouseFilter.Ignore。底层遮住透明像素及等比缩放留白，卡图仍为原PNG、原比例，Power头像不变；不改原版Highlight/可用提示Shader，也不全局删光效。底层受父插画原生显隐和CanvasGroup遮罩约束，反复刷新复用同节点，切换到未补图牌/其他角色时隐藏，避免污染池化NCard。原有非英雄等比布局恢复及先古英雄布局钩子保持。

v0.13.13 Release零警告零错误，SmokeTests新增399项通过：调用真实FitPortrait托管钩子，覆盖99牌基础/升级、81张需底层、普通/先古两节点及复用到原版铁甲打击时隐藏；仅以替身截获原生NodePath/节点/布局属性及底层请求。全部既有回归通过，含259塔百科、1129英雄语音、747塔建造音效、99模型/198描述/99升级预览。55资源路径/两文件包与正式数据导出一致性通过，全部原始PNG/Ogg和99牌玩法字段与7aae0dc一致。

原生局部复现命令为python scripts/test_portrait_backdrop_render.py：读取现装PCK的card.tscn校验Highlight→PortraitCanvasGroup→Portrait层次和青蓝颜色，在项目内最小PCK重建CanvasGroup/TextureRect及生产底层配置，用现装引擎隐藏窗口渲染。军粮透明角落修复前(0.0039,0.9451,0.9765,1)、cyan_leak=true/退出1；加底层后(0.1686,0.1451,0.1255,1)、false/退出0；外沿提示像素不变，重复创建/隐藏检查通过。--before-only可单独返回失败。结果/图片保存在.work/portrait-backdrop-render-check，探针超时会终止自己，不加载正常游戏项目、其他Mod或玩家存档。此为局部原生渲染证据；SmokeTests的nativeRenderingTested=false保持，不能据此宣称完整NCard/手牌、模糊遮罩或全部先古卡图已验收。

v0.13.13卡图透蓝修复已获用户反馈通过；确认游戏进程退出，portrait-backdrop-baseline.py after核验两文件归属及哈希后执行Deploy-General.ps1 -Mode Remove，再执行cleanup。上轮清理时receipt=removed、mods/KingdomGeneral不存在，game-portrait-backdrop-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致。源码与artifacts保留；下轮部署另建独立基线。v0.13.11/12未补验收标签；保留的塔百科卡图与建造音效不据本次透蓝反馈视为逐项专项通过。


### 0.13.12四级塔建造音效（待游戏复测）

12张IV塔牌的建造音效由GeneralTowerCard.OnPlay在IsFirstInSeries时调用GeneralTowerAudio.PlayBuild，先请求音频再执行既有SelectBranch；基础/升级及自动打出一致，不以达到IV为播放前提。直接Build/SelectBranch、塔行动、普通建造牌、遗物与药水不触发此卡牌语音。六个原sequence事件保留全部原文件顺序并循环，按PlayerCombatState弱附着的玩家/分支索引独立记录，本场不中途重置，新战斗重置，不占玩法存档或随机流。T200的sound_events.insert数组同时播放MechTauntReady和MechSpawn；四代炙热宝石/死灵墓严格取level4.build_taunt_4。共12分支、27轮换位置、28 Ogg（555193字节），保留原gain/volume、非循环，经BaseLib SFX管理音量与生命周期。TowerSound使用独立AssetFile读取DLL，捕获播放异常避免中断建设；不复用继承的ModSound.File。extract_tower_build_audio.py只解析LuaJIT中原实体定义的局部sound_events.insert字面赋值及KR4 plist，不执行原作脚本、不转码；sources.json含实体/事件、绑定/音频哈希及codec/时长，--check重读原作逐字节核对。

Release及SmokeTests均零警告零错误；新增747项塔音效检查覆盖全部12张真实塔牌基础/升级、手动/自动打出、重复结算只播一次、原组顺序/循环、同分支副本共享进度、玩家和新战斗隔离、非卡牌建设不播放、死亡来源/空分支不播放。28个真实TowerSound构造与内嵌读取已送达替代的Godot解码入口，逐个核对SHA256、Vorbis、原音量及有限时长，验证T200两层并发和四代专属IV语音；无头进程不创建真实音频播放器。原作提取--check通过，55资源路径/两文件包通过；既有259塔百科卡图、1129英雄语音及全部玩法回归通过，99模型/198描述/99升级预览保持。正式JSON仅新增12条塔音效出处/状态并导出CSV，99牌玩法字段与v0.13.11实现e6a7943一致；三文档正文同步。nativeRenderingTested=false，真实听感与塔卡图显示待用户复测。

v0.13.12实现提交7aae0dc。用户随后报告透明卡图在手牌中透蓝；本轮确认游戏进程退出，tower-build-audio-baseline.py after核验其两文件归属→Deploy-General.ps1 -Mode Remove→cleanup。receipt=removed、目录不存在，6本体/8其他Mod SHA256及完整集合与原before一致。没有收到塔音效独立听感验收，不创建v0.13.12标签；声音随v0.13.13继续复测。


### 0.13.11四级塔百科卡图（待游戏复测）

12张四级塔牌使用原作百科大全的四级防御塔演示图：游侠匿所、神圣秩序、魔法师、特斯拉X104、火枪手要塞、蛮族大殿、咏剑士殿堂、T200型战斗机甲、自动钻地武器平台、炙热宝石、死灵墓、奥术弓手塔。一至三代按原tower_data表中的实体名、icon覆盖值或索引及encyclopedia_tower_fmt核对大图，三代奥术弓手为17、咏剑士为20，不能按列表位置直接取图；四代按encyclopedia_settings的level4实体和img_idx核对PC高清百科图。完整保留原演示画面和比例，不用缩略图或技能按钮；基础/升级共用，不改Power或牌效。 GeneralTowerPortraits读取12张内嵌PNG，按稳定DesignId接入GeneralCard.CustomPortrait/BaseLib原生Portrait；与其他非英雄卡图共用唯一FitPortrait钩子，节点复用恢复原布局。extract_tower_portraits.py只重建连续TNEW/TDUP/TSETB字面表、不执行Lua；sources.json记录名称键、实体、UI绑定、图集帧/区域/旋转/尺寸及SHA256，--check在内存重新提取并逐字节比对。现有三套卡图测试排除新增路由，避免无头进程创建Godot真实纹理。

Release及SmokeTests均零警告零错误；新增259项四级塔百科卡图检查覆盖12张内嵌PNG签名/尺寸/哈希、99牌基础与升级、真实CardModel.Portrait/BaseLib路由和唯一布局钩子。既有269英雄技能/法术、289塔技能、294科技、134头像、1129语音及全部玩法回归通过，99模型/198描述/99升级预览保持。四套提取--check和55资源路径/两文件包检查通过；nativeRenderingTested=false，本轮实际图鉴/升级/战斗显示待用户复测。99牌玩法字段与v0.13.10完全一致，仅12条新增素材元数据，JSON/CSV及三文档同步。

v0.13.11实现提交e6a7943；用户在本轮音效任务确认游戏退出后，tower-encyclopedia-art-baseline.py after核对两文件归属，Deploy-General.ps1 -Mode Remove清理，再cleanup对照其原before。receipt转为removed、目录不存在，6本体/8其他Mod SHA256及完整集合一致。用户未给出该版独立显示验收，不补建v0.13.11标签；卡图随v0.13.12保留继续复测。

### 0.13.10英雄技能与法术卡图（用户反馈通过，已清理）

14张英雄技能/法术来源牌已接入原作图标：天降火雨、闪电、呼叫援军、凛冬怒咏、灵魂冲击、皇家号令、传送符印、闪电箭打击、冰刺、鼓舞、勇气旗帜、黑曜庇护、誓言守护者、背负宿命之人。8张法术来源＋6张英雄技能来源，基础/升级同源，保留透明和比例；其中冰刺不带法术词条，先古牌也计入卡图范围。冰刺按用户指定取四代艾斯酷特冰峰，鼓舞取六代杰拉尔德英勇鼓舞（牌名来源仍一代），背负宿命之人取六代同名技能；闪电取本机FL版收录的一代Flash lightning_0001，明确区分Steam原作来源与FL收录来源。其余分别核对原作按钮、英雄技能字段或研究表的名称与图片绑定。

新增可复现提取脚本、14张内嵌PNG和来源清单，GeneralHeroSpellPortraits按稳定ID缓存，统一卡图路由和布局钩子；新增Headless用例核对真实内嵌文件、原版/BaseLib Portrait getter及99牌基础/升级。牌效不变，正式JSON仅新增美术字段并核实冰刺原作出处，CSV/总览原素材清单和三入口同步。

Release及SmokeTests均零警告零错误；269英雄技能/法术卡图、289塔技能、294科技、134英雄头像、1129语音及全部既有回归通过，99模型/198描述/99升级预览保持。三套提取--check通过，14张新增图含6英雄技能/8法术，55原生资源路径/两文件包核验通过。无头nativeRenderingTested=false；随后用户确认本轮新增卡图无问题，不冒称助手直接观察游戏。

v0.13.10用户确认卡图无问题；确认游戏已退出后，hero-spell-card-art-baseline.py after→Deploy-General.ps1 -Mode Remove→cleanup完成。receipt=removed、临时目录不存在，game-hero-spell-card-art-cleanup.json对照本轮原before核验6本体/8其他Mod SHA256及完整集合一致；仅删除本轮DLL、清单与空目录。 保存本地验收记录及v0.13.10附注标签，实现提交bcba535。


### 0.13.9四级塔技能卡图（用户反馈通过，已清理）

用户要求将名字来自四级塔技能的牌使用原作技能图片。核对正式origin与本机1—6代数据后接入18张：动脉打击、多重战斧、揭示弱点、远古橡木矛、偷袭、霰弹射击、弹幕、熔炉爆裂、剑刃乱舞、驯鹰者、完美闪避、守护圣域、烈焰火柱、完美风暴、终结一钉、狂袭箭矢、群簇轰炸、知识之卷。群簇轰炸保留用户卡名，对应群簇极限轰炸；狂袭箭矢取四级箭塔终极技能。塔建筑名称牌、法术名称牌及Power图标不混入本批。

extract_tower_skill_portraits.py只读Steam文件：1—3/5代白名单还原tower_menus_data的表、_本地化标记与原菜单对象，技能名/image在同一条目；五代仅将i18n.cjk的熊猫语音分支保留为不透明元数据，不加载模块或执行Lua。四代towers_settings的level4 quickmenu将STORM tooltip直接绑定special_icons_0058；六代map_data的title_key直接绑定研究img，避免猜测技能序号。1—3代使用fullhd PNG、5/6代ipadhd_bc3 DDS原图集解码、四代HD PNG，均按原区域裁出、保留透明/比例，无绘制或放大重采样；来源清单保存名称键、绑定路径、原文件/输出SHA256、区域和尺寸，--check内存重建核对。

GeneralTowerSkillPortraits缓存18张内嵌PNG，GeneralCard路由新增技能图；沿用科技牌唯一FitPortrait处理比例及复用节点恢复，不增加另一套互相干扰的布局补丁。正式18条增加artwork_source/artwork_status/tower_skill_art_source，其他牌和99牌玩法字段保持；导出CSV/总览，更新三入口当前数量55张原图/44张待补，不创建额外设计文档。

实际检查：extract_tower_skill_portraits.py --check与科技提取--check通过；Build-General.ps1和SmokeTests零警告零错误，289技能图、294科技图、134头像/卡图、1129语音，238英雄、112蜂房、89反伤及全部既有回归通过；99模型/198描述/99升级预览、55资源路径及两文件包保持。无头nativeRenderingTested=false，联系表仅核对图案和透明裁切，原生显示等待用户复测。

游戏进程不存在后建立独立game-tower-skill-card-art-before，6本体/8其他Mod与此前清理快照一致；Deploy-General.ps1 Install部署v0.13.9两文件，after核验原before完整集合/SHA256及receipt所属文件一致，receipt=installed-awaiting-user-test。最近验收仍v0.13.8，不创建0.13.9验收标签；用户结束测试退出后按本轮receipt和原before清理，不能以旧cleanup代替。 用户随后反馈“没有问题”；确认游戏退出，after→Remove→cleanup完成，receipt=removed、目录不存在，6本体/8其他Mod与本轮原before一致；同步三文档和正式素材状态后保存v0.13.9验收，不复建、不移动旧标签。


### 三文档维护守则强化（文档任务，不升游戏版本）

用户要求实际更新三文档并提高文档维护优先级。已在AGENTS开头增加全项目强制完成条件，本文第1/7.1/8/11节同步接手、执行与交付要求，总览原维护约定同步。核查发现总览末尾仍有81张待补卡图、v0.13.4当前验收及17段语音的过时表述，现分别改为62张待补、v0.13.8及17组67个Ogg/69个轮换位置；本文第8节同时更正当前验收范围。未改任何卡牌效果或正式数据。

已从磁盘回读三份文件并与修改前SHA256及Git差异核对，三份均有正文改动；本地Markdown文件目标和新增规则锚点检查通过，JSON/CSV及总览CARDS、SOLDIERS生成块与HEAD一致。卡牌目录`--check`为99种/99已实现/0新建，专属对白`--check`为21段57句；素材实数17英雄PNG、19科技PNG、67 Ogg。receipt仍为removed，临时目录不存在。本次不构建、不部署、不重复游戏验收，既有v0.13.8标签保持原位；接下来继续按本文真实待办等待用户指定目标，今后每轮先完成文档同步核验再报告完成。

### 0.13.8迪纳斯新兵力量

v0.13.8迪纳斯力量修正获用户“没有问题，保存版本，更新3个文档”反馈通过。迪纳斯每回合首次召集的新兵获得原版2力量与4最大/当前生命；19张科技卡图保留。游戏已退出，本轮临时包按receipt清理，receipt=removed、mods/KingdomGeneral不存在；game-denas-strength-cleanup.json与原before的6本体/8其他Mod SHA256及完整集合一致。实现提交15d4416，验收记录见附注标签v0.13.8。此次只同步验收文档/状态，不改牌效、不重新构建或部署；不扩大为逐图、全联机或完整读档验收。

用户明确要求把伤害+2改为力量+2。按diagnosing-bugs先将现有HeroCombatChecks中首次召集断言改为StrengthPower==2且基础攻击仍4，构建测试后对旧artifacts/KingdomGeneral/KingdomGeneral.dll运行SmokeTests：确定抛出“Denas first new soldier +4 HP/+2 Strength, without changing base damage”，复现缺少原版力量状态。已知规则明确，无需另做设计选项或扩大根因假设。根因为AfterSoldierSummoned调用model.AddAttackBonus(2)。

最小修正：回调接收召集来源PlayerChoiceContext，经PowerCmd.Apply<StrengthPower>(context,soldier,2,Owner,null)施加原版状态；保留SummonFired、GainMaxHp(4)、当前士兵归属/存活检查与意图刷新。GeneralDenasPower补原版力量悬浮说明。正式JSON只改迪纳斯四个描述字段，生成cards.json并导出CSV/总览原条目，powers.json同时同步；费用/即时格挡/先骑士后驻场次序不改。

回归238英雄项及全部既有项通过：真实士兵攻击与意图为骑士4+2=6，原始攻击仍4；后续其他来源+3力量合计5时民兵2+5=7，未重复加伤。力量离场行为遵循原版：存活士兵不因英雄切换失去力量；满员退场后的实体会清理原生Power，故测试验证留场士兵而不要求逃离实体保留Buff。没有新增诊断日志。

v0.13.8临时包已清理。进程检查游戏已退出，denas-strength-baseline.py after核验本轮两文件归属与哈希后，执行Deploy-General.ps1 -Mode Remove及denas-strength-baseline.py cleanup；receipt=removed、mods/KingdomGeneral不存在，game-denas-strength-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致。源码与artifacts保留；下轮另建独立基线。v0.13.7此前已清理，未补验收标签。

用户验收与保存：用户反馈“没有问题，保存版本，更新3个文档”。确认游戏无进程后完成上述after→Remove→cleanup，直接同步三个入口当前版本、规则、待办、部署状态与正式JSON总状态。保留238英雄/294科技卡图/134头像/1129语音及全部既有实现阶段回归证据；本次不重新构建、不改卡牌或资源、不部署。执行99牌/9兵种导出、卡牌/对白一致性、三个入口本地链接、正式卡牌/兵种生成段与源码未变及Git差异检查。保存本地验收文档提交，并创建v0.13.8附注标签；实现提交15d4416。验收范围以本轮迪纳斯反馈为准，不给v0.13.7单独补标签或把反馈扩大为全部美术/联机/读档专项。

### 0.13.7原作科技卡图

v0.13.7科技卡图已实现：19张科技相关牌使用本机原作科技图标，基础与升级同源；牌效、费用和描述不变。Release零警告零错误，294项科技卡图检查及既有回归通过，原生显示待用户复测。最近游戏验收仍v0.13.6，不创建v0.13.7验收标签。

19张科技相关牌已接入19张原作科技图标：军团士兵、战地后勤、精良护甲、强化魔力、玄奥研究、双箭齐发、防御姿态、团队精神、侏儒技术、震骇效应、黑曜石箭头、月铸剑刃、放血射击、附魔护甲、军粮、商人行会、建筑大师、加速施法、高效补货。来源为本机1/2/3/4/6代；现有牌名未发现五代科技的明确对应，不为凑齐代数强配图片。震骇效应取二代Shock and Awe（当地中文“震慑”），保留卡名。图标原像素裁出、透明背景、保持比例，基础/升级同源；PNG及含名称键、帧、区域和SHA256的来源清单位于[TechnologyPortraits](../src/KingdomGeneral/Assets/TechnologyPortraits)。一至三代按科技索引核对，六代按title_key→img核对；四代三图按食物/存钱罐/建筑图纸及原文效果人工匹配，未冒称恢复其UI绑定。只接入卡图，相关Power仍未换图。

新增extract_technology_portraits.py及只读LuaJIT常量审计器，英雄提取器兼容LuaJIT v2并通过原17头像--check。KR1使用ix桌面首参，KR2/3使用科技icon索引，KR6使用map_data标题到帧的直接绑定；只读源游戏、不执行Lua、不修改源图集。PNG嵌入DLL、通过GeneralCard.CustomPortrait和实际BaseLib接口加载；独立NCard后处理只调整19科技图的KeepAspectCentered，节点复用恢复原值，不影响英雄/普通牌。正式JSON逐牌记录artwork与technology_art_source，导出CSV及总览原条目；修正震骇效应的来源而不改名称/效果。

Build-General及SmokeTests零警告零错误，294科技、134英雄头像、1129音频及全部既有回归通过；55原资源路径/两文件包核验通过，nativeRenderingTested=false。独立technology-card-art-baseline.py before使用上一轮cleanup核对6本体/8其他Mod完整集合与SHA256；after核验6本体/8其他Mod完整集合与SHA256一致，receipt=installed-awaiting-user-test，两部署文件哈希一致。部署状态见页首，不复用已结束before。用户反馈前仅保存实现，不创建验收标签。

### 0.13.6英雄语音无声修复

用户报告0.13.5听不到声音，按diagnosing-bugs流程读取本机godot.log。日志4112、4170行分别确认Gerald选中与Taunt01已触发，但报Missing hero audio: kingdomgeneral_hero_Gerald.ogg/kingdomgeneral_hero_Gerald_Taunt01.ogg；因此触发缺失/全局音量并非本次报错根因。现装BaseLib.ModSound是record，已有只读File属性；派生record HeroSound(string File)复用了该继承属性，其值由基类构造设为带kingdomgeneral_hero_前缀的播放ID，资源读取因此查错名字。

新增实际声音对象构造→GetOrLoadStream→解码入口回归，旧0.13.5 DLL稳定失败并报告与游戏日志相同的Missing hero audio。改为HeroSound(string AssetFile)，基类File仍为独立播放ID，内嵌资源只用AssetFile。语音轮换、原音量、67文件及99牌效不变，不修改游戏音量/本体/其他Mod。测试仅替换Godot SimplifyPath（平面ID恒等）及LoadFromBuffer的原生边界，保留真实ModSound构造与资源读取；不宣称无头测试实际解码或出声。首次夹具发现LoadFromBuffer重载歧义，指定byte[]；其后构造触及Godot原生SimplifyPath，无头缺少引擎导致进程退出，补齐上述仅测试替代后，旧包准确复现资源缺失。没有用绕过资源读取的模拟掩盖错误。

Build-General.ps1及SmokeTests Release构建零警告零错误，1129语音项（新增67文件各验证原始数据到解码入口及播放ID，共134项）和全部既有回归通过；verify_character_assets.py通过55资源路径/两文件包。再次以.work/KingdomGeneral-before-voice-loader-fix.dll跑相同新测试，退出1、报Missing hero audio: kingdomgeneral_hero_Gerald.ogg，新DLL相同命令退出0。原作声音来源--check仍通过；未加运行时临时诊断日志，实际听感仍待用户再次反馈。

确认游戏进程已退出，hero-voice-rotation-baseline.py after通过后Remove及cleanup，0.13.5失败包已删除且原6本体/8其他Mod哈希及完整集合一致。独立hero-voice-loader-fix-baseline.py before、Install、after通过，0.13.6仅两文件与receipt哈希一致；receipt=installed-awaiting-user-test。测试退出后按新receipt Remove与独立cleanup核验。同步三个文档原条目及JSON/CSV状态，保存本地修复提交，不创建0.13.5/0.13.6验收标签。

用户验收与保存：用户反馈“没有问题，保存版本，更新文档”。Get-Process确认游戏退出；hero-voice-loader-fix-baseline.py after通过本轮两文件归属/哈希，Deploy-General.ps1 -Mode Remove及cleanup成功。receipt=removed、mods/KingdomGeneral不存在，game-hero-voice-loader-fix-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致。源码与artifacts包保留，三文档原条目及正式JSON/CSV同步验收状态；只执行导出、卡牌/对白一致性和Git差异核验，不改逻辑、不重复构建或机制回归、不重新部署。保存本地验收记录提交并创建附注标签v0.13.6，实现提交98e58ee；0.13.5为失败版本、不补标签。验收范围按本轮用户语音正常反馈记录，不扩大为逐英雄逐句、全部联机或完整战斗读档。

### 0.13.5英雄获得与驻场重打语音

用户确认本场保留进度：切走切回选中语音，重打继续轮换，下一战从第一句开始。采用原生GeneralHeroPower.AfterApplied播选中，GeneralHeroCard首次序列且已有同名Power时播轮换；语音展示进度通过ConditionalWeakTable弱附着PlayerCombatState，各玩家/具名英雄分别计数，英雄全部离场也不丢失，新PlayerCombatState自然重置。无新增隐藏Power、不占玩法状态、无随机流消费、不修改存档格式；完整战斗读档的语音进度恢复不在本轮保证范围。

扩展原有只读提取脚本，保留原Lua/plist组的槽位顺序及重复位置、每用途gain、文件/配置哈希；17组69位置去重为67Ogg，1665587字节，无转码。四代三个英雄沿用taunt首句代选中，天十原随机组5位置含3次同句，按用户顺序播放需求依原表循环。来源验证--check通过。模型/牌效/卡牌描述不变；正式JSON增加每英雄轮换资源/规则，CSV和总览原条目同步。

实际执行Build-General.ps1、SmokeTests Release构建与完整无头回归，零警告零错误；995语音项覆盖18牌×基础/升级×手动/自动出牌、实际AfterApplied后选择语音、同次回放去重、不同副本共享、组内循环、换回继续、新回合保留、全英雄移除后继续、双英雄/先古别名/两玩家分别计数、新PlayerCombatState重置、无头不分配播放器及原音量。初次测试夹具因连续抽牌填满手牌而缺少combat_messages表失败，调整每次出牌前把已抽牌移入弃牌堆后通过；未改实际牌效或跳过抽牌命令。

确认游戏已退出；新建hero-voice-rotation-baseline.py before，Deploy-General.ps1 -Mode Install及after均通过，独立game-hero-voice-rotation-before/after.json核验6本体/8其他Mod SHA256及完整集合一致，仅本Mod两文件与receipt哈希一致。receipt=installed-awaiting-user-test，实际原生音频播放仍待用户试听；用户退出后after核验→Remove→cleanup。保存本地实现提交，不创建0.13.5验收标签，最近验收仍v0.13.4。

以下为各版本当时的执行记录，保留原始验证范围；旧版“待实现/待测试”不代表当前缺口。当前状态统一见本文第1—11节。

### 0.13.4人体蜂房回合结束修复

文档维护补充：用户指出三个入口正文仍有过期内容，本次依据当前代码、正式数据及v0.13.4/a66e5ce核对后，重整AGENTS为当前规则入口、更新本文第1—11节、直接修正总览原机制/实现/待办章节并移除重复修订流水。卡牌逐牌内容和源码不变；不构建、不部署、不创建新验收标签。实际执行generate_card_catalog.py --check（99牌/99已实现）、sync_dialogue_catalog.py --check（21段57句）、三文档UTF-8/66个本地链接及正式卡牌/兵种生成段与HEAD完全一致检查、99牌/10法术/版本/receipt/目录状态核验、git diff --check，均通过。仅三个Markdown文件变化，保存独立本地文档提交，游戏标签仍为v0.13.4。

用户报告士兵攻击带人体蜂房的敌人后回合结束卡住，随后明确要求士兵不要加入状态牌。最终规则为GeneralSoldier攻击不触发PersonalHivePower塞牌，正常伤害与回合继续结算；将军本人及原版奥斯提保留原版规则。总览士兵章节、正式JSON和开发入口直接更新原条目，卡牌数值/正文/CSV不变。此规则覆盖命令、自然回合末、多段、群攻及队友士兵，仅针对人体蜂房，不增加全部负面状态免疫。

godot.log实际3515—3533行记录PersonalHivePower.AfterDamageReceived→CardPileCmd.AddGeneratedCardToCombat/AddGeneratedCardsToCombat空引用，经GeneralSoldierCmd.Attack、GeneralSoldier.BeforeSideTurnEnd、Hook.BeforeSideTurnEnd传播至EndPlayerTurnPhaseOneInternal和回合循环。先新增最小SoldierHiveChecks，用真实民兵回合末攻击与原生蜂房1层，运行SmokeTests退出1、在同一AddGeneratedCardsToCombat栈失败。按diagnosing-bugs比较状态牌缺Owner、战斗提前清理、生成牌预览等待三种原因；现装sts2.dll原生PersonalHivePower只将Osty映射到PetOwner.Creature，再以dealer.Player创建Dazed。GeneralSoldier是Monster/Pet，Player为空，生成牌没有所属玩家；并非存活敌人主动跳过行动。

GeneralCombatPatches.SoldierIgnoresPersonalHive前缀仅对GeneralSoldier跳过PersonalHivePower.AfterDamageReceived，返回Task.CompletedTask让原生伤害流程安全await。其他生物执行原方法；实际伤害命令的dealer、PetOwner不变，荆棘仍反给士兵，电云等将军直接攻击被动不改变。没有复制原生生成实现、改全局Player getter、吞异常或替换回合循环；原0.13.3格挡归属补丁保持。

SoldierHiveChecks共112项：八兵种×蜂房1/2层×命令/自然回合末，检查无新增卡、原伤害/段数及真实PetOwner/Player；圣骑士单体和群体圣击、蛮族溅射、蜂房＋荆棘非致死/士兵先被反伤击倒、完全格挡/Unpowered无塞牌、电云不因士兵攻击获金币、队友双方均不新增卡、原版奥斯提及玩家仍正常获得Dazed。额外使用真实RunState/CombatState与Hook.BeforeSideTurnEnd，确认士兵造成2伤害且抽牌堆未新增卡，再按原生回合初始化顺序执行Hook和两只GeneralOverseer.TakeTurn；32攻击伤害扣民兵6生命后玩家为49，两敌人均实际行动。省略横幅、界面等待和网络展示，不声称启动完整原生主循环或双端联机。

Build-General.ps1与SmokeTests Release零警告零错误；112蜂房、89反伤及全部既有回归通过，nativeRenderingTested=false。修复前DLL只留.work/KingdomGeneral-before-personal-hive.dll用于同夹具对照，不纳入Git/发布；无临时运行时诊断日志。版本清单/日志升0.13.4，头像语音保留，最近验收仍v0.13.0。

进程检查游戏已退出；旧0.13.3先soldier-retaliation-baseline.py after核验，再Deploy-General.ps1 -Mode Remove及cleanup，6本体/8其他Mod SHA256与完整集合一致、receipt=removed、目标目录不存在。旧0.13.1—0.13.3未获明确验收，不补标签。独立personal-hive-baseline.py before、Deploy-General.ps1 -Mode Install、after均通过；新game-personal-hive-before/after.json确认6本体/8其他Mod SHA256及完整集合一致，仅本Mod两文件且与receipt哈希一致，receipt=installed-awaiting-user-test。设计导出99牌/9兵种、卡牌/对白目录一致，verify_character_assets.py通过55资源路径/2文件包，git diff --check通过。保存本地待复测实现提交，不创建v0.13.4验收标签；用户退出后按当前receipt Remove及personal-hive-baseline.py cleanup。

用户验收与保存：用户反馈“没有问题，保存版本”。Get-Process确认无SlayTheSpire2；personal-hive-baseline.py after通过本轮已安装两文件归属/哈希，再执行Deploy-General.ps1 -Mode Remove及personal-hive-baseline.py cleanup。仅删除receipt记录的DLL/清单与空目录，receipt=removed、目标目录不存在；game-personal-hive-cleanup.json与原before的6本体/8其他Mod SHA256及完整集合一致。源码和artifacts包保留。直接同步总览士兵规则、正式JSON实现状态、AGENTS和本开发文档；只执行设计导出、卡牌/对白一致性和Git差异检查，未改逻辑、未重复机制测试。保存验收记录提交并创建附注标签v0.13.4，实现提交为84413c8。验收依据为用户本轮反馈，范围为人体蜂房修复，不补建旧版本标签或扩大为所有音频/美术/联机/读档专项。下一目标待用户指定。

### 0.13.3士兵荆棘反伤修复

用户报告士兵攻击荆棘敌人时反伤伤及将军。按diagnosing-bugs技能先建立实际GeneralSoldierCmd.Attack→原生ThornsPower→CreatureCmd.Damage回归；无主人格挡的首次最小测试通过，说明并非所有宠物反伤都扣错生命。加入将军5格挡后稳定复现：3荆棘后将军75生命/2格挡、民兵6生命；期望75/5、民兵3。先后考虑主人格挡共享、攻击者来源、代挡转移三种可证伪原因，再核对当前sts2.dll的ThornsPower与CreatureCmd.Damage实际实现：前者直接伤害dealer，士兵攻击也已用士兵作dealer；后者originalTarget.PetOwner?.Creature ?? originalTarget用于DamageBlockInternal，因此共享主人的格挡，而HP目标仍是士兵。症状精确为主人格挡被扣，未伪称最小测试观察到主人失血。

新增GeneralSoldierDamagePatches，使用真实AsyncStateMachineAttribute找到7参数Damage异步体MoveNext，Transpiler只替换唯一get_PetOwner格挡查询，为GeneralSoldier返回null以走原始目标自身格挡分支；其他生物返回原PetOwner。保留标签/异常块、不改原生伤害/击杀/回调主体、不临时移除PetOwner、不加静态战斗队列。将军受到敌方攻击仍先扣本人格挡后执行既有代挡钩子；奥斯蒂和其他宠物维持原版。当前原生体若不再恰有一个查询会明确失败，避免版本变化后错配。士兵归属、知识倍率及多人所有权不变。

新增SoldierRetaliationChecks 89项：八兵种×自身0/2/6格挡，主人生命与5格挡保持，自己的格挡/生命逐段扣除，原攻击数值不变；后排士兵自负反伤、致死移出Pets且无溢出将军/另一士兵、咏剑士致死停止第二段；真实回合末圣骑士单体与群体神圣打击、蛮族溅射、知识与月铸剑刃、实际团队精神OnPlay、将军本人的荆棘、原生奥斯蒂与死灵法师队友士兵共存均通过。首次夹具使用不存在的GeneralTeamSpirit名称，按稳定ID GENERAL_RALLY改为真实GeneralRally后编译通过，未改牌效。全部既有回归保持通过：99模型/198描述/99升级、16流血/40法术/22回合流程/50先古/100多人/233英雄/306语音/134头像/44基础塔/37显示/158IV/121塔反馈/284单人/418对白/135遗物/30反馈/145药水/9目录/115专属池/133事件。nativeRenderingTested=false，不冒称原生画面已复测。

修复前DLL只存.work/KingdomGeneral-before-soldier-retaliation.dll；以同一89项夹具运行dotnet run --no-build --project tests/KingdomGeneral.SmokeTests -c Release -- .work/KingdomGeneral-before-soldier-retaliation.dll "D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64" D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib退出1，首例准确报告General HP/block=75/2；新DLL相同夹具退出0。实际构建与SmokeTests Release零警告零错误，未添加运行时诊断日志。仅用于核查的全程序集IL临时文件已删除，反编译代码未提交。

进程检查无SlayTheSpire2，旧0.13.2按hero-selection-audio-baseline.py after→Deploy-General.ps1 -Mode Remove→cleanup完成；6本体/8其他Mod SHA256及完整集合一致，receipt=removed、目标目录不存在。0.13.2及0.13.1卡图未收到用户验收反馈，不补建标签。版本清单/日志升0.13.3，正式JSON仅更新实现状态与集中士兵受伤规则，卡牌数值、费用、正文不变。三个入口直接同步；独立soldier-retaliation-baseline.py before、Deploy-General.ps1 -Mode Install及after通过，新game-soldier-retaliation-before/after.json核验6本体/8其他Mod SHA256及完整集合一致，仅本Mod DLL/清单且与receipt哈希相同，receipt=installed-awaiting-user-test。verify_character_assets.py通过55资源路径/2文件包，extract_hero_selection_audio.py --check通过17原音频；git diff --check通过。保存本地待复测提交，不提前创建v0.13.3验收标签。下一步用户复测、退出后按receipt Remove和独立cleanup。最近验收仍v0.13.0。

### 0.13.2英雄牌出牌语音

用户授权打出英雄牌时播放原作选中英雄语音。实际核对现装BaseLib3.4.7 ModSound/ModAudio、Godot AudioStreamOggVorbis.LoadFromBuffer及原生CardPlay.IsFirstInSeries；使用BaseLib SFX音量和播放对象生命周期，不改原版音频管理器。GeneralHeroCard.OnPlay在有效战斗/存活持有者判定后、首次序列开始时调用GeneralHeroAudio，技能/攻击均覆盖，英雄被动不播放。资源缓存只保存音频对象与静态来源，不保存玩家/战斗计数；原生PlayIndex处理重放去重。无头/非交互/战斗结束不申请原生播放器，音频失败仅警告、不终止牌效。

scripts/extract_hero_selection_audio.py只读本机Steam文件，以已有LuaJIT静态解析器读取1/2/3/5代sounds配置，一代天十在extra.lua；四代读取units_settings.plist和sounds.plist，不执行游戏Lua。17段Ogg直接复制无转码，共440833字节，14段显式Select；四代阿斯拉/艾斯酷特/电云为对应taunt轮换组首句，记录区别，不伪称找到独立Select事件。sources.json保留游戏代数、原文件/事件/配置路径及SHA256、原gain、声道/采样率/时长。--check验证原文件一致、连续Ogg页/序号/串号、Vorbis标识及有限时长；不把文件结构检查当作Godot实际解码/试听。17音频及清单嵌入DLL，包仍两文件。先古杰拉尔德复用普通版。

HeroAudioChecks共306项通过：17资源及来源/哈希/音量/时长，18牌基础/升级×手动/自动/序列重放共108次实际OnPlay，正确英雄与仅首段请求，死亡持有者不播，无头不创建播放器。初次测试直接引用新夹具造成依赖解析过早、修为既有反射入口；随后发现测试未将牌放入原生PlayPile，补齐真实出牌前置后通过，运行时代码未因此改判定。Release构建零警告零错误；SmokeTests的99模型/198描述/99升级颜色、134头像、233英雄及全部既有回归通过，nativeRenderingTested=false，未声称助手已试听。正式18条selection_audio_source/selection_audio_status与CSV、总览英雄机制/音频清单及开发入口直接同步；牌效不变，无验收标签。

旧0.13.1进程检查已退出，hero-card-portraits-baseline.py after、Deploy-General.ps1 -Mode Remove、cleanup通过；6本体/8其他Mod SHA256及完整集合一致，receipt=removed、目标目录不存在。旧版未收到用户验收反馈，不补v0.13.1标签。0.13.2使用独立hero-selection-audio-baseline.py及game-hero-selection-audio-*.json。实际before、Deploy-General.ps1 -Mode Install、after通过；仅本Mod两文件，6本体/8其他Mod哈希及完整集合一致，receipt=installed-awaiting-user-test。额外执行extract_hero_selection_audio.py --check、generate_card_catalog.py --check、verify_character_assets.py，通过17原音频/99卡目录/55资源路径/2文件包；git diff --check通过。保存本地待复测实现提交，不创建v0.13.2验收标签。等待用户复测实际语音/音量与卡图，退出后按receipt Remove及独立cleanup。

### 0.13.1英雄卡头像接入

用户在确认设计后授权先替换英雄卡图。核对现装sts2.dll SHA256=0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9，ILSpy读取BaseLib CustomCardPortrait/CustomCardPortraitPath/CustomCardPortraitPngPath实际入口及原生NCard.UpdatePortrait，并只读PCK中的card.tscn：普通Portrait已用KeepAspectCentered，AncientPortrait默认Scale。GeneralHeroCard.CustomPortrait返回既有GeneralHeroPortraits.GetPortrait缓存，不重裁切/生成头像、不新增PCK；先古英雄Postfix补等比居中，弱引用保存节点原StretchMode，复用为其他牌时恢复，不改变其他牌的初始布局。

扩展HeroPortraitChecks，走现装BaseLib真实卡图Patch和CardModel.Portrait getter，覆盖18牌基础/升级与Buff同一纹理、先古Gerald同源、非英雄不提供头像、原生NCard布局挂载；总134项通过，使用无纹理身份替身，nativeRenderingTested=false。直接执行Build-General.ps1：99牌/21对白57句目录一致，Release零警告零错误，部署包仍仅DLL/清单。首次误用Windows PowerShell 5读取无BOM脚本出现编码解析错误，改用当前PowerShell执行原脚本后通过，未改构建脚本。SmokeTests Release通过：198描述/99升级着色/8原版词条、16流血/40法术/22回合流程/50先古/100多人/233英雄/44基础塔/37士兵显示/158IV/121塔反馈/284单人/418对白/135遗物/30反馈/145药水/9药水目录/115专属池/133事件。verify_character_assets.py通过55资源路径、2文件包及介绍/事件正文一致。

正式18条artwork_status更新为已接入待游戏复测，卡牌效果/其他81张卡图不变；同步CSV、总览原条目与三个入口，版本0.13.1仅待测实现，不提前标记验收。独立部署基线使用.work/hero-card-portraits-baseline.py及game-hero-card-portraits-*.json；进程检查无SlayTheSpire2，before与原0.13.0清理快照一致，Deploy-General.ps1 -Mode Install成功，after核验6本体/8其他Mod哈希及集合一致、本Mod两文件与receipt哈希一致，receipt=installed-awaiting-user-test。测试退出后Remove/cleanup，最近验收仍v0.13.0。保存本地待复测实现提交，不创建新验收标签。

### 英雄牌卡图选材

用户要求先设计卡牌图片，并明确所有英雄牌使用与Buff一致的原作英雄头像。应用brainstorming梳理已给定的选材，不增加替代风格或重复确认；按本轮设计范围，仅更新正式设计与清单。读取GeneralHeroCard、18个具体英雄模型及GeneralHeroPortraits，核对Hero枚举到PNG的映射：17普通英雄各一图，GeraldBeyond复用Gerald，合计18牌/17图。

在正式cards的18个条目记录artwork_source与artwork_status，基础/升级一致；直接更新总览卡图清单及英雄机制原章节、AGENTS和本文状态与下一步，再运行export_design_cards.py同步CSV和正式牌表。导出99牌/9兵种通过，generate_card_catalog.py --check确认99实装/0新增文件；内联Python检查18映射/17真实PNG、CSV99行/18映射、两版杰拉尔德同源，去除新增美术字段后JSON与本轮起点完全一致。三个入口UTF-8、git diff --check与临时目录仍不存在检查通过。当前卡牌加载仍使用Beta占位，设计确认不写成已显示；其他81张牌仍待选材。未改牌效、C#、本地化、构建包或版本号，不部署、不创建新验收标签，最近验收仍v0.13.0。

### 美术素材缺口统计

用户要求先统计缺少哪些美术，本轮仅审计现有源码/资源路由。读取GeneralCard、General/GeneralCardPool、GeneralSoldier、GeneralEventMonster、遗物/药水/事件基类、全部Power及GeneralHeroPortraits；核查BaseLib的CustomCharacterModel/PlaceholderCharacterModel资源接口。正式Assets仅17个英雄PNG及来源映射，不据此把英雄卡插画也视为完成。未逐项提取或筛选王国保卫战士兵/塔/敌人/物品图集。

结果：99种卡牌全部缺正式插画（97Beta、2铁甲）；将军17视觉接口均借用铁甲；8种士兵借用缩小铁甲、3事件敌人借用染色TwigSlimeS；6遗物/3药水各三个显示位置均缺失占位、2事件主图占位。扫描确认48个具体Power，18英雄Power经纹理路由使用17头像，GeneralFateSpentPower隐藏，剩余29可见模型待补图；四塔模型另有12种IV分支用途，因此41个显示用途，解锁复用后可按37个主题准备。只计当前启用8兵种，未启用黑暗骑士不混入；原生通用状态图标、血条/意图/跳字不算缺口。特效与5个将军声音接口/对白配音另列可后置，不设置未经核实的尺寸、帧数或总文件数。

清单写入总览固定“美术素材清单”，更新阅读导航及AGENTS/本文当前状态、约定和下一步。执行rg资源引用搜索、Get-Content源码/接口读取、python -内联数量/路径校验：99模型与2个卡图覆盖、48Power/18英雄/1隐藏、17PNG、17角色接口、8士兵/3敌人/6遗物/3药水/2事件均对应，清单15个本地链接及三个文档UTF-8检查通过。内联统计最初未兼容C#主构造器与辅助意图类，修正筛选后通过，不涉及运行时修复。git diff --check通过；部署receipt仍removed、目标目录不存在。不改正式牌表/CSV、C#、本地化、版本号或构建包；不重复机制测试、不部署、不创建新验收标签，最近验收仍v0.13.0。

### 2026-10-04：建立开发文档

- 用户澄清将军为玩家指挥官，已记录为固定角色定位。
- 检查初始工作目录：空目录；`git rev-parse --show-toplevel` 报告不是 Git 仓库。
- `dotnet --list-sdks` 输出 `9.0.316 [C:\Program Files\dotnet\sdk]`。
- 查阅 Alchyr 角色模板、环境搭建、Modding Basics 和 BaseLib 自定义角色文档。
- 新增 `AGENTS.md` 与本文，记录候选方向、开发顺序与验证规范。
- 文档检查通过：两个文件均存在，UTF-8 内容无替换字符，开发入口的本地链接目标存在，无未填写的占位标记；已复核需求、草案与环境事实的区分。
- 本轮交付为文档；未创建或执行 Mod 代码，未安装依赖，未进行游戏内测试。

### 2026-10-04：第一轮角色机制讨论

- 用户要求开始角色设计，参考两款游戏提出独特机制。
- 查阅 Ironhide 原版游戏介绍及回顾初代塔系的官方说明、Mega Crit 的 Regent 与 Necrobinder 官方角色介绍。
- 新增第一轮机制草案，比较三种玩法方向，重点讨论塔阵、分支专精、军令和援军协同。
- 对原作信息与原创改编分别标注来源；示例容量、费用和数值为讨论用假设，未进行平衡验证。
- 用户回复希望英雄、法术、防御塔同时作为核心，并加入原作梗卡；已按该初步方向调整草案，未新增游戏逻辑。
- 文档检查通过：三份文件 UTF-8 内容正常，本地 Markdown 链接均有目标；已复核草案标记，并同步主文档与入口的阶段描述。
- 补查初代、Origins、Frontiers 与 Alliance 的官方资料，确认取材依据。
- 用户明确英雄以对应名字的 Power 表达，同时只能一个，英雄牌用于切换；已同步草案，撤下此前的英雄实体与支援形式选择。

### 2026-10-04：防御塔参考提案

- 用户请开发助手构思防御塔机制供参考，未指定最终形式。
- 新增防御塔方案文档，比较塔 Power 与建设等级、独立塔位、短期工事三种玩法。
- 推荐讨论有限塔种、同名建设升级与出牌触发，列出英雄和法术配合、升级后仍需出牌的体验及边界问题。
- 主文档与三大核心草案同步该建议；未增加已选定的塔规则或编写游戏代码。
- 文档检查通过：修改与新增文件 UTF-8 内容正常，本地 Markdown 链接目标存在；方案与数值均标注为未选定建议。

### 2026-10-04：四级成长与初始塔位调整

- 用户认可推荐方向，并提出塔应有四个等级、“塔位也应该是四种开始”。
- 将塔成长统一改为 I—IV，记录为用户决定；四级效果和专精分支仍为设计建议。
- 用户回答明确为四个固定塔位：箭塔、兵营、法师塔、炮塔各一个；已撤下暂定容量与分配疑问，记录为 D-008。
- 同步开发入口、主文档与两份设计材料；未编写或测试游戏代码。

### 2026-10-04：四级塔具名牌切换

- 用户进一步指定 I—III 级“都一样”，四级只能一座，通过不同四级塔的卡牌切换对应 Buff。
- 同步 IV 级的卡牌与 Buff 表达，撤下基础牌自动进入 IV 专精选择的默认流程及未确认的基础级递增数值。
- 用户已澄清每塔位各一座 IV 级塔，同塔系互换、不同塔系共存，记录为 D-010。
- 用户进一步明确同系分支共用 I—III 基础塔，效果可以逐级增强，到 IV 才区分具体塔型，记录为 D-011；四级前置和具体效果仍待细化。
- 未编写游戏代码。

### 2026-10-04：法术参考提案

- 用户要求接下来设计法术，记录为 D-012；没有将此前候选冷却规则升格为已确认需求。
- 用 `Get-Content -LiteralPath ... -Raw -Encoding UTF8` 阅读开发入口、开发文档和现有机制草案，复核英雄与防御塔约束。
- 用网页工具阅读 Ironhide 初代、Origins、Vengeance 官方介绍；以初代的火焰与援军主题作为取材依据，不把中文工作名与原创卡牌效果写成官方规则。
- 新增法术方案文档，比较冷却、蓄能、常驻装备三个方向；提供冷却循环、配合与三张测试卡牌示例。
- 同步主文档、三大核心草案与开发入口。用户随后选择冷却型法术牌，记录为 D-013；继续讨论恢复位置。
- 用户指定冷却结束回到抽牌堆，记录为 D-014；撤下回手牌与回弃牌堆作为当前方向的建议。随机插入及回合计时仍为未确认建议。
- 文档检查通过：PowerShell 严格 UTF-8 解码及本地 Markdown 链接检查退出码为 0，五份文档内容正常、链接目标存在；复核了建议与已确认规则的区分。
- 没有创建代码、项目、资源或安装包，没有运行编译与游戏内测试。

### 2026-10-04：确认法术基础规则

- 用户回复“没有问题”，接受上一轮呈现的法术基础方案，记录为 D-015。
- 将法术词条、本人回合开始计时、正常抽牌前恢复、随机插入抽牌堆与副本独立规则同步为已确认；英雄切换和塔升级不重置冷却。
- 保留三张示例牌为初版测试草案。冷却缩减下限等只在文档中提出、未在上一轮方案里呈现的细则仍待讨论。
- 用 `Get-Content -LiteralPath ... -Raw -Encoding UTF8` 阅读四份受影响文档，再同步开发入口、主文档与两份机制材料。
- 文档检查通过：PowerShell 严格 UTF-8 解码、本地链接及法术确认状态检查退出码为 0；五份文档内容正常，未保留计时与随机插入仍待确认的旧描述。
- 本轮只更新文档，没有创建或测试 Mod 代码。

### 2026-10-04：第一批卡池设计与严格原版统计

- 用户要求卡牌数量、稀有度分布和牌型严格参照原版，随后选定故障机器人为基准，记录为D-016、D-017。
- 阅读开发文档和相关机制草案；网页调研用于定位资料，正式数量以本机原版程序集为依据。
- 从Steam注册表定位D:\steam，读取libraryfolders、对应appmanifest与游戏release_info；确认游戏版本v0.111.0、public-beta、Build24724944。只将版本、Build和分支作为设计数据。
- 现有ILSpy首次因缺少.NET8退出1；进程级设置DOTNET_ROLL_FORWARD=Major后，工具版本、类型枚举与反编译均成功，没有安装依赖。
- 在`.work/card-audit-v0.111.0`保存临时本机反编译文本与统计/草案生成脚本，供复核使用，不作为Mod实现或发布内容。
- 原版统计第一次因全限定类型名漏计一项而失败；定向核对故障机器人池后修正解析，五个原版角色的声明、提取和去重数量一致，脚本退出0。
- 统计结果：五个角色单人常规均为20普通、35罕见、25稀有；各有5张多人专属。故障机器人完整池另含4种Basic和2种Ancient，合计91种。
- 新增版本化统计CSV、JSON与说明，以及完整91种将军卡牌的CSV、JSON、效果清单与共享规则草案。
- 设计数据逐格对齐故障机器人，单人80和完整91均匹配；91个ID和名字无重复，起始牌组10张，法术均有正冷却且未与消耗冲突，基础及升级费用非负。执行`python .work/card-audit-v0.111.0/build_general_card_draft.py`成功退出0。
- 最终文档与数据检查退出0：454条原版元数据、91张设计牌、CSV/JSON/清单一致；各名额逐项对应原版稀有度/牌型/多人约束；所有Markdown严格UTF-8和本地链接通过。验证范围是数量、设计数据与文档，不是游戏机制或平衡。
- 所有卡牌效果与共享新增规则为建议，尚无C# Mod项目、游戏卡牌实现、构建、打包或游戏内验证。

### 2026-10-04：四级塔上限修订与反编译源码准备

- 用户提供`C:\Users\Lenovo\Desktop\sts2mod\sts2.beta`，要求阅读以准备编码，并把所有四级塔能力牌改为升级1级、不可叠加Power解锁IV上限、到IV时更换具名Buff，记录D-018。
- 先同步主文档与共享规则，再调整八张IV塔能力牌；同系分支I—III不提前生效，上限按塔系管理，默认III。结算先选分支/解锁再升级；空位建I、IV重打与次数保留等补充细则仍标为建议。
- 更新卡牌生成输入，执行`python .work/card-audit-v0.111.0/build_general_card_draft.py`退出0，重新导出JSON、CSV和完整清单。保持全部ID、费用、稀有度、牌型及数量；单人80和完整91逐格匹配故障机器人。
- 使用`rg --files`、`rg -n`、`Get-Content -Encoding UTF8`只读阅读卡牌、Power、命令、Hook、战斗、玩家、牌堆和保存/同步相关源码；没有修改外部反编译工程或游戏。
- 再次读取游戏release_info，使用现有ILSpy定向反编译14个目标类型到`.work/source-readiness`，没有安装依赖。Python导出文件及程序集哈希、14类文本比对和3个方法体比对，退出0。
- 提供源码完整版本未知，与现装v0.111.0的卡牌和战斗控制流程存在差异。记录局部一致性，不将样本核对当作整体兼容证明；新增[源码准备记录](reference/2026-10-04-source-readiness.md)和[核对数据](reference/2026-10-04-source-audit.json)。
- 核实BeforeHandDraw在正常抽牌前、AfterPlayerTurnStart在后；随机插入可沿用CardPileCmd.Add；Single不应被当作自动固定Amount的保证，解锁须检查存在并保持幂等。原版没有冷却牌堆，私有Power数据也不能默认保存/同步。
- 最终执行Python文档/数据检查退出0：9份Markdown严格UTF-8、56个本地链接有效；91张牌的JSON/CSV/清单一致，八张IV能力牌全部具有上限解锁、一级升级和到IV生效文字；14个源码样本非空，6类文本及3个方法体匹配统计复核通过。
- 本轮范围是设计、文档数据与源码阅读，没有C# Mod实现、编译、打包或游戏内测试。

### 2026-10-04：基础牌修改与固定设计总览

- 用户指定建设阵地基础获得4格挡，升级改0费；杰拉尔德爵士1费、8/10格挡，切换英雄并提供反射被动，记录D-019。
- 阅读提供源码`Reflect.cs`、`ReflectPower.cs`、`DamageResult.cs`，发现倒映使用BlockedDamage。向用户明确区别后，用户选择按格挡挡住的伤害反射，记录D-020；不套用倒映的回合递减，英雄在场时持续生效。
- 根据用户要求建立固定名称`docs/将军角色设计总览.md`，集中角色定位、起始配置、英雄/塔/法术、共享规则、全部91种卡牌和待决定项。更新开发入口，记录D-021；带日期的原方案/卡牌数据作为历史快照保留，本轮未继续修改它们。
- 当前数据迁移到`docs/design/general-cards.json`与CSV，只修改GENERAL_ESTABLISH_LINE和GENERAL_GERALD两条卡牌记录。费用、英雄数值和被动分别同步；其他89张牌、稳定ID、起始牌组数量和原版稀有度/牌型分布不变。
- 新增文档导出脚本`python scripts/export_design_cards.py`，执行退出0；它读取当前JSON并同步总览卡牌段及CSV，不是Mod游戏代码。
- 最终Python文档/数据检查退出0：只有2条卡牌变化；总览恰有91个卡牌条目，JSON/CSV/正文一致；建设阵地1→0费且两版4格挡，杰拉尔德两版1费、8→10格挡且均按格挡抵消量反射；10份Markdown严格UTF-8和62个本地链接有效。
- 没有进行Mod编译、资源打包或游戏内测试。后续继续在固定总览中修改卡牌，并在每轮回复复述最新效果供用户核对。

### 2026-10-04：固定文档维护约定

- 用户要求以后Mod文档统一写入现有总览，并同步更新AGENTS与设计文档，记录D-022。
- 已在AGENTS、总览及本文持续工作流程写入约定；没有新增分散文档，也没有改变任何机制或卡牌数据。
- 执行Python文档检查退出0：3份修改文档严格UTF-8解码通过、22个本地链接有效，总览仍包含91个卡牌条目；本轮只做文档验证。

### 2026-10-04：动脉打击、流血与六代本机取材

- 用户要求军刀突击改为动脉打击、1费、8/11伤害、3/4流血，并要求更多名字与效果共同对应本机王国保卫战1—6代；用户提示游戏位于Steam，随后明确流血直接扣生命、忽略格挡，记录D-023—D-025。先同步决策与总览机制，再调整当前数据。
- 只读查看Steam安装与游戏目录，在`D:\steam\steamapps\common`找到六代。用Python zipfile读取一、二、三、五、六代EXE附带归档，四代读取独立Localization文本；没有启动游戏、执行Lua或改动外部文件。完整原作语言表仅作`.work`研究材料。
- 首次按UTF-8读取Lua资源失败，识别为LuaJIT字节码后查阅官方lj_bcdump.h/lj_bcread.c，改用安全字面量解析。四代文本存在嵌入引号，调整逐项读取后成功。执行`python .work/kingdom-rush-reference/read_localization.py`退出0，六代中英文表均读取；具体入口与中文条目数记录于总览取材章节。
- 对照本地名称与真正的效果描述，区别NAME/TITLE、分等级DESCRIPTION与纯风味文本；六代数值占位符不当作已知数值。保留稳定ID，用来源与明确的回合制牌效展示对应，未增加新卡池名额或新的燃烧、道路、眩晕、金币资源系统。
- 执行`python .work/kingdom-rush-reference/align_cards.py`：首次匹配到同名提示键TIP_11而缺少机制说明，检查在写入数据前中止；调整为优先POWER/TOWER/UPGRADE等实际技能键后退出0。共更新52张记录、49张改名，四张基础与所有英雄保持原效果，所有费用/稀有度/牌型/ID/关键词/冷却不变。八张IV塔保留解锁上限＋升级一级＋到IV激活模板，仅调整译名和分支效果。
- 流血回合归属、暂不衰减及≥10层每次结算触发易伤只作为总览中的待审阅建议，不写成用户决定；其他原作对应数值同样仍为草案。
- 扩展`scripts/export_design_cards.py`，为每张牌展示“原作对应”，执行`python scripts/export_design_cards.py`退出0：当前JSON同步到固定总览卡牌段和CSV，单人80/完整91的每个池×稀有度×牌型仍对齐故障机器人。没有运行日期版本生成器或修改历史快照。
- 执行`python .work/kingdom-rush-reference/validate_alignment.py`退出0：91个卡牌正文/JSON/CSV条目一致；52张变化/49个名称、八个IV模板、11张法术、六代本地名称及效果键验证通过；基础与英雄数据和全部稳定元数据保持；10份Markdown严格UTF-8及62个本地链接通过。同步AGENTS、总览与本文的当前状态、待办、来源和修改记录。
- 本轮仅为本地资料核对、设计文档与导出数据更新，没有C# Mod实现、编译、安装包或游戏内测试；文档检查不能证明数值平衡或实际可玩。

### 2026-10-05：灼伤与两张火焰牌

- 用户要求新增灼伤服务于熔炉爆裂和天降火雨，记录D-026。阅读brainstorming技能、AGENTS、当前开发入口、总览与两条卡牌数据；仍属设计阶段，没有创建实现项目。
- 复核已有本地语言表：二代`TOWER_DWAARP_BLAST_DESCRIPTION`为持续灼烧；一代`UPGRADE_RAINUPSCORCHEDEARTH_DESCRIPTION`为陨石点燃地面。对应事实已写入总览，不重新下载或修改游戏资源。
- 提出减半、减1、固定两回合三种设计并给出可审阅的具体牌面。用户选择持续2个敌方回合、层数不衰减，记录D-027；进一步选择再次施加叠加层数并整体刷新为2回合，记录D-028。撤下减半/独立批次计时作为当前方案，明确补充结算边界与数值仍为草案。
- 天降火雨草案改为2费、14/18范围伤害、4/6灼伤、冷却2；熔炉爆裂草案改为2费、10/14范围伤害、4/6灼伤，有炮塔额外施加2层。用一次性Python设计数据编辑同步两条记录，保存先前数据到`.work/burn-design-before.json`用于核对；不改其他89张牌、卡池名额或稳定元数据。
- 执行`python scripts/export_design_cards.py`同步当前总览卡牌段与CSV，退出0；收到刷新时间回复后更新确认状态，再执行导出退出0。总览集中记录灼伤、两牌数值、来源、例子和待办，AGENTS及本文同步规则与下一步，没有新增分散设计文档。
- 执行一次性Python文档/数据检查退出0：仅两条卡牌记录变化，91条JSON/CSV/总览内容一致，所有ID、名称、费用、牌型、稀有度、关键词、目标、冷却均保留；11张法术，原版名额核对通过；10份Markdown严格UTF-8及62个本地链接有效，三份入口文档同步两回合/叠层刷新规则。
- 灼伤核心设计已确认；流血的未决规则没有因此改动。未实现C#灼伤Power、运行编译、打包或游戏内测试，数值与实际生命周期仍需后续验证。

### 2026-10-05：四种基础塔前三级

- 用户要求设计四种基础塔的前三级，记录D-029。阅读AGENTS、开发入口、现有基础行动与八张IV塔牌；沿用已阅读的brainstorming工作流，先提出设计，不编写Mod实现。
- 只读复核本机已提取的一代语言表，确认12种基础塔名称及法师穿透物理护甲、炮击范围伤害等描述。将原作事实与尖塔改编区分，集中补充总览的12条I—III效果与行动边界，没有新增分散设计文档。
- 最初比较法师的技能/法术、仅法术、自动回合结束三种触发。用户纠正所有塔不要绑定法术，记录D-030；按最新要求撤下施法门槛，推荐法师第2张非塔牌、炮塔第3张。前三级提案为箭塔3/5/7伤害、兵营3/5/7格挡、法师3/5/7穿透伤害、炮塔2/4/6范围伤害。具体次数、数值与穿透仍为提案，不能将用户的“不绑定法术”扩大成全套数值已确认。
- 同步两个IV法师分支的牌面：魔法师为第2张非塔牌后随机9穿透伤害＋1易伤，奥术防御塔为第2张非塔牌后最低生命目标16穿透伤害。保留两牌原费用、升级降费、一级升级和IV上限模板；记录基础/IV共用塔位计数、不因升级换塔刷新次数的建议。
- 用一次性Python更新总览与两条JSON卡牌记录，将修改前数据保存在`.work/base-tower-design-before.json`作核对。执行`python scripts/export_design_cards.py`退出0，同步91张完整卡牌段与CSV。没有修改其他89张卡牌或历史日期方案。
- 执行一次性Python文档/数据检查退出0：四系12级条目与本地名称一致，只有两条IV法师记录变化，所有稳定ID/费用/稀有度/牌型/关键词/冷却/目标保持；所有防御塔牌已移除原施法前提，91条JSON/CSV/总览一致；10份Markdown严格UTF-8及62个本地链接通过。AGENTS、总览和本文的规则、状态与下一步同步。
- 尚无C#塔实现、编译、安装包或游戏内测试；包括特斯拉相对III炮塔的多敌收益在内，数值与实际战斗强度需要继续审阅。

### 2026-10-05：召集、独立士兵与配套卡牌

- 用户提出独立召集机制：有血条、替将军承伤、本人回合结束或卡牌命令攻击、不同兵种特性、最多3名混编，记录D-031。先阅读入口/当前方案，撤下旧兵营仅用格挡表示士兵的方向，英雄本人仍维持单个Power。
- 用户选择先结算格挡、仅一名士兵承伤、溢出直接伤及将军，记录D-032；随后选择满员时选一名退场替换，记录D-033。当前前排承伤、退场不算死亡、随机自动攻击、切换保留士兵等补充规则明确为建议，未扩大成用户已确认。
- 只读阅读当前v0.111.0定向反编译的CreatureCmd和PlayerCombatState，以及提供源码的DieForYouPower/Osty。核实格挡先于承伤重定向、承伤目标的溢出回原目标；Pets为集合但GetPet返回首个同类型。该阅读不证明三士兵UI/存档/同步已支持，新增技术结论集中到总览召集章节，没有新建分散技术文档。
- 从已有本机语言表核对阿尔里奇沙漠勇士及雷琳指挥号令召唤黑暗骑士，保留原作机制与原创数值/特性的区分。提出民兵、步兵、骑士、圣骑士、蛮族、沙漠勇士、黑暗骑士七种候选，I—III兵营改为召集相应基础兵种，IV改为专精兵种；兵营升级不自动重做现存士兵为补充建议。
- 调整九张当前卡牌记录：阿尔里奇、雷琳、呼叫援军、团队精神、神圣秩序、蛮族大殿、精良护甲、月铸剑刃、附魔护甲。伤害/生命/特性为草案，不改卡牌ID/名称/费用/稀有度/牌型/冷却与IV上限模板；五张牌增加召集词条，团队精神为命令攻击改成敌人目标。修改前数据保存`.work/soldier-design-before.json`仅用于复核。
- 执行`python scripts/export_design_cards.py`退出0，同步91条完整卡牌段和CSV，单人80/完整91每个池×稀有度×牌型仍对齐故障机器人。
- 一次性Python文档校验首次把绝对文件链接的`:17`行号误当作文件名而失败，修正为支持带行号文件链接后退出0；没有修改有效链接。最终九条变化、七种候选、三级兵营、本地英雄技能键、13张英雄/11张法术均核对；91条JSON/CSV/总览一致；10份Markdown严格UTF-8及62个本地链接通过。同步AGENTS、总览、本文的规则、待办和下一步。
- 本轮完成设计与源码阅读，没有创建C#士兵实体、修改游戏、编译、打包或游戏内测试。多人容量、士兵站位、攻击/死亡细则和具体强度仍需讨论或验证。

### 2026-10-05：兵种数值与兵营自动补兵

- 用户开始兵种数值设计，记录D-034。阅读开发入口、七种初稿和九张配套牌，比较消耗/均衡/守备尺度；用户选定均衡型民兵6生命/2攻击、步兵8/3、骑士10/4，记录D-035。这些是未强化基础数值，未同时确认额外特性。
- 推荐四种特殊数值：圣骑士12/3、自疗2；蛮族8/5、其他目标附伤2；沙漠勇士6/3、被敌人击败施加1虚弱；黑暗骑士12/6、忽略格挡。特殊数值与特性均为草案。补充单名承伤不能合并三名生命、与科技加成分开计算的例子，不把纸面比较当作试玩平衡。
- 用户在同轮追加I—III每两回合补兵、IV速度可不同，记录D-036；随后选择本人回合开始自动计时、自动补兵，记录D-037。撤下基础/IV兵营的技能出牌门槛，IV草案神圣秩序2回合、蛮族大殿1回合。首次等待2回合、正常抽牌前结算、升级/换分支保留进度仍为补充建议，英雄与法术自身召集触发不改。
- 用一次性Python将七种兵种写入现有`general-cards.json`的`soldiers`字段，建立与卡牌分开的稳定ID/确认状态；补兵配置写入同文件`barracks_replenishment`。修改前数据保留`.work/soldier-numbers-before.json`作检查，不新增分散设计文件或C#基础设施。
- 扩展`scripts/export_design_cards.py`，同步固定总览中的SOLDIERS标记段，同时沿用原有卡牌段/CSV导出。执行脚本退出0：91卡牌和7兵种分别导出，兵种不参与卡池计数，原版80/91各池×稀有度×牌型继续匹配。两张IV兵营牌同步自动补兵草案，费用、升级/上限模板和其他89条卡牌不变。
- 执行一次性Python文档/数据检查退出0：七种数值/状态、JSON与总览兵种段一致，兵种ID/分支引用有效；只有两条IV牌变化，所有稳定元数据及英雄/法术召集保持；91条JSON/CSV/卡牌正文一致；10份Markdown严格UTF-8、63个本地链接通过。同步AGENTS、总览、本文的确认状态、记录、待办和下一步。
- 本轮为设计和文档导出，没有创建C#兵种或兵营计时实现、编译、安装包、游戏内测试。具体IV速度、特殊数值/特性以及补兵/承伤/死亡/多人边界仍需审阅或实际验证。

### 2026-10-05：圣骑士自疗调整

- 用户指定圣骑士每回合开始自疗4，记录D-038；确认每个本人回合开始恢复自身4生命，替代此前自疗2草案。12生命/3攻击及补充结算边界仍为建议。
- 修改JSON中圣骑士的特性与确认状态，同步总览的兵种介绍、取舍、神圣秩序配套说明、待定事项及AGENTS当前规则；本文的决策、待办和下一步同步。修改前数据保留`.work/paladin-heal-before.json`用于核对。
- 执行`python scripts/export_design_cards.py`退出0，导出91卡牌与7兵种。一次性Python检查首次误将变更记录中说明旧自疗2的文字当作现行效果，限定为允许明确的历史对照后通过；仅圣骑士trait_effect/status变化，其余数据不变，JSON/CSV/总览一致，10份Markdown严格UTF-8及63个本地链接通过。
- 本轮仅修改设计文档和数据，未实现或测试游戏逻辑。

### 2026-10-05：初始、升级与四件专属遗物草案

- 用户要求六代关卡特殊物品与塔/英雄/科技取材，记录D-039；比较开战召集、开战预建、首次英雄优惠三个方向，用户选择预建基础塔，记录D-040。
- 使用一次性Python只读搜索已有六代中文/英文语言表，查看关卡简介与物品、英雄、塔、科技相关项；重点核对二代远古之锤、三代艾纳妮之泪、四代阿努瑞强力水晶、五代水晶法器/冷却科技、六代烈阳宝石/日光之塔及一代索尔雷电战锤。设计引用的17个本地文本键均在中英文表存在；未运行或修改Steam游戏。
- 只读查看提供反编译目录中的CrackedCore、InfusedCore、BlackBlood及Defect起始遗物配置，用于理解开战和初始强化方向；搜索Ancients子目录发现该路径不存在，因此未声称核实升级取得入口。现装版本的升级替换/角色专属池接口仍待开工前核对。
- 在固定总览新增遗物章节，记录六件设计ID、牌面、建议稀有度、原作证据与改编区别、互斥/冷却/计时/伤害边界；同步角色初始配置、待定事项、导航与修改记录。AGENTS和本文同步确认状态、决策、待办与下一步，没有新建分散设计文档。
- 执行一次性Python文档/数据检查退出0：6个唯一遗物ID、其中4件额外专属；17个六代中英文文本键有效；91张卡牌和7种兵种及JSON/CSV/总览标记段一致；10份Markdown严格UTF-8和63个本地链接通过。未修改卡牌/兵种JSON或CSV，因此未运行导出脚本。
- 本轮完成遗物草案，具体名称/效果/数值/稀有度等待用户审阅。没有创建遗物C#、注册取得池、编译、游戏内测试或安装包。

### 2026-10-05：艾纳妮遗物改名与圣剑免死

- 用户指定初始/升级改名艾纳妮之泪/被腐化的艾纳妮之泪，原雷神之锤改为艾纳妮圣剑并采用一次致命伤害免疫和70%恢复，记录D-041；通过选项明确恢复至最大生命70%，记录D-042。初始预建效果沿用草案，未新增腐化负面效果。
- 只读查看提供目录的LizardTail、CreatureCmd死亡/治疗流程；读取现装release_info仍为v0.111.0。执行已有`ilspycmd -t MegaCrit.Sts2.Core.Models.Relics.LizardTail`定向反编译现装程序集，设置`DOTNET_ROLL_FORWARD=Major`，退出0，参考输出仅存`.work/source-readiness/Models.Relics.LizardTail.cs`。确认稀有、SavedProperty保存WasUsed、ShouldDieLate阻止死亡及AfterPreventingDeath回复50%最大生命；原版不是直接将伤害改为0，圣剑真正免疫与伤害记录仍需实现适配。
- 核对六代杰拉尔德濒死圣剑逆转时间/恢复生命和圣剑斩，以及三代艾纳妮祝福科技，中英文3个新增引用键有效。现有士兵治疗专属与初始遗物重名，暂拟艾纳妮祝福护符，保留治疗2草案并标明名字未确认；圣剑稀有度暂建议稀有，未当成用户指定。六个已有设计ID不变。
- 同步总览的初始配置、六件遗物当前状态、触发/生命/次数/共同边界与修改记录，以及AGENTS和本文的规则、决策、待办、下一步。一次性Python文档/数据检查退出0：六ID和四件专属、圣剑口径、现装参考、来源键、91卡牌/7兵种的JSON/CSV/总览一致；10份Markdown严格UTF-8及63本地链接通过。80→56、75→52、1→1仅为建议取整的算术核对，不是游戏逻辑测试。
- 本轮只改文档与读取参考材料，未修改卡牌/兵种数据，未运行导出、编写遗物实现、编译或进行游戏内测试。

### 2026-10-05：远古战锤替代治疗专属

- 用户要求重新设计远古战锤替代给士兵治疗的遗物，记录D-043。撤下祝福护符改名方案及全体士兵每回合治疗2，不迁移治疗到初始遗物；圣骑士自疗4和其他五件遗物保持。
- 一次性Python只读检索本机语言表，核对二代远古之锤关卡物品、一代马利克粉碎重锤/地震、六代马利克地震和普通攻击范围伤害。四个引用键均在中英文表存在；不将马利克武器与二代神器断定为同一物品，远古战锤显示名由用户指定。
- 比较开战地震、重击破甲、连续攻击地震三个方向，提出每本人回合第3张攻击牌后6范围伤害＋1虚弱、每回合最多一次的稀有草案。补充普通/英雄/法术攻击的计数、技能/士兵/塔不计、多段仅一次、伤害后对存活敌人施加虚弱、回合重置及不递归；这些数值与边界未当作用户已确认。
- 同步固定总览的专属二、当前定位、共同伤害规则、后续验证和修改记录，及AGENTS与本文的决策/状态/待办/下一步。保留六个历史设计ID，不增加专属数量。一次性Python文档检查退出0：六ID、四专属、旧治疗牌面已撤下、四个中英文来源键、91卡牌/7兵种与JSON/CSV/标记段一致，10份UTF-8 Markdown与63个本地链接通过。
- 本轮仅替换遗物设计，未修改卡牌/兵种JSON或CSV，未运行导出、编写C#、编译或游戏内测试。战锤效果与稀有度等待用户审阅。

### 2026-10-05：基础生命与角色选择介绍草案

- 用户要求生成一版基础血量与选角介绍，记录D-044。读取开发入口与总览当前配置，比较70／75／80，推荐基础最大生命75、初始75／75；区分冒险开始满血和每战回满，保留难度/遗物修正及士兵独立生命边界。
- 首次检索误用PowerShell不支持的Bash花括号路径而返回解析错误；改为`rg`搜索Characters目录后成功，提供源码显示正式五角色基础生命80/70/75/75/66。再执行已有`ilspycmd -t MegaCrit.Sts2.Core.Models.Characters.Defect`读取现装程序集，进程设置`DOTNET_ROLL_FORWARD=Major`，退出0，确认StartingHp为75；其他四角色本轮未定向复核现装版本。
- 写入三句原创选角正文，突出将军指挥官定位、建塔/英雄/法术及士兵阵地。同步总览的起始配置、数值理由、界面文案、待定事项和修改记录，AGENTS与本文同步状态/决策/待办/下一步。75与正文均标为待用户审阅，不将血量与原版卡池基准绑定。
- 一次性Python文档检查退出0：三份入口文案及75／75一致，草案状态明确，6件遗物与91卡牌/7兵种数据和标记段保持；10份Markdown严格UTF-8、63个本地链接通过。未修改JSON/CSV、未运行导出、未编写角色代码/编译/完成游戏内展示与平衡测试。

### 2026-10-05：选角介绍加入六代关卡剧情

- 用户在血量/介绍设计过程中补充必须结合六代关卡简介的剧情，记录D-045；保留75／75血量提案，替换纯机制介绍。
- 使用一次性Python只读查看六代中英文关卡简介，核对国王将军/利尼维亚城墙、被盗远古之锤、艾纳妮神殿决战、黑暗军队侵略、与旧敌同舟共济及未来来者的警告。正文的11个引用键在六代双语表有效，逐代对应写入总览同一介绍章节。
- 生成以“王国的命运，曾无数次交付于将军的号令”起句的剧情正文，末尾接Mod原创高塔远征；不称将军本人穿越，不把六代指挥官断定为同一人或顺次历史。原“历经王国战火的统帅”只保留为可选定位短句，不占正式正文。
- 同步总览当前文案/取材/说明/修改记录及AGENTS、本文状态/决策/下一步。一次性文档检查退出0：六代剧情覆盖、11个中文英文键、75／75草案状态，10份Markdown严格UTF-8和63本地链接通过。未改变卡牌、士兵或遗物数据，未实现选角UI或进行游戏内展示检查。

### 2026-10-05：采用用户指定的选角介绍

- 用户给出三行介绍原文，记录D-046。原样保存“游戏王国保卫战的玩家”开头、三项称谓和高塔远征末行，不改称谓拼写、不补第二行句末标点，撤下助手长版和可选短句。
- 同步总览正文/状态/背景说明/待定事项/修改记录，以及AGENTS和本文的当前状态、决策、待办与下一步。文案已由用户指定，75／75血量仍是建议，未将本次文字修改当作确认数值。
- 一次性Python文档检查退出0：正文与用户三行文字逐字、逐行、标点和顺序一致，入口状态同步，三个文件UTF-8有效。未修改卡牌/兵种/遗物数据、运行导出或实现游戏界面。

### 2026-10-05：三种品质的将军专属药水草案

- 用户要求每种品质各1种。只读核对提供源码的`PotionRarity`、`DefectPotionPool`、`Defect4Epoch`及示例药水，再以`DOTNET_ROLL_FORWARD=Major`运行`ilspycmd -t`核对现装v0.111.0的枚举、池/解锁列表、FocusPotion、PotionOfCapacity、EssenceOfDarkness，均退出0；正常品质为Common/Uncommon/Rare，Event/Token/None不扩展为本轮常规药水名额。先前按记忆尝试的OrbPotion/ChaosPotion/FrostPotion文件不存在，改为实际目录与Epoch列表后核对，不以猜测的类型名作为开发依据。
- 从本机六代已提取语言表只读筛查药水词与相关塔/英雄文本，重点复核一代冰冻药水、五代酿酒战匠神奇药酒、六代布莱克本腐化药剂的中英文键。未执行游戏Lua、未修改Steam文件。
- 固定总览新增药水章节与导航，提出3种稳定设计ID、品质、牌面、取材、改编与联动边界：召集步兵、群体2虚弱＋8格挡、已建塔受上限约束升1级并各额外行动。同步AGENTS及本文的范围、确认状态、D-047、待办与下一步；没有新建分散设计文档。
- 一次性Python文档检查退出0：3种药水品质/牌面/草案状态及7个双语来源键有效，三个入口同步，10份Markdown严格UTF-8和63个本地链接通过。JSON/CSV及总览CARDS/SOLDIERS段的SHA-256与修改前一致，用户三行介绍逐字保持；既有91卡牌/7兵种和6遗物数量未改变。
- 不改卡牌/兵种结构化数据、导出段、六件遗物或用户三行介绍；本轮没有运行卡牌导出、编写药水代码、编译或游戏内测试。后续先审阅效果，再核对可用性/消耗时点、专属池/多人选择与额外塔行动接口。

### 2026-10-05：剧情、英雄语音与Boss实句专属对话

- 用户认可药水方案后要求先古之民/建筑师专属对话，连续补充英雄语音可联网、结合将军剧情、建筑师取Boss关的实际对白并举出“你能走到这里很了不起！”。记录D-048/D-049，同步药水确认状态，不将未展示的扩展细则一并确认。
- 用`rg`与定向读取核对提供源码的8位具名AncientEventModel、AncientDialogueSet/Dialogue/Line和TheArchitect。核对现装sts2.dll的SHA-256与既有v0.111.0统计记录相同，再读实际程序集的既有ILSpy转储，确认全局firstVisitEver优先、角色分组/重复r键、建筑师此前TotalWins及WinRun尾声流程。建筑师是EventModel，不是以本次对话作为普通Boss战前开场。
- 一次性Python只读解析现装Godot PCK v3目录，定向读取简体/英文ancients.json并核对包内MD5，保存到`.work/sts2-dialogue-reference`作为本机核查材料；中文434键、英文437键，中文与提供反编译对应表完全一致。未修改游戏PCK或程序集。
- 按用户授权联网搜索杰拉尔德、迪纳斯王子、马利克、炎之魔神（Ignus）、马格纳斯·灾祸魔导（Magnus Spellbane）、阿尔里奇、维兹南的英雄语录；中文称呼同时核对本机HERO_FIRE_NAME/HERO_MAGE_NAME。社区Wiki页面部分直接打开受限，使用搜索返回的可核查Quotes内容并保留来源链接，没有绕过限制。未逐条试听语音，中文为Mod改写，不宣称官方配音/译文。
- 用本机六代中英文语言表核对Boss实句与剧情，找到一代VEZNAN_TAUNT_0001原句及同组策略指导，四代迪纳斯面对面/攻城武器/关门对白，三代布拉姆丰功伟绩/敌人犯错对白。Boss实句与STAGE关卡简介分开，继承资源键不当作所有游戏实际调用证明；主出处与改写差异写入总览。
- 总览新增导航、8位首遇/复访及建筑师4段，共20稳定文案ID、54句；写明守城/安布拉/维兹南与联盟记忆、英雄口号、Boss实句、按钮、访问/胜利索引、首遇遮蔽/补播与游戏收尾建议。同步AGENTS及本文状态、决策、待办、下一步；没有新建分散设计文档，未实现对话注册、配音、VFX或进行游戏内测试。
- 一次性Python文档检查退出0：20个唯一文案ID、54句与8位本机译名有效；19个双语来源键有效，维兹南开场与迪纳斯关门句逐字一致；用户三行选角介绍保持，三种药水核心牌面确认状态同步。10份Markdown严格UTF-8、63个本地链接通过；卡牌JSON/CSV及总览CARDS/SOLDIERS段SHA-256与修改前一致，未运行导出或增加卡牌/兵种/遗物。

### 2026-10-05：瓦库恶魔引荐与两句用户指定回应

- 按用户原话新增瓦库3句，追加GENERAL_DIALOGUE_VAKUU_DEMONS，保留已有首遇/复访；替换达弗及坦克斯复访将军句，保留其他对白与20个原ID。新总数21段57句，新增段的出现方式暂建议另一个重复候选，未自行添加击败恶魔/拥有遗物等条件。
- 同步总览的正文、确认状态、英雄语音对应说明、行数/重复候选边界、待决定项与修改记录；同步AGENTS和本文的当前入口、D-050、工作记录、待办与下一步。摩洛克/奥洛克拼写及标点按用户文本采用，不把用户指定的Mod引荐联系写成已验证的原版跨世界剧情。
- 本轮为文档修改，未改卡牌/兵种数据、未运行导出、未新增Mod代码/配音或进行游戏内测试。
- 一次性Python文档检查退出0：21个唯一文案ID、57句有效，保留20个原ID；原有对白仅达弗和坦克斯的指定回应变化，瓦库新增3句逐字一致。三个入口同步，10份Markdown严格UTF-8和63个本地链接通过；卡牌JSON/CSV及总览CARDS/SOLDIERS段的SHA-256与修改前一致。

### 2026-10-05：安布拉封印与全视之魔眼专属事件草案

- 阅读入口、总览相关配置、卡牌数据及brainstorming技能，按用户固定文档约定设计而不创建实现项目。用户选定安布拉封印和复明教会决战，随后补充全视之魔眼可以作为决战对象，按最新要求撤下旧战场候选，记录D-051；主题来自用户，具体草案不当作已获确认。
- 一次性Python定向读取既有本机六代中英文语言表，核对二代LEVEL_15_HISTORY/安布拉及暗影元素说明、五代水晶开采/传送门/救回迪纳斯/魔眼终战与仆从献祭文本。用rg及Select-Object阅读v0.111.0实际程序集既有转储中的Decay与GraveOfTheForgotten，并核对提供中文cards.json的DECAY.title/description。第一次cards.json路径多加了src/Core而未找到，rg文件列表定位后改读实际localization/zhs/cards.json；没有修改游戏或运行游戏脚本。
- 总览新增“将军专属事件”章节、导航、待定项和修改记录：两个稳定设计ID、各三种选项、正文/结局、封印最大生命/删牌/诅咒边界、魔眼与仆从/触手战斗原型、奖励及读档/取消原则。当前数字为6最大生命、1—2删牌、灵魂冲击+与腐朽；魔眼160生命、两仆从各18生命，胜利100金币加三选一稀有，撤退失血10换50金币。数值与幕次待审阅，不声称已经平衡。
- 同步AGENTS当前规则与入口、本文状态/决策/待办/下一步。未新增卡牌或遗物、未运行卡牌导出、未注册事件或敌人，也未编译、生成安装包或进行游戏内测试；后续在方案审阅后核对事件池/战斗返回/奖励保存等目标API。
- 一次性Python文档检查退出0：两个稳定事件ID、六项选择、11个双语来源键及3个敌方本地名称有效；灵魂冲击+费用2/伤害24/冷却2与当前JSON一致。角色介绍、21段对白、遗物、药水、CARDS/SOLDIERS段及JSON/CSV的SHA-256保持；91卡牌/80单人/7兵种数量不变，10份Markdown严格UTF-8与63个本地链接通过。检查覆盖文档和数据一致性，不是事件运行或战斗平衡测试。

### 2026-10-05：事件方案认可与三项奖励调整

- 用户认可上一轮展示的两个事件，并指定封印删1牌、决战胜利增加2遗物、炸毁水晶金币150，记录D-052。保留封印代价6最大生命、决战100金币及稀有三选一、撤退失血10；其他已展示核心方案按认可采用，未展示细则不一并升格。
- 同步总览按钮、合法牌选择数量、奖励组成/去重、两件遗物独立领取保存建议、当前确认状态/待定项/修改记录，以及AGENTS规则和本文状态/决策/待办/下一步。遗物未指定品质或名称，暂采用将军正常可获得池随机2件不同遗物的建议，未增加专属设计名额。
- 本轮只改三份文档，未改卡牌/兵种数据、未运行导出、未编写事件/遗物代码或进行游戏内测试。历史初稿记录保留原数值，当前执行入口以D-052和总览事件正文为准。
- 一次性Python文档检查退出0：三个入口的删1牌/2件遗物/150金币及确认状态一致；两个事件六项选择保持，当前正文已撤下1—2删牌、50金币及不发遗物的旧限制。角色介绍、对白、遗物、药水、CARDS/SOLDIERS段及JSON/CSV哈希与调整前一致；10份Markdown严格UTF-8与63个本地链接通过。未做战斗平衡或游戏内测试。

### 2026-10-05：最小将军角色加载、用户验收与临时部署清理

- 用户授权编码最小可选/可开局角色，以本机BaseLib为前置，提供其他Mod反编译、sts2.beta与既有AI项目踩坑资料；补充指定游戏mods目录和测试后删除、不得修改本体。先读当前入口/总览及相关资料，记录D-053。外部项目AGENTS仅作为其项目经验，不把其要求覆盖本项目。
- 用rg和定向读取核对HomoMod角色、入口、csproj及角色ID/资源/PCK踩坑说明；找到Steam工坊3737335127中的BaseLib3.4.7，参考目录清单为3.4.5。使用已有ilspycmd（DOTNET_ROLL_FORWARD=Major）定向反编译实际BaseLib五个相关类型至.work/character-api，结合实际游戏既有转储/提供源码核对模型构造、自动发现、本地化及原版起始内容。
- 创建src/KingdomGeneral项目、入口、独立General模型、嵌入中文JSON、清单、.gitignore、Build-General.ps1/Deploy-General.ps1、只读资源检查及独立进程冒烟检查。17项原版资源显式覆盖，独立身份不设为ironclad；临时采用铁甲战士牌组/遗物/内容池，75测试生命/99金币，不将尚未实现的塔/英雄牌伪装为可用内容。没有下载模板、复制他人素材或打包PCK，正式JSON/CSV不改。
- 执行dotnet build与Build-General.ps1，Release均退出0、0警告0错误。dotnet --info遇到本机工作负载读取异常；设置MSBuildEnableWorkloadResolver=false及工作目录DOTNET_CLI_HOME后普通构建通过，无SDK升级或游戏文件修改。后续脚本关闭首次体验/HTTPS证书生成；首次构建CLI输出开发证书初始化信息，不属于游戏修改。
- 执行python scripts/verify_character_assets.py退出0：PCK v3目录15890项，17项资源/导入目标与元数据MD5有效，三行介绍逐字一致，部署包只有DLL及清单。初始一次性检查仅识别.remap，误把实际.png.import资源判缺失；核对导入元数据后修正检查器，无须改正确的资源路径。独立进程dotnet run冒烟检查退出0：实际ModelDb构造、实际BaseLib注册、10张起始牌、燃烧之血、三个池、14本地化字段通过；未调用原生渲染，Sentry无Godot扩展提示符合此进程环境。
- 先在.work/deploy-check-game完成Install/Remove往返测试，再记录本体6个关键文件及现有8个其他Mod文件SHA-256；按用户授权实际Install到mods/KingdomGeneral，写入DLL＋清单并哈希复核。用户随后确认能选角、开局并进入战斗且退出，记录D-054，立即执行Remove退出0。最终目录不存在、receipt.status=removed、mods文件集合及原有哈希完全恢复；6个本体文件SHA-256保持。第一次一次性新增文件集合检查使用了斜杠字面量，与Windows反斜杠不符；最终直接比较完整部署前/清理后集合与哈希通过，不是文件异常。
- 同步AGENTS、总览与本文当前实现/验证/清理状态、工作记录、待办、下一步。保留artifacts/KingdomGeneral包，撤下当前入口“尚无C#项目/未测试/待清理”等过时描述；历史设计记录保持。完整机制、最终美术、介绍排版、继续存档与全流程未验收，不将用户首场战斗测试扩大成全部可玩内容。
- 最终一次性文档检查退出0：三个入口的实现、用户验收与清理状态一致，10份Markdown严格UTF-8及72个本地链接有效；正式卡牌JSON/CSV、CARDS/SOLDIERS和对白/遗物/药水章节哈希保持。构建包仅DLL和清单，部署记录为removed，临时目标目录不存在。

### 2026-10-05：选角介绍精简与原版排版参照

- 用户反馈介绍字数过多、选角排版不美观，要求适当缩短且保留自己添加的部分，并补充可以参考原版介绍排版。按D-055执行，保留玩家身份与三项称谓原文，精简命运/号令和统军远征表达；从91字缩至63字（含标点、不含换行），减少约30.8%。
- 只读解析现装PCK目录并读取localization/zhs/characters.json，核对五个角色可见字符数28—40且均一次显式换行；读取现装程序集既有转储的NCharacterSelectScreen，确认介绍直接赋值Text而非标题的SetTextAutoSize。定向读提供反编译场景的DescriptionLabel，记录参考字号24/行距-2/关闭自动缩放；不把参考场景的数值写成现装二进制场景验证。没有增加UI补丁或修改原版场景。
- 总览正文、取材/状态、原型说明、待验证项与修改记录，以及AGENTS和本文的决策、当前状态、下一步同步；仅改嵌入JSON的description，其他语言字段、角色逻辑及正式卡牌/兵种数据不改。既有资源检查器的错误提示改为当前总览正文，不再写死三行。
- 执行Build-General.ps1退出0、0警告0错误，本地artifacts包更新；verify_character_assets.py退出0，17项资源和当前介绍/总览一致，包仍仅DLL和清单。一次性文本检查退出0：一次换行、四项用户身份短语保留、三个文档同步，部署记录仍为removed且游戏目标目录不存在。本轮未重新安装、运行游戏或验证实际画面；此前加载成功反馈仅对应旧版。

精简前的用户指定原文（历史备查，不作为当前游戏正文）：

> 游戏王国保卫战的玩家，王国的命运，曾无数次交付于将军的号令。
> 利尼维亚守护者，安布拉的封印者，维兹南最信任的将军
> 如今，正召集英雄与士兵，筑起防线，带领王国的军队迎接高塔中的下一场战争。

### 2026-10-05：91种卡牌图鉴原型与打击、防御

- 用户授权创建完整卡池与全部卡牌文件，仅实装打击/防御，随后要求正文参照原版、不重复自身费用/降费或自动词条说明，并明确兼容打击木偶/勒紧；记录D-056/D-057。读取入口、总览、91卡牌数据、角色/项目/既有测试，以及本机BaseLib和游戏实际API，没有扩展未确定的塔/英雄/士兵机制。
- 使用DOTNET_ROLL_FORWARD=Major运行已有ilspycmd，定向转储实际BaseLib CustomCardModel/CustomCardPoolModel/PoolAttribute/能量图标与默认已见补丁，以及游戏CardModel/CardPoolModel/TargetType、原版打击/防御/卡池、图鉴格子、ModHelper/ModelId、StrikeDummy/FastenPower等至.work/card-api；现装API优先于所给旧源码。阅读实际ModelLocPatch、默认已见流程及原版词条自动描述，核对diff()/IfUpgraded:show等原版模板。
- 新增GeneralCardPool、共享基类、只含不可变展示数据的目录读取器及91独立模型文件（2实装＋89占位）；嵌入cards.json。打击6/9伤害、防御5/8格挡均1费，按原版命令/动态变量/Move属性及Strike/Defend标签实现；其余89张OnPlay返回已完成任务，仅能展示牌面与升级费用/原版关键词，未实施正文中的塔/英雄/冷却等效果。起始牌组改为4打击/4防御/建设/杰拉尔德，后两者占位；原型初始遗物与遗物/药水池仍为原版。
- 新增generate_card_catalog.py：从正式设计恢复完整升级正文，删去自身降费/效果不变等备注，消耗/保留转为CardKeyword，由原版自动显示；自定义词条中文展示。仅创建缺失的源文件，不覆盖已存在实现；Build-General.ps1先运行--check。初次数据转换遇到布鲁莎简写升级、随机敌人与“自己及一名队友”目标映射缺项，在生成写入前拒绝，补全后91条通过。正式JSON/CSV及卡牌数值不修改，未运行设计导出。
- 版本升至0.2.0并更新清单为“卡池原型”；运行Build-General.ps1退出0、0警告0错误。独立进程检查使用实际ModelDb/BaseLib与原版格式化器，内存语言夹具读取现装词条表，91模型/5多人/80单人交叉分布/10起始牌/182基础与升级描述/升级费用/单次词条显示通过。图鉴使用SeenByDefault由BaseLib在打开时按正常流程标记已见，不直接编辑存档；原生UI未在这些检查中运行。
- 原版兼容测试直接调用现装StrikeDummy/FastenPower加成方法，基础及升级的打击/防御正例与交叉反例共8个断言通过。首个Power夹具直接调用ToMutable(2)要求战斗上下文，改为ToMutable(0)后仅在测试内填充计数/持有者字段；继承私有Owner设置器改为测试内基类字段赋值。失败测试出现Windows崩溃等待与apphost文件占用，核对仅本项目路径后终止本项目失败进程，加顶层异常捕获避免WER等待；最终检查退出0，未改游戏逻辑来适配测试。无Godot扩展提示仅对应无渲染进程，不代表游戏崩溃。
- 资源检查扩展至17个角色路径、两张基础牌图及游戏缺图共20项，退出0；PCK15890目录/导入目标及介绍一致，部署包仅DLL和清单。读取实际BaseLib默认已见补丁确认图鉴流程；曾误读SimpleLoc的Utils路径，rg定位至Patches/Localization后读取，TrySimplify对没有#前缀的正文保持不变。
- 重新保存部署前6个本体关键文件/8个其他Mod的SHA-256基线至.work/deployment/game-cardpool-before.json；按已有授权运行Deploy-General.ps1 -Mode Install退出0，仅复制本Mod两个文件到指定mods/KingdomGeneral，记录installed-awaiting-user-test。已向用户请求重启、图鉴与基础战斗测试；本轮尚未收到验收，不能写成已完成游戏内验证或已清理。用户测试并退出后必须立即Remove并复核基线。
- 同步AGENTS、总览的当前范围/代码/牌面约定/测试/部署状态与修改记录，以及本文的D-056/D-057、工作记录、待办和下一步；历史0.1.0验收及清理记录保留，当前部署不得据旧记录跳过清理。
- 最终一次性文档/部署检查退出0：三个入口同步，10份Markdown严格UTF-8及78个本地链接有效，91个卡牌文件存在；本体6个关键文件与其他Mod原有8文件哈希保持，临时两个文件与包及部署记录一致，用户测试仍待反馈。初次链接检查未剥离旧参考链接的行号后缀`:17`，修正验证器后通过，引用文件无需修改。

### 2026-10-05：0.2.0用户验收与部署清理

- 用户回复“测试通过，游戏已退出”，记录D-058；本轮图鉴牌名/描述/升级预览与开局打击6伤害、防御5格挡测试通过。保留用户反馈与本地检查的证据区分，不扩大为完整机制、存档继续或原版加成的游戏内专项验收。
- 执行`./scripts/Deploy-General.ps1 -Mode Remove`退出0；脚本先核对游戏退出、目标绝对路径、部署记录与两个文件哈希，仅删除本Mod的DLL、清单及空目录。随后只读Python基线复核退出0：记录status=removed、目标目录不存在、本轮6个游戏本体关键文件与8个其他Mod文件SHA-256一致，其他Mod完整文件集合一致。
- 同步AGENTS、设计总览及本文的当前状态、D-058、工作记录、已完成待办与下一步；保留源码、0.2.0构建包及核查记录。未修改卡牌设计数据或机制代码，本轮仅做清理与文档检查，不重复编译或机制测试。
- 最终一次性文档检查退出0：三个入口状态同步，10份Markdown严格UTF-8、78个本地链接有效，91个卡牌文件及仅DLL/清单的构建包保留；部署记录为removed、用户测试待办已完成。检查结果更新至.work/card-api/final-check.json。

### 2026-10-05：升级描述局部着色修复

- 用户指出升级图鉴整段变绿，要求只标绿改变的部分，记录D-059。使用diagnosing-bugs流程，先在实际GetDescriptionForUpgradePreview路径加入杰拉尔德颜色断言；运行dotnet run冒烟检查退出1，输出green包住完整英雄正文，准确复现用户症状。此前182描述测试只覆盖GetDescriptionForPile，并不检查升级预览的颜色，这是漏检原因。
- 核对现装ShowIfUpgradedFormatter（ilspycmd定向转储至.work/card-api），证实UpgradePreview会将show升级分支整体包green。生成器此前使用完整正文分支导致问题，未发现需要改原版UI或BaseLib。首次参考目录查询使用不存在的MegaCrit.Sts2.Core路径，rg定位实际src/Core后读取；随后以现装程序集为准。
- generate_card_catalog.py改为保留共同片段，仅在变化数值/文字处使用局部show；整个数字及gold片段作为不可拆分单位，避免10与12只标一位或颜色标签跨越条件分支。重新生成91条牌面、创建0个新卡牌文件；打击/防御保留diff()，不改正式JSON/CSV、费用、数值、牌型、稀有度或89种占位范围。
- 冒烟检查扩展真实升级预览91例：绿色片段逐一对应变化数字，援军对应“民兵→步兵”的“步”；全文保持升级效果，Finalize后普通描述无green，未变的英雄/塔/冷却说明与仅降费正文不标绿。原失败用例及全部91例通过，182普通描述、8个原版加成断言、10起始牌与卡池分布保持。移除临时预览输出，仅保留回归断言和摘要。
- 清单版本升至0.2.1；运行Build-General.ps1退出0、0警告0错误，冒烟检查及verify_character_assets.py退出0（20项资源、介绍一致、包仅两文件）。没有运行原生画面或改游戏存档，仍需用户确认实际图鉴渲染。
- 保存本轮部署基线.work/deployment/game-highlight-before.json，按既有授权执行Deploy-General.ps1 -Mode Install退出0，记录installed-awaiting-user-test。只读复核6个本体关键文件与8个其他Mod文件哈希及集合保持，两个部署文件与构建包/记录一致，正式JSON/CSV哈希保持。已发出0.2.1用户着色复测请求，测试退出后必须Remove；0.2.0历史清理不代表本轮已清理。
- 同步AGENTS、总览当前牌面规则、实现/测试/部署状态及修改记录，以及本文决策、待办和下一步。后续生成描述须覆盖真实升级预览颜色检查，不仅检查普通描述文字。
- 最终一次性文档/部署检查退出0：三个入口同步，10份Markdown严格UTF-8及79个本地链接有效，91个卡牌文件保留，0.2.1包/部署一致；检查摘要更新.work/card-api/final-check.json。当前用户复测仍待反馈，不能写成修复版已验收或已删除。

### 2026-10-05：0.2.1着色修复验收与清理

- 用户对升级着色复测回复“测试通过，游戏已退出”，记录D-060，完成本轮图鉴颜色验收；证据来自用户反馈，助手未直接操作或观察画面，不扩大为完整卡池效果、存档继续或原版加成专项验收。
- 执行`./scripts/Deploy-General.ps1 -Mode Remove`退出0；先核对游戏退出、目标绝对目录、记录与文件哈希，仅删除本Mod DLL、清单及空目录。随后只读Python复核退出0：记录status=removed、目标目录不存在；本轮game-highlight-before.json的6个本体关键文件、8个其他Mod文件SHA-256及完整文件集合一致，正式JSON/CSV两文件哈希保持。
- 同步AGENTS、总览及本文的当前实现/验收/清理状态、D-060、工作记录、已完成待办和下一步。源码、0.2.1构建包与核查记录保留；本轮仅清理和文档更新，不改卡牌效果、不重复构建或机制测试。

### 2026-10-05：启用Git版本管理

- 用户要求使用Git，每次测试没有问题后更新Git版本，记录D-061。此前项目未初始化仓库；现以通过图鉴着色复测的0.2.1作为首次本地Git基线，不补造旧版历史。
- 执行`git init -b main`退出0；使用现有Git提交身份，不修改全局配置。扩展.gitignore排除Python缓存和IDE个人文件，保留.work、artifacts、bin/obj忽略规则；新增.gitattributes统一源码/文档文本行尾，PowerShell脚本采用CRLF，保留Markdown的两空格硬换行。
- 通过`git add -- .gitignore .gitattributes AGENTS.md docs scripts src tests`暂存正式项目，审查127个文件包含91个卡牌文件、结构化数据与三个入口；无DLL/EXE/PCK、反编译、构建物或缓存。初次git diff --cached --check报告旧Markdown两空格硬换行，采用仅Markdown的whitespace属性保留其排版，其余文件照常检查，不删除用户文档格式。
- 验收基线提交包含本轮清理、D-060/D-061与Git规则，版本附注标签为v0.2.1；收尾核对标签对应HEAD、工作区干净、忽略项有效及本轮部署已删除。仅操作本地仓库，没有创建或推送远程；后续通过测试的新版本继续提交与打标签。

### 2026-10-05：动脉打击与流血0.3.0实现，等待游戏验收

- 用户要求实现该牌和Debuff，随后确认所属方回合末、不衰减、每次≥10触发1易伤。更新D-062、总览机制、正式卡牌状态和AGENTS；不改起始牌组或其他来源牌。
- 从现装sts2.dll定向读取PoisonPower、VulnerablePower、PowerModel、CreatureCmd、PowerCmd、Hook和CombatManager，确认敌方回合末扣血阶段及易伤原有时长扣减阶段。BaseLib3.4.7 CustomPowerModel、ModelLocPatch、PackedIconPath/BigIconPath确认本地化/图标接口；参考源码版本差异以现装为准。
- GeneralSwordThrust改为实际攻击8/11后施加3/4流血；GeneralBleedPower在BeforeSideTurnEnd以Unblockable|Unpowered扣血，再在AfterSideTurnEndLate施加阈值易伤。Power实例维护短暂待触发标志，无静态战斗资源。使用原版命令与Debuff兼容人工制品；标题/description/smartDescription嵌入powers.json，图标暂复用破裂，牌图仍占位。
- 执行python scripts/export_design_cards.py、python scripts/generate_card_catalog.py，91种/80单人交叉分布保持，仅动脉打击的已实现标志、真实变量描述与正式确认状态改变。执行./scripts/Build-General.ps1，Release退出0、0警告0错误，构建包0.3.0两文件；verify_character_assets.py退出0，22资源路径有效。
- 执行dotnet run --project tests/KingdomGeneral.SmokeTests -c Release -p:MSBuildEnableWorkloadResolver=false -p:NuGetAudit=false -- artifacts/KingdomGeneral/KingdomGeneral.dll "D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64" "D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib"，最终退出0：91模型、182描述、91颜色、8标签加成、16流血逻辑案例。案例含基础/升级变量、本地化、叠层/不衰减、忽略格挡及乘算、10层重复触发、旧易伤时长正确扣减、错误阵营/非参与者不触发、独立目标/战斗、人工制品阻挡及致死不追加易伤。输出确认真实模型ID为GENERAL_SWORD_THRUST/GENERAL_BLEED_POWER。
- 测试夹具修正：构造悬停触及Godot原生纹理、无引擎进程不能验证，因此改为实际SmartDescription文本加PCK资源核对、原生显示留游戏验收；补充ColorlessCardPool等最小ModelDb夹具。人工制品初始断言失败是CombatManager未进入starting/active阶段导致所有Hook监听被过滤，加入实际CombatTurnState的测试阶段后通过，未改生产命令。向顶层测试直接引用模型打印ID引发程序集在AssemblyResolve设置前加载，改为反射取ID后退出0；路径可验证的停滞测试宿主已终止。以上均为测试进程问题，不称为已发生的游戏故障。
- 测试仅调用实际命令与分阶段Power生命周期，未跑Godot场景、真实卡牌出牌/完整回合调度或保存继续。现装NDevConsole/CardConsoleCmd核对反引号控制台、card GENERAL_SWORD_THRUST命令；升级/阈值测试步骤写入总览，不改正式起始牌组。
- 0.3.0只部署mods/KingdomGeneral中的DLL及清单，receipt=installed-awaiting-user-test；本轮game-bleed-before.json记录6本体/8其他Mod文件，部署后哈希与排除本Mod的完整文件集合一致。用户结束并退出后立即Remove和基线复核。Git仍以提交69424050及附注标签v0.2.1为已验收基线，本轮尚未提交/打验收标签，用户通过后再记录0.3.0。

### 2026-10-05：0.3.0用户验收、清理与Git版本

- 用户反馈“经测试没有问题”，接受动脉打击/流血；进程检查未发现SlayTheSpire2，按既有授权执行Deploy-General.ps1 -Mode Remove退出0。receipt=removed、目标目录不存在，仅删除本轮两个文件及空目录。
- 对照game-bleed-before.json只读复核6个本体关键文件、8个其他Mod文件SHA-256及完整集合一致。三个入口、正式卡牌状态和CSV同步验收；本地Git提交并创建v0.3.0附注标签，未推送远程，未扩大为完整机制或存档继续验收。
- 用户下一目标：实现冷却及灼伤，用天降火雨测试；0.3.0基线先保存，再开始新实现。

### 2026-10-06：天降火雨、冷却与灼伤0.4.0，等待用户测试

- 用户要求在已通过0.3.0后实现冷却/灼伤，用火雨测试。先保存0.3.0的验收、清理和Git版本1d1efa2/v0.3.0，再按D-064将原有设计转为代码，不改卡池/起始牌组。灼伤名称沿用既有设计，不另建同义状态。
- 定向核对当前游戏v0.111.0/41cef1ea和BaseLib3.4.7的AbstractModel/CardModel/PlayerCombatState/CardPile/CardPileCmd、CustomPile/CustomPiles/CustomEnums/自定义关键词及ModelLocPatch。原版出牌结果允许CustomPile；BeforeHandDraw在正常抽牌前运行，CardPileCmd.Random用原有Shuffle随机源插入而非重洗，PlayerCombatState.AfterCombatEnd清理所有牌区。
- 新GeneralSpellCard保存每实际副本RemainingCooldown；原版结果去向映射到冷却区，最后一次回放后施加一次冷却Power，消耗/临时重复牌原版去向优先。GeneralCooldownPile经BaseLib按PlayerCombatState创建，Power仅调度所属玩家/战斗和展示提示；静态字段只定义枚举/注册元数据，无静态战斗队列。GeneralSpellKeywords为本地化元数据模型，法术/冷却2由原版关键词正文路径自动显示，不新增卡牌。
- 火雨OnPlay以原版范围攻击14/18后向存活敌人施加4/6灼伤。Burn为Counter Debuff，DynamicVar Duration保存2回合时间，成功正向PowerAmountChanged刷新2；BeforeSideTurnEnd敌方按Amount失血、不衰减，第二次移除。PowerCmd保留人工制品兼容，被阻挡不刷新。powers.json按Bleed/Burn/Cooldown分节，原流血文本/逻辑保持；新增keywords.json嵌入并经BaseLib本地化注入。
- 运行python scripts/generate_card_catalog.py、./scripts/Build-General.ps1退出0，Release0警告0错误；verify_character_assets.py退出0，26路径有效。最初资产检查发现不存在的inflame图标，改为实际PCK中inferno资源，冷却复用loop图标；无游戏文件写入。编译初次Nullable报警由本地战斗状态变量守卫修正。
- 运行原有dotnet run冒烟命令最终退出0：91模型、182描述、91升级颜色、8标签加成、16流血与34冷却/灼伤案例。新增实际火雨OnPlay伤害/叠层、灼伤两次移除/正向刷新/人工制品阻挡/死亡/错误阵营/独立敌人，实际BaseLib关键词本地化和牌区查找/成员，最后回放只计一次、两副本错开恢复、抽牌前调度、Random保持其他牌顺序、升级保留、消耗优先与原版战斗牌区清理检查。
- 无Godot测试进程首次触及BaseLib枚举日志时失败，加入仅测试进程的Logger环境探测/原生日志禁用适配；Player初始化触及UnlockState全解锁表和SaveManager原生输入初始化，改用实际私有Player构造器的最小夹具，并在测试进程阻止SaveManager构造。测试中实际伤害/Power/牌区/抽牌前命令不替换；不初始化真实存档、不改生产逻辑。升级牌提示断言按实际带+牌名修正；测试GetTitle签名以实际本地化键检查替代。原生纹理/场景与完整出牌队列仍待用户验证，不能把无渲染检查称为游戏验收。
- 同步正式JSON状态、CSV与总览，91数量/80交叉分布保持，只有火雨新增实际效果（共4种，87占位）；其他灼伤/法术来源、缩减、复制/多人完整支持未实现。0.4.0两文件临时部署，receipt=installed-awaiting-user-test；本轮game-spell-before.json的6本体/8其他Mod文件哈希和排除本Mod的完整集合部署前后相同。用户测试退出后清理、复核再提交/标记v0.4.0；Git已验收v0.3.0保持。

### 0.4.0用户验收、清理与Git版本

用户反馈“没有问题”，接受天降火雨/冷却/灼伤原型。游戏进程已退出，执行Deploy-General.ps1 -Mode Remove退出0；仅删除两个临时Mod文件及空目录，receipt=removed。复核game-spell-before.json：6个本体关键文件、8个其他Mod文件SHA-256及完整集合一致。保存本地Git提交和v0.4.0附注标签。用户下一要求为灼伤改在敌方回合开始触发，后续版本须重新测试。

### 0.4.1：灼伤改为敌方回合开始，待用户复测

- 用户指定将灼伤结算改为敌方回合开始。本轮先验收清理0.4.0，保存75ea4fd/v0.4.0，再同步最新规则并修改代码，保留旧版回合末设计为历史记录。
- 核对实际v0.111.0 AbstractModel/Hook/CombatManager：BeforeSideTurnStart四参数接口先于ExecuteEnemyTurn。GeneralBurnPower接该钩子，检查敌方、参与者、存活、战斗归属；原版CreatureCmd处理失血/死亡。两次结算、不衰减、成功叠层整体刷新及人工制品兼容保持；悬停改为“敌方回合开始时”。流血仍回合末，冷却仍BeforeHandDraw。
- Build-General.ps1退出0：Release0警告0错误。原有dotnet run冒烟命令退出0：91模型、182描述、91升级颜色、8标签加成、16流血及37冷却/灼伤案例；新增错误战斗不触发、旧回合末无效果、开始后结束不重复，首次结算改由真实Hook.BeforeSideTurnStart调度；致死断言包含从CombatState移除。测试进程临时设置LocalContext.NetId并finally恢复，无生产补丁或真实存档修改。
- verify_character_assets.py退出0，26资源路径/2包文件有效。export_design_cards.py退出0：91卡池及交叉分布一致，7兵种独立保留。正式起始牌组、牌型/稀有度/数值与其余占位保持；git diff --check无空白错误。
- 创建game-burn-start-before.json，Deploy-General.ps1 -Mode Install退出0，0.4.1仅DLL/清单临时部署；部署后6本体/8其他Mod文件SHA-256及完整集合一致。原生画面、敌人实际行动顺序与完整回合仍待用户复测，不用0.4.0验收代替。

测试：启用BaseLib及将军0.4.1，单人战斗用`card GENERAL_RAIN_OF_FIRE`加入手牌。基础2费对全体造成14伤害并施加4灼伤，升级18伤害/6灼伤，均法术、冷却2。结束玩家回合时，灼伤须在敌人行动前扣4/6生命；敌方回合结束不再扣一次，第二次敌方回合开始扣血后移除。检查成功追加叠层刷新2回合、低生命敌人被灼伤击杀后不行动、冷却2依然在本人抽牌前归零并随机插回抽牌堆。退出游戏后报告结果，随后清理本轮部署、复核基线并保存v0.4.1。

### 0.4.1用户验收、清理与Git版本

用户反馈“没有问题”，接受灼伤改为敌方回合开始触发。本轮未修改机制、牌面或数值，不重复已通过的构建和逻辑测试。检查未发现SlayTheSpire2进程，执行Deploy-General.ps1 -Mode Remove退出0，仅删除本Mod的两个临时文件及空目录；receipt=removed、目标目录不存在。对照game-burn-start-before.json复核6个本体关键文件、8个其他Mod文件SHA-256及完整集合一致。

同步AGENTS、总览和本文的当前状态、决策、待办与下一步，以及正式JSON/CSV卡牌确认状态；export_design_cards.py和git diff --check通过。验收源码/测试/文档提交本地Git并创建v0.4.1附注标签，未推送远程。源码及artifacts构建包保留；用户测试证据为反馈，助手未直接观察游戏画面，不扩大为完整玩法或多人支持验收。下一实现目标等待用户指定。

### 0.5.0四基础塔与建设阵地：开发开始

按用户明确的新规则及0→I立即召集、最早承伤、占位美术补充同步总览，先核对实际DLL和BaseLib，再实现。本机TouchOfInsanity调用SetToFreeThisCombat，冷却移动同一牌副本，故本战降费保留；增加回归验证。当前仅0.4.1已验收，不能提前声称0.5.0可玩。

### 0.5.0四基础塔、建设阵地与基础士兵：本地实现完成

- 同步用户最新箭塔、炮塔、法师塔规则；兵营实际升级含0→I立即召集，自动补兵仍每2本人回合，升级保留进度。最早存活士兵承伤与满员自动替换已采用。士兵为原生Pet/Creature，三基础兵种不实现未确认的额外特性。
- 核对现装DLL：CreatureCmd.Damage七参数、角色GenerateAnimator两参数、CardPlayFinished在AfterCardPlayed之前写入、Pets插入顺序及伤害重定向/溢出。箭塔Unpowered，法师Unpowered|Unblockable；炮塔保留Move正常倍率、通过局部伤害命令前缀增加Unblockable。士兵用原生召集和回合末生命周期；仅针对其Weak倍率排除虚弱。原生没有退场解绑公开命令，复用经核对的OnPetDied解绑后Escape，不触发死亡。
- 建设阵地用原生格挡命令与单选网格，显示目标塔级和效果的临时选择副本；选择不新增卡池/出牌。只更新临时副本描述，普通卡牌文本保持；满级选项过滤，全部满级仍给4格挡。三个基础士兵用35%铁甲战士场景及Attack动画占位；未提取或接入王国保卫战动画。
- TouchOfInsanity实际调用SetToFreeThisCombat；冷却移动同一副本，新增真实费用回归，返回后本战0费保持，下一战恢复基础费用。冷却时间不受此降费影响。
- 执行Build-General.ps1，Release 0警告0错误。执行真实程序集SmokeTests：91模型/182描述/91升级颜色/8标签/16流血/39冷却灼伤/44塔士兵案例通过。资源检查29路径有效。原生UI、士兵摆放/生命条/动画未由助手运行，仍需用户测试。
- 同步AGENTS、总览与本文及JSON/CSV；91卡池和起始牌组不变，实际效果5种、占位86种。0.5.0尚未游戏验收，不提前提交已验收版本标签；最近基线保持v0.4.1。

### 0.5.0临时部署与待验收

0.5.0已临时部署到D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral，仅DLL与清单两个文件；receipt=installed-awaiting-user-test。game-towers-before.json记录的6个本体/8个其他Mod文件哈希及排除本Mod后的完整集合在部署前后相同。用户测试退出后必须Remove并再次复核，再提交Git及v0.5.0附注标签；最近已验收标签仍v0.4.1。

执行`python .work/tower-baseline.py before`、`./scripts/Deploy-General.ps1 -Mode Install`、`python .work/tower-baseline.py after`均成功。实际版本仍为游戏v0.111.0/41cef1ea、BaseLib3.4.7；安装前未发现游戏进程。DLL SHA-256为9D6FA8D84610CEAA547BAA4B712194DFFFEE864359DCE620142304EC4557F957；清单SHA-256为458B6CB8ADDB8345BF387B64412FAB0698A43DA233B3C8EA3B39336D7BC034E6。游戏结果等待用户反馈，未创建v0.5.0验收标签。


### 0.5.0游戏反馈与0.5.1显示修复

0.5.0用户测试发现选塔描述缺失本地化键、士兵间距不稳和生命条/伤害显示缺失，未通过验收；本轮临时部署已删除，6本体/8其他Mod哈希及集合复核一致。开始0.5.1修复，最近验收Git版本仍v0.4.1。

用户进一步确认同时需要士兵攻击数值和攻击/受击跳字。保持已定塔/兵种数值与结算，只修复显示：选塔描述使用实际ModelId；士兵按最早召集顺序固定间距，加入/死亡/退场均重新排列；恢复原生HP条及跳字，每名士兵显示基础攻击。正常角色、敌人和其他Mod宠物不受该适配影响。

### 0.5.1显示修复：根因、实现与验证

- 用户测试0.5.0发现三项问题，游戏进程已退出。按部署记录删除DLL/清单及空目录，复核game-towers-before.json的6本体/8其他Mod哈希和完整集合一致；0.5.0未通过验收，不创建v0.5.0标签。
- 本机godot.log报告`GENERAL_ESTABLISH_LINE.choiceDescription`缺失；运行时模型实际为`KINGDOMGENERAL-GENERAL_ESTABLISH_LINE`。原测试夹具漏掉BaseLib.PrefixIdPatch，未能捕获硬编码裸键。将夹具补为实际前缀后，相同GetDescriptionForPile路径先复现LocException；修复为使用ModelDb.Card<GeneralEstablishLine>().Id.Entry，12个等级/塔系描述通过，保留普通卡牌与91升级颜色。
- 现装NCombatRoom.AddCreature将通用宠物以角色未缩放宽度均分，并调用ToggleIsInteractable(false)。实际NCreature方法同时隐藏生命条，NDamageNumVfx还会跳过不可交互的单位。新增回归先失败于这一显示决策；只对存活GeneralSoldier恢复交互，正常角色/其他单位和死亡隐藏路径不变。继续使用原生HP事件/刷新及伤害命令，不另扣血、不重复创建伤害跳字。
- GeneralSoldierPresentation在原生AddCreature、PositionPlayersAndPets与RemoveCreatureNode后，按所属玩家Pets先后顺序重新排列。采用缩放后的Hitbox宽度：角色半宽+32起，士兵占位宽至少104、间隔32、脚点Y+20；增加第2/3名不拉伸已有位置，退场/死亡后补齐。只移动将军士兵，不移动其他宠物/敌人。缩小原生HP悬停区域避免相邻士兵互抢。
- 士兵顶部增加中文“攻击 2/3/4”标签，文本与逻辑分离，通过兵种实际Id.Entry取本地化。显示的是基础攻击，敌人的易伤仍在实际命中时改变伤害；伤害跳字沿用原版实际结算数值。缩小铁甲战士与原版攻击动画继续占位，未接入王国保卫战攻击帧。
- 执行Build-General.ps1和SmokeTests真实程序集命令，Release0警告0错误；91模型/182描述/91升级颜色/8标签/16流血/39冷却灼伤/44塔士兵保持通过，新增28显示路径案例通过。verify_character_assets.py的29资源路径通过。显示检查包含原生交互入口但跳过Godot调用体；布局检查验证实际纯计算函数，不能声称已经渲染或截图。最终位置、血条、文字大小、攻击/受击跳字需用户复测。
- 本轮不改变卡牌费用、塔数值、兵种生命攻击、承伤顺序、满员规则、冷却或状态结算；同步AGENTS/开发文档/总览及正式JSON/CSV。当前不提交已验收版本，等待复测成功并清理后创建v0.5.1。

### 0.5.1临时部署与待复测

0.5.1已临时部署到D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral，仅DLL和清单；receipt=installed-awaiting-user-test。本轮game-tower-ui-before.json的6本体/8其他Mod文件哈希及排除本Mod的完整集合部署前后相同。用户复测退出后必须Remove，再复核、同步三个入口并提交Git/v0.5.1标签。0.5.0失败且已清理，不创建其验收标签；v0.4.1仍为最近验收版本。

执行独立基线before/after与Deploy-General.ps1 -Mode Install均退出0。部署文件归属与SHA-256逐项一致：KingdomGeneral.dll=9E6A0379E2FF8AADC9F980CC46C16340F0943495F9F3BE12A173AAE7E8791E95；KingdomGeneral.json=6DD7387D04D54E42554DD2E6FEE85576C6F86ABDD7A45DAA8A70566F4E9D6C9A。本轮构建/测试成功不等于原生画面已通过；等待用户反馈，源码与包保留，不提前提交验收版本。

### 0.5.1用户验收与清理

0.5.1用户反馈“没有问题”，本轮选塔描述、士兵固定间距、独立生命条/攻击数值/伤害跳字通过用户复测。游戏进程已退出，临时DLL/清单及空目录已删除，game-tower-ui-before.json的6本体/8其他Mod文件哈希及集合一致；最近验收版本保存本地Git v0.5.1。5种牌实际效果、86种占位，未扩大为完整玩法/多人验收。

用户同时提出下一项显示修改：以原版敌人头顶攻击意图图片＋数字替代纯文字攻击标签。该修改另做0.5.2，不倒写为0.5.1已有功能；显示基础攻击，不在UI中提前随机选敌或发动攻击。

### 0.5.2士兵攻击意图显示：实现范围

用户要求把士兵头顶纯文字攻击数值改成原版敌人的图标＋数字。本轮直接复用NIntent和SingleAttackIntent的图片、动画、数字格式与悬停交互；显示基础攻击2/3/4，因为自然攻击时才随机选敌。显示不提前选敌，不消费CombatTargets随机流，不施放攻击，不改变伤害倍率。兵种生命、塔和建设牌数值、已验收固定间距/血条/跳字全部保持。意图描述使用兵种实际Id.Entry说明本人回合末随机攻击；不误显示为攻击将军。原版AttackIntent默认朝本地玩家计算伤害，因此士兵适配覆盖数值与说明。UI适配仅针对GeneralSoldier，敌人和其他宠物保持原版流程。新版本单独验证并临时部署，退出后清理；0.5.1已验收清理并保存Git提交93f9c98/v0.5.1。

### 0.5.2原版攻击图标：实现与本地验证

0.5.2已实现士兵原版攻击意图图标＋数字，Release零警告零错误；本地91模型/182描述/91升级颜色/8标签/16流血/39冷却灼伤/44塔士兵/37显示路径及36资源路径通过。原生画面的图标位置、悬停与血条需游戏内复测；最近已验收并清理版本仍为Git v0.5.1（93f9c98）。

- GeneralSoldierAttackIntent继承实际SingleAttackIntent，复用攻击图、动画与数字格式；覆盖GetTotalDamage与悬停描述，避免原版敌人预览错误按将军状态计算。民兵/步兵/骑士头顶分别显示基础攻击2/3/4，实际命中易伤目标的伤害仍由原生跳字显示。
- GeneralSoldierPresentation仅拦截GeneralSoldier的NCreature.UpdateIntent；在其现有IntentContainer创建NIntent，定位到头顶，保持Idle状态机，不生成敌方行动。刷新沿用原生状态订阅/退出解除，不提前选目标，不增加伤害命令。
- Build-General.ps1和SmokeTests Release运行通过，零警告零错误；nativeRenderingTested=false。37项显示检查覆盖实际带前缀的选塔描述、原生交互开关、固定间距、三兵种数字/动画/中文悬停及Idle无行动。其他机制44/39/16项回归保持通过。
- verify_character_assets.py检查36资源路径及角色介绍一致、部署包仅DLL和清单。原版攻击图为启动时由intent_atlas.tpsheet注册的虚拟.tres；验证图集对应五档精灵、图集校验和及导入纹理，不能将虚拟路径误判为缺失文件。检查不修改或复制游戏资源。
- 三个入口和正式兵种状态同步；卡牌、兵种生命/攻击及塔效果不变，暂不创建v0.5.2验收标签。

### 0.5.2临时部署与待复测

0.5.2已临时部署，receipt=installed-awaiting-user-test，仅D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral内的DLL和清单。game-soldier-intent-before.json的6本体/8其他Mod文件SHA-256及完整集合部署前后相同。等待用户重启复测士兵头顶图标/数字/悬停、血条、固定间距与跳字，测试结束退出后执行Remove、复核基线并保存Git版本；v0.5.2尚未验收或打标签。

### 0.5.2用户验收、清理与版本保存

0.5.2用户反馈“没有问题，可以先保存版本了”，士兵原版攻击意图图标＋数字通过用户复测。进程检查确认游戏已退出，临时DLL/清单及空目录已删除，receipt=removed；game-soldier-intent-before.json的6本体/8其他Mod文件SHA-256及完整集合一致。最近验收版本为本地Git v0.5.2。5种牌实际效果、86种占位；验收依据为用户反馈，不扩大为完整玩法/多人验收。

实际执行进程检查（无SlayTheSpire2进程）、部署后归属/哈希核对、Deploy-General.ps1 -Mode Remove，以及清理后原始game-soldier-intent-before.json对照；均通过。清理后快照存于.work/deployment/game-soldier-intent-after-cleanup.json，本轮目标目录不存在，源码与artifacts构建包保留。同步三个入口和兵种JSON，执行设计导出/目录一致性/资源与Git diff检查；本轮仅验收记录更新，不重复已通过的机制测试。源码、显示适配、测试、脚本及文档保存同一Git提交并创建v0.5.2附注标签；历史0.5.2待测段为本轮部署时记录，以此验收段和入口当前状态为准。下一实现目标等待用户指定。

### 英雄牌修订与84张常规卡池草稿

用户明确要求“先别直接写代码，等数值设计好后再编写代码”。本轮仅读取本地六代英雄文本与官方纪念英雄/迪纳斯背景页面，修改正式设计JSON/CSV、总览与AGENTS；文档导出工具适配显式批准的卡池增量，不涉及C#或运行时本地化。源技能主题及七张新牌费用、升级和被动集中在总览“英雄修订”，状态逐张区分用户指定与待审阅。

本轮决策：常规84张已获用户回复允许；阿尔里奇每回合只召集一次、技能/攻击顺序不限；波恩哈特加毒只计将军直接攻击。艾瑞莉雅10/13及6群伤、阿尔里奇5/7攻击与格挡、伊罗拉7/10格挡和1/2即时虚弱/2被动虚弱、马格纳斯12群伤、艾斯酷特2→1费/16群伤/一次4能量全体击晕、波恩哈特2费/20或28群伤/2毒/死亡20群伤、尼鲁1→1费均写入卡牌。后四项中未指定变化的即时效果及升级收益保持。删除三张保存retired_cards；七个新ID加入草稿，维兹南和迪纳斯稀有、其余五位罕见为建议。当前95设计/17英雄，0.5.2实际代码仍91/13英雄占位。

待审阅边界：驻场后的累计能量是否跨回合、入场牌是否计入；波恩哈特每段实际攻击与死亡连锁；被动伤害倍率及各英雄驻场计数。这些已在总览标为建议，不因本轮写入文档而当作确认。黑暗骑士撤去雷琳来源，保留候选数据。运行时同步留待用户后续授权，本轮不新增Mod版本标签、不部署。


本轮文档检查：执行python scripts/export_design_cards.py，95设计卡牌/7兵种导出通过，84常规池各格为原始统计＋显式增量。独立数据检查通过：17英雄、3个旧英雄退役记录、7个新增ID、恰好7张既有英雄修改，其他卡牌与10张起始牌组不变，CSV与总览95条逐一对应。git diff --check通过；git diff --exit-code v0.5.2 -- src tests/KingdomGeneral.SmokeTests返回0，证实运行时源码/本地化及现有机制测试未改。receipt仍removed、目标目录不存在。本轮未运行卡牌目录生成器、构建或游戏测试；设计已领先运行时，后续编码前必须同步目录及数量断言，不能把旧91模型通过记录当作新95卡池通过。保存为单独设计提交，不创建新Mod版本标签，最近验收标签仍v0.5.2。


### 五名新英雄数值继续修订（仅设计）

用户指定：维兹南即时改20/24全体穿透，被动最低生命敌人失血改15；电云被动改每回合首次伤害获得2金币；天十即时8/10全体伤害＋4/5灼伤，被动两张攻击后1力量；威尔伯即时4/5伤害四次，被动每段3、仍回合末四次随机；纽维斯法术每段直接伤害加成改4。未指定的费用、稀有度、牌型及即时治疗/抽牌等沿用现稿，不视为新增确认；法术牌增强不加持续状态失血。灼烧按既有灼伤机制处理，天十仍英雄攻击牌，不自动添加法术/冷却词条。84/95设计数量、17英雄与起始牌组保持，0.5.2运行时不变、不编码或部署。天十每回合次数、电云伤害来源已向用户补充询问；当前暂按天十每回合第二张攻击时触发一次，电云建议将军/塔/士兵/英雄被动与流血/灼伤/中毒的实际正伤害或失血均可触发，二者仍待用户确认。

本轮检查：python scripts/export_design_cards.py导出95卡牌/7兵种通过；独立数据检查确认仅5张英雄修改，84/95总数、费用/稀有度/牌型/词条/起始牌组不变，CSV和总览完整牌面对应。git diff --check通过；运行时src/tests对v0.5.2无差异。仅保存设计提交，不生成卡牌目录、不编译、不部署、不创建新Mod验收标签。下一步继续审阅新英雄和补充边界，用户授权后才编码。

用户补充确认：电云只计将军直接攻击伤害，每回合首次成功伤害获得2金币，排除塔、士兵、英雄被动及流血/灼伤/中毒；天十在每回合第二张攻击牌后获得1力量，每回合仅一次，不在第4/6张重复触发。当前hero_design_rules与牌面已同步；本轮此前“待补充/暂按建议”的记录由本确认覆盖。实际伤害必须大于0、计数切换不刷新等其他边界仍按总览建议待审阅，不扩大本次确认范围。本轮仍只改设计，0.5.2运行时不变。


### 0.6.0英雄实现：已授权与范围

用户明确要求实现全部英雄牌和Buff，并使用英雄头像。本轮落实总览现有17英雄方案，迁移95张运行时模型与描述、22张实际效果；新沙漠勇士使用6生命/3攻击，不提前实现额外兵种特性。即时效果先于切换，同名不刷新、同回合切回保留次数；艾斯酷特实际支付跨回合累计，死亡爆炸逐实体连锁，附伤不吃力量/虚弱、吃易伤等采用已列出的补充边界作为实现选择。核对实际v0.111.0/BaseLib3.4.7伤害、生命、金币、眩晕、抽牌和选牌API。提取本机头像并内嵌，部署包保持DLL/清单。最近用户验收仍v0.5.2；本轮源码/本地验证/用户复测分别记录，不提前创建验收标签。

### 0.6.0本地实现与验证

0.6.0已实现全部17张英雄牌与17种互斥英雄Power、原作头像、沙漠勇士及迪纳斯新兵强化；95张运行时卡牌（84常规＋4基础＋5多人＋2远古），22种有实际效果、73种占位。Release零警告零错误，95模型/190描述/95升级着色/8原版标签/16流血/39冷却灼伤/44塔士兵/37显示路径/223英雄机制/17嵌入头像及38资源路径通过；本地头像与5代游戏来源图集逐像素裁切一致。未运行原生画面，待用户复测；最近游戏验收仍本地Git v0.5.2。

执行Build-General.ps1、dotnet run --project tests/KingdomGeneral.SmokeTests -c Release（传入部署DLL、现装游戏程序集目录、BaseLib目录）、extract_hero_portraits.py与--check、verify_character_assets.py均通过。首次检查揭露不变Damage/Block调用UpgradeValueBy(0)会错误标绿，修复为只升级非零差值，95个真实升级预览通过。

核对实际DLL的ReflectPower/PowerModel/CardSelectCmd/CardPileCmd/AbstractModel/CardModel，以及既有实际CreatureCmd/PlayerCmd/MonsterModel：盾反沿用BlockedDamage/Unpowered；Stun与吹哨使用同一原版命令。英雄即时伤害使用AttackCommand/FromCard/WithHitCount，格挡使用BlockVar、抽牌与金币沿用原生命令。法术置牌流程证实AfterCardPlayedLate发生于搬入冷却之前，选择刚施放真实副本无需克隆。

223英雄案例覆盖17张基础/升级即时伤害/目标/格挡/抽牌/持续状态、17个独立命名Power、全体被动、切换账本、跨回合累计、实际原版灼伤与腐朽自伤排除、死亡连锁、最早退场/三名上限、实体属性和玩家/新战斗隔离。死亡测试初始未设LocalContext.NetId，原版AfterDeath主动跳过；补充本地玩家上下文后，真实死亡链通过，不修改生产死亡逻辑。金币夹具的NullRunState无本地UI玩家，关闭可选SFX玩家查找，仍调用真实GainGold/修正钩子。无完整出牌队列/Godot原生场景，nativeRenderingTested=false；图标大小/位置/悬停及完整多人、继续存档仍需后续实际验证。

头像来自本机KR1/2/3/4/5的GUI图集（阿什比特使用二代头像），KR4plist旋转帧逆转90度，其他只读取LuaJIT字面表；没有执行原作脚本或修改游戏资源。17PNG及manifest内嵌DLL，两图标getter仅处理GeneralHeroPower。来源图集逐像素复核、嵌入PNG尺寸/哈希通过，尚未声称原生渲染成功。

下一步：临时部署后等用户重启复测，退出后按本轮部署记录Remove并复核独立基线，再同步三个入口、提交源码与验证记录并创建v0.6.0标签；未通过时先修复，不创建验收标签。


### 0.6.0临时部署与待复测

0.6.0已临时部署到D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral，仅本轮DLL/清单；receipt=installed-awaiting-user-test。独立game-heroes-before.json的6本体/8其他Mod文件SHA-256及完整集合部署前后一致。等待用户重启游戏复测，退出后必须按receipt清理并复核本轮基线，再提交Git/v0.6.0。当前尚未游戏验收，不创建新标签；最近验收仍v0.5.2。


### 0.6.0用户反馈与0.6.1英雄头像修复

用户反馈阿斯拉、尼鲁、电云头像错误，血条下英雄Buff仍显示循环占位图标；截图中悬停杰拉尔德头像已正确。0.6.0未通过显示验收，不能创建验收标签。游戏进程已退出，按receipt移除本轮DLL/清单及空目录；game-heroes-before.json的6本体/8其他Mod文件SHA-256与完整集合一致，清理后快照为game-heroes-after-cleanup.json，最近验收仍v0.5.2。

本轮修复目标：用户明确头像编号为阿斯拉03、电云14、尼鲁第二张图集03；KR4 units_settings.plist的hero_asra/hero_dianyun.portrait.background分别核对为0003/0014。不依靠外观猜测角色编号。原版NPower.Reload实际为血条小图标调用PowerModel.Icon、闪光调用BigIcon；仅补丁getter无法保证此前已内联的调用点更新，本轮在实际Reload调用点直接接入英雄头像，保留其他Power流程。牌面、英雄数值与触发规则不变。

修复前验证：python .work/hero-api/repro_icons.py复现两项原作绑定不一致；SmokeTests新增NPower.Reload实际补丁指令检查，旧DLL失败“Native NPower.Reload still uses the placeholder combat icon route.”。原生渲染仍须用户复测；本地检查不声称能覆盖原生布局或其他Mod全部组合。


### 0.6.1英雄头像：本地验证与临时部署

0.6.1保留全部17英雄牌/Power与95卡牌（22实装、73占位），修正阿斯拉/电云/尼鲁头像，并在原版NPower.Reload小图标及闪光调用点接入英雄头像，其他Power小图/大图路径保持原样。Release零警告零错误；95模型/190描述/95升级着色/8原版标签/16流血/39冷却灼伤/44塔士兵/37士兵显示/223英雄机制/58头像资源与路由检查、38原版资源路径通过。17头像裁切与来源一致；KR4三英雄绑定与用户确认的尼鲁03额外核对。nativeRenderingTested=false，待用户实际显示复测。

0.6.1仅DLL和清单临时部署于D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral，receipt=installed-awaiting-user-test。game-hero-icons-before.json的6本体/8其他Mod文件SHA-256及完整集合部署前后相同。测试结束退出后Remove、执行python .work/hero-icons-baseline.py cleanup，再同步三文档及保存Git/v0.6.1；本轮未验收、不创建新标签。

- 头像身份：原KR4配置hero_asra.portrait.background=hero_portrait_0003.png、hero_dianyun=0014、hero_eiskalt=0013；尼鲁按用户指定KR5 hero_portraits_0003。裁切来源、坐标、PNG尺寸与SHA-256更新到嵌入sources.json，extract_hero_portraits.py --check同时检查KR4身份绑定。上一版裁切精确性没有验证英雄身份，此缺口现已补上。
- 显示修复：原版血条NPower.Reload调用Icon/BigIcon。Getter可在Mod加载前被内联，单独补丁getter不能可靠覆盖这些调用点，这是当前截图最符合的解释，未通过原生调试认定唯一原因。本轮直接重写Reload的两处纹理调用；保留原节点布局、数量、订阅、悬停和动画。实际战斗小图标与闪光复用头像缓存，其他Power仍分别用原Icon/BigIcon。
- 回归：旧DLL上新增实际Reload指令检查失败；新DLL验证两处调用、17张嵌入图片、3个错误身份以及17英雄的小图/闪光纹理路由、普通虚弱Power的小图/大图互不替换，共58项。测试只使用无原生句柄纹理占位检验路由，不替代原生图像生成、渲染、尺寸布局验收。
- 实际命令：Build-General.ps1、完整SmokeTests、extract_hero_portraits.py --check、verify_character_assets.py、头像身份复现脚本和独立部署前后基线均退出0；未改变牌面、英雄数值、兵种或核心机制。0.6.0本轮先清理并核对game-heroes-before.json一致，再独立部署0.6.1。等待用户重启检查三个头像、血条下英雄Buff及切换后的头像；退出后删除本轮部署并保存通过版本。


### 0.6.1用户验收、清理与Git版本保存

0.6.1用户反馈“没有问题，可以保存版本了”，阿斯拉/电云/尼鲁头像及血条下英雄Buff头像通过用户复测。进程检查确认游戏已退出，临时DLL/清单及空目录已删除，receipt=removed；game-hero-icons-before.json的6本体/8其他Mod文件SHA-256及完整集合一致。最近验收版本保存为本地Git v0.6.1；95种卡牌、22种实际效果、73种占位。验收依据为用户反馈，不扩大为完整玩法、全部英雄交互或多人验收。

0.6.1临时部署已按receipt清理，目标mods/KingdomGeneral不存在；game-hero-icons-before.json基线复核一致，清理快照game-hero-icons-cleanup.json。源码与artifacts构建包保留，三个入口及正式JSON/CSV同步后提交本地Git并创建v0.6.1附注标签。下一实现目标等待用户指定。

本轮实际执行：Get-Process确认没有SlayTheSpire2进程；python .work/hero-icons-baseline.py after核对本轮两个部署文件归属/哈希以及6本体/8其他Mod基线；Deploy-General.ps1 -Mode Remove删除本轮DLL/清单及空目录；python .work/hero-icons-baseline.py cleanup确认receipt=removed、目标不存在、原基线及完整文件集合一致，均通过。未修改游戏本体或其他Mod，保留源码和构建包。

本轮只有验收记录/部署清理/版本保存，不改变已测试机制，不重复已通过的编译和223英雄机制/58头像路由回归。更新三个入口、正式JSON确认状态、导出95卡牌/7兵种和CSV，检查目录一致性、UTF-8/链接/Git差异，再将源码、头像、脚本、测试与文档保存于同一Git提交并创建v0.6.1附注标签。0.6.0未通过头像显示测试，不补打v0.6.0验收标签；历史待测记录保留，以本验收段及入口当前状态为准。未推送远程。下一实现目标等待用户指定。


### IV防御塔设计修订：88张常规、99张完整设计

用户要求先改设计，再编写四级塔代码。已确认：非炮IV牌1费/升级0费，全部炮系IV牌2费/升级1费；删2增6后允许常规卡池88张。完整设计99张（88＋4基础＋5多人＋2远古），运行时v0.6.1保持95张，不能声称新塔已能在图鉴看到。用户最初要求IV数值慷慨，随后指出初稿整体过强；当前六张新增分支已下调，仍待审阅，不把修订数值记为用户确认。

五张指定修改已同步JSON与完整牌面：游侠每张单体攻击后随机4伤害＋1中毒、每2本人回合全体-2力量；神圣秩序的圣骑士每2本人回合额外神圣打击全体6，自疗4保持；魔法师第2技能后随机8穿透/-1敏捷/1回合诅咒；特斯拉群体穿透＋每段9、单体向其他敌人溅射1次、每张攻击后全体6；火枪手单体牌后随机4，每3次全体24。升级只降费，被动数值不另加强。

六张新增分支当前为下调后的待审阅草稿，费用/IV模板已确认：咏剑士每2回合补1名10生命/3×2士兵；T200每回合首次群体牌后2枚10伤害导弹；钻地平台每回合首次群体牌后熔炉爆裂全体4伤害＋2灼伤；炙热宝石8→14→20→26射线及击杀全体6；死灵墓单次8穿透、每2次召集10/2石像鬼；奥术弓手4穿透、每3次全体8穿透。撤下咏剑士额外减伤、T200全体虚弱、死灵墓双段、奥术弓手减敏捷与击晕，避免高伤/控制/承伤同时堆叠。基础I—III、用户指定的五塔与英雄既有实现不改；新增两兵种不计卡牌名额。

诅咒为敌方Debuff，不是诅咒牌型：25%增伤、每回合4伤害、叠持续回合由用户指定；敌方回合开始直接失血已确认，回合末扣时长为本轮推荐方案。普通伤害增伤/直接失血不增伤、与易伤乘算、固定箭塔例外仍为补充建议。游侠全体-2力量已确认；首次进入IV后第二个本人回合开始触发为建议。神圣打击每名实体独立计时及本人回合末额外攻击、火枪等计数跨回合、同名/切回不刷新与特斯拉多段溅射数值仍需审阅。

原作来源：本机KR1/2/3/4中文文本的塔与技能说明；包括咏剑士剑刃乱舞/完美闪避/利刃大师，T200大黄蜂导弹/废料处理，钻地平台熔炉爆裂/岩芯钻，炙热宝石扩增宝石/不稳定的力量，死灵墓通灵/守墓石像鬼，奥术弓手爆裂箭矢/睡眠箭矢。原文秒数、概率和伤害数值只作为取材，不当成尖塔数值。读取实际v0.111.0 Omnislice：用主目标TotalDamage+OverkillDamage伤害结果溅射其他敌人，不重放卡牌；多段牌合计仅溅射1次为本轮建议，尚未实现。

本轮只保存设计数据/固定总览/AGENTS/开发文档与CSV，并提交设计记录。不运行卡牌目录生成器、不创建/删除运行时卡牌、不修改C#与本地化、不构建、不部署、不创建新Mod验收标签。当前分布草稿20普通/40罕见/28稀有、31攻击/34技能/23能力；保留原版80张统计证据不变。下一步先由用户修改六座新塔、两兵种和补充结算，获得编码指示后再同步99张运行时卡池并分批实现。


#### 钻地平台收敛：以熔炉爆裂为重点（前稿，已再次下调）

用户反馈“这也太慷慨了，钻地平台的重点是熔炉爆裂”。撤回初稿40穿透岩芯钻、每张群体牌无限触发4灼伤的方案，避免单体处决抢占主题及多次出牌无限堆叠。修订草稿：2费/升级1费；群体攻击穿透与每段+9保持；每本人回合首次打出群体攻击牌后，全体6伤害并对存活敌人施加4灼伤。升级只降费。进入IV之前不触发；同名重打或切回不刷新本人回合一次的名额，灼伤沿用两次敌方回合开始失血规则。6/4及每回合一次是助手收敛草稿，待用户继续修改；没有修改运行时。其他五座新增塔仍是上一稿，不能把本次局部修改视为用户批准全部数值。


#### 新增六塔整体收敛：当前草稿

用户继续反馈“其他的数值设计也很慷慨啊”。本稿对六张助手新增塔全面下调，用户指定的游侠/神圣秩序/魔法师/特斯拉/火枪手数值保持。咏剑士10生命/3×2自然攻击、每2回合补兵，不叠减伤；T200每本人回合首次群体牌后2枚10伤害导弹，不叠全体虚弱；钻地平台同一触发下全体4伤害＋2灼伤，以熔炉爆裂为重点；炙热宝石射线8/14/20/26、击杀其他全体6；死灵墓单次8穿透、每2次召集10/2石像鬼；奥术弓手单箭4穿透、每3次全体8穿透，不叠减敏捷/击晕。两炮分支保留群体牌每段+9和穿透，法师两分支保留同目标-1敏捷；此处为上一轮完整分支稿，本轮用户要求保留III基础后增加IV内容，重合行动现已确认强化合并一次。

非炮1费/升级0费，炮系2费/升级1费；升级只降费。新增数值、触发次数和兵种为助手草稿，等待用户审阅，尚无代码或平衡验收。卡池88常规/99完整设计，运行时仍v0.6.1的95张。本轮仅更新三个入口、JSON与CSV，下一步继续修改设计，明确后再编码。


本轮文档检查：`python scripts/export_design_cards.py`导出99卡牌/9兵种通过；`python .work/validate-iv-design.py`确认删2增6、12张IV费用与解锁模板、非IV牌/原版基准/起始牌组不变、JSON/CSV/总览对应、三入口UTF-8与本地链接有效。`git diff --check`通过。正式src/scripts/tests无改动，临时部署目录仍不存在。未编译或运行机制测试；本轮保存本地设计提交，最近游戏验收标签仍v0.6.1。


### IV基础与分支最终合并规则：本轮确认

用户选择“强化合并一次”。所有IV保留III基础行为，并在同一次行动上强化、附加分支技能，不另叠重复III行动。

- 箭塔：游侠单次4伤害并加毒；火枪单次4并累计霰弹计数；奥术弓手单次4改为穿透并累计爆裂计数，不额外再射一发III箭塔的4伤害。
- 法师塔：第2张技能只发动一次基础射击，伤害由7提高到分支8或充能值；同目标减敏捷一次。魔法师另加诅咒，炙热宝石另有充能/击杀爆炸，死灵墓累计两次IV塔行动召集，不加另一段7伤害或第二次减敏捷。
- 炮塔：全部群体攻击牌仍忽略格挡、每段+9，只有一份此基础效果。T200首次群体牌后的两枚10伤害导弹、钻地平台首次群体牌后的熔炉爆裂全体4伤害＋2灼伤均是额外分支技能，独立附伤不再吃群体牌+9。
- 兵营：改召当前IV分支士兵，保留自动补兵、每次实际升级立即召集、等待进度；不额外补骑士。I—III兵种不变，升IV立即召集一次分支士兵；同级换分支不算升级，不额外触发升级召集，已召集士兵保留自身特性。特殊补兵间隔仍按当前草稿2/1/2。

咏剑士按最早召集的存活士兵顺序承担敌人攻击；先结算将军格挡，轮到咏剑士时由其承受整次剩余攻击，被击倒的溢出不伤将军、不交其他士兵。状态/诅咒等非攻击伤害和主动支付生命不代挡，普通士兵溢出规则保持。当前咏剑士10生命/3×2、每2回合补兵；死灵墓两次行动召集1名10生命/2攻击石像鬼。非炮费用1→0、炮系2→1，升级只降费。共同上限解锁/升一级/到IV才激活不变。

本轮承伤范围、溢出及重合行动已澄清，原有新增塔数值/特殊兵种/稀有度仍按当前草稿继续审阅。继续修改固定总览和结构化设计，收到编码指示后再实现；运行时仍v0.6.1，无构建或部署。


本轮核对：设计导出通过（99卡牌、9兵种）；IV设计/费用/起始牌组/非IV牌、CSV与总览、三个入口UTF-8及链接检查通过。源码、脚本、测试及临时部署保持不变。新要求与未定边界保存本地设计记录，不创建新的游戏验收标签。下一步继续审阅新增塔数值和特殊兵种；收到编码指示后才实现。


咏剑士承伤澄清：用户选定“只代挡敌人攻击，但整次承受、溢出不伤将军”。先结算将军格挡，沿用最早召集的存活士兵先承伤；轮到咏剑士时，剩5生命承受20余伤则咏剑士倒下、将军不失血。非攻击状态失血/诅咒自伤/主动支付生命不代挡，其他士兵溢出仍伤将军；不增加英雄攻击触发。10生命/3×2及补兵间隔仍是数值草稿。IV基础/分支已确认强化合并一次，尚未编码。


最新数值追加：用户指定T200大黄蜂导弹每枚10伤害，仍每本人回合首次群体攻击牌后发射2枚、各自随机目标；炙热宝石射线改为8/14/20/26，连续命中同一目标每次增加6、最高26，换目标重置为8，击杀爆炸仍为6。基础效果保留并强化合并一次、咏剑士整次代挡敌人攻击且溢出不伤将军、死灵墓两次行动后召集等本轮规则保持。非炮1→0、炮系2→1，升级只降费，未编写代码。


本轮最终文档验证：`python scripts/export_design_cards.py`导出99卡牌/9兵种通过；`.work/validate-iv-retention.py`确认12分支保留基础、强化合并一次、咏剑士仅代挡整次敌人攻击且不溢出、死灵墓两次召集、T200两枚10及宝石8/14/20/26，其余牌效/元数据/兵种数值/数量不变；`.work/validate-iv-design.py`的CSV/总览/费用/UTF-8/链接及源码未变检查通过。`git diff --check`通过，未编译、未部署。本地保存设计提交，最近游戏验收标签仍v0.6.1。

本轮导出与检查修正：初次将保留III说明增加到卡牌对象时，CSV导出因固定列不接受新增字段而失败；已把这些说明移至根级`iv_tower_design_rules.retained_iii_by_card`，恢复现有卡牌结构并重新导出99张完整CSV，不修改导出脚本。专项检查首次未允许死灵墓来源文字从3次同步为2次而失败，修正检查范围后通过；后续T200/宝石指定数值纳入同一文档检查。


### 0.7.0四级塔：编码授权与实施目标

用户明确“兵营的补兵是补当前的兵种，现在实现代码吧，记得同步增加卡牌和修改卡牌描述”。按当前总览实现全部12张IV塔，将运行时卡池从95迁移到99（删除两个退役占位模型、增加六塔），实现卡数目标34，其余65占位；此处是目标统计，完成后核对实际结果。

实施顺序：先扩展等级/独立不可叠加IV解锁Power与分支切换，再实现三塔触发/炮塔附加效果/诅咒；接入当前兵种补兵及四个新兵种；同步中文卡牌、Power、兵种与选塔描述；最后构建、实际程序集机制/描述/显示回归及资源检查，通过后独立临时部署。默认III上限、未达IV不生效、同名/切回不刷新次数；满员仍自动退最早者。补兵查询当前等级与IV分支，升级和自动补兵共用，不另补骑士。

沿用已经展示的补充边界作为本轮实现选择：周期按本人回合开始；圣骑士实体两次本人回合开始后在回合末额外圣击；计数按塔行动跨回合；特斯拉按实际万向斩伤害结果合计主目标各段后向其他敌人各溅射一次；诅咒在敌方回合开始失血4、回合末扣持续时间，直接失血不放大、固定箭击不受增伤。完整多人/存档继续与组合平衡仍需后续实测。

尚无本轮编译/游戏测试结果；不改游戏本体/其他Mod。最近验收保持v0.6.1，后续临时部署测试结束退出游戏后必须清理，再保存通过版本。

### 0.7.0四级塔：实现与逐项核查

用户已授权编写代码，并要求检查所有IV塔是否实现。本轮将运行时卡池迁移为99张（88常规、4基础、5多人、2远古），34种有实际效果、65种占位；新增六座塔牌、移除两张退役占位。四个塔位分别保留等级Power，增加四个不可叠加IV解锁Power；先保存分支/解锁，再实际升一级。未达IV只显示基础塔，实际IV的等级Power标题/描述切换为具名塔；不同系共存，同系互换。普通建设不能生成无分支IV。

已实现的12座塔及核查结果：

- 游侠匿所：每张单体攻击后随机4伤害＋存活同目标1毒，两个本人回合开始后全体-2力量。
- 火枪手要塞：单体攻击后随机4；累计三次行动全体24，切回保留计数。
- 奥术弓手塔：单体攻击后随机4穿透；累计三次全体8穿透。
- 神圣秩序：每两回合补当前圣骑士（12/3）；每个本人回合开始自疗4，实体经过两次本人回合开始后在回合末额外全体6神圣打击，自然攻击保持。
- 蛮族大殿：每回合补当前蛮族（8/5）；自然攻击后其他敌人受到2伤害。牌面补全旋风斩说明。
- 咏剑士殿堂：每两回合补当前咏剑士（10/3×2），同目标自然攻击两次。将军格挡先结算；前排咏剑士承受整次敌人余伤，不向将军转移溢出；状态/诅咒直接失血不代挡。原生多段意图格式显示3×2。
- 魔法师：每回合第2张技能后随机8穿透、存活同目标-1敏捷和1回合诅咒；诅咒敌方回合开始固定失血4、末尾扣持续时间，叠加只延长，人工制品可阻挡。普通伤害增25%，与易伤乘算；直接失血和固定箭击不放大。
- 炙热宝石：第2技能射线8/14/20/26，连续同目标每次+6封顶；换目标重置8，穿透并减敏捷一次。射线击杀仅爆炸一次，对其他敌人6伤害，爆炸受格挡、不递归射线。
- 死灵墓：第2技能8穿透、同目标-1敏捷；两次实际塔行动召集1名守墓石像鬼（10/2），共享三名上限。
- 特斯拉X104：群体攻击每段+9/穿透一次；单体主目标各段实际伤害（包括格挡与溢出）合计，向其他敌人各溅射一次，参照万向斩；不重算主目标力量/虚弱/易伤，不复制中毒等非伤害效果，不额外吃群体炮塔+9。每张攻击后全体6。结果消费后不会重复溅射。
- T200型战斗机甲：群体攻击每段+9/穿透；每回合首次群体牌后随机两枚10伤害导弹，独立选存活可命中目标。
- 自动钻地武器平台：群体攻击每段+9/穿透；每回合首次群体牌后熔炉爆裂全体4＋存活敌人2灼伤，灼伤沿用敌方回合开始/两次结算规则。

所有非炮IV牌基础1费/升级0费，炮系基础2费/升级1费；升级不改分支数字，正文不重复费用或自动关键词。兵营实际升级和自动补兵统一查询当前等级/分支，保留等待进度；同级换分支没有免费召集，既有士兵保留原特性。所有塔III基础与IV强化合并一次，法师减敏捷不重复、炮塔每段+9不重复、兵营不额外召集骑士。圣骑士/蛮族/咏剑士/石像鬼共用基础兵与英雄召唤的三名名额；满员最早者自动退场，不算死亡。黑暗骑士仍为未启用设计。

本地验证：Build-General.ps1 Release零警告零错误；实际游戏/BaseLib程序集测试99模型、198描述、99升级颜色、8原版标签、16流血、39冷却灼伤、44基础塔士兵、37既有士兵显示、223英雄、58头像资源路由及152项IV专项通过。IV检查覆盖全部12张真实OnPlay、未达IV不激活、不可叠加上限、选塔描述、等级上限、不同系共存、各分支伤害/计数/召集、圣骑士自疗/圣击、咏剑士整次承伤、宝石充能/换目标/击杀爆炸、特斯拉格挡/多段/溢出溅射、诅咒追加/人工制品/时点/乘算。verify_character_assets.py验证42原版资源路径及仅DLL/清单包；17英雄头像裁切复核通过，git diff --check通过。

实际执行：python scripts/export_design_cards.py、python scripts/generate_card_catalog.py、./scripts/Build-General.ps1；dotnet build tests/KingdomGeneral.SmokeTests -c Release --no-restore -p:NuGetAudit=false；dotnet tests/KingdomGeneral.SmokeTests/bin/Release/net9.0/KingdomGeneral.SmokeTests.dll artifacts/KingdomGeneral/KingdomGeneral.dll "D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64" "D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib"；资源/头像脚本及Git差异检查。首次冒烟发现目录运行时95计数未迁移，已修正99并通过；首次编译发现AfterDamageGiven的dealer应为可空，按现装API修正。

限制与下一步：nativeRenderingTested=false。机制与文本是本地验证结果，不是游戏内验收；原生UI、整体平衡、完整多人及战斗继续存档未验收。下一步独立临时部署0.7.0后由用户复测；退出后删除本轮部署、核对本体/其他Mod基线、同步入口并保存通过的Git版本。最近验收仍v0.6.1，不能提前创建v0.7.0标签。上述早期“未编码/95运行时”段为历史设计记录，以当前状态和本段为准。

### 0.7.0临时部署与待用户复测

0.7.0已临时部署到D:\steam\steamapps\common\Slay the Spire 2\mods\KingdomGeneral，只包含本轮DLL与清单；receipt=installed-awaiting-user-test。进程检查确认部署时游戏已退出；game-iv-towers-before.json与game-iv-towers-after.json的6本体/8其他Mod SHA-256及完整文件集合一致。尚未收到本轮游戏内测试结果，不视为验收、不打v0.7.0标签。源码保存本地Git为待复测实现提交；最近已验收标签仍v0.6.1。

复测重点：图鉴新增六牌及退役两牌、1→0/2→1升级费用与正文不全绿；III上限/IV解锁后建设及分支切换；兵营补当前兵种、升级只召集一次、旧士兵保留能力与满员退最早者；咏剑士整次代挡、圣骑士自疗/两回合圣击、法师每回合第二技能且减敏捷一次、死灵墓两次行动补石像鬼；宝石8/14/20/26与换目标/击杀6，特斯拉溅射与群体+9，T200两枚10及钻地平台4+2灼伤，诅咒敌方回合开始4失血。塔与士兵美术仍使用原版占位；已有英雄头像保持。

下一步必须在用户测试结束并退出游戏后执行Deploy-General.ps1 -Mode Remove、python .work/iv-towers-baseline.py cleanup，并核对receipt=removed/目标不存在；修复反馈或确认通过后同步三个入口和Git验收版本。不得删除本轮以外文件或改本体。

### 0.7.1奥术弓手强化：用户指定修订

用户要求把奥术弓手的全体8穿透从每3次改为每2次，并在触发时向随机敌人施加1虚弱。按每两次合格单体攻击牌触发的箭塔行动计数，不按卡牌多段命中次数。先结算本次4穿透箭击，再结算全体8穿透，随后重新从存活可命中敌人随机选择虚弱目标；无目标不施加，人工制品沿用原版阻挡。跨回合、换分支计数保持；火枪手依旧每3次。

基础牌1费、升级0费，均解锁本箭塔IV上限并升一级、选择奥术弓手分支，到IV启用：单体攻击后随机4穿透；每2次行动全体8穿透＋随机1虚弱。升级只降费。同步结构化设计、CSV、总览卡牌段、Power与卡牌中文描述及虚弱悬停说明。0.7.0仍未游戏验收，正在准备0.7.1替代测试包；最近验收Git仍v0.6.1，不打新验收标签。

### 0.7.1奥术弓手强化：验证与部署

已完成代码及卡牌/Power/关键词悬停同步。专项增加首行动不提前触发、第二行动全体8＋随机1虚弱、切走/切回保留计数、第四行动再次触发、人工制品仅阻挡虚弱、两个敌人全体受伤而仅一名获得虚弱、全体伤害击倒末名敌人后安全跳过虚弱目标选择等检查。火枪手仍每3次，奥术弓手每2次跨回合累计；卡池数量、稀有度与费用不变。

Build-General.ps1与SmokeTests Release均零警告零错误；99模型、198描述、99升级着色、8标签、16流血、39法术灼伤冷却、44基础塔士兵、37显示、223英雄、58头像路由、158项IV专项全部通过，42原版资源路径检查通过。实际执行设计导出/目录生成、构建、dotnet build --no-restore与实际程序集SmokeTests、资源验证及git diff --check。nativeRenderingTested=false，游戏内复测尚未完成。

检查无SlayTheSpire2进程后，旧0.7.0按receipt执行Remove；game-iv-towers-cleanup.json记录6本体/8其他Mod SHA-256及完整集合一致，旧包未获得游戏验收。随后创建独立game-arcane-before.json并部署0.7.1，仅DLL/清单；game-arcane-after.json基线一致，receipt=installed-awaiting-user-test。源码/设计/验证保存为本地待复测Git提交，不打v0.7.0或v0.7.1验收标签。用户测试结束退出后必须执行Deploy-General.ps1 -Mode Remove与python .work/arcane-baseline.py cleanup，再按结果保存通过版本或修复。旧IV计数为历史记录，以本轮奥术弓手2次＋随机1虚弱为准。

### 0.7.2用户反馈：圣骑士轮替与塔悬停修复

用户指出圣骑士神圣打击未按预期生效，明确第1次本人回合末单体3、第2次本人回合末由圣骑士自己全体6，圣击替代普通攻击。按实体的回合末动作轮替计数，从召集当回合开始；自疗4仍本人回合开始。塔牌与Buff精简只保留效果，机制判定放专门悬停说明，不把伤害计算举例/源码术语写到牌面。新字段card_text为精简牌面，base_effect保留完整设计规则，生成器优先采用card_text；升级仅降费的12张IV正文保持不变。

已添加真实Hook.BeforeSideTurnEnd/Start反馈测试，初始运行退出1：Second paladin action through native hooks is only all-enemy six, not extra single three，准确复现召集当回合未计入旧回合开始计时，第二次动作仍只有单体攻击。旧代码也会在圣击前叠加普通攻击，旧直接调用测试错误期待3＋6。将按用户最新轮替规则修复，补全四塔I—III及12个IV分支、建设选项与卡牌的专门机制悬停，并让圣骑士意图显示下一次攻击类型。当前0.7.1测试反馈未通过，不创建验收标签；修复版为0.7.2，最近已验收仍v0.6.1。

### 0.7.2修复验证：圣骑士轮替与机制悬停

根因已验证：旧实现用回合开始累计圣击进度，召集时已经经过回合开始，因此第二次回合末没有圣击；旧代码还先执行普通攻击再额外圣击。真实Hook.BeforeSideTurnEnd/Start回归初始失败，修复后通过。现在以圣骑士实体的自然回合末行动轮替：召集当回合单体3，下一本人回合全体6，之后循环；神圣打击使用圣骑士为伤害来源并播放其攻击动画，不再先追加普通攻击。本人回合开始自疗4不变。攻击不受将军力量/虚弱或士兵虚弱影响、受目标易伤影响；头顶原生意图跟随下一动作切换3/6并显示神圣打击说明，行动后刷新本士兵意图。

牌面与Buff只保留简短效果；详细机制单独悬停：四种塔I—III、12种IV具名分支、IV解锁Power、四系建造选项、建设阵地与IV卡牌均接原版HoverTips。涵盖召集/兵种、箭塔行动、法师技能触发、炮塔加成、分支计数、诅咒/毒/虚弱/灼伤及特斯拉溅射范围。I—III与IV分支没有新增攻击或计数，仅补说明。圣骑士不再保留旧“额外圣击”规则；此前相关段落为历史，以本段为准。

设计数据新增card_text为实际精简牌面，base_effect继续记录完整规则；generate_card_catalog.py优先采用card_text。12张IV升级均仅降费，基础与升级正文一致。export_design_cards.py按所有卡牌字段的并集导出CSV，缺省字段为空，并在总览记录“游戏牌面”，解决首张牌没有card_text时的字段导出问题。生成器不覆盖既有C#逻辑。

验证：Release及SmokeTests零警告零错误；99模型/198描述/99升级着色、8标签/16流血/39法术冷却灼伤/44基础塔士兵/37旧显示/223英雄/58头像路由/158 IV专项及121反馈专项通过；42原版资源路径检查通过。121项覆盖召集当回合真实钩子3→6→3、本人伤害来源与倍率、自疗4及3/6原生意图、四塔各I/II/III的真正Power.HoverTips、所有12牌/选塔/IV Power/解锁Power机制悬停、本地化字段、升级正文一致及无源码术语。测试进程仅屏蔽Power.Icon的Godot原生加载后读取真实HoverTips，结束解除补丁，不改变生产图标；nativeRenderingTested=false，原生排列/动画仍待用户复测。

实际运行python scripts/export_design_cards.py、python scripts/generate_card_catalog.py、Build-General.ps1、dotnet build tests/KingdomGeneral.SmokeTests -c Release --no-restore -p:NuGetAudit=false、实际程序集SmokeTests、verify_character_assets.py及git diff --check。未重复不相关测试，没有临时日志或静态战斗状态；兵营补兵/IV费用与奥术弓手2次＋随机虚弱保持。

### 0.7.2临时部署与待复测

已确认游戏退出，按receipt清理未通过用户反馈的0.7.1临时DLL/清单与空目录；game-arcane-cleanup.json核对6本体/8其他Mod文件SHA-256及完整集合一致。独立game-tower-feedback-before.json随后建立本轮基线，0.7.2仅临时安装到mods/KingdomGeneral的DLL和清单，game-tower-feedback-after.json复核6本体/8其他Mod文件与集合一致；receipt=installed-awaiting-user-test。最近验收仍v0.6.1，不创建v0.7.2验收标签。

等待用户复测圣骑士召集当回合起3→全体6→3轮替、神圣打击攻击动画/头顶意图、自疗4，以及四系I—III/IV的简洁Buff正文与专门机制悬停。测试结束退出游戏后必须执行Deploy-General.ps1 -Mode Remove，并用python .work/tower-feedback-baseline.py cleanup复核本轮基线，更新三个入口后再保存验收Git版本。当前源码与设计保存为待游戏复测的本地Git提交。

### 0.7.2用户复测与清理

用户反馈“没有问题”，圣骑士3/6轮替与塔悬停功能通过本轮复测；同时要求继续修订塔展示文本，标题删除“机制”，自动钻地武器平台直接说明效果，全部塔措辞对照原版Power/卡牌。本次验收限于反馈覆盖功能，不扩大为完整玩法/多人/平衡验收。已确认无SlayTheSpire2进程，按receipt执行Remove删除本轮DLL、清单及空目录；python .work/tower-feedback-baseline.py cleanup复核6本体/8其他Mod SHA-256与完整集合一致，receipt=removed。源码构建包保留，保存本地Git v0.7.2；下一文本修订独立为0.7.3。

### 0.7.3塔文本修订约定

按用户要求，全部基础塔/IV分支悬停标题只显示塔名，删除“机制”；直接描述伤害、目标、层数、时点与次数，不用“释放熔炉爆裂/发射导弹/发射射线/溅射”等技能简称替代实际效果，不在展示文本写切换账本或判定举例。对照本机v0.111.0 PCK的中文powers/cards：势不可当的“每当你……时，对随机敌人造成X点伤害”、雷暴的出牌触发句式、神气制胜的回合内次数、万向斩的“对所有其他敌人造成等量的伤害”。Power沿用原版数值蓝色、词条金色；卡牌保留原版升级着色和独立费用。自动钻地武器平台完整效果：群体攻击牌无视格挡，每段伤害增加9点；每回合首次打出群体攻击牌后，对所有敌人造成4点伤害并施加2层灼伤。全部数值、费用与实际逻辑保持0.7.2。

### 0.7.3文本检查与验证

已逐项修订四种基础塔/12个IV分支Power正文和独立悬停、全部IV牌及四种建设选项。悬停标题仅显示塔名；显式补全随机/全体目标、“点伤害/层”、回合触发。T200直接写随机10点伤害2次，炙热宝石直接写8点起步、连续命中每次+6至26及击杀全体其他6点，特斯拉参照万向斩写对所有其他敌人造成等量伤害；自动钻地武器平台直接写群体攻击无视格挡/每段+9、每回合首次群体牌后全体4点伤害与2层灼伤，不出现熔炉爆裂。能力Power数值蓝色、机制词条金色，卡牌升级只降费、正文一致。

只修改展示文本与原有标题断言，不改实际机制。与v0.7.2结构化数据逐一比较：99张卡牌的全部非card_text字段和9种兵种数据一致。33项塔正文/悬停检查通过，16个机制悬停标题无“机制”，四个建设选项同步，十二张IV牌显示与Power一致。对照原版证据只读自D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck中localization/zhs/powers.json与cards.json，不修改或打包原作文件。

实际运行export_design_cards.py、generate_card_catalog.py、Build-General.ps1、SmokeTests Release构建与实际程序集测试、verify_character_assets.py及git diff --check：Release零警告零错误，99模型/198描述/99升级着色/8原版标签/16流血/39冷却灼伤/44基础塔士兵/37显示/223英雄/58头像/158 IV/121反馈全部通过，42资源路径通过。原生0.7.3文本排版未测试，不创建v0.7.3验收标签；最近验收v0.7.2。

### 0.7.3临时部署待复测

0.7.3已独立临时部署到mods/KingdomGeneral，仅DLL/清单，receipt=installed-awaiting-user-test。game-tower-text-before.json与game-tower-text-after.json核对6本体/8其他Mod SHA-256和完整集合一致。待用户复测塔标题、正文与卡牌的措辞/排版；退出游戏后按receipt执行Deploy-General.ps1 -Mode Remove，再用python .work/tower-text-baseline.py cleanup复核。当前只保存待复测Git提交，不创建v0.7.3验收标签。

### 0.7.3用户验收与清理

用户反馈“没有问题”，全部塔标题、直接效果描述和原版句式通过本轮复测。确认游戏退出后执行Deploy-General.ps1 -Mode Remove，删除本轮DLL/清单及空目录；python .work/tower-text-baseline.py cleanup复核6本体/8其他Mod SHA-256及完整集合一致，receipt=removed。更新三个入口，保存本地Git v0.7.3，未扩大为完整玩法/多人/平衡验收。用户同时授权继续同步全部99卡基础和升级描述，按原版中文描述修订，独立为0.7.4。

### 0.7.4全卡牌描述修订与编写规范

用户授权同步所有99张牌的基础/升级描述，并要求记录编写方法。本轮只修订展示文本，不更改费用、稀有度、牌型、目标、词条属性、数值和机制；已实装牌仍34种，其余65种是设计展示占位。保留base_effect/upgraded_effect作为完整设计规则，为全部牌提供独立card_text/upgraded_card_text作为实际基础/升级牌面；禁止把设计讨论、实现细节、费用升级说明放进描述。

编写卡牌描述时：先核对本机PCK中localization/zhs/cards.json的相近原版牌，再按同一语序写实际效果。伤害用“造成X点伤害”，全体/随机伤害必须写目标，多段用“两次/三次/四次/五次”；防御用“获得X点格挡”；负面状态用“给予X层……”或“给予所有敌人X层……”；抽弃牌用“抽X张牌”“丢弃X张牌”；失血/治疗用“失去/恢复X点生命”；触发用“每当你……时”“在你的回合开始/结束时”“每回合首次……”。条件效果明确“如果……”及收益，独立效果换行，避免一句串满。

费用只写EnergyCost属性，不把“1费/升级0费/效果不变”写进正文；消耗、保留、固有、虚无由CardKeyword自动添加，不手写重复词条。已实现英雄/塔/法术/冷却走现有自动关键词；展示占位的自定义关键词按现有展示路径保留，不能因描述修订赋予未实现冷却或战斗效果。格挡、力量、敏捷、虚弱、易伤、中毒、抽牌堆、弃牌堆、手牌等原版概念及自定义英雄/塔/法术/召集按标准金色词条；原版能量图标仅在已有DynamicVar支持时使用，不编造占位符。

已实现伤害/格挡及英雄即时数值继续使用DamageVar/BlockVar和{字段:diff()}，数值由逻辑提供；静态占位牌以基础/升级牌面逐段比较生成局部IfUpgraded:show，仅变化的数字或文字标绿，整段共同文本必须放在分支外。仅降费升级正文相同；升级添加标准词条通过属性自动显示。必须运行真实GetDescriptionForPile与GetDescriptionForUpgradePreview验证基础、升级、关键词次数、颜色和所有字段格式，不能用普通描述替代升级预览。

修改流程：先核对总览/设计JSON与实际实现，编辑card_text及必要的upgraded_card_text，不改判定数据；执行export_design_cards.py同步总览和CSV，再generate_card_catalog.py同步运行时本地化（不覆盖C#卡牌逻辑），构建并验证198描述/99升级着色及相关回归，人工检查不同牌型/单体全体/多段/条件/英雄/法术/塔/多人和远古牌。最后更新AGENTS.md、开发文档与总览，复述代表卡基础和升级效果；游戏通过后清理临时包、复核基线并保存验收Git标签。

原版参考：本机v0.111.0痛击/中和/带毒刺击的伤害+给予状态，双重打击的多段，杂技/耸肩无视的独立换行，祭品的失血/能量/抽牌，头槌的牌堆，致命毒药/毒雾的状态语序，万向斩的其他敌人，集结/抱团的所有玩家句式。原作数据只读，不复制游戏资源到发布包。

### 0.7.4全卡文本验证与后续

全部99张牌提供独立基础/升级牌面，保留完整设计数据和判断细则。已逐张核对单体/全体/随机、多段、条件、英雄即时/驻场、法术冷却、建设/IV塔、召集、辅助能力、多人和远古文本，去除升级备注与源码术语，统一“点伤害/点格挡/点生命/层状态”、原版“给予/丢弃”和独立效果换行。使用card_text/upgraded_card_text同步JSON/CSV/总览中的两份游戏牌面，未来不能用“升级后效果不变”等说明当实际升级正文。已实装动态字段继续用diff()，占位描述局部对比标绿。标准关键词仍通过属性，仅降费升级正文不变。

与v0.7.3独立比较：99张卡所有非展示字段、9种兵种数据和10张起始牌组完全一致；正式C#源码无差异。独立检查198文本无Power/Buff、即时、效果不变、费用降至、存活可命中等说明，数值单位和金色标签完整。说明展示不等于新效果实装，65种占位仍不执行设计效果。

实际运行export_design_cards.py、generate_card_catalog.py、Build-General.ps1、SmokeTests Release构建和实际程序集检查、verify_character_assets.py、git diff --check以及对v0.7.3的JSON/C#差异检查。Release零警告零错误；99模型、198描述、99升级着色、8标签、16流血、39冷却灼伤、44基础塔士兵、37显示、223英雄、58头像、158 IV、121反馈及42资源路径全部通过。nativeRenderingTested=false，本轮新的换行密度/长牌排版与图鉴原生显示待用户复测；不创建v0.7.4验收标签。上一版v0.7.3已经按用户反馈清理并保存验收标签。

下一步独立临时部署0.7.4，复测图鉴各类基础/升级牌面、仅变化部分标绿、费用与消耗/保留等词条、英雄和IV长牌排版。用户退出后按本轮receipt清理、核对独立基线并更新三个入口，最后保存通过的Git版本。描述编写规范见本文件“0.7.4全卡牌描述修订与编写规范”，以后增改牌必须遵循。

### 0.7.4临时部署与待复测

已独立临时部署0.7.4，仅mods/KingdomGeneral内DLL/清单；receipt=installed-awaiting-user-test。game-all-card-text-before.json与game-all-card-text-after.json核对6本体/8其他Mod SHA-256和完整集合一致。待用户检查图鉴各类基础/升级牌面、词条与长牌排版；退出后执行Deploy-General.ps1 -Mode Remove和python .work/all-card-text-baseline.py cleanup，更新入口并保存通过版本。当前仅待复测本地Git提交，最近验收仍v0.7.3。

### 本轮电云收益修订与资源牌设计

本轮追加工作记录：七张正式牌直接修改原条目，不增加设计修订章节。阵地重整改6元3士兵，0费无消耗、扣最多6金币并召集3民兵，用户选择不足金币仍召集；玄奥研究保留1/0费消耗，将选中手牌法术本战设0；放血射击取消每回合首次限制，每次箭塔行动后对存活目标3流血；附魔护甲1/1费、每兵给将军3/4格挡；高效补货保留2/1费，每次施法后刚使用副本本战-1费用最低0，移除旧缩冷却与抽牌；联合阵线1/0费，四塔行动每回合一次2能量和抽2；知识之卷（用户写券）保留原名及ID，3/3费、50/100%全部我方对敌伤害倍率，用户确认塔/士兵/英雄被动/持续伤害均纳入，自伤/生命支付仍排除。配套士兵格挡、费用修饰与伤害口径同步原机制章节。卡总数/分布保持，运行时仍0.7.5，本轮未编码、构建、部署或游戏验收。

本轮文档验证：export_design_cards.py导出99牌/9兵种通过；独立检查恰好七张正式牌变化，金币不足仍召集/零费与消耗去除、玄奥设0、放血取消首次、附魔1费3/4格挡、高效真实副本逐次减费、联合1/0与2能量、知识3费50/100%全伤害范围均一致。99条CSV与总览基础/升级牌面逐一对应，卡池分布/ID/牌型/稀有度/兵种/起始牌组保持，无新增修订标题；src/tests/scripts与HEAD无差异，git diff --check通过。只验证设计数据，本轮未生成目录、构建、部署或游戏测试，保存本地设计提交，不创建验收标签。

用户明确电云每回合首次将军直接攻击伤害的金币由2改为7；格挡6/9、士兵治疗4/6、1费及伤害来源/正生命伤害/每回合一次/切换不刷新规则全部不变。这一项按已明确数字单独落实为0.7.5；其余资源和四建造牌数字先写草稿，用户追加希望选中指定卡降费，并确认“加费”指可复用能量回复。改造原有再来一波！、军粮、商人行会、玄奥研究即可保持88常规/99完整、稀有度及牌型分布，不需退役卡或新增ID。

已确认无游戏进程后清理0.7.4临时DLL/清单及空目录，game-all-card-text-cleanup.json复核6本体/8其他Mod SHA-256和完整集合一致，receipt=removed。用户本轮提出设计修订，未明确反馈0.7.4文本验收，因此不创建v0.7.4标签；最近验收仍v0.7.3。原版参考只读本机PCK中文卡牌和Turbo/ChargeBattery/Bloodletting/Outmaneuver源码，准确中文为内核加速/充电/放血/抢占先机。基础效果数值是Mod草稿，不声称等同原版牌。

### 本轮资源与建造牌数值草稿（待审阅）

当前资源/建造设计直接见正式cards和总览原条目，无新卡或删卡，88常规/99完整。四普通建造均1/0费且升级只降费，基础数值为箭塔3×2、兵营4格挡、法师抽1、炮塔全体6。军粮人数供能、商人行会塔系供能、再来一波2/3能量及玄奥研究持续法术减费已写正式设计。英雄新增双英雄模式例外，塔增伤覆盖箭/炮/法师I—IV所有行动；当前常规30攻击/34技能/24能力。运行时保持0.7.5，后续实现以正式cards为准。

推荐两张可复用能量牌：

- **再来一波！**（罕见技能，0费，升级仍0费，不消耗）：基础“获得2点能量。所有敌人获得1点力量。”升级获得3点能量，敌人仍获得1点力量。取消旧抽2张牌和消耗，升级从降费变为能量增长。每次使用都支付敌人力量代价，以提前迎战取得额外资源为主题；参考内核加速的可复用即时收益＋代价结构。
- **军粮**（普通技能，1费，升级仍1费，无消耗；用户已选）：基础“获得6点格挡。每有一名士兵，获得1点能量。”升级格挡9，回复规则不变。每名本人存活士兵即时回复1能量，最多3；正常支付1费后，0/1/2/3名士兵净能量变化为-1/0/+1/+2。撤下固定2能量与延迟补给稿，不提高最大能量。

指定降费的推荐组合：

- **商人行会**（罕见技能，0费，升级仍0费，无消耗）：每有一种已建防御塔，获得1点能量并抽1张牌，最多获得2点能量并抽2张牌。基础/升级相同；取代旧选定塔牌降费。只按本人已建的四种塔系计数，IV分支与解锁Power不重复计数。
- **玄奥研究**（稀有技能，1费、升级0费，消耗）：基础与升级同为“选择一张手牌中的法术牌，使其在本场战斗的费用变为0。”取消旧抽2/3张和下一张法师塔优惠。消费一张研究牌，给选中的真实法术副本持续收益；进入冷却、再回抽牌堆应保留本战降费，不缩冷却、不改永久牌组。参考原版战斗费用修饰形式。目标仍通过牌内选牌，保持Self属性。

已提供替代组合：商人行会保持上述临时优惠，玄奥研究改为0费、无消耗，选一张手牌法术本回合减1/2。两张都可复用但优惠都限本回合；其余数字不变。用户旧选择现由本轮新商人行会效果覆盖；玄奥研究持续法术降费保持。能量与建造数字仍为草稿。另一较小范围路线是只改再来一波！、保留军粮格挡＋抽牌，减少改动但缺少延迟能量。当前组合提供有代价的即时能量、兼顾格挡的即时能量、当前塔牌优惠和持续法术费用；军粮不再采用下一回合储备。

四张普通建造牌：

- **修筑箭塔**：1/0费，基础与升级均随机3伤害两次，建造或升级箭塔。
- **征召步兵**：1/0费，基础与升级均4格挡，建造或升级兵营。
- **设立法师塔**：1/0费，基础与升级均抽1，建造或升级法师塔。
- **架设炮塔**：1费、升级0费，基础与升级均对所有敌人造成6点伤害，建造或升级炮塔。

牌面独立效果换行，升级只把变化数值标绿，费用/消耗等走属性。实施草稿先结算特色即时效果，再执行普通建设。两种附伤是技能牌的独立塔伤害：箭伤沿用不吃力量/虚弱/易伤；炮伤不吃力量/虚弱、吃易伤与格挡。它们不属于将军攻击牌，不触发电云/波恩哈特，不额外享受炮塔只作用群体攻击牌的+3/6/9或穿透，也不触发单体攻击牌监听。现有将军第二张技能、技能＋攻击等牌型计数保持。满级时不升级，但卡牌即时效果仍能结算；等级上限/IV分支解锁、实际升级立即召集和3名上限保持。

已确认的军粮、修筑箭塔、商人行会、玄奥研究已合并general-cards.json的正式cards及总览逐牌条目；其余未确认提案仍独立保留，运行时尚未同步。将军当前17英雄/12 IV塔/8兵种保持。用户审阅后，再合并正式牌面/效果并同步目录、实际命令/修饰器、升级字段及有意义的回归。


### 0.7.5电云7金币本地验证

只更改GeneralHeroPower的GainGold(2)为7，中文Power及电云基础/升级牌面同步，金币次数/来源条件完全不变。即时效果基础1费6格挡＋全士兵恢复4生命，升级1费9格挡＋全士兵恢复6生命；均切换电云，每回合首次将军攻击牌对敌人造成正生命伤害获得7金币。切换同回合不再给金币，下一本人回合能再给7；自伤、原版Decay/Burn、纯格挡、塔/士兵/技能/被动/持续伤害不触发。

Build-General.ps1与SmokeTests Release零警告零错误；99模型/198描述/99升级着色/8标签/16流血/39冷却灼伤/44基础塔士兵/37显示/223英雄/58头像/158 IV/121反馈/42资源路径全部通过。原有223英雄测试更新7金币、同回合重伤害与换英雄保持7、下一回合累计14断言，其余即时英雄矩阵保持；未新增镜像实现测试。实际运行设计导出/目录生成、构建、真实程序集SmokeTests、资源检查、数据范围差异和git diff --check。

当前没有临时部署，receipt=removed，mod目录不存在；artifacts中保留0.7.5本地构建包，游戏内7金币未复测，不创建v0.7.5标签。0.7.4没有显式验收，不补打标签；最近验收仍v0.7.3。下一步审阅资源/建造草稿，再同步正式实现并统一安排临时复测；不为未确认的数字新增基础设施。

### 指定降费组合：用户已选择

用户最新已撤下商人行会选定塔牌降费，改为每种已建塔系获得1能量并抽1，最多2能量/2抽牌；玄奥研究1/0费、消耗，一张手牌法术本场战斗费用设为0。这两张的方案按选择记录，不再标为偏好未回复。能量回复牌与普通建造附带效果数字尚未得到用户审阅；正式目录及其战斗逻辑本轮仍原值，待下一步整体同步实现。电云7金币的单独实装与本地验证事实保持，无新部署/验收标签。

### 修筑箭塔与军粮：最新设计修订

用户指定普通建造牌修筑箭塔的随机伤害为基础3、升级5，各两次；保留1费技能及建造/升级箭塔。当前补充建议每段分别随机选择当前可命中敌人，可重复命中；不更改I—III箭塔Power或任何IV分支。用户要求军粮改为当回合收益的可复用能量牌；当前建议基础/升级均1费、不消耗，获得6/9格挡及2能量，正常支付后净增加1能量。方向已确认，军粮具体数字仍是建议，撤下下一回合能量稿。

本轮只更新card_revision_proposals及三个入口；正式99张cards、运行时本地化、C#逻辑、费用/牌型/稀有度与既有机制均保持。下一步继续审阅剩余资源与建造牌数字，再统一同步正式数据并编码；无临时部署或新验收标签。

本轮文档检查：export_design_cards.py导出99卡牌/9兵种通过，generate_card_catalog.py --check通过；独立比较确认只有提案数据改变，正式设计及已选降费组合保持，三个入口同步。git diff --check通过；本轮未构建、未游戏测试。保存为本地设计提交，不创建Mod验收标签。

### 军粮：按士兵人数回复能量（已确认设计）

用户提出依据士兵人数或总生命决定军粮回能量，并选择问题中的人数方案：基础/升级均1费、无消耗，获得6/9格挡，每名本人存活士兵回复1能量，最多3。正常支付费用后，0/1/2/3名士兵的净能量变化为-1/0/+1/+2；无士兵仍获得格挡。能量效果结算时统计本人存活士兵实体，不计英雄Power、其他玩家或敌方单位；不召集、牺牲或治疗士兵，升级只提高格挡。该方案不改变已定兵种和三名上限。

未选总生命方案仅作对照：回复为存活士兵当前总生命除以10、向下取整，最多3；会奖励高生命兵种与维持健康，但受伤会降低收益。三名满血民兵总生命18时，人数方案回复3，总生命方案回复1；三名满血骑士总生命30时，两者均回复3。对照公式与示例不写入当前军粮牌面，也不作为实施规则。

仅更新提案JSON与三个入口。正式99牌、C#、运行时描述及已选降费方案保持；无临时部署或新验收标签。下一步继续审阅其他未明确数字，再统一同步正式数据并编码已确认方案。

本轮文档检查：export_design_cards.py导出99牌/9兵种、generate_card_catalog.py --check和独立范围比较通过；仅军粮提案与入口状态改变，正式设计与其余卡牌提案保持。未构建、未游戏测试；本地Git保存设计，不创建验收标签。

本轮实现工作记录：用户授权实现全部基础和单人牌，明确排除5多人和2先古牌。0.8.0以正式cards为准，将58张占位模型接入GeneralActionCard，保留独立稳定文件与ID；同步全部费用/牌型/词条和动态伤害、格挡、抽牌。新增12种能力Power、两种临时Power，双英雄互斥与顺序替换，命令额外塔行动、炮塔贡献增伤、箭塔放血与联合阵线行动记录，士兵力量/最大生命/独立格挡/攻击意图数值，10张实际法术的冷却与原生费用修饰。知识之卷用户新增不可叠加，重复打出保留较强50/100%，DOT由Applier归属；仅原版中毒的我方知识来源接入定向Tick适配，排除所有自伤与生命支付。没有实现多人牌、先古牌、遗物、药水、事件或对话。

执行验证：export_design_cards.py与generate_card_catalog.py；Build-General.ps1 Release零警告零错误；SmokeTests Release及实际程序集运行通过99模型/198描述/99升级着色/8原版标签/16流血/39原冷却灼伤/44基础塔士兵/37显示/223英雄/58头像/158 IV/121塔反馈/177新增牌检查，新增检查执行全部58张基础和升级，并验证典型伤害、能量、选择、真实费用、士兵格挡、双英雄、知识不可叠加和持续伤害归属。verify_character_assets.py通过46资源路径，包仅DLL/清单。升级不变字段不调用UpgradeValueBy(0)，禁止误标绿；SharedCardPower数值不作即时效果，按当前层数显示Buff描述。nativeRenderingTested=false，仍需游戏内复测；不打v0.8.0验收标签。下一步临时部署并等待用户反馈，测试退出后仅删除本轮DLL/清单及空目录，复核本体与其他Mod基线。

本轮部署记录：确认SlayTheSpire2无进程，python .work/solo-cards-baseline.py before核对上次清理基线，6本体/8其他Mod一致；Deploy-General.ps1 -Mode Install成功，仅指定mods/KingdomGeneral两个文件；after核对0.8.0清单及receipt哈希、完整集合一致。receipt=installed-awaiting-user-test，原生画面与整局组合需用户测试。最新新增卡检查177项含原版中毒预测、实际结算及较强知识覆盖，源码/测试保存为待游戏验收提交；不创建新验收标签。

本轮反馈修复记录：0.8.0用户反馈修筑箭塔、架设炮塔应为攻击牌，团队精神升级无提升；用户选择团队精神保持1费、驻场英雄抽2，并要求验证冰刺力量、本能附魔、知识之卷。先增加真实牌型/目标断言，对原0.8.0包复现失败（Archer construction is a random-target attack），根因是正式JSON与运行时元数据仍为Skill/Self；伤害命令本身已走原生攻击。改为Attack/RandomEnemy与Attack/AllEnemies，不增加独立增伤分支。团队精神使用原生抽牌命令1/2，正式cards、CSV、总览原条目与本地化同步；常规32攻击/32技能/24能力，完整33攻击/40技能/26能力，原版统计不改。

本轮冰刺验证：实际DLL核对Instinct仅接受攻击牌、PoweredAttack伤害倍率2；Hook.ModifyDamage先附魔、再战斗加法、最后乘法。测试最初预期力量也被本能翻倍，与原版实际3005不符；查明原版顺序后修正测试公式，冰刺无需代码补丁。24组覆盖基础15%/升级20%、力量0/5、本能无/有、知识0/50/100；10000最大生命基础冰刺在力量5＋本能＋知识50%时造成4507，升级知识100%时8010。原生末尾向下取整。另验证建设攻击触发新建箭塔、现有II炮塔+6与穿透后升III、不推进法师技能计数、电云7金币；团队精神有/无英雄的基础升级抽牌与攻击次数。

本轮执行：export_design_cards.py、generate_card_catalog.py及--check；Build-General.ps1与SmokeTests Release零警告零错误，真实程序集99模型/198描述/99升级着色及218单人牌检查通过，既有流血16/冷却灼伤39/塔士兵44/显示37/英雄223/头像58/IV158/反馈121保持通过。verify_character_assets.py通过46路径与2文件包。0.8.0退出进程后after归属/哈希检查、Deploy-General.ps1 -Mode Remove、cleanup对照通过，receipt=removed且目录不存在；6本体/8其他ModSHA256与集合一致。0.8.0不验收不打标签。下一步独立部署0.8.1复测三张牌，收到通过反馈并退出后再清理及创建v0.8.1验收标签；全局组合平衡、战斗续存及多人未验收。

本轮0.8.1部署：builder-feedback-baseline.py before对照0.8.0清理快照，Deploy-General.ps1 -Mode Install和after通过；仅指定mods/KingdomGeneral两个文件。receipt=installed-awaiting-user-test；game-builder-feedback-before/after.json证明6本体/8其他ModSHA256及集合一致。本轮源码、正式设计和验证记录保存待复测Git提交，不创建验收标签。用户测试完成退出后必须Remove、cleanup对照，再按反馈保存验收版本。

本轮塔触发检查：用户明确“触发N次xx塔效果”指当前基础行动（游侠每次4伤害＋1中毒），随后确认额外行动也推进火枪手、奥术弓手、死灵墓计数，达阈值正常结算。审计当前全部3张命令牌：双箭齐发Arrow(1/2)，加攻击牌正常箭塔触发合计2/3；王国防空战Mage.Act一次；终结一钉Arrow(3/4)，本身技能不追加自然箭塔触发。所有路径共用实际Act，逐次随机选存活目标、执行当前等级/分支攻击与附带状态、推进相应行动阈值；游侠回合减力量独立BeforeHandDraw不被额外推进，法师额外行动不占用或刷新正常第2技能触发。本轮无需更改运行时。

新增36项实际命令断言：两个升级状态×游侠/火枪手/奥术弓手×双箭齐发/终结一钉，验证确切总伤、逐次中毒、周期爆发/虚弱与回合力量计时不推进；魔法师验证8穿透/敏捷/诅咒一次，死灵墓第二次才召集1名，炙热宝石连续射线8→14。SmokeTests Release零警告零错误，单人牌218→254项及99升级着色、全部既有机制回归通过。正式JSON、总览原条目、CSV、AGENTS同步规则，牌面基础/升级文字与运行时代码不变。0.8.1临时部署继续等待复测，不覆盖或撤除正在测试的包；测试结束退出后按既有独立receipt/基线清理，最近验收仍v0.7.3，无新验收标签。

本轮对话实现工作记录：用户要求补齐全部先古之民与建筑师对白以解除通关问题，授权采用总览已有内容。首先用实际TheArchitect.DialogueSet/GetValidDialogues重现将军无候选失败，原版LoadDialogue调用Rng.NextItem且禁用ANY回退；文本为空也会使后续WinRun访问Dialogue.EndAttackers异常。BaseLib3.4.7 AddAncientDialogues在PopulateLocKeys前解析自定义角色键，AncientDialogueUtil默认将普通NPC第1/2组绑定1/4访问索引；本轮Priority.Last前缀在BaseLib之后仅整理将军分组为正式0/null访问索引，建筑师0/1/2/null胜利索引。新段字符/行/按钮键按实际角色Id和r重复后缀生成；每行传入空SFX，正文不调用军令伤害命令。原版会话分组、全局首次见面、ANY池与其他角色、选项奖励、保存与胜利结算均保持。

嵌入dialogues.json保存21稳定文案ID/57句，sync_dialogue_catalog.py从总览原对白段生成并纳入Build检查。GeneralDialoguePatches调用LocTable.MergeWith与BaseLib实际解析器，语言LoadTable重载只注入原版ancients表中自有键；不写游戏语言文件。全部建筑师段Start=None、End=Both，保留模板已提供的原版攻击VFX；末句由实际CreateOptionForCurrentLine生成WinRun按钮。全局首次相遇可占用角色索引0，本轮沿用原版优先、不新增补播/已看存档；文本不固定礼物或代价。

本地验证：本机sts2.dll与BaseLib3.4.7定向反编译核对AncientDialogueSet/AncientDialogue/AncientEventModel/TheArchitect/AncientDialogueUtil/AddAncientDialogues/LocManager/LocTable/EventOption；反编译仅.work保留不提交。实际BaseLib前缀与Mod前缀共同运行，418项检查覆盖21段57句、9组、重填不重复、其他角色和全局首遇不变、0至int.MaxValue候选非空、重复行与36中间按钮键、建筑师既有胜数和末句WinRun、语言重载、自有关键用户原话。测试语言表增加真实英语fallback，修正仅中文表遗漏PROCEED公共键造成的测试夹具错误，不为该夹具问题打运行时补丁。Release/SmokeTests零警告零错误，254单人牌及既有完整机制/描述着色回归保持。实际尾声动画和RunManager.WinRun执行未在无渲染测试中运行，需游戏验证，不声称整局已通关。

临时包交接：用户确认游戏已退出，确认进程无SlayTheSpire2；builder-feedback-baseline.py after、Deploy-General.ps1 -Mode Remove、cleanup通过，0.8.1仅两本轮文件及空目录被删除，receipt=removed；6本体/8其他ModSHA256及完整集合一致。0.8.1无显式通过反馈，不创建v0.8.1标签。下一步独立部署0.8.2，复测先古之民/建筑师对白、继续按钮、攻击收尾和正常胜利结算；退出后清理本轮包、复核独立基线，再按用户反馈提交验收并创建版本标签。

本轮0.8.2部署记录：确认游戏已退出；dialogues-baseline.py before对照0.8.1清理快照，Deploy-General.ps1 -Mode Install与after通过，仅指定mods/KingdomGeneral的DLL/清单。6本体/8其他ModSHA256及完整集合一致，receipt=installed-awaiting-user-test。418对话与254单人牌检查通过，46资源路径/2文件包通过，源码及三个入口保存待复测Git提交。下一步由用户重启并测试先古之民对白和建筑师末句胜利结算；退出后Remove、dialogues-baseline.py cleanup、复核基线，再按验收反馈保存版本标签。

本轮0.8.2验收与遗物交接：用户确认“可以正常通关”。进程检查无SlayTheSpire2，dialogues-baseline.py after、Deploy-General.ps1 -Mode Remove、cleanup均通过；仅删除本轮DLL/清单及空目录，6本体/8其他Mod SHA256及集合保持。同步三个入口，保存本地Git v0.8.2验收版本。下一步实现总览六件遗物；用户明确腐化艾纳妮之泪由欧洛巴斯先古遗物升级初始遗物取得，不能加入普通奖励/商店池。

本轮0.9.0遗物实现：用户授权六件专属遗物并明确升级由欧洛巴斯先古遗物取得，追加要求计数显示参考开信刀。实际DLL核对CustomRelicModel.GetUpgradeReplacement及BaseLib StarterUpgradePatches，接入原版TouchOfOrobas.SetupForPlayer/AfterObtained/RelicCmd.Replace，不修改先古选项或普通掉落。GeneralRelicPool含六件图鉴，GetUnlockedRelics仅四件普通专属，初始从铁甲燃烧之血替换为艾纳妮之泪。BeforeSideTurnStart一次选择空塔位并构建I塔，兵营即时召集及自然补兵进度验证。圣剑在AfterOsty末端拦截致命失血、按70%整数恢复，WasUsed原生保存，归零备用回调，后续伤害照常。战锤第三攻击后6全体+1虚弱；水晶实际末次回放冷却初始化时第一次>=2减1；宝石输出塔RecordAction后4穿透，不计兵营或递归。

计数采用原版ShowCounter/DisplayAmount/InvokeDisplayAmountChanged，战锤0—3、水晶与宝石0—1、圣剑剩余1—0；本人回合/战斗重置和图标状态更新，原生数字层无需补丁。84项真实程序集遗物检查通过，涵盖BaseLib池/本地化/欧洛巴斯实际替换、四系选塔及占位、兵营计时、致命伤害0、整局保存与原生序列化还原、流血归零保护、回放/消耗/冷却到期、计数事件、敌人易伤/知识倍率及玩家隔离。初测发现Unpowered不吃原版易伤，改复用独立被动伤害标记，排除力量/虚弱和直接攻击英雄响应而保留易伤与知识。测试缓存用原版AssemblyInfo测试映射和ModelIdSerializationCache初始化，不读写用户存档。

执行Build-General.ps1和SmokeTests Release均零警告零错误；99模型/198描述/99升级着色、254单人牌、418对话以及既有16/39/44/37/223/58/158/121回归保持；verify_character_assets.py新增六遗物小图/轮廓/大图校验，64路径及仅DLL/清单包通过。图标暂用游戏原版资源，未作美术生成。下一步独立临时部署0.9.0，用户复测开战选择、计数数字和欧洛巴斯升级及四件专属效果；测试退出后清理、核对基线，再创建验收标签。nativeRenderingTested=false，不以本地存档还原测试替代真实游戏读档验收。

本轮0.9.0临时部署记录：确认无SlayTheSpire2进程，relics-baseline.py before对照0.8.2清理快照通过；Deploy-General.ps1 -Mode Install及after通过，6本体/8其他Mod哈希与集合一致，仅本轮DLL/清单，receipt=installed-awaiting-user-test。提交待复测源码/文档/检查，不创建v0.9.0验收标签。0.9.0已临时部署到指定mods/KingdomGeneral，仅DLL/清单，receipt=installed-awaiting-user-test；game-relics-before/after.json的6本体/8其他Mod SHA256及完整集合一致。用户测试结束并退出后必须执行Deploy-General.ps1 -Mode Remove及python .work/relics-baseline.py cleanup，再按反馈保存验收版本。

本轮遗物完整性复核：用户要求检查全部遗物是否实现。逐件对照总览原条目与GeneralRelic/六个具体模型、GeneralRelicPool、General角色入口、GeneralSpellCard冷却入口及GeneralTowerCmd行动入口，六件均有实际代码。复核BaseLib实际StarterUpgradePatches与TouchOfOrobas替换，未新增自定义古神选项。执行SmokeTests Release零警告零错误，84遗物专项及此前254单人牌/418对话和全部机制回归再次通过；verify_character_assets.py 64路径/2文件通过，relics-baseline.py after归属和6本体/8其他Mod哈希及集合一致。未改玩法或替换临时包，不标为游戏验收。0.9.0仍临时部署，测试结束退出后清理；后续处理反馈并按验收保存标签。

本轮0.9.2遗物品质调整：用户先要求至少1件商店，后明确四件额外专属每种品质各1件，最终采用普通阿努瑞水晶、罕见远古战锤、稀有艾纳妮圣剑、商店烈阳宝石。直接修改总览原条目及RelicRarity，所有效果、稳定ID、计数和初始两种保持。本机MerchantInventory有Shop品质遗物槽，RelicGrabBag按品质独立队列初始化；90项检查新增原生Shop抽取、Common/Uncommon/Rare分别获取对应模型及普通抽取不移除Shop队列。新品质针对新冒险初始化，不修改用户已有存档袋。Build-General与SmokeTests Release零警告零错误，全部回归保持。确认游戏无进程，旧0.9.0及中间0.9.1各按receipt删除两文件/空目录并复核6本体/8其他Mod基线；无显式验收，不打标签。下一步部署0.9.2并由用户复测，退出后清理并保存验收。

本轮0.9.2部署记录：确认无SlayTheSpire2进程，relic-qualities-baseline.py before对照0.9.1清理快照、Install及after通过。0.9.2已临时部署到指定mods/KingdomGeneral，仅DLL/清单，receipt=installed-awaiting-user-test；game-relic-qualities-before/after.json的6本体/8其他Mod哈希及完整集合一致。测试结束退出后执行Deploy-General.ps1 -Mode Remove及python .work/relic-qualities-baseline.py cleanup，复核基线后再保存验收标签。 未启动游戏，不把90本地检查计为游戏验收；源码/正式设计与技术记录保存待复测Git提交。

本轮0.9.3遗物规则实现：用户明确只有远古战锤保留图标数字；战锤改为每3张攻击触发6全体＋1虚弱，本轮采用跨回合累计、每战清零。同回合第3/6/9张均触发，技能/能力、重复回放、塔/士兵不推进，显示0/1/2，2时原生高亮，触发后归零继续。移除水晶/圣剑/宝石的ShowCounter、DisplayAmount及数字通知，不删除水晶回合标记或圣剑SavedProperty整局标记。

烈阳宝石从RecordAction的4穿透附伤改为Build实际等级增加后回复1能量，四塔系合计每本人回合一次，含III→IV，满级无效建设及同级IV换分支不占次数。采用持有者PlayerCombatState.TurnNumber识别新回合，避免初始泪比宝石更早执行时重复重置使用标记。预建属于实际建造：首回合奖能在AfterEnergyReset发放，避免原版能量重置覆盖；两座预建仍只奖一次，反向遗物顺序相同；中途Play阶段取得宝石立即奖能。实际DLL核对PlayerTurnPhase和AfterEnergyReset、PlayerCmd.GainEnergy，未写本体/其他Mod或用户存档。

本地执行Build-General.ps1、dotnet build SmokeTests Release及实际程序集测试，零警告零错误；132遗物检查、99模型/198描述/99升级着色/8原版标签、16流血/39冷却灼伤/44塔士兵/37显示/223英雄/58头像/158四级塔/121塔反馈/254单人牌/418对白通过。verify_character_assets.py 64路径及2文件包通过，git diff --check通过。旧0.9.2在无游戏进程后按receipt Remove，仅删本轮两个文件/空目录；relic-qualities-baseline.py after及cleanup核对6本体/8其他Mod SHA256与完整集合一致，旧版未验收不打标签。正式总览原遗物条目及药水联动边界、AGENTS与本文同步；卡牌/兵种/CSV不变。下一步独立部署0.9.3复测数字隐藏、战锤重复与跨回合、宝石预建/建设回能；退出后按新receipt清理并核对game-relic-rules-before.json，再按反馈保存验收版本。

本轮0.9.3部署记录：确认无SlayTheSpire2进程；独立relic-rules-baseline.py before对照旧0.9.2清理快照通过，Install和after通过。0.9.3已临时部署到指定mods/KingdomGeneral，仅DLL/清单，receipt=installed-awaiting-user-test；game-relic-rules-before/after.json的6本体/8其他Mod SHA256及完整集合一致。测试结束且退出游戏后必须执行Deploy-General.ps1 -Mode Remove及python .work/relic-rules-baseline.py cleanup，再按反馈保存验收标签。 本轮代码/正式设计/技术记录保存本地Git待复测提交，不创建v0.9.3验收标签，最近验收仍v0.8.2。

本轮0.9.4反馈检查：用户确认使用控制台Mod且完整列表中也找不到六件遗物。通过本机实际程序集识别FreeLoadout 0.11.0，其AddRelicsTab从ModelDb.AllRelicPools/AllRelics枚举，未按解锁、将军或名称过滤。实际源集合包含6件，真实SearchKeyOf中文名及运行时ID全部通过；原版控制台完成提示和ID取物也通过。原版中文名/设计ID不支持属于另一入口的正常限制，不能解释本次面板症状，未增加无关别名补丁。NRelic.Create/Reload未查询计数，因此已复现的无Owner战锤ShowCounter空引用是独立预览问题，不能声称它造成整表缺失。

图鉴锁定的失败复现：旧GeneralRelicPool.GetUnlockedRelics排除Starter，使UnlockState.Relics遗漏艾纳妮之泪及腐化版；SeenByDefault只标已见，不解除该锁定。0.9.4改为解锁AllRelics，真实RelicGrabBag.Populate(Player,Rng)仍过滤Starter，测试确认两个初始遗物均在图鉴解锁集合、四个正常品质在奖励池且共享原版遗物保留。GeneralRelic.InCombat新增Owner空值保护，未取得的预览副本安全隐藏数字；战斗内战锤计数保持。

商人行会正式条目直接更新：基础/升级均0费、无消耗，每种已建塔系获得1能量并抽1、各上限2；升级独立额外抽1，无塔也抽1、最多3张，能量仍最多2。GeneralActionCard实际Draw命令加V(0,1)，同步JSON/CSV/总览原条目/嵌入牌面；真实升级预览仅新增抽牌句标绿，原正文不变绿。新增0—4塔系×基础升级30项出牌检查，测试升级正文新增效果的独立预期。

执行：python scripts/export_design_cards.py、generate_card_catalog.py；Build-General.ps1 Release零警告零错误；SmokeTests实际程序集135遗物/38目录预览/284单人牌、99模型/198描述/99升级着色及既有全部回归通过。38项含真实FreeLoadout SearchKeyOf及只读诊断Harmony钩子的挂载；测试无原生Godot面板，nativeRenderingTested=false。最小测试UnlockState通过仅测试的AllEncounters空集合初始化，未读写真实存档。verify_character_assets.py通过64路径/2文件包。

控制台面板症状未复现，临时GeneralRelicCatalogDiagnostics在列表Build记录6件是否存在，并在AddRelicEntry结束记录将军条目completed或原异常；不替换列表、不吞异常、不改变取得操作。诊断前缀DEBUG-relic-catalog是本轮待复现用途，问题定位后删除；不能将本地模型及搜索键通过标为真实面板已修复。下一步用户重启打开添加遗物页后，读取实际godot.log，对照源集合与逐条构建结果继续诊断。

部署：检查无SlayTheSpire2进程；relic-rules-baseline.py after、Remove及cleanup完成0.9.3清理，6本体/8其他Mod哈希与完整集合一致。独立relic-feedback-baseline.py before、Install、after通过，0.9.4仅临时部署指定mods/KingdomGeneral的DLL/清单，receipt=installed-awaiting-user-test；用户测试结束并退出后Remove及cleanup。代码/正式设计/验证记录保存为本地待复测提交，不创建v0.9.4验收标签，最近验收仍v0.8.2。

本轮0.9.4验收与版本保存：用户回复“遗物都没有问题，保存版本吧”。进程检查确认无SlayTheSpire2；实际godot.log两次FreeLoadout列表Build均列出六件将军遗物且missing为空，随后每件AddRelicEntry均completed。这是本轮实际运行的目录构建证据，用户反馈作为画面/玩法验收依据；前次缺失根因仍未锁定，不归因于战锤预览计数。商人行会此次无单独卡牌验收反馈，仍保留已完成的本地出牌与升级预览检查，不扩大验收范围。

按receipt先运行python .work/relic-feedback-baseline.py after，Deploy-General.ps1 -Mode Remove与cleanup；两个临时文件及空目录删除，receipt=removed，game-relic-feedback-before/cleanup.json的6本体/8其他ModSHA256与完整集合一致。随后删除只读临时GeneralRelicCatalogDiagnostics、入口调用及2项挂载测试，保留36项目录/搜索键/原版控制台/无Owner预览回归；源码tests检索DEBUG-relic-catalog/GeneralRelicCatalogDiagnostics无结果。未改变遗物数值、结算、商人行会或ID。

移除诊断后的Build-General.ps1、SmokeTests Release零警告零错误，实际135遗物/36目录预览/284单人牌、99模型/198描述/99升级着色、流血16/冷却灼伤39/塔士兵44/显示37/英雄223/头像58/IV158/塔反馈121/对话418通过；verify_character_assets.py通过64路径与2文件包。该清理构建未再部署；移除仅诊断钩子，不增加玩法更改。同步三个入口原条目和工作记录，Git保存清理与验收提交，创建v0.9.4附注标签；旧0.9.x失败或待测试版本不补标签。下一步等待用户指定；事件、药水、多人/先古牌仍未实现。

本轮0.10.0药水实施决策：用户授权实装已有三种药水并修改腐化药剂为建造或升级所有塔1级后将军扣2血，随后要求药水描述参照原版。直接更新总览原药水条目，普通/罕见效果保持；稀有不再额外行动，空位建I，满级不增长仍付生命，四级解锁/分支/兵营即时补兵/宝石按既有Build。自损采用原生Unpowered|Unblockable、无攻击者来源的2生命损失，不增加低血量禁用或非致死保护。已确认本机仍v0.111.0/BaseLib3.4.7，核对实际CustomPotionModel、CustomPotionPoolModel、PotionModel.OnUseWrapper/PotionCmd与原版WeakPotion/BlockPotion。待实现、测试、独立临时部署；最近验收v0.9.4和removed状态保持。

本轮0.10.0实施及验证：新增GeneralPotionPool、GeneralPotion基类和三独立模型，General.PotionPool切换为自有池，保持BaseLib autoAdd及原版PotionFactory共享池合并；不是将三瓶加到所有角色共用池。稳定设计ID及中文标题保持，新增嵌入potions.json，原版blue数值、gold词条、PowerVar/BlockVar/HpLossVar对应正文与实际命令，额外HoverTips复用召集/塔与原版虚弱/格挡；不在正文写费用或技术限制。普通召集1名8/3步兵，继承科技、三名上限及最早替换；罕见按原版人工制品处理全体2虚弱、Unpowered获得8格挡。

稀有按Archers/Barracks/Mages/Artillery依次Build1级，空位建I、受III/已选分支IV上限约束，实际兵营升级才即时召当前兵种，保留进度、同级IV不补兵。最后无攻击者来源Unpowered|Unblockable损失2生命，忽略格挡和士兵；不计出牌/法术/攻击，不加知识倍率或电云金币，不给予旧额外塔攻击。生命1无圣剑可死亡，有圣剑则原生保护恢复52/75，建塔已完成。烈阳宝石四塔实际建设合计一次1能量。

执行Build-General.ps1、SmokeTests Release均零警告零错误。新增148项调用真实PotionModel.OnUseWrapper（不以手工移除替代）及BaseLib注册/本地化/图标路径、PotionFactory/GetUnlockedPotions、FreeLoadout 0.11.0 AddPotionsTab.SearchKeyOf；原生当前瓶移除、0能量、3品质、存取恢复、召集/科技/满员、人工制品/不吃敏捷、空位/III/四种IV/满级、自损/知识/宝石/跨持有者、致命生命结算通过。99模型/198牌面/99升级着色、135遗物/36目录、284单人牌/418对话及所有既有回归保持通过。测试最初直接读取OutlinePath和弱化HoverTip图片调用了未初始化Godot原生环境，测试进程终止；改为核对实际BaseLib PackedOutlinePath并仅在测试屏蔽Power.Icon加载，正式代码未加绕过渲染补丁。verify_character_assets.py核对原版图集精灵和导入资源共73路径，包仅DLL/清单；nativeRenderingTested=false。

临时部署：无SlayTheSpire2进程，独立potions-baseline.py before对照v0.9.4清理快照通过；Install/after成功，仅指定mods/KingdomGeneral两文件，receipt=installed-awaiting-user-test，6本体/8其他Mod SHA256及完整集合一致。旧0.9.4部署不再存在，构建包与源码保留。同步AGENTS/总览原药水章节/本文入口、待办及工作记录，保存本地Git待复测提交，不创建v0.10.0验收标签。下一步用户重启在药水图鉴/控制台添加三瓶后复测描述、使用、血量与塔级；退出后Remove和potions-baseline.py cleanup再按反馈保存版本。

本轮0.10.1控制台药水目录修复：用户反馈0.10.0控制台无法看到药水。只读核对实际FreeLoadout0.11.0 AddPotionsTab，列表来源为ModelDb.AllPotionPools.SelectMany(AllPotions)；原版ModelDb将AllCharacterPotionPools/AllPotionPools/AllPotions缓存，角色集合在首次查询时固定。原有148药水检查在所有模型注册后执行，未覆盖缓存建立时序；这些通过不能证明用户实际面板可见。

新增GeneralPotionCatalogChecks启动复现：先应用实际BaseLib AddCustomCharacters、构建除General外的模型，读取并缓存真实全局药水目录，再用原生ModelDb.Inject注册General并执行InitIds。未修复时实际SmokeTests命令退出1，报“FreeLoadout source is missing the three potions after late General registration.”；不是手工构造列表。测试初次遇到Harmony装载、日志环境与序列化缓存初始化限制，移至独立测试方法并复用隔离日志探针、初始化原生序列化缓存后到达上述失败；这些测试环境问题不当作游戏根因。

实现GeneralPotionCatalogPatches：仅在原生InitIds末尾且General已存在时，将三层全局药水缓存置空，使后续列表重新枚举BaseLib已注册的角色池；不用共享池绕过专属范围，不替换FreeLoadout条目或取得逻辑，不改变药水效果。新增9项检查覆盖早读/晚注册、实际控制台来源、全局目录、原版集合完整保留、无重复、角色分类、共享池与其他角色专属范围；同一失败命令修复后通过。缓存遗漏是已复現并修复的路径，实际用户启动时序与Godot面板未直接观测，不认定它是唯一根因。无临时DEBUG诊断钩子。

实际执行Build-General.ps1及SmokeTests Release，零警告零错误；9目录时序/148药水/135遗物/36遗物反馈/284单人牌/418对白及全部既有机制、99模型/198描述/99升级颜色检查通过。verify_character_assets.py通过73路径及2文件包。无游戏进程时按receipt Remove清理0.10.0，potions-baseline.py cleanup通过；新potion-catalog-baseline.py独立before/Install/after通过，6本体/8其他Mod SHA256与完整集合一致。0.10.1待真实控制台列表与使用复测，receipt=installed-awaiting-user-test，仅自己的两文件；0.10.0未验收，不打标签。三个入口原状态/药水章节/待办同步，代码保存待复测Git提交，最近验收仍v0.9.4。下一步用户重新启动在添加药水页检查神奇药酒、冰冻药水、腐化药剂并实际使用，退出后Remove及potion-catalog-baseline.py cleanup再按反馈继续修复或保存版本。

本轮0.10.1用户验收与清理：用户反馈“没有问题”，药水控制台列表与本轮使用通过用户复测；不扩大为全部药水组合、平衡或完整多人验收。Get-Process确认游戏退出，Deploy-General.ps1 -Mode Remove仅删receipt两文件/空目录；potion-catalog-baseline.py cleanup确认6本体/8其他Mod SHA256与完整集合一致，receipt=removed、目标不存在。三个入口原状态/待办同步，保存本地Git验收提交与v0.10.1附注标签。用户同时要求遗物/药水不再借用原版具体物品贴图，统一占位；下一步另做0.10.2，不倒写验收版本。

本轮0.10.2美术替换决策：用户明确不要使用原版已有具体遗物/药水贴图临时充当素材，改用占位。采用现装游戏明确提供的missing_power.png与missing_potion.png缺失美术资源，分别用于所有将军遗物及药水的小图、轮廓、大图；不新增正式美术、PCK或改变游戏资源。删除构造器里的六个遗物/三个药水借图参数，固定在基类提供占位路径，并同步资源核查。0.10.1已验收清理保存；新显示另做0.10.2。

本轮0.10.2实现与核查：GeneralRelic直接覆盖PackedIconPath/PackedIconOutlinePath/BigIconPath为missing_power.png；GeneralPotion的三类Custom路径为missing_potion.png。移除具体模型的借图构造参数，及资源验证脚本中六遗物/三药水原版物品图集清单；验证器自动读取基类明确占位路径，核对PCK导入资源与哈希。不新增贴图加载Harmony、资源包或渲染绕过，沿用原生ResourceLoader/Preload路径；未改变描述、效果、稀有度、计数、ID或缓存修复。

Build-General.ps1及SmokeTests Release零警告零错误；135遗物、148药水、9目录时序及所有既有回归通过，verify_character_assets.py通过48资源路径/2文件包，借图名称在Relics/Potions源码检索无匹配，git diff --check通过。原生画面nativeRenderingTested=false；新占位图不倒写为0.10.1已验收内容。无游戏进程后item-placeholders-baseline.py独立before/Install/after通过，6本体/8其他Mod SHA256及完整集合一致；0.10.2已临时部署指定mods/KingdomGeneral，仅DLL/清单，receipt=installed-awaiting-user-test。三个入口原章节/规则/待办同步，保存待复测源码提交；最近验收v0.10.1，未打v0.10.2标签。下一步用户确认遗物/药水占位图与战锤计数显示，退出后Remove和item-placeholders-baseline.py cleanup，再按反馈保存验收。

本轮0.10.2用户验收与获取池审计：用户反馈占位图版本“没有问题”，请求检查双向专属获得范围。只读核对现装v0.111.0实际PotionFactory/RelicGrabBag/MerchantInventory/RelicFactory及Wellspring、TheLegendsWereTrue、PotionCourier、EndlessConveyor、BattlewornDummy五事件。随机遗物奖励PullFromFront/商店PullFromBack使用当前玩家RelicGrabBag，Populate(Player,Rng)仅SharedRelicPool＋本人Character.RelicPool并剔除Starter等非正常品质；药水奖励/战中生成/商店三瓶经GetPotionOptions，仅本人PotionPool＋SharedPotionPool；五事件直接使用相同本人＋通用集合。全局AllRelics/AllPotions及UnlockState.Relics/Potions服务目录/控制台，不直接作为正常随机候选；修改目录缓存不使专属变通用。

新增GeneralExclusivityChecks（仅测试，无运行时补丁）：6角色×未解锁/全解锁，比较原生遗物袋完整候选与本人/共享合集，剔除所有外角色专属；真实PotionFactory完整集合双向排除，并以每组合64固定种子实际生成战外1瓶、战中1瓶、商店3瓶，共3840瓶，全部属于当前合法集合。验证将军两池IsShared=false、6遗物/3药水不在共享池、正常袋恰含4件额外遗物且不含2初始、全局目录仍包含9种模型。115项通过；测试fixture允许指定实际CharacterModel及全部Epoch解锁，不改变存档或游戏机制。适用现装原版正常候选规则，不将控制台显式授予、其他Mod重写获取规则或未测试完整多人交互算作自然串池。

SmokeTests Release零警告零错误，115专属池及135遗物/148药水/9目录时序和既有回归均通过；资源检查48路径/2文件包通过，git diff --check通过。本轮不改运行时源码、不新建Mod版本或部署。Get-Process确认游戏退出，Deploy-General.ps1 -Mode Remove按receipt删0.10.2两文件/空目录，item-placeholders-baseline.py cleanup确认6本体/8其他Mod哈希及集合一致，receipt=removed、目录不存在。三个入口原有状态、遗物/药水获得范围与待办同步；保存验收与审计Git提交，创建v0.10.2附注标签，未推送远程。验收依据为用户反馈，未扩大为全角色真实游玩、多人或全部组合平衡。下一步等待用户指定；专属池当前无需修复。

本轮0.11.0专属事件实现：读取现装v0.111.0及BaseLib3.4.7的CustomEventModel、CustomEncounterModel、EventModel、CreatureCmd、CardSelectCmd、CardReward、EventCombatSynchronizer、CombatRoom和MinionPower，反编译仅保留于.work/event-api。新增GeneralUmbraSeal、GeneralOverseerBattle、GeneralOverseerEncounter及魔眼/仆从/触手模型，本人/战斗/实体状态独立；不改本体或存档。两个事件各三选择，封印取消无支付，灵魂冲击+修正总览旧24为正式20全体及-2力量；魔眼升级/奖励按用户追加原生Boss和第一幕限定，不使用不可序列化手工CardReward。正常遗物袋耗尽对应品质时尝试其他普通品质，保证正常候选不串其他角色/商店/初始/先古或重复已有遗物。

验证命令：Build-General.ps1、SmokeTests Release构建和真实程序集运行、verify_character_assets.py、git diff --check。Release零警告零错误，128事件/敌人项及99模型/198描述/99升级着色、284单人牌、418对白、135遗物/36反馈、148药水/9目录/115专属池、既有塔/英雄/状态回归通过；53资源路径/2文件包、事件正文/六结局与总览一致。测试运行原版命令、移动状态机、HP变化、献祭和Minion清理、Boss候选生成/奖励和预结束CombatRoom原生序列化；只替换无Godot测试进程的控制器替代奖励UI与场景/网络展示边界，不替换玩法命令。一次无Godot控制器初始化触发C0000005，改为测试进程UI边界隔离后全部通过，未向Mod添加测试补丁。nativeRenderingTested=false；真实出现/画面/读档及第一幕平衡待用户复测。已确认无SlayTheSpire2进程，执行python .work/events-baseline.py before、Deploy-General.ps1 -Mode Install及after；0.11.0仅临时部署指定mods/KingdomGeneral的DLL/清单，receipt=installed-awaiting-user-test，6本体/8其他Mod哈希及集合一致。源码与验证记录保存待复测Git提交，不创建验收标签。下一步用户重启复测事件选择、专属战斗、胜利奖励及读档；退出后Remove、events-baseline.py cleanup，再按反馈保存验收版本。

本轮0.11.0用户验收与清理：0.11.0用户反馈“测试完毕，没有问题”，两事件及魔眼专属遭遇通过本轮用户复测；未扩大为全部组合、真实自然出现概率或所有读档节点验收。已确认游戏退出，Deploy-General.ps1 -Mode Remove及events-baseline.py cleanup完成，仅删临时DLL/清单及空目录；game-events-before/cleanup.json的6本体/8其他Mod哈希与完整集合一致，receipt=removed。最近验收保存本地Git v0.11.0。用户另要求提高三敌人伤害及魔眼虚弱，另做0.11.1，不倒写为本次验收内容。实际执行Get-Process（无游戏进程）、events-baseline.py after、Deploy-General.ps1 -Mode Remove及cleanup，所有检查通过。此步仅更新验收记录，不修改运行时代码或重复无变化的机制检查。

本轮0.11.1平衡决策：用户要求增加魔眼、仆从、触手伤害及魔眼虚弱。采用魔眼12→16、6×2→8×2、虚弱1→2；仆从4→6、触手6→9。仅调整实际攻击和同一动作意图，生命/轮次/护卫转换/奖励不改，直接修改总览原敌人条目。无需新增机制或另建设计文档；数值为本轮按用户要求制定的初稿，待真实第一幕复测。

本轮0.11.1实施与验证：同步三Monster的Attack和Single/MultiAttackIntent数值，魔眼召唤Apply Weak为2；版本清单与加载日志升0.11.1。事件专项更新真实扣血断言，并增加四种攻击原生意图数值及空位召唤第二次再加2虚弱检查，133项通过。实际Build-General.ps1、SmokeTests Release构建及程序集运行零警告零错误，既有回归保持通过；verify_character_assets.py通过53路径/2文件包和事件正文一致，git diff --check通过。无游戏进程时执行events-balance-baseline.py before、Deploy-General.ps1 -Mode Install及after；仅自己Mod两文件、6本体/8其他Mod哈希及集合一致，receipt=installed-awaiting-user-test。保存本地待复测提交，不创建v0.11.1验收标签；测试退出后Remove及cleanup。

本轮0.11.2缺陷诊断与决策：用户报告多敌人时灼伤击杀后其余敌人不行动。godot.log实际栈为Hook.IterateCombatHookListeners→ShouldClearBlock→Creature.ClearBlock→AfterTurnStart→CombatManager.StartTurn空引用。新增TurnStartDamageChecks按实际参与者快照/BeforeTurnStart/BeforeSideTurnStart/AfterTurnStart/AfterBlockCleared/AfterSideTurnStart/TakeTurn顺序执行；旧0.11.1 DLL运行SmokeTests退出1、在同一ClearBlock栈失败，已建立可复现回归。原版StartTurn在Before钩子后还初始化快照内死亡生物，其CombatState已为空；原版PoisonPower用AfterSideTurnStart安全结算。决策仅将灼伤与相同路径诅咒迁至该阶段，维持开始时、行动前、层数/持续时间/来源倍率规则；不增加全局死亡跳过补丁或吞异常。0.11.1已按receipt Remove并events-balance-baseline.py cleanup，基线一致，未创建验收标签。

本轮0.11.2修复与流血审计：GeneralBurnPower/GeneralCursePower改接原生AfterSideTurnStart，使用原版Poison同样的ThrowingPlayerChoiceContext；保留归属、参与者、存活、时长、叠层、Artifact与知识伤害来源。更新既有39项灼伤测试到真实新钩子，并新增旧Before钩子无扣血检查，共40项。TurnStartDamageChecks共22项，覆盖一名/多名/最后一名灼伤或诅咒致死、混合目标、非致死两次灼伤、不重复结算、每个存活敌人实际TakeTurn。流血调用实际EndEnemyTurnInternal而非仅Power callback，致死与10层非致死后本人回合初始化、两敌人下一轮16伤害各一次通过；原16流血与全部回归保持通过，流血代码不改。没有新增全局生命周期补丁、吞异常或诊断日志。

实际Build-General.ps1、SmokeTests Release构建和程序集命令均通过、零警告零错误，133事件/22流程/40灼伤冷却/16流血及既有回归通过；verify_character_assets.py通过53资源/2文件包/正文一致，git diff --check通过。旧DLL执行同一新增复现时退出1，新DLL同一路径退出0；其余模拟仅省略原生场景横幅/等待/网络展示，不省略Creature和Hook命令，不声称已直接跑完整Godot主循环。独立burn-turn-baseline.py before、Install、after通过，6本体/8其他Mod哈希及集合一致，0.11.2仅临时部署自己两文件。保存本地待复测Git提交，最近验收v0.11.0；用户退出后Remove及cleanup，0.11.1/0.11.2均尚未创建验收标签。

本轮0.12.0先古牌决策：用户要求重设计并实装两张替代现占位。保留两个稳定ID与总数99/常规88，改为杰拉尔德爵士.超越布莱克本1→0技能、12→15格挡、双倍格挡反射与每张攻击全体士兵1格挡/1力量；同杰拉尔德头像。背负宿命之人3→3能力、50→70%最大生命、不可叠加；用户补充每战只触发一次，移除后重复打出不重置。采用战斗归属的隐藏已用Power保持次数，不用静态布尔。正式牌表直接替换原条目。实际核对BaseLib3.4.7 ITranscendenceCard/ITomeCard及对应补丁、现装ArchaicTooth/DustyTome；沿用原生转化、附魔/升级继承与Tome给予升级牌，不新增古老牙齿替代遗物，也不影响既有欧洛巴斯之触升级初始遗物。0.11.2修复随新包保留，未因后续任务自动标为验收。

本轮0.12.0实现与验证：GeneralGerald实现BaseLib ITranscendenceCard，GeneralGeneralEpic实现ITomeCard并绑定将军，沿用BaseLib实际补丁，不另写先古遗物全局替换。GeneralKingdomAtlas复用GeneralHeroCard；新增GeraldBeyond枚举末项及Power，维持既有枚举值、切换与双英雄顺序，同名不刷新。头像来源映射Gerald，血条下小图及闪光沿用既有路由。宿命GeneralFatePower在原生AfterOstyLate阶段防止致命失血、恢复floor(MaxHp×百分比)最低1，原生零HP死亡兜底共用Restore。触发后移除可见能力、保留隐藏GeneralFateSpentPower阻止重打；实际Player.AfterCombatEnd清理全部Power，下一战恢复资格。重复牌仅提升同一保护的恢复百分比、不增加次数、不降低较强值。

本轮0.12.0测试记录：AncientCardChecks 50项走实际BaseLib古老牙齿/尘封魔典SetupForPlayer与AfterObtained，验证基础/升级转化、合法Nimble附魔继承、原生遗物预览/指定牌序列化、五个原版转化映射保留；真实英雄OnPlay与伤害命令检查12/15格挡、1/0费用、双倍反射、自伤不反射、全体存活士兵1格挡/1力量、回放只计一次与切走停止。宿命3费、50/70%、非致命不消耗、致命归零伤害与恢复37/52、移除/隐藏、重复无法重置、较强值不降级、状态伤害/零HP路径、士兵先挡与溢出、圣剑同击不双耗、实际原生战斗清理及下一战重新生效均通过。无头测试在原生图标加载点使用无纹理替身；获取链真实运行，不伪称Godot渲染验收。测试补齐原生Cards/CardPools注册和enchantments本地化，保持程序集解析在测试初始化之后；没有把反编译代码或游戏程序集写入Mod。

实际执行python scripts/export_design_cards.py（99卡/9兵种）、generate_card_catalog.py（94实装/5占位）、Build-General.ps1和SmokeTests Release，零警告零错误；99模型/198描述/99升级颜色/8标签/16流血/40冷却灼伤/22回合流程/50先古/233英雄/60头像/44基础塔/37士兵显示/158 IV/121塔反馈/284单人/418对白/135遗物/36遗物目录/148药水/9药水目录/115专属池/133事件均通过。verify_character_assets.py通过55路径、2文件包、介绍与事件正文一致性。游戏进程未运行，旧0.11.2先after核验，再Remove与cleanup；0.12.0独立before/Install/after均通过，6本体/8其他Mod SHA256和完整集合一致。正式牌表/CSV/总览原条目与入口已同步，保存待复测Git提交、不创建v0.12.0验收标签；测试退出后按当前receipt Remove和ancient-cards-baseline.py cleanup。

本轮0.12.0用户验收与保存：用户反馈“没有问题，保存版本”。Get-Process确认无SlayTheSpire2进程；ancient-cards-baseline.py after核验已安装两文件的归属/哈希，通过后执行Deploy-General.ps1 -Mode Remove，再执行ancient-cards-baseline.py cleanup。receipt=removed、目标目录不存在，game-ancient-cards-cleanup.json对照原before快照的6本体/8其他Mod SHA256与完整集合一致。只删除本轮两文件及空目录，源码与artifacts构建包保留。直接更新两张先古正式条目的确认状态、JSON/CSV与三个入口；执行设计导出、卡牌/对白目录一致性及git diff --check，不重复已通过且未变更的机制测试。保存验收记录提交并创建v0.12.0附注标签；此前64192bf为本轮实现提交。验收依据为用户反馈，不声称助手直接观察画面，也不补建旧0.11.1/0.11.2标签或扩大为全部卡牌组合/读档/多人验收。下一目标等待用户指定。

本轮多人牌设计记录：用户要求暂不编码，参照原版角色多人牌数量/牌型，并从王国保卫战1—6代取材。读取现装release_info及sts2.dll SHA256（0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9），与本项目既有v0.111.0统计一致；以MultiplayerOnly筛选25张原版牌，逐类核对本机反编译构造/升级及中文描述。每角色5张，3罕见/2稀有；铁甲2攻击2技能1能力、亡灵3技能2能力、静默/储君/故障4技能1能力。参考骸骨军团分享召唤、休眠分享冰霜格挡、锤子时间分享铸造、炽焰定向力量和一心化万团队伤害。

候选仅存card_revision_proposals.multiplayer_redesign与总览卡池附近的设计段，不替换未确认的正式cards/CSV，不生成运行时目录。5张候选一对一沿用稳定ID、保持3罕见技能/1稀有技能/1稀有能力。鼓舞取自1代杰拉尔德；黑曜庇护为5代赛莉恩；勇气旗帜为4代浚湃，治疗方向另参考2代德得尔圣光；誓言守护者为3代迪纳斯王子；诏令天下为6代皇家号令的全图升级。六代本机本地化字典与对应文本键保存到同一候选数据，数值明确为Mod草稿。用户已确认给队友召集士兵，归队友控制并替队友承伤；骑士每玩家1名、每玩家3名上限和其他具体数值为建议，非已验收联机事实。

本轮仅检查候选数量/稀有度/牌型、稳定ID与原作文本键，核对正式cards/CSV与v0.12.0相同、运行时代码未改、部署receipt仍removed，git diff --check。保存独立设计提交，不更改Mod版本号或创建新验收标签。下一步让用户审阅五张费用/基础升级效果与共享士兵边界；收到明确编码授权后再实施，不能把候选稿或原版类似接口视为多人已实现。

本轮建筑大师修改与显示核查：用户要求诏令天下另取英雄技能/科技/魔法名，删除力量并改为所有玩家各选择建造1座I级塔。核对KR4_UPGRADE_TACTICIAN_SUPREME_ARCHITECTS_TITLE/TEXT，名称建筑大师、提高所有防御塔伤害；建造内容补充参考KR5托雷斯HERO_BUILDER_DEFENSIVE_TURRET_TITLE/DESCRIPTION_1。沿用GENERAL_ALLIANCE_OATH稳定ID，2→2费/2→3持续塔增伤，加入防御塔词条；只修改这一张正式cards/CSV/总览原条目及对应候选，其余四张候选不提前确认。每名玩家从空位选建I塔，无空位仍获得增伤，不升级/降级旧塔；兵营建造立即召集民兵，受益者归属与其他既定建造触发沿用。机制边界为助手依据现有规则补充，未做联机实现验证。

用户询问塔增伤有无Power显示：实际GeneralTowerDamage.Flat读取GeneralTurnTowerDamagePower、GeneralMagicPower、GeneralObsidianPower和艾瑞丹英雄状态。GeneralActionCard的皇家号令与为了王国！共用前者，GeneralTemporaryPowers文本为本回合累计增伤；后两者为各自可见GeneralPassivePower，艾瑞丹在英雄Power里说明，不另增图标。新增建筑大师尚未编码，设计为每位受益玩家独立同名持续Power显示累计值，不能复用回合末移除的临时Power。仅做源码核查并记录，不改变现有持续时间或逻辑。

本轮执行设计导出与文档/数据检查，正式cards只有GENERAL_ALLIANCE_OATH变化、仍99张且多人3罕见/2稀有与4技能/1能力保持，防御塔词条设计22张/运行时21张分别标明。runtime源码、tests、scripts及已验收包不改，部署receipt仍removed；不运行目录生成器/构建以免越过用户暂不编码要求。保存本地设计提交，不创建新Mod验收标签；后续整组确认并获编码授权后再同步运行时目录及相应断言。

### 0.13.0多人牌实现与本地验证

用户授权实现全部五张当前多人设计，直接合并正式cards与原逐牌条目，删除已确认的multiplayer_redesign提案，将来源/边界保留于正式牌与multiplayer_design_rules。保持99总数、88常规、五张多人3罕见/2稀有及4技能/1能力，不修改稳定ID或其他牌效。

GeneralMultiplayerCard接原生PowerCmd、CreatureCmd.Heal/GainBlock、PlayerCmd.AddPet与CardSelectCmd.FromSimpleGrid；传入每名受益Player，由原版选择同步器按其NetId处理菜单。骑士与塔使用已有按玩家隔离的执行命令；空塔位过滤后建I，不升级旧塔，满塔仍获得增伤。GeneralArchitectPower每名玩家独立显示累计增伤，接GeneralTowerDamage.Flat覆盖三系基础/IV行动及炮塔群攻贡献，不复用回合末移除的皇家号令。黑曜庇护采用现装PowerInstanceType.InstancedPerApplier/Counter保留来源，同源重复累计Amount，敌方powered攻击WasBlockBroken或下一玩家方AfterSideTurnStart触发；先移除再结算HeroPassiveDamage，忽略力量/虚弱、接受易伤和施法者知识之卷，自伤与主动LoseBlock不提前引爆，死亡与原生战斗清理不保留。无静态可变战斗状态、新网络协议或游戏本体改动。

已核对现装sts2.dll SHA256=0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9、BaseLib3.4.7及原版Tutor/LegionOfBone/PowerCmd.FindExistingInstanceForStacking/CreatureCmd.Damage的实际接口。已有奥斯蒂再获骑士的真实原生伤害路径：先扣玩家格挡，奥斯蒂优先承受，溢出回玩家；奥斯蒂死亡后后续攻击交给最早存活士兵，不把同击溢出接力给骑士。没有改变原生重定向顺序。

执行python scripts/export_design_cards.py、generate_card_catalog.py与Build-General.ps1，Release零警告零错误。新增MultiplayerCardChecks 100项通过：基础/升级、非法/死亡目标、队友力量与本人士兵、治疗范围及上限、黑曜格挡精确击破/未击破/截止/主动清盾/自伤/多来源/知识易伤/致死、五个原版角色接骑士/各自容量/所属回合攻击/溢出、奥斯蒂共存、四人各自选塔、空位/满位/不升级旧塔/无力量、跨回合增伤及原生清理。198描述、99升级着色、8标签、16流血、40冷却灼伤、22回合流程、44基础塔、37士兵显示、158IV塔、121塔反馈、284单人、233英雄、60头像、418对白、135遗物及36目录、148药水及9目录、115专属池、133事件和50先古均保持通过。测试创建原生对象、走真实命令并在Godot图标点使用无纹理替身；不宣称已运行原生画面/双端网络/断线重连。

0.13.0先独立临时部署，仅授权mods/KingdomGeneral内DLL和清单；before/after确认6本体/8其他Mod SHA256和集合不变，55资源路径与2文件包通过，实现保存为待复测提交d93849e。本轮用户反馈“没有问题，保存版本”，按反馈记录五张多人牌游戏复测通过；进程检查确认SlayTheSpire2已退出，执行Deploy-General.ps1 -Mode Remove和python .work/multiplayer-cards-baseline.py cleanup。receipt=removed、目标目录不存在，game-multiplayer-cards-cleanup.json与本轮原before的6本体/8其他Mod SHA256及完整集合一致。直接更新正式五张牌状态、CSV、总览与AGENTS，保存验收提交及附注标签v0.13.0；本轮未改牌效、未重复构建或扩大测试。用户反馈不等于全部联机组合、完整读档、原生画面逐项观察或断线重连验收。

### 历次部署清理证据（历史归档）

以下从旧交接区移入，描述各自版本当时的执行，不覆盖第10节当前v0.14.1已清理状态。


用户确认v0.13.34测试无问题；确认无游戏进程后controller-baseline.py after核验两部署文件归属/哈希，Deploy-General.ps1 -Mode Remove删除，再以cleanup复核game-controller-before.json的6本体/8其他Mod SHA256及完整集合一致，receipt=removed、mods/KingdomGeneral不存在。源码与artifacts保留，验收提交be8fe43及附注标签v0.13.34已保存；不改已有标签，不扩大为完整原生引擎、联机或读档等价。

v0.13.25魔眼居中放大及五代末关BGM已获用户“没有问题”反馈（实现9009e16），游戏已退出。overseer-presentation-baseline.py after核验两文件归属/哈希后执行Remove与cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256及完整文件集合与原before一致。仅删除本轮DLL/清单和空目录；保存v0.13.25验收，不补造v0.13.24标签，不扩大为全部读档/联机验证。

v0.13.19已获用户“这些都没有问题”反馈，覆盖本批英雄技能释放音效与科技/英雄技能Buff图标，以及随包保留的法术/塔技能音画。确认游戏退出后已按hero-skill-media原before核验归属、Remove及cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256和完整集合一致。保存v0.13.19验收，不补造v0.13.17/18标签，不扩大为逐句语音、联机或读档全部通过。

v0.13.20四张补充卡图旧包尚未单独验收；确认无游戏进程，supplemental-portraits-baseline.py after核验归属后按receipt Remove及cleanup，临时目录已删除，6本体/8其他Mod SHA256和完整集合与原before一致。四张卡图随v0.13.21保留，不创建v0.13.20标签。

v0.13.21临时包已在确认无游戏进程后核验receipt，执行remaining-card-art-baseline.py after→Remove→cleanup，所属两文件和空目录已删除，6本体/8其他Mod的SHA256与完整集合对照原before一致；此前12张补图保留。未创建v0.13.21验收标签。

v0.13.17/18旧临时包已分别核验清理；法术/塔技能音画随v0.13.19获本批用户反馈，不补造旧版本标签，逐句/联机/读档专项另行核验。

v0.13.17未收到游戏验收反馈，不创建验收标签。确认游戏退出后，spell-audio-baseline.py after核验归属，Remove仅删除旧DLL/清单及空目录，cleanup确认6本体/8其他Mod的SHA256和完整集合与原before一致；旧包已清理。8张法术音效内容保留在v0.13.18，可随新版试听，仍独立待确认。

唯一授权目录为`D:/steam/steamapps/common/Slay the Spire 2/mods/KingdomGeneral`。每轮先记录独立before基线（本体/其他Mod SHA256与完整集合），确认游戏退出、目标归属安全，再执行`./scripts/Deploy-General.ps1 -Mode Install`。只安装本轮DLL/清单，不改启用设置、本体、其他Mod或存档。

用户结束测试且游戏退出后：核验receipt的本轮两文件→`./scripts/Deploy-General.ps1 -Mode Remove`→对照本轮原before复核完整集合及哈希。Remove只删除核实归属文件与空目录，遇未知额外文件/变化先核对；不递归删除。源码、构建包和核查记录保留。下轮不复用已结束的before快照。

用户复测通过后，同步三个入口、正式数据和状态，提交本地Git，为新验收版本创建附注v标签，不强制覆盖、不为未测/失败版本造标签。`.work`、artifacts、bin/obj、游戏/依赖/反编译材料与个人缓存不提交。远程创建/推送另按用户要求；仅文档维护使用独立提交，不改变既有游戏验收标签。

v0.13.22打击/防御卡图已获用户“没有问题”反馈（实现ba80048）。确认无游戏进程后，basic-card-art-baseline.py after核验归属→Deploy-General.ps1 Remove→cleanup完成；receipt=removed、临时目录不存在，6本体/8其他Mod的SHA256及完整集合与原before一致。此前素材保留，不补造v0.13.20/21标签，不扩大为全部读档/联机专项通过。

v0.13.23士兵原作图片与动画已获用户“可以，没有问题”反馈通过（实现86fc505）。确认游戏退出后，soldier-animation-baseline.py after核验本轮两文件归属/哈希，再执行Deploy-General.ps1 -Mode Remove及cleanup；receipt=removed、临时目录不存在，6本体/8其他Mod SHA256及完整文件集合与原before一致。仅删除本轮DLL/清单和空目录，源码/artifacts保留；保存本地验收，不扩大为全部联机/读档专项。
