# 《断界：四百与十三》　V0.3-A

**Fractured Realm: The Four Hundred and the Thirteen** 是《断界》的独立剧情向前传。复桥纪 422 年春，故事围绕维斯塔王国盐闸地区的第三维修闸事件展开。采用第一人称固定场景互动，成品目标 25–40 分钟。本次提供五幕占位预览和独立的 V0.2 演出测试，正式对白、结局和美术仍待确认。

## 直接运行

双击 [Builds/Windows/Gatekeeper.exe](Builds/Windows/Gatekeeper.exe)。转移到其他电脑时，将 [Gatekeeper-Windows.zip](Builds/Gatekeeper-Windows.zip) 完整解压后运行。EXE 必须与同目录下的 DLL、Gatekeeper_Data 和 MonoBleedingEdge 一起使用。无需安装 Unity 编辑器。

需要改变量或跳到指定节点时，运行 [Builds/Development/Gatekeeper.exe](Builds/Development/Gatekeeper.exe)。点击左上角「调试」或按 F2 打开面板，按 F8 跳过演出。开发版的存档独立，适合内部试播。要增删节点或批量调整剧情结构，请在 Unity 中打开剧情编辑器。

- **开始游戏** 默认从第一幕“寻常的一天”进入五幕预览。点击对话区补全或前进，点击桌上标记并确认调查，再选择一条占位路径。第五幕“记录”的出口显示“预览结束”，可返回主菜单。初次启动不生成进度。
- **切换至 V0.2 演出测试** 在主菜单右下角。切换后“开始游戏”“继续游戏”和“读取存档”指向原测试剧情。再次点击右下角可回到五幕预览。当前模式写在主菜单左下角，每次启动默认进入五幕模式。
- 已有自动存档时，开始新游戏会先提示确认。只替换当前模式的自动档，手动档和另一模式的进度会保留。
- **继续游戏** 在还没有存档时为灰色。有进度后优先恢复自动存档。手动保存后，主菜单会在「继续游戏」右侧显示「读取存档」，也可从暂停菜单进入。
- **设置** 可调整主音量、背景音乐、音效与环境声、每秒字数、窗口或全屏、分辨率。滑块会即时试听，点击「应用设置」保存。「取消」恢复之前的设置。
- 窗口以 1920×1080 为设计基准，可拖动缩放。非 16∶9 的窗口会在两侧或上下留边，画面比例和热点坐标保持一致。

## 跑一遍 V0.2 演出测试

先在主菜单右下角切换至 V0.2。下列测试专用人物、选项和物件不属于前传设定。

1. 从「开始游戏」进入。点击对话区补全当前句，再次点击前进。可试用左下角「自动播放」和「对话历史」。第二页后会收起对话框，背景交叉淡化并浮现独立文字。
2. 场景变暗，局部光照亮桌面。等右侧出现信件，点击图片或标签检查。可以先关闭物品窗口再打开，点「确认调查」后会轻微震动，右上角「线索记录」应只有一条 TEST_CLUE。
3. 选 A 检查背景淡变，选 B 检查立绘替换。到存档提示页时自动播放会关闭。
4. 点击右上角「暂停菜单 → 手动存档」，选择 01、02 或 03。点「返回主菜单」再点「继续游戏」，也可以用「退出游戏」关闭程序，重新打开 EXE。要核对手动进度，从「暂停菜单 → 读取存档」选择刚才的槽位。
5. 检查读档恢复的画面与记录。调查第二件物品后，线索仍应只有一条。前进至 TEST_END_A 或 TEST_END_B 后返回主菜单。开始新游戏可测试另一分支。

鼠标即可完成全部操作。Esc 可用来打开暂停菜单或关闭普通弹窗。自动播放会等待选项和调查操作。测试提示不会强制玩家存档。

## 存档和设置

在资源管理器地址栏输入 `%USERPROFILE%\AppData\LocalLow\FracturedRealm\Gatekeeper\V01`。V0.2 的原始存档与设置在此，五幕进度另存到其下的 `FourHundred` 子目录。两个模式共用根目录的显示、音量和文字速度设置。开发版和常规 Play 模式使用同级 `Workshop` 目录，按同样规则分开。编辑器分幕和指定节点预览使用临时目录。

