# 将军逐帧动画与游戏接入

人物基准为用户重新附上的原PNG：`Reference/general-unit-approved.png`，SHA256为`ee31f81f2720e32c21ed1fdfae9646aeac78f404c6c0f9f2f63303c8661e92ee`。原样归档，不使用被否决的v15/v16抠图，也不重画该基准。动画由内置image_gen参照此图生成，完整提示词及生成原件路径见`provenance.json`和`plan.json`。

七套动作各12张独立PNG，合计84帧，统一640×512画幅、脚底锚点(320,464)。`Frames`为逐帧文件，`Atlases`为4×3透明图集，`animations.json`记录帧序、源矩形、偏移、速度及循环。

- `idle_loop`：普通呼吸待机，12FPS，1秒，循环。
- `low_health_loop`：低血量前倾喘息，10FPS，1.2秒，循环。
- `attack`：v02右手从腰侧→胸前→脸旁→头顶上举，再向前下劈与收招，20FPS，0.6秒，一次；第7帧对应建议命中时点0.30秒。
- `cast`：抬起卷轴发号施令，16FPS，0.75秒，一次；第5帧对应建议施法时点0.25秒，PowerUp可复用。
- `hurt`：后仰受击、站稳，24FPS，0.5秒，一次。
- `die`：失力、跪地、倒地，10FPS，1.2秒，一次；保持末帧。
- `relaxed_loop`：放松站姿呼吸，12FPS，1秒，循环。

以上是新创作动画的设定速度，不冒称原作将军已有这些动画。用户已认可攻击v02并要求接入游戏；v0.13.36通过BaseLib的CreateCustomVisuals接入全部7套84帧，攻击延迟同步为0.30秒、施法0.25秒、死亡1.20秒。低血量阈值≤25%，PowerUp复用cast，动作结束按当前生命回待机，死亡保持末帧；复活沿原版0.2秒淡出/恢复待机/0.2秒淡入。所有帧保留原像素和速度，场景统一0.9倍显示，不再逐帧定位或缩放。v0.13.36已获用户实际游戏反馈“没有问题”，测试后临时包已核验清理；联机、完整读档与全部窗口比例仍可专项验证。

运行时只内嵌7张图集和sources.json，位于src/KingdomGeneral/Assets/CharacterAnimations；原始生成图、预览与参考不入包。`python scripts/import_general_character_animations.py --check`逐字节和逐帧核对；`python scripts/test_general_character_animation_render.py`用现装引擎的独立项目验证全部84帧顺序、完成时长、快速攻击及节点清理，不加载游戏项目、存档或Mod。C#状态与实际Harmony适配另由SmokeTests覆盖；独立探针不能替代游戏验收。

`Previews`每套提供真实透明APNG（`.png`扩展名）和深色底GIF；一次性动作只播一次，可重新打开回放。`all-animations.gif`为方便同时比较而统一10FPS循环的总览，实际速度请看单独预览。GIF底色与文字仅供预览，不存在于逐帧PNG或图集里。

拆帧按透明前景的完整连通轮廓提取，不按格子硬裁跨格剑尖。在统一画幅内登记锚点；攻击v02整套固定按298/245比例统一缩放，让低位起手身高与待机一致，12帧使用相同常量，不进行逐帧动画缩放或变形，不用静图晃动替代动作。半透明轮廓做白色底色去污染、全透明区域隐藏RGB清零，不沿用被否决的Alpha阈值腐蚀抠图。生成帧保留简单双眉、省略眼睛、剑和卷轴及原人物配色；不能宣称生成出的各帧与基准逐像素同一。

只读复核：`python scripts/export_general_character_animation.py --check`。检查来源SHA256、每套12个完整人物、84帧尺寸与边界、独立绘图像素哈希、登记锚点及可复现解码像素。实际视觉播放体验不由像素哈希代替。

攻击v02运动参考来自六代杰拉尔德attack_1的44帧；attack_2的32帧为横扫，未用于本次下劈设计。原始EXO3/图集哈希与12姿势采样见Reference/OriginalAttacks/sources.json，原速GIF仅作原作姿势参考，不称原生控制器完整还原。image_gen只借鉴运动，人物保持用户指定将军。旧攻击v01在Revisions/attack-v01中保留并标记否决。attack-v02-review.gif为带700毫秒额外停顿的循环复看，真实单次攻击仍为600毫秒。其他六套90个导出文件字节不变。
