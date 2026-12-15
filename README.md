# Riftbound · 断界：四百与十三

V0.4.1 Windows 候选版采用叙事 v1.1。五幕剧情、调查、文书、选择和三个结局均可从标题进入。美术和音频采用已有占位资源。

## 直接游玩

**[下载 Windows 玩家版 ZIP](https://github.com/fertiterUS/Riftbound/blob/builds/v0.4.1/Riftbound-V0.4.1-Windows.zip)**　·　[开发版 ZIP](https://github.com/fertiterUS/Riftbound/blob/builds/v0.4.1/Riftbound-V0.4.1-Development.zip)　·　[SHA-256](https://github.com/fertiterUS/Riftbound/blob/builds/v0.4.1/SHA256SUMS.txt)

完整解压后双击 **Gatekeeper.exe**。保持程序和同目录的 DLL、Gatekeeper_Data、MonoBleedingEdge 在一起。开发版请另行解压。项目本机的两个入口分别在 `Builds/Windows` 和 `Builds/Development`。

- 点击对白区域显示全文或继续。必须阅读的文书会标注，收起后返回当前剧情页。
- 暂停菜单支持保存和读取。新版使用独立存档，继续旧进度请打开 V0.4。
- F8 提前完成当前演出。开发版可用 F2 打开调试工具。
- 本机已完成自动化与构建验证。首次玩家的理解与节奏待观察。

## 工程与记录

用 Unity 6000.7.0f1 打开本目录，主场景为 `Assets/Scenes/Gatekeeper.unity`。v1.1 正式运行文件为 `Assets/StreamingAssets/campaign.json`，使用 [转换和验收工具](Tools/V04/README.md) 从私有 Narrative 资料生成。作者资料、测试证据及设计文档不用于分发。

[开发报告](V0.4.1_开发报告.md) · [剧情逻辑验收](Design/V041/V0.4.1_剧情逻辑验收报告.md) · [节点映射](Design/V041/源节点与原生节点映射表.md) · [资源绑定](Design/V041/v1.1资源绑定更新说明.md) · [存档兼容](Design/V041/存档隔离与兼容性说明.md) · [人工试玩表](Design/V041/剩余问题及人工试玩观察清单.md)

历史基线见 [V0.4 开发报告](V0.4_开发报告.md) 和 [V0.3-A 说明](README-V03A.md)。旧版报告中的构建位置和原生节点数量只适用于相应历史版本。