| 文件 | 用途 |
| --- | --- |
| auto.json | 每到一个可停留页面自动记录，包括选项、调查、结局 |
| slot1.json 至 slot3.json | 手动存档，覆盖前确认 |
| endings.json | V0.2 汇总测试结局。五幕目录内仅保存预览结束标记 ACT_05_EXIT |
| settings.json | 两个模式共用，放在 V01 或 Workshop 根目录 |
| 同名 .bak | 存档和结局记录的备用副本，主文件损坏时自动尝试读取 |

读档回到相应页面并显示整句，不重放已经执行的一次性事件。自动播放默认关闭，音乐从该音轨起点播放。V0.2 存档会恢复环境亮度和局部光照，V0.1 旧档采用原始亮度和关闭局部光照的初值。备份进度时请关闭游戏后复制整个 V01 目录。

## 继续制作

使用 Unity Hub 将本文件所在目录作为项目打开。开发使用 Unity 6000.7.0f1、Universal 2D、uGUI、TextMesh Pro 和 Input System。打开 `Assets/Scenes/Gatekeeper.unity` 运行，场景是唯一启用的构建入口。主菜单和剧情区已保存在 Canvas/Stage 中，弹窗及动态按钮由同一套布局代码生成。

- [立项和设计目录](Design/项目立项文档.md) 汇集历史约束、五幕结构和素材清单。内部历史资料不放入玩家包。
- **Gatekeeper → 剧情编辑器** 默认打开 [formal.json](Assets/StreamingAssets/formal.json)。点击 ACT_01 至 ACT_05 可分别启动 Play 模式。预览另一幕前先停止 Play。切换至 V0.2 可搜索 `TEST_PANEL_HIDE` 并点击「从此节点测试」。运行中可点「调试」或按 F2，F8 跳过演出。玩家版不提供调试面板。
- [剧情编辑器指南](剧情编辑器指南.md) 说明如何插入对白、修改分支、设置调查和管理草稿。
- [剧情数据编写指南](剧情数据编写指南.md) 说明两套数据共用的事件、条件、演出和调查对象。原测试文件仍为 [story.json](Assets/StreamingAssets/story.json)。
- [美术资源替换指南](美术资源替换指南.md) 说明 `Assets/Resources/Art` 的图片、坐标及 `Assets/StreamingAssets/ui.json` 的菜单配置。
- [开发报告](开发报告.md) 记录工程组成、验收证据和当前限制。

### 构建 Windows

在 Unity 中保存场景，运行 **Gatekeeper → Validate story**，再运行 **Gatekeeper → Build Windows**。等待 Console 显示 Succeeded，使用更新后的 `Builds/Windows/Gatekeeper.exe`。需要同时更新开发版时，再执行 **Gatekeeper → Build Development Windows**。替换美术、音频或脚本以后必须重新构建。

关闭编辑器后也可在工程根目录用 PowerShell 运行以下命令。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
& $editor -batchmode -quit -projectPath $PWD.Path -executeMethod Gatekeeper.Editor.ProjectBuild.Windows -logFile "$PWD\WindowsBuild.log" | Out-Null
if ($LASTEXITCODE -eq 0) { & .\Tools\PackageWindows.ps1 }
```

运行 [Tools/PackageWindows.ps1](Tools/PackageWindows.ps1) 会核对发行程序集、剧情、界面和字体许可，排除 Unity 调试备份目录，压缩后逐文件比对 SHA-256。通过后更新 `Builds/Gatekeeper-Windows.zip` 并将旧包留在 `Builds/Archive`。

**Gatekeeper → Run sample checks** 是 V0.2 测试剧情专用回归入口。**Gatekeeper → 检查五幕骨架** 校验占位标记、五幕入口和 32 种路径组合。**Validate story** 校验两份剧情、素材登记、界面和字体。独立构建开发版后可运行 `& .\Tools\SetWindowsVersion.ps1 -Build Development` 写入 Windows 文件属性。工程和 EXE 名保留 Gatekeeper，窗口及游戏标题使用新作名。
