# 盐闸手抄本 · Windows V0.6.3

[九组新旧界面并排对照](Compare.html)　·　[规范](../../UI_DESIGN.md)　·　[美术来源](ART.md)　·　[参照观察](ANATOMY.md)

| 《隐迹渐现》书页参照 | 《断界》实机候选 |
| --- | --- |
| [发行方截图](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1205520/ss_43572e235e0b64651a7f7bd7f55efd2931181732.600x338.jpg?t=1759874806)，沿用上一轮记录的纸页层次和边注观察。原图未随游戏分发。 | [双页标题](Screens/V063/00-Menu.png)将过桥人与桥下工人放在同一幅细密画中。[剧情页](Screens/V063/01-Opening.png)只占桌下三分之一，角色仍由原舞台调度。 |

## 视觉复查

| 观察 | 最终处理 |
| --- | --- |
| 初稿左页英文行略偏左，空进度解释难读，封蜡遮住翼兽 | 英文居中，原因文字改用深墨 24，蜡印向内移动。主操作加金线与钥匙记号。 |
| 大窗口四角的花蔓侵入标题、印记和底部操作 | 页面改用九片拼接，角花固定为 82 个设计单位。对照[设置](Screens/V063/Settings.png)、[存档](Screens/V063/Load.png)和[文书](Screens/V063/View-IT_ROSTER.png)。 |
| 三个决定同时出现，题头与织边距离偏近 | 题头下移。保留锁形、序号与悬停箭头，选择与物件保持独立点击区域。见[三项决定](Screens/V063/Choice-Hover.png)和[最长物件名](Screens/V063/Long-Label.png)。 |
| 隐藏窗口首次模拟按键没有获得焦点 | 在验收程序中为虚拟输入临时开启后台接收，结束即恢复。玩家 UI 明确空档、已有进度各自的起始项。复查首项、跳过不可用项、进入设置、音量 80→79→80 和 Esc 均通过。 |

## 验收范围

- 1920 × 1080 标准字号 完整走到“功绩”结局，含键盘、存读、经手簿、预览与回到标题。5,668 项自动断言通过，102 张运行截图。
- 1280 × 720 大字号 走至三选项，1,892 项自动断言通过，42 张运行截图。该组为快速视觉检查，未走到结局。
- 检查程序使用独立临时进度。操作通过原有 Canvas 事件系统，截图时用 Unity 摄像机离屏输出，不含 Windows 边框。上方对照页选取 9 对真实画面，没有把外部参考素材放进安装包。
- 最终构建 记录成功，构建摘要零错误、零警告。Windows 正式版 实际启动至标题并正常退出，玩家包 的 216 个文件均逐项核对 SHA-256。正式 EXE 没有再重复一轮通关。
- 变更前指纹 与改版后的 campaign.json、Campaign.cs、NarrativeManager.cs、SaveShelf.cs 及 SoundDesk.cs 均一致。未对个人存档执行写入验收。
- 本版只交付正式 Windows 版。未复验超宽屏、F2 开发面板、全部结局、其他设备或实体键盘。中文沿用可缩放的印刷宋体，未制作手写字形及逐字书写动画。小字与低亮度长时阅读仍需真人体验。
- 首轮验收版编译时 Burst 服务曾短暂连接中断，后续构建完成。正式版退出日志 仍有与旧版相同的 ComputeBuffer 和 D3D12 资源回收提示，未观察到崩溃。未评估长时内存变化。

Unity 资料采用随项目安装的 uGUI 文档 Canvas、Canvas Scaler、Designing UI for Multiple Resolutions、Basic Layout、Rect Transform、Event System、Input Modules、Graphic Raycaster 及 TextMesh Pro。工具使用 Unity CLI、uGUI 和 Input System。

---

# 埃文篇 V0.6.2 界面运行记录

[设计规范](../../UI_DESIGN.md)　·　[旧版审查与四款画面参照](ANATOMY.md)　·　[美术来源](ART.md)

