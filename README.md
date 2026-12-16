# Riftbound · 断界：四百与十三

V0.5-A 是基于 V0.4.1 的值守室美术接入分支。沿用叙事 v1.1 的五幕、调查、文书和三个结局。BG_ROOM 使用提供的值守室原图。人物与缺少专图的物件继续使用占位图。

## 直接游玩

**[下载 V0.5-A Windows 玩家版 ZIP](Distribution/V0.5-A/Riftbound-V0.5-A-Windows.zip)**　·　[SHA-256](Distribution/V0.5-A/SHA256SUMS.txt)　·　[保留的 V0.4.1 构建](https://github.com/fertiterUS/-Riftbound-Four-Hundred-and-Thirteen/tree/builds/v0.4.1)

下载 ZIP 并完整解压，双击 **Gatekeeper.exe**。保持程序和同目录的 DLL、Gatekeeper_Data、MonoBleedingEdge 在一起。本机构建的两个入口分别在 `Builds/Windows` 和 `Builds/Development`，仓库随附玩家 ZIP。

- 在标题选择 **美术预览** 或按 **F6**。按 **1–4** 切换晨间、阴天、夜间和尾声。可选人物组合、桌面组合和构图线。按 **Esc** 或 **F6** 退出预览。
- 可在程序旁的 `RoomArt` 目录放入同 ID 的 PNG，重启即可试图。详见[美术资源规范](Design/V05A/美术资源规范.md)和[物件 ID 表](Design/V05A/物件ID表.md)。
- 点击对白区域显示全文或继续。必须阅读的文书会标注，收起后返回当前剧情页。
- 暂停菜单支持保存和读取。**与 V0.4.1 共用存档**，新游戏会按原规则写入自动档。美术预览不推进剧情。V0.4 的独立存档仍需使用 V0.4 打开。
- F8 提前完成当前演出。开发版可用 F2 打开调试工具。

![值守室晨间](Design/V05A/Screens/1920x1080-Art-01-Room.png)

[开发报告](V0.5-A_开发报告.md) · [场景分层](Design/V05A/场景分层说明.md) · [运行截图](Design/V05A/Screens) · [构建与复验](Tools/V05A/README.md)

## 工程与记录

用 Unity 6000.7.0f1 打开本目录，主场景为 `Assets/Scenes/Gatekeeper.unity`。v1.1 正式运行文件为 `Assets/StreamingAssets/campaign.json`，本分支保留原版文件。美术替换无需重新导出剧情。玩家包不包含作者资料、测试证据或设计文档。

[V0.4.1 开发报告](V0.4.1_开发报告.md) · [剧情逻辑验收](Design/V041/V0.4.1_剧情逻辑验收报告.md) · [节点映射](Design/V041/源节点与原生节点映射表.md) · [资源绑定](Design/V041/v1.1资源绑定更新说明.md) · [存档兼容](Design/V041/存档隔离与兼容性说明.md) · [人工试玩表](Design/V041/剩余问题及人工试玩观察清单.md)

历史基线见 [V0.4 开发报告](V0.4_开发报告.md) 和 [V0.3-A 说明](README-V03A.md)。旧版报告中的构建位置和原生节点数量只适用于相应历史版本。
