# Steam创意工坊发布

当前已验收v0.19.1，2026-11-29用户确认翻译与详情修复测试通过。Steam原条目3824434334的v0.19.1及完整改动说明已准备，待上传核验。原条目[3824434334](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)保持；[完整改动说明](releases/WORKSHOP_CHANGELOG_v0.19.1_ZH.txt)包含繁体、英语及卡图修复。验收清理见[记录](reference/acceptance-v0.19.1.json)。

## 上传材料与同条目更新

运行`python scripts/Prepare-Workshop.py`只准备工作目录，不上传、不构建、不部署。脚本从用户验收记录取发布日期，读取当前清单及对应`reference/acceptance-v版本.json`，要求用户已验收，逐项核对已测字节与实现提交的清单；既有staging文件先对照原发布记录确认归属，再替换为新已测文件。不得用尚未验收的构建冒充发布版本。

- 工作目录为`artifacts/steam-workshop/KingdomGeneral`，`mod_id.txt`必须保留3824434334，不新建重复条目。
- content仅含已测DLL、清单、现行LICENSE和工坊NOTICE.md，共4文件；v0.19.1 DLL为99,487,232字节，清单446字节，不重建或内嵌依赖。准确总字节与哈希以本版工坊记录为准。
- 配置[workshop.json](releases/workshop.json)的description必须逐字等于[工坊介绍](releases/WORKSHOP_DESCRIPTION_ZH.txt)，changeNote必须等于[本版改动说明](releases/WORKSHOP_CHANGELOG_v0.19.1_ZH.txt)。版本升级时须同时修改这两项，不只替换DLL。
- 封面沿用已认可将军小头像原件917449字节，低于1MB；Character标签、BaseLib必需前置3737335127、public可见性及已测public-beta分支保持。

## 官方工具与回读验证

沿用已核验的Mega Crit官方sts2-mod-uploader v0.2.0 Windows x64，下载包SHA256为`2b55c19cc5932235ca9dbd663ca07d04e5d5a0018402303199f9b4ec8ca06578`。工具和日志只在.work，正式包不含工具。原源代码UploadCommand通过SubmitItemUpdate的changeNote提交变更记录，并在成功后更新依赖；不得代替用户接受协议。

从工具目录执行，工作目录必须用绝对路径：

```powershell
& './ModUploader.exe' upload -w 'C:/Users/Lenovo/Desktop/codex/sts2王国保卫战将军mod/artifacts/steam-workshop/KingdomGeneral'
```

本轮v0.19.1回读：官方工具最终回执k_EResultTimeout、退出1，但匿名API已匹配新介绍、99,494,353字节文件及新的服务器时间戳，公开变更页完整文本与本版改动说明一致。主页面首次回读仍为旧介绍，追加不缓存读取HTTP429，已停止请求；不把缓存/刷新状态或订阅后游戏实测记为完成。BaseLib依赖配置保持3737335127，上传前读取到1项原有依赖，本次主页面未独立读到依赖ID。只更新原条目一次，无重复上传；详见[本轮记录](reference/steam-workshop-v0.19.1.json)。

历史v0.17.8上传经验（仅描述当时）：v0.17.8实际上传内容后，工具等待最终回执超时并返回k_EResultTimeout。未盲目重试：匿名GetPublishedFileDetails已显示完整v0.17.8介绍、正确标题、public/未封禁、Character标签和99,233,802字节内容；实际工坊变更记录页全文规范化比较匹配改动说明，主页面确认BaseLib依赖仍存在。故远端更新已独立核实，不将工具退出码伪记为0，也没有重复上传。尚未把订阅下载后的再次进游戏记为完成。

2026-11-25首次v0.17.9提交（历史尝试）：官方工具最终回执k_EResultTimeout、退出1；未重复上传。匿名接口确认条目3824434334为public/未封禁，v0.17.9介绍逐字一致、Character标签与99,233,758字节内容匹配。完整改动说明随SubmitItemUpdate提交，文本与配置SHA256一致；主页面返回HTTP500，变更页返回Steam错误，尚未独立核验改动说明可见全文。BaseLib依赖配置未改，工具上传前读到1项既有依赖；当前页面依赖ID未重新读到，不写成已核验。记录见reference/steam-workshop-v0.17.9.json；工坊订阅后的游戏测试另计。

2026-11-28用户授权重传一次：使用同一已测content四文件及原介绍/改动说明、封面、BaseLib依赖和条目ID，再执行官方上传工具1次。最终回执仍为k_EResultTimeout、退出1，服务器时间戳未改变；主页面HTTP500，变更页Steam错误。只确认元数据可读取，完整发布/审核和订阅下载新版均未确认。本轮不继续重试、不新建条目、不重新构建。记录见[重传证据](reference/steam-workshop-retry-v0.17.9-2026-11-28.json)。

今后遇到回执超时，先读取远端条目及变更记录，确认是否已提交再决定重试；不得删除mod_id.txt重建。若Steam提示需要接受工坊协议，交给用户阅读确认。上传与远端元数据核对不等于新版本游戏验收。

## 声明、许可与本地清理

必须保留“大部分内容由AI辅助生成和制作”、免费/非盈利及原作素材来源声明。代码采用PolyForm Noncommercial 1.0.0，LICENSE与NOTICE保留；原作图片/音频不冒称AI原创，也不把非盈利声明当作第三方授权。

本轮v0.19.1已按回执核验并清理手动两文件及空目录，6本体/0其他手动Mod/330工坊文件/225项游戏集合与原before一致；不修改工坊下载、订阅或存档。GitHub现有私有main和已验收标签待同步，不改变仓库可见性。
