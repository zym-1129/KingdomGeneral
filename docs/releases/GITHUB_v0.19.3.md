## v0.19.3 联机手势与兼容性维护

- 修复联机事件预加载将军手势时可能找不到贴图的问题。指向、石头、布、剪刀均使用将军自己的图像，其他角色保持原样。
- 启动日志改为从模组清单读取版本要求，避免仍显示旧版游戏版本。
- 更新安装说明。BaseLib 3.4.10 无需额外安装兼容助手，使用旧版本时请按该版本清单安装。
- 卡牌、数值、三语文本和存档结构不变。

本版在 Windows Steam v0.115.0 public-beta 与 BaseLib 3.4.10 下通过本地回归，尚未进行双客户端实机复测。

## 安装

在 Assets 下载 `KingdomGeneral-v0.19.3-playtest.zip` 和同名 `.sha256`。Source code 是开发源码。

需要 Windows Steam《杀戮尖塔2》v0.115.0，建议使用 public-beta（Build 27301894）。单独订阅 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) ≥3.4.8，安装该版本随附的全部文件。BaseLib 3.4.10 无需另装兼容助手。

1. 完全退出游戏。工坊订阅版与手动版二选一。手动安装前取消将军订阅，保留 BaseLib。
2. 核对 ZIP 的 SHA256，解压后将 KingdomGeneral 文件夹放入游戏安装目录的 mods 文件夹。升级前先移走旧版文件夹。
3. 检查 mods/KingdomGeneral/ 下面直接是 KingdomGeneral.dll 与 KingdomGeneral.json。启动游戏，启用 BaseLib 和将军，按提示重启，选择将军开始新冒险。
4. 卸载手动版时退出游戏，只移走上述 KingdomGeneral 文件夹，保留存档与其他模组。

本版通过本地回归，待游戏验收。尚未验证真实联机、全部读档与跨模组组合。反馈请附版本、复现步骤和脱敏日志。
本项目免费、非营利，大部分内容由 AI 辅助制作。MIT 适用于有权许可的原创代码等，第三方媒体除外，详见 LICENSE 与 NOTICE.md。