下方是停止测试前，Windows 验收程序在本机独立测试进度下输出的 Unity 运行画面。画面通过 Unity 摄像机离屏采集，交互使用原有 Canvas 和事件系统。正式玩家包直接构建，未另行启动验收。

| 已有记录 | 画面 |
| --- | --- |
| 标题和暂停 | 主菜单 · 有存档时 · 暂停 |
| 设置与进度 | 设置 · 保存 · 读取 · 覆盖确认 |
| 值守室 | 开场 · 大字三选项 · 长物件名 · 对话历史 |
| 阅读与图录 | 经手记录 · 名单 · 双人预览 · 道具图录 · 纸张样张 |

## 已完成与未完成

停止前已有三条完整路线的通过记录，分别为 1280 × 720、1440 × 900 和 1920 × 1080。运行截图暴露的长标题截断、选项双高亮、方向键重复调节、历史末页只剩少量记录等问题已做界面修正。

2560 × 1080 的按钮复位检查曾失败。已调整测量前的等待和初始坐标检查，停止前没有重跑这组验收。开发面板与正式包不计入上述通过范围。旧版和验收版在退出时都曾记录 Unity ComputeBuffer 回收警告。未对玩家实际进度执行读写测试。

原有剧情、存档、音频和美术文件的改动前清单见 本机哈希记录。核对 185 个旧文件时，差异仅涉及界面版本、界面场景和显示演出的 StageDirection 脚本。

<details>
<summary>本地验收文件索引</summary>

下列路径相对于工作副本的 `Builds/Verification` 目录。仓库只收录选定的截图和预览，原始验收输出保留在本地。

| 记录 | 相对路径 |
| --- | --- |
| 1920 × 1080 标准字号 | `Manuscript/Final/1920x1080/merit/merit.txt` |
| 1280 × 720 大字号 | `Manuscript/Final/1280x720/testimony/testimony.txt` |
| 最终构建 | `Manuscript/Player.log` |
| Windows 正式版 | `Manuscript/Launch-Windows.txt` |
| 玩家包 | `Manuscript/Package.txt` |
| 变更前指纹 | `Manuscript/CoreBefore.csv` |
| 正式版退出日志 | `Manuscript/Launch-Windows.log` |
| 主菜单 | `UI/Final/1920x1080/merit/00-Menu.png` |
| 有存档时 | `UI/Final/1920x1080/merit/Menu-Progress.png` |
| 暂停 | `UI/Final/1920x1080/merit/Pause.png` |
| 设置 | `UI/Final/1920x1080/merit/Settings.png` |
| 保存 | `UI/Final/1920x1080/merit/Save.png` |
| 读取 | `UI/Final/1920x1080/merit/Load.png` |
| 覆盖确认 | `UI/Final/1920x1080/merit/Overwrite.png` |
| 开场 | `UI/Final/1920x1080/merit/01-Opening.png` |
| 大字三选项 | `UI/Final/1280x720/testimony/Choice-Hover.png` |
| 长物件名 | `UI/Final/1280x720/testimony/Long-Label.png` |
| 对话历史 | `UI/Final/1280x720/testimony/History-Full.png` |
| 经手记录 | `UI/Final/1920x1080/merit/04-Records.png` |
| 名单 | `UI/Final/1920x1080/merit/View-IT_ROSTER.png` |
| 双人预览 | `UI/Final/1920x1080/merit/Art-05-Pair.png` |
| 道具图录 | `UI/Final/1920x1080/merit/Props-1.png` |
| 纸张样张 | `UI/Final/1920x1080/merit/Stock-2.png` |
| 1280 × 720 | `UI/Final/1280x720/testimony/testimony.txt` |
| 1440 × 900 | `UI/Final/1440x900/copy/copy.txt` |
| 1920 × 1080 | `UI/Final/1920x1080/merit/merit.txt` |
| 本机哈希记录 | `UI/baseline.csv` |

</details>
