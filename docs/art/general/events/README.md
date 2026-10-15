# 将军专属事件插画

两张v01已获用户确认并授权接入，v0.13.43使用完整1774×887不透明PNG。

- [安布拉的封印](Candidates/umbra-seal-v01.png)：洞窟石门、破裂的蓝色晶体封印与青眼安布拉，将军仍在观察抉择。
- [决战全视之魔眼](Candidates/overseer-battle-v01.png)：水晶传送门、跪伏教徒与魔眼；将军在光明和黑暗盟军前集结，尚未交战或破坏水晶。

取材核对二代终战简介、漫画04、Stage15和finalBoss实体；五代第8/11/12/16关简介、漫画04—05、Stage11、魔眼及教徒实际单位。现代漫画画风参考五代加载图，将军身份参考用户认可的原创统帅。10张输入保留于References；漫画输入为已有静态可见层组图，不代表原生动画完整播放。高塔中的再次遭遇和当前布阵按Mod正文生成，成品不是原作直接提取画面。

[generation-v01.json](generation-v01.json)保留完整提示词、输入顺序及角色；[sources.json](sources.json)保留母版SHA256、初始正文快照及用户批准；[References/sources.json](References/sources.json)保留原件路径、文本、绑定及参考哈希。Candidates目录保留生成时命名，状态以清单为准。

`import_general_event_art.py`原样复制两定稿为Assets/EventArt PNG，`--check`核对54项，不裁切、不填底、不重画。GeneralEventArt按稳定DesignId路由，BaseLib原生CustomInitialPortraitPath进入EventModel.CreateInitialPortrait/NEventLayout；Entry提前注册纹理，仅扩展现有资源缓存白名单。使用原生2560×1200框与等比居中，不新增布局补丁；六结局及战斗返回共用各自事件主图。

[runtime-evidence.json](runtime-evidence.json)记录23项实际模型/生命周期检查、144项既有事件回归、原生资源和场景核对；[Previews/native-layout.png](Previews/native-layout.png)为两纹理在独立现装引擎中的完整显示截图。独立渲染不是完整游戏事件房间测试。

v0.13.43已获用户“没有问题”包级反馈。确认游戏退出后after→Remove→cleanup完成，临时DLL/清单及空目录已删除；6本体/8其他Mod哈希及完整集合与原before一致。保留源码与定稿，本轮文档核验后保存验收提交和附注标签；包级反馈不扩大为每个事件选项/保存节点专项。
