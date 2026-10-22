# Steam创意工坊发布

2026-10-22用户明确要求上传将军Mod，并在介绍中声明大部分内容由AI生成制作、项目不用于盈利。此授权针对Steam工坊，不改变GitHub仓库的私有状态，也不代表第三方媒体的发布范围已经确认。

## 当前上传材料

运行`python scripts/Prepare-Workshop.py`只准备工作目录，不上传、不构建、不修改本地部署或历史验收包。

- 工作目录：`artifacts/steam-workshop/KingdomGeneral`。
- `content`直接放已测v0.16.3 DLL、原清单、现行LICENSE和工坊NOTICE.md，共4文件；不含源码、存档、其他Mod、BaseLib或游戏程序集。
- 工坊配置：[workshop.json](releases/workshop.json)；介绍原文：[中文工坊介绍](releases/WORKSHOP_DESCRIPTION_ZH.txt)，必须逐字一致。
- 预览图直接使用已认可的将军百科头像原件，917449字节，低于官方工具的1MB限制，不重画、不裁剪。
- 标题为“王国保卫战：将军 | Kingdom Rush: The General”，标签Character，必需前置BaseLib（3737335127）。兼容分支仅填写已测public-beta，不声称其他分支已验证。
- 本轮用户请求公开上传，因此visibility设为public；是否实际公开，以Steam返回及工坊页面核对结果为准。

详细状态、内容哈希、条目ID及结果见[工坊发布记录](reference/steam-workshop-v0.16.3.json)。官方工具上传成功，条目[3824434334](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)已设置为公开。匿名GetPublishedFileDetails返回result=1、visibility=0、banned=0，标题与介绍逐字一致，Character标签及预览存在，BaseLib前置添加成功；mod_id.txt已保存。

本次没有提示需要确认工坊协议。HTML抓取返回HTTP错误，未将其记为页面渲染检查通过；实际订阅下载并进游戏测试尚未执行，此前上传时保留手动部署；用户随后明确要求删除以测试订阅版，现已按原回执清理手动目录，工坊文件未改。

## 声明与许可

介绍明确写明“大部分内容由AI辅助生成和制作”，具体包括大部分代码、文档及部分原创美术/动画；原作提取素材不冒称AI原创。作者提供并确认角色方向、需求、修改和试玩反馈。介绍和随包NOTICE均声明免费、非营利、不用于商业盈利，适用修改版和二创也受非商业代码许可约束。

代码使用PolyForm Noncommercial 1.0.0，LICENSE保留官方原文，NOTICE含Required Notice。原作图片、动画、音频、角色及商标继续归各权利人；FL和网上图片的已知来源与未知项保留。本次上传请求、AI声明和非盈利声明不能替代第三方许可；不以“全部原创”“全部获得授权”等措辞发布。

## 官方上传工具与更新

使用[Mega Crit官方sts2-mod-uploader](https://github.com/megacrit/sts2-mod-uploader)，本次为[v0.2.0 Windows x64](https://github.com/megacrit/sts2-mod-uploader/releases/tag/v0.2.0)。下载包SHA256为`2b55c19cc5932235ca9dbd663ca07d04e5d5a0018402303199f9b4ec8ca06578`，已与GitHub发行元数据一致。工具与原始日志只在.work，不捆绑到工坊内容或纳入Git。

先读取官方模板及UploadCommand：工具使用本机已登录Steam账号，上传整个content，发布介绍/封面、设置BaseLib依赖和分支信息；成功后写入工作目录mod_id.txt。它不能证明全部媒体授权，也不等于实际订阅游戏验收。

```powershell
& '.work/steam-workshop/official-uploader-v0.2.0/ModUploader.exe' upload -w 'artifacts/steam-workshop/KingdomGeneral'
```

实际调用须使用工作目录的绝对路径，并从工具目录运行以便Steam读取其steam_appid.txt。首次成功后保存mod_id.txt；当前ID为3824434334，记录同时保存在reference/steam-workshop-v0.16.3.json。后续使用同一目录更新同一条目，不删除ID后重复创建。若工作目录丢失，先从记录恢复mod_id.txt再更新，不能以新条目重复发布。失败时先从日志核对是否已经创建远端ID，不能直接盲目重试。工具若提示需要接受Steam工坊协议，由用户在Steam自行阅读确认，不代点协议。

成功上传后须核对Steam返回、条目页面的标题、AI/非盈利声明、Character标签、BaseLib前置、可见性和版本分支。未实际订阅并进游戏测试时，只能报告上传和页面核对，不能冒称订阅包已通过游戏验收。作者现有手动部署按要求保留，若自行订阅需先移出手动版以免重复加载，不自动修改当前游戏目录。
