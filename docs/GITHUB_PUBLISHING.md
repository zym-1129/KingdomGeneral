# GitHub 发布与试玩包

## 每版试玩包交付

每次发布已验收版本，须把对应试玩 ZIP 与同名 SHA256 作为 GitHub Release Assets 上传，同步更新仓库 README、Release 正文和包内安装说明。使用验收标签与验收二进制，核对解压、SHA256、游戏最低版本及 BaseLib 依赖；上传后核对仓库可见性、标签指向、附件状态、大小、摘要和下载地址。在[原仓库](https://github.com/zym-1129/KingdomGeneral)仅保留最新版试玩包公开下载。新包经过匿名下载及 SHA256 校验后，再将上一版 Release 转为草稿并复核标签和附件。保留历史 ZIP，不删除标签或覆盖已测文件。主分支原创代码采用 [MIT](../LICENSE)，素材范围见 [NOTICE](../NOTICE.md)。

现行 [v0.19.3 Release](https://github.com/zym-1129/KingdomGeneral/releases/tag/v0.19.3) 的附件为 KingdomGeneral-v0.19.3-playtest.zip 和同名 SHA256。见[安装说明](releases/PLAYTEST_README_v0.19.3_ZH.txt)和[试玩包核对](releases/v0.19.3-playtest.json)及[发布回读](reference/github-release-v0.19.3.json)。旧版 v0.19.2 已转回草稿，标签和两份附件均保留。

维护版直接发布须有明确授权、完整本地回归记录、固定运行文件及附注发布标签。v0.19.3 使用 releaseTag 和 releaseCommit，不记作实机验收。执行 `python scripts/Package-General.py --spec docs/releases/v0.19.3-playtest.json`，再复核解压内容与同源校验。

## 当时的同步（2026-11-29）

v0.19.1已获用户本轮游戏反馈并授权保存发布，包含繁体、英语翻译及图鉴详情卡图修复。现有私有main及附注标签v0.19.1已推送并回读，验收标签指向458dfed；此前已验收v0.18.0/f9cd35d标签一并同步，旧标签不动。手动部署已清理，复用已测DLL/清单，不改历史ZIP、Release草稿420333643或仓库可见性。见[GitHub同步](reference/github-sync-v0.19.1.json)及[验收记录](reference/acceptance-v0.19.1.json)。

Steam原条目3824434334已提交同源v0.19.1及完整改动说明。上传最终回执超时，但新版介绍API、99,494,353字节内容、更新的服务器时间戳与完整变更记录均已独立核验；主页面首次回读仍显示旧介绍，后续读取HTTP429，因此不声称主页面版本介绍已刷新或订阅后游戏测试完成。未重复上传，BaseLib原依赖与AI/非盈利声明保持。见[工坊证据](reference/steam-workshop-v0.19.1.json)。

文档及发布证据的后续提交继续同步main，验收标签固定不移动。

本机GitHub访问需沿用Windows已配置代理；用户全局Git配置含空credential.helper，覆盖了系统manager。仅本次Git进程显式使用`-c credential.helper=manager`，凭据通过系统管理器在内存中使用，不保存到项目，不改全局Git设置。

## 2026-10-22 首次私有上传存档

以下各节均记录当时的操作、许可与候选，现行发布规则见页首。

本指南对应当前本地项目及v0.16.3。2026-10-22已确认计划为“整理好素材和历史后再公开”；用户已创建私有仓库[zym-1129/KingdomGeneral](https://github.com/zym-1129/KingdomGeneral)并提供地址，origin已配置，main和既有v0.16.3附注标签已推送，远程引用已核对。原已测ZIP、同名SHA256、LICENSE和NOTICE已上传至[私有Release草稿](https://github.com/zym-1129/KingdomGeneral/releases/tag/untagged-e605d1e4606b967cca50)，4件附件的大小及服务端SHA256已核对。结果见[上传记录](reference/github-upload-2026-10-22.json)。草稿未发布，公开可见性保持关闭，本地历史未重写。

后续Steam发布：用户明确授权后，已通过官方工具将已测v0.16.3上传至[工坊条目3824434334](https://steamcommunity.com/sharedfiles/filedetails/?id=3824434334)并设为公开，AI制作与非盈利声明已随介绍发布，BaseLib为必需前置。结果见[工坊记录](reference/steam-workshop-v0.16.3.json)。这不公开GitHub源码/历史，也不将此前第三方媒体范围缺项改记为已经解决。

## 已准备的文件

| 文件 | 用途 |
| --- | --- |
| [README.md](../README.md) | GitHub首页：介绍、安装、版本、构建和反馈入口 |
| [CHANGELOG.md](../CHANGELOG.md) | 已验收版本的主要变化 |
| [CONTRIBUTING.md](../CONTRIBUTING.md) | 本地构建、验证、文档同步和贡献约定 |
| [NOTICE.md](../NOTICE.md) | 自编代码、原作素材与依赖的来源和许可边界 |
| [LICENSE](../LICENSE) | PolyForm Noncommercial 1.0.0许可证，适用范围见NOTICE |
| [.gitignore](../.gitignore) | 忽略构建产物、临时文件及本机凭据 |
| [.github/ISSUE_TEMPLATE](../.github/ISSUE_TEMPLATE) | 问题反馈与改进建议表单 |
| [.github/PULL_REQUEST_TEMPLATE.md](../.github/PULL_REQUEST_TEMPLATE.md) | 代码贡献说明模板 |

用户现已明确选择PolyForm Noncommercial 1.0.0，根目录LICENSE已替换为官方原文。本项目不用于商业盈利；适用原创代码的修改版和二创同样不得用于商业盈利，分发须提供条款及Required Notice。旧版MIT授权不追溯撤销；当前许可不替第三方素材授权。原作图片、动画和音频以及其他第三方内容不因此获得重新授权；适用范围见NOTICE。[GitHub许可证说明](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository)

## 当前仓库检查结果

本地已有Git仓库和 `main` 分支；最初配套文件准备时没有远程，当前已完成用户私有origin的首次上传。以下数量为文件准备开始时的快照：已跟踪1,245份文件、约340MB，其中 `src/KingdomGeneral/Assets` 有483份文件。完整可达历史的未压缩blob合计约463MB，这不等于实际网络上传大小。

检查当前所有分支与标签可达的历史，没有发现超过100MiB的单个blob。最大的两份文件是动画草稿ZIP，约38MB和41MB，位于 `docs/art/general/animations`；这两份已经进入历史，后来加进 `.gitignore` 也不会使它们从历史消失。

GitHub网页直接添加文件的上限为25MiB，普通Git拒绝超过100MiB的文件。该项目应通过Git或GitHub Desktop上传源码，通过Releases提供试玩ZIP。[GitHub文件大小说明](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)

上述检查针对大小、文件集合及已知来源，不等于完整历史敏感信息审计或素材公开授权证明。检查摘要见[准备记录](reference/github-preparation-2026-10-22.json)。

## 本机Hoshino仓库参考

已只读查看用户指定的 `Takanashi Hoshino/StS2Hoshino` 本地副本：README、忽略规则、工程文件及Git跟踪清单。该副本有652份被跟踪文件，其中451份位于其资源目录；没有跟踪DLL/PCK、`.godot`、`packages`或`obj`。README采用截图、机制、卡池数量、语言支持、BaseLib及Releases入口的结构。

将军README据此补充现有已认可海报及四个核心机制，保留自己的中文安装、已测环境、校验和开发说明；同样采用“源码仓库＋Release安装包”的分发方式，不因此改成Hoshino的Godot/PCK工程结构。

参考仓库的 `.gitignore` 包含 `*.py`，将军项目不照搬，因为Python脚本是正式构建、导出和核验工具。本地副本的被跟踪根目录中未发现独立许可证；这仅是本机检查结果，不代表已核实其线上仓库许可，也不能据此替将军选择开源许可证或推定素材授权。

## 公开准备已完成的整理

[公开范围审阅](PUBLIC_PREPARATION.md)与[逐文件审计](reference/public-preparation-2026-10-22.json)现已生成：817份素材/来源文件分类，144提交/2790 blob的限定凭据扫描，完整私有bundle备份，以及319文件、单提交、无媒体的独立源码候选ZIP（现已换为非商业许可候选）。原开发历史和现有私有Release不变。候选需要另行恢复461份私有运行输入，不能直接构建完整Mod；源码同步与安全恢复等10项检查通过，这些检查针对备用副本；完整素材候选的独立构建见下一段，未部署游戏。

用户现已选择公开完整Mod与素材、先核对范围，无媒体源码仅为备用。另已准备含461份运行输入、783文件的现行非商业完整本地源码候选；构建相关305文件与此前成功候选逐字节一致，此前Release构建0警告0错误，本轮未重新构建，不替换现装或原已测试玩ZIP；来源逐项表见[98卡图来源](PUBLIC_CARD_ART.md)，包含天意宝石原帖未知及FL改版具体版本及媒体授权等缺项（作者已署名流辉一枪349）。完整候选与原试玩DLL均尚未在本次核对中建立全部媒体发布依据，继续保持私有。如沿用现有地址，要另外规划私有档案迁移、远程ref/标签/草稿和旧对象处理；本轮不执行强推、删除或公开。两份历史草稿、原作媒体和网上图片不因新目录删除或代码许可声明自动从旧历史消失。

## 先确定上传范围

按已确认的“整理后再公开”方案：

1. 保留当前本地仓库、历史标签、现装v0.16.3及已测ZIP。不要为了首次上传删除 `.git`、重置已有提交或移动验收标签。
2. 将原作提取的素材、自制/生成素材、来源记录和历史草稿分开核对。当前来源目录并不代表已经获得公开再分发许可；不能只加NOTICE后就认为授权完成。
3. 原创代码许可证现为PolyForm Noncommercial 1.0.0；继续确认公开仓库是否包含原作素材及对应范围。源码使用 `Assets`中的内嵌资源，排除素材后要明确说明构建需要另行准备资源，不能声称克隆后直接生成完整Mod。
4. 如果完整历史不适合公开，另建一个**独立的公开源码仓库**，从经过选择的当前文件开始；原本地完整开发仓库继续保留。这个方案不需要破坏或重写本地验收历史，但公开副本需要单独核对文件、依赖及构建说明。
5. 若先在GitHub建立私有仓库保存完整项目，之后切换公开前仍需检查所有可达历史；不能只清理最新文件夹就直接切换可见性。

本次已按用户提供的私有仓库地址上传现有历史；没有自动移走素材、删除历史草稿、清理Git对象或执行历史重写。以后公开前仍须确定公开文件集合，再决定沿用现有历史还是准备独立公开副本。

## 创建仓库

准备范围确定后，在GitHub登录自己的账号，选择“New repository”：

- 名称可以用 `KingdomGeneral` 或 `sts2-kingdom-general`。
- 描述可以填：`Slay the Spire 2 character mod inspired by Kingdom Rush.`
- 按当前计划先选Private；整理完成后再评估公开。
- **不要勾选自动创建README、.gitignore或许可证**，因为本地已经有对应文件，本地已包含PolyForm Noncommercial 1.0.0许可证。

创建后复制自己的HTTPS仓库地址，例如 `https://github.com/YOUR_NAME/KingdomGeneral.git`。这里的 `YOUR_NAME`是示例，不能原样执行。

## 第一次推送

以下为首次上传操作的说明；当前origin已配置且首次推送成功，无需重复添加远程。后续保存新改动并提交后运行git push即可同步main；版本标签仍须明确选择后单独推送，实际记录见页首链接。上传前查看Git提交作者信息；如希望使用GitHub提供的隐私邮箱，应先在账号设置中确认自己的地址。修改今后的提交邮箱不会改变旧提交里的作者信息。

在项目根目录打开PowerShell：

```powershell
git status
git remote -v
git log -5 --oneline
```

如果确定要上传这个完整本地仓库，且尚无 `origin`：

```powershell
git remote add origin https://github.com/YOUR_NAME/KingdomGeneral.git
git push -u origin main
git push origin v0.16.3
```

有 `origin` 时先核对地址，不要重复添加或直接覆盖。第一次按GitHub或凭据管理器提示登录；不要把令牌放进远程URL、README或命令文件。不要用 `--force` 或 `--all`代替核对内容。[GitHub导入现有本地仓库指南](https://docs.github.com/en/migrations/importing-source-code/using-the-command-line-to-import-source-code/adding-locally-hosted-code-to-github)

这组命令只适用于经过确认的完整仓库。选择“独立公开源码副本”方案时，应在那个新目录初始化和推送，不能复用这条原仓库的完整历史。

## 给朋友下载：创建Release

代码推送与试玩包上传是两个步骤。公开下载试玩包前，也需要确认包中所含素材的发布范围；DLL已经内嵌图片、动画和音频。

当前[v0.16.3草稿](https://github.com/zym-1129/KingdomGeneral/releases/tag/untagged-e605d1e4606b967cca50)已创建并完成附件校验，无需重复新建。保持草稿时只有相应仓库权限的账号可查看；若以后要让朋友下载，需按计划准备发布并设置其访问权限。手动创建后续版本时，在仓库Releases页面选择“Draft a new release”：

1. 选择已经推送的 `v0.16.3` 标签，标题填“王国保卫战：将军 v0.16.3”。
2. 发布说明可使用 [v0.16.3发布说明](releases/GITHUB_v0.16.3.md)。
3. 将本机 `artifacts/releases/KingdomGeneral-v0.16.3-试玩版.zip` 和同名 `.zip.sha256`拖到附件区域，并附上适用的LICENSE及NOTICE；当前草稿的4件附件均已上传，LICENSE与NOTICE现按非商业版本更新，初次上传记录仅为历史快照，当前附件哈希见reference/github-license-update-2026-10-22.json。GitHub会清理中文附件名，因此远程ZIP统一为`KingdomGeneral-v0.16.3-playtest.zip`，远程校验文件使用相同英文名；本地中文ZIP及其校验文件不变，ZIP内容逐字节一致。
4. 核对标签和附件后保存草稿，再按准备好的发布范围选择发布。代码仓库里的 `artifacts`仍保持忽略，不需要强行 `git add -f`。

试玩ZIP共93,215,788字节，SHA256为：

```text
dcd4eff0ddaf081571696bbdf8c3c66b127eb3adeced577256820222fd5cc100
```

不要让朋友下载GitHub自动生成的 `Source code (zip)`来安装游戏。它是源码归档，不是上述试玩包。[GitHub Release官方操作说明](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)

## 本项目的检查与CI范围

卡牌目录及对白同步检查可从源码运行。完整构建、素材提取和SmokeTests依赖本机游戏/BaseLib/素材档案；部分测试仍有固定安装路径，文档全文审计还使用本地历史及未入库的 `.work`报告。本轮没有添加“上传游戏DLL到Actions”的流程，也没有把云端无法执行的测试标成通过。

本次在仓库配套文件中加入PolyForm Noncommercial 1.0.0许可证及适用范围说明；现装v0.16.3、试玩ZIP、已验收标签及游戏本体保持原件，旧包未因此包含新的LICENSE文件。公开发布时，源码和安装包须提供相应版权及许可声明。
