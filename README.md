# Worldsunder: Four Hundred and Thirteen

**断界：四百与十三　·　埃文篇　V0.6.1**

你叫埃文，在盐闸桥头坐了十一年。朵娜又来问，几点能接她男人下工。这回你答不上来。

## 音频版

本版沿用 V0.6.0 的剧情、角色和画面。新的锁声在第二击后留出空拍，灯、印章、木牌和钥匙各自使用独立录音。雨、风和人群从值守室内听见。四段配乐以拨弦与低弓呼应。

[音频交付记录](Design/AudioV061/README.md)　·　[第三方音频](Design/AudioV061/THIRD-PARTY-AUDIO.txt)　·　[上一版 V0.6.0 玩家包](Distribution/V0.6.0/Worldsunder-Four-Hundred-and-Thirteen-V0.6.0-Windows.zip)

## 直接游玩

[下载 V0.6.1 完整 ZIP](Distribution/V0.6.1/Worldsunder-Four-Hundred-and-Thirteen-V0.6.1-Windows.zip)　·　[校验值](Distribution/V0.6.1/SHA256SUMS.txt)　·　[旧版 V0.5-C](Distribution/V0.5-C/Worldsunder-Four-Hundred-and-Thirteen-V0.5-C-Windows.zip)

下载玩家 ZIP 并完整解压至新目录，双击 **Worldsunder - Four Hundred and Thirteen.exe**。保持程序和同目录的 DLL、`Worldsunder - Four Hundred and Thirteen_Data`、MonoBleedingEdge 在一起。本机构建的两个入口分别在 `Builds/Windows` 和 `Builds/Development`。看见标题下的“埃文篇”后，点“开始值守”。

**开发版**请将 [Engine](Distribution/V0.6.1/Worldsunder-Four-Hundred-and-Thirteen-V0.6.1-Development-Engine.zip) 和 [Data](Distribution/V0.6.1/Worldsunder-Four-Hundred-and-Thirteen-V0.6.1-Development-Data.zip) 两个 ZIP 的内容解压到同一个空文件夹，确认 `Worldsunder - Four Hundred and Thirteen.exe` 和 `Worldsunder - Four Hundred and Thirteen_Data` 并排后双击启动。仓库版保留 F2 工具，调试符号仅在本机完整开发包内保留。

- 在标题选择 **美术预览** 或按 **F6**。按 **1–4** 切换晨间、阴天、夜间和尾声。可选人物组合、桌面组合和构图线。按 **Esc** 或 **F6** 退出预览。
- 选择“道具图录”，翻看 43 个物件，点单件可对照晨间、阴天和夜间。选择“文书样张”可切换底纸、印记、字号和页码。只显示独立排版示例。
- 在程序旁的 `RoomArt/Props` 或 `RoomArt/Documents` 放入同 ID 的 PNG，在美术预览按 **F5** 重载。详见[道具与文书绑定表](Design/Evan/道具与文书绑定表.md)和[文书美术规范](Design/V05C/文书美术规范.md)。
- 点击对白区域显示全文或继续。必须阅读的文书会标注，收起后返回当前剧情页。
- 埃文篇有一个自动档、三个手动档。重开会保留手动档和本篇已看过的结局。想换个选择时，可以在决定前打开暂停菜单手动保存。
- 音频版与 V0.6.0 共用埃文篇存档目录 `V01/FourHundred/Evan1R`，更早的 `StoryV1_1` 仍在原处。请用相应版本打开旧篇进度。
- F8 提前完成当前演出。开发版可用 F2 打开调试工具。

![Worldsunder: Four Hundred and Thirteen](Design/Evan/Screens/1920x1080-00-Menu.png)

[道具图录](Design/V05C/Screens/1920x1080-Props-1.png) · [文书样张](Design/V05C/Screens/1920x1080-Stock-1.png)

## 埃文篇如何复验

公开工程提供已编译的剧情数据和源文件校验值。持有作者原稿的本地工作副本可用 `node Tools/V04/audit.cjs` 复核剧情。无需重新生成剧情或美术。

用 Unity 6000.7.0f1 的批处理模式运行 `Gatekeeper.Editor.EvanAudioBuild.All`，依次导入音频并构建验收、正式与开发版。再用 `Gatekeeper.Editor.CampaignChecks.AllRoutes` 核验发行剧情。点错人数后可以反复重数，测试会单独验证这个循环。

运行 `Tools/V05C/Matrix.ps1`，再用 `node Tools/V05C/VerifyWindows.cjs` 核对 Windows 实际点击过的选项和画面。验收程序使用临时存档。发行前运行 `Tools/PackageWindows.ps1 -Build Windows` 和 `Tools/V04/Smoke.ps1 -Build Windows` 核对玩家包、程序版本与启动情况。

## 以前的版本

[V0.5-C 开发报告](V0.5-C_开发报告.md) · [素材生成提示词](Design/V05C/素材生成提示词.md) · [运行截图，含剧透](Design/V05C/Screens) · [构建与复验](Tools/V05C/README.md)

[V0.5-A 开发报告](V0.5-A_开发报告.md) · [原场景分层](Design/V05A/场景分层说明.md) · [保留的 V0.4.1 构建](https://github.com/fertiterUS/-Riftbound-Four-Hundred-and-Thirteen/tree/builds/v0.4.1)

## 工程与记录

用 Unity 6000.7.0f1 打开本目录，主场景为 `Assets/Scenes/Gatekeeper.unity`。当前的 `Assets/StreamingAssets/campaign.json` 来自埃文篇重构稿。[剧情覆盖](Design/Evan/Coverage.json)、[Windows 验收](Design/Evan/Windows.json)和[标题截图](Design/Evan/Screens/1920x1080-00-Menu.png)含剧透。旧版运行数据保留在 `Design/V041/Archived`。美术替换无需重新导出剧情。玩家包不包含作者资料、测试证据或设计文档。

[V0.4.1 开发报告](V0.4.1_开发报告.md) · [剧情逻辑验收](Design/V041/V0.4.1_剧情逻辑验收报告.md) · [节点映射](Design/V041/源节点与原生节点映射表.md) · [资源绑定](Design/V041/v1.1资源绑定更新说明.md) · [存档兼容](Design/V041/存档隔离与兼容性说明.md) · [人工试玩表](Design/V041/剩余问题及人工试玩观察清单.md)

历史基线见 [V0.4 开发报告](V0.4_开发报告.md) 和 [V0.3-A 说明](README-V03A.md)。旧版报告中的构建位置和原生节点数量只适用于相应历史版本。
