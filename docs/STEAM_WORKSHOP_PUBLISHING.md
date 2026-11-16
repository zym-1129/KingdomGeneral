# Steam创意工坊发布

当前版本v0.17.4，2026-11-16用户本轮测试反馈通过。已更新原条目[3824434334](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)，[完整改动说明](https://steamcommunity.com/sharedfiles/filedetails/changelog/3824434334)已发布。记录见[本次上传证据](reference/steam-workshop-v0.17.4.json)和[验收/本地部署清理](reference/acceptance-v0.17.4.json)。历史首次v0.16.3上传证据保留在[原记录](reference/steam-workshop-v0.16.3.json)。

## 上传材料与同条目更新

运行`python scripts/Prepare-Workshop.py`只准备工作目录，不上传、不构建、不部署。脚本从用户验收记录取发布日期，读取当前清单及对应`reference/acceptance-v版本.json`，要求用户已验收，逐项核对已测字节与实现提交的清单；既有staging文件先对照原发布记录确认归属，再替换为新已测文件。不得用尚未验收的构建冒充发布版本。

- 工作目录为`artifacts/steam-workshop/KingdomGeneral`，`mod_id.txt`必须保留3824434334，不新建重复条目。
- content仅含已测DLL、清单、现行LICENSE和工坊NOTICE.md，共4文件。v0.17.4总大小99,228,645字节，DLL为99,221,504字节；未重新构建，无PCK、依赖程序集、存档或源码。
- 配置[workshop.json](releases/workshop.json)的description必须逐字等于[工坊介绍](releases/WORKSHOP_DESCRIPTION_ZH.txt)，changeNote必须等于[本版改动说明](releases/WORKSHOP_CHANGELOG_v0.17.4_ZH.txt)。版本升级时须同时修改这两项，不只替换DLL。
- 封面沿用已认可将军小头像原件917449字节，低于1MB；Character标签、BaseLib必需前置3737335127、public可见性及已测public-beta分支保持。

## 官方工具与回读验证

沿用已核验的Mega Crit官方sts2-mod-uploader v0.2.0 Windows x64，下载包SHA256为`2b55c19cc5932235ca9dbd663ca07d04e5d5a0018402303199f9b4ec8ca06578`。工具和日志只在.work，正式包不含工具。原源代码UploadCommand通过SubmitItemUpdate的changeNote提交变更记录，并在成功后更新依赖；不得代替用户接受协议。

从工具目录执行，工作目录必须用绝对路径：

```powershell
& './ModUploader.exe' upload -w 'C:/Users/Lenovo/Desktop/codex/sts2王国保卫战将军mod/artifacts/steam-workshop/KingdomGeneral'
```

v0.17.4实际上传内容后，工具等待最终回执超时并返回k_EResultTimeout。未盲目重试：匿名GetPublishedFileDetails已显示完整v0.17.4介绍、正确标题、public/未封禁、Character标签和99,228,645字节内容；实际工坊变更记录页全文规范化比较匹配改动说明，主页面确认BaseLib依赖仍存在。故远端更新已独立核实，不将工具退出码伪记为0，也没有重复上传。尚未把订阅下载后的再次进游戏记为完成。

今后遇到回执超时，先读取远端条目及变更记录，确认是否已提交再决定重试；不得删除mod_id.txt重建。若Steam提示需要接受工坊协议，交给用户阅读确认。上传与远端元数据核对不等于新版本游戏验收。

## 声明、许可与本地清理

必须保留“大部分内容由AI辅助生成和制作”、免费/非盈利及原作素材来源声明。代码采用PolyForm Noncommercial 1.0.0，LICENSE与NOTICE保留；原作图片/音频不冒称AI原创，也不把非盈利声明当作第三方授权。

本轮按项目测试后清理规则，已核验后只删除手动mods/KingdomGeneral的DLL和清单及空目录。未直接改动工坊下载、订阅、其他Mod或存档；本轮清理前后及原测试基线6本体/0其他手动Mod/323工坊文件和225项游戏文件集合一致。Steam上传授权不改变GitHub私有状态；本轮另有GitHub同步授权，仅更新现有main和验收标签。
