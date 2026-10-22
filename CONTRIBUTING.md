# 开发与贡献指南

## 开始前

请先阅读 [README](README.md)、[AGENTS.md](AGENTS.md)、[开发文档](docs/DEVELOPMENT.md)及[设计总览](docs/将军角色设计总览.md)。当前卡牌数量为98种，稳定ID不可因改名或版本调整随意复用。

维护者有权许可的原创代码采用 [PolyForm Noncommercial License 1.0.0](LICENSE)，范围见[NOTICE](NOTICE.md)。提交原创贡献时，请明确同意按该非商业许可提供相应代码；适用的修改版和衍生作品也不得用于商业盈利。其他权利人的代码和素材须单独说明来源与可用条件，不默认被重新许可。不要将无权提交的内容加入仓库。

## 本地构建

1. 安装.NET 9 SDK、Python 3.11或更高版本，并准备本机的游戏及BaseLib。
2. 使用README中的 `Build-General.ps1` 命令，传入自己的安装目录。
3. 脚本先检查卡牌目录及对白同步，然后输出DLL与清单；它不会自动部署。
4. `tests/KingdomGeneral.SmokeTests` 为依赖本机游戏程序集的回归检查，不是可直接在GitHub托管Runner上运行的纯单元测试。其工程引用目前包含固定本机路径；迁移时先调整本地测试引用，避免提交个人路径差异。

现有测试命令示例（先保证测试工程引用和参数路径均正确）：

```powershell
dotnet run --project tests/KingdomGeneral.SmokeTests -c Release -- 'artifacts/KingdomGeneral/KingdomGeneral.dll' 'D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64' 'D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib'
```

这些检查不会替代实际游戏、联机、完整读档及长期平衡验证。不要为了让云端构建通过而上传游戏或依赖DLL。

## 修改流程

- 修改牌效时，同步正式 `docs/design/general-cards.json`、运行时逻辑和描述；保持原版卡牌描述格式及局部升级着色。
- 同一任务修改三文档所有相关原条目：`AGENTS.md`、`docs/DEVELOPMENT.md`、`docs/将军角色设计总览.md`。不能只改日期或追加修订说明。
- 按改动运行需要的回归；牌表或机制变化需导出实际基础/升级文本，再运行现有导出及文档审计脚本。脚本依赖的 `.work`运行报告和本机资源不会随公开克隆自动提供，不能据此宣称云端验证已通过。
- 提交前回读文件、核对差异，说明改了什么、为什么改、验证了什么，以及尚未验证的范围。
- 用户要求保留部署时，不自动清理；其他情况下遵循项目既有部署、反馈及清理流程。只修改本Mod目录，不能修改游戏本体、其他Mod或存档。

## 素材与构建物

试玩ZIP通过Releases发布；不要把 `artifacts`、`bin`、`obj`、`.work`、本机反编译档案或账号凭据加入提交。`.gitignore`不会删除已经进入Git历史的内容，公开准备须另外检查历史。

素材改动应记录来源和用途，区分原作提取物、加工图和生成图。原作素材的许可范围见 [NOTICE](NOTICE.md)，不要用代码许可证覆盖整个素材目录。

## 提交说明

建议一次提交围绕一个问题，写明触发场景、最终行为和验证结果。不要把日志中的取消、旧版本构建记录或本地模型检查写成真实游戏验收。版本标签只在用户反馈及项目核验完成后创建，不移动已经验收的标签。
