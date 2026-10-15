# 将军遗物与药水美术定稿及接入

用户已确认6件遗物、3瓶药水全部v01图片，并授权接入；**v0.13.42已接入27份原生尺寸资源，实际游戏显示已获v0.13.42包级反馈通过**。沿用王国保卫战物品/单位的轮廓、配色和粗线条画法，不借尖塔原版物品图。各张1254×1254 RGBA母版原样保存，实际Alpha0—255；可见主体完整。母版低Alpha外缘原样保留；仅导出副本清除Alpha<32和透明RGB，并生成白色Alpha轮廓，不重画或裁切定稿。

- [艾纳妮之泪](Candidates/tear-v01.png)：三代女神像所举的蓝色菱晶。
- [被腐化的艾纳妮之泪](Candidates/corrupted-tear-v01.png)：三代漫画中的红色腐化菱晶。
- [艾纳妮圣剑](Candidates/elynie-sword-v01.png)：六代杰拉尔德的实际宽刃银蓝剑、蓝纹与金护手；完整Mod名由用户指定。
- [远古战锤](Candidates/ancient-hammer-v01.png)：四代马利克的金色方头锤与青绿菱形宝石。其百科英文明确Hammer of Ages，本机中文为“时代之锤”；二代关卡物品译“远古之锤”。不将此证据扩展到马利克所有世代的武器。
- [阿努瑞水晶](Candidates/anurian-crystal-v01.png)：四代阿努瑞漫画水下绿色晶簇，独立库存摆放为Mod适配。
- [烈阳宝石](Candidates/sun-gem-v01.png)：六代罗德胸口橙金色宝石。
- [神奇药酒](Candidates/magic-brew-v01.png)：五代酿酒战熊与哈尔丹的酒液、桶箍材质；独立琥珀玻璃瓶型为Mod设计。
- [冰冻药水](Candidates/frozotov-v01.png)：一代商店原长颈蓝瓶、尖塞和白霜；去除价格签。
- [腐化药剂](Candidates/corrupted-potion-v01.png)：六代女巫、绿色药锅及布莱克本剧情；独立紫瓶绿液为Mod设计。

原作实物与剧情见[逐件证据](lore-evidence.json)，24份视觉参考和输入哈希见[参考清单](References/sources.json)。已查看相关人物的游戏内造型：马利克、玛丽西娅、黑寡妇、哈尔丹、杰拉尔德、罗德、女巫和布莱克本；另核对酿酒战熊塔身与武器/宝石部件。六代人物按原EXO3静态部件变换合成，仅作造型参考，不冒称完整原生动画播放。四代漫画使用原图集，六代漫画10为原CSV可见图层的静态组合参考，分别标明。

[完整提示词与有序输入](generation-v01.json)和[生成原件/成品/Alpha记录](sources.json)保留九次内置image_gen实际输入输出。生成图是参考原作的新绘定稿，已获用户明确认可；不能声称逐像素等同原作或可由原图确定重建。

`python scripts/verify_general_item_art.py`通过189项原作输入、可重建裁图、候选哈希、有序参考和Alpha检查。运行时六遗物小图/白轮廓85×85、三药水80×80，大图均256×256，共27PNG，已内嵌DLL并沿用原生模型路径。GeneralItemArt提前注册，沿用唯一AssetCache归属入口，避免直接资源读取失败或跨菜单释放。140项模型/资源专项、189项来源核验、27纹理独立原生加载/渲染通过；[查看原生尺寸预览](Previews/native-layout.png)，[技术证据](runtime-evidence.json)。两事件主图已于v0.13.43另外接入并获用户包级反馈，来源见相邻events目录。效果、品质、计数、掉落池均不变。

用户确认后已按item-art基线after→Remove→cleanup清理临时包，6本体/8其他Mod及完整集合一致；保留源码与素材，不扩大为全部界面/联机/读档专项验收。
