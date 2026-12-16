# V0.5-C 构建与复验

游玩或审图只需[下载相应构建](../../README.md)，双击 Worldsunder - Four Hundred and Thirteen.exe。以下步骤供开发复验使用。开发环境为 Windows x64、PowerShell 7、Node.js 24、Unity CLI 1.3.0、Unity 6000.7.0f1 及 Windows 构建模块和 Windows SDK。脚本默认从工程根目录运行。旧工程保持独立。

Windows 文件名以短横线替代冒号，界面名称由 `Assets/StreamingAssets/ui.json` 的 title 指定。ProjectBuild.Setup 同步 Unity 产品名并刷新场景。打包、启动与分发脚本共用 `Tools/WindowsProduct.ps1`。Windows 旧版存档目录与内部命名空间仍使用 Gatekeeper。

## 准备

使用新的工程副本，以免旧测试报告混入结果。先让编辑器完成首次导入和 Search 索引初始化，再关闭该副本。必要时从菜单 Gatekeeper → Room art → Reimport 确认 PNG 设置。下列工具会在当前副本写入 Builds。每步都应核对退出码和日志，失败时不要继续发布。无需重新导出或转换剧情。

```powershell
$ErrorActionPreference='Stop'
$logs=Join-Path $PWD 'Builds/Verification/V041'
$art=Join-Path $PWD 'Builds/Verification/V05C'
New-Item -ItemType Directory -Force -Path $logs,$art | Out-Null
node Tools/V04/audit.cjs
unity run . --timeout 1400 --log-file "$art/QA-Final.log" --no-tail -- -executeMethod Gatekeeper.Editor.ProjectBuild.Acceptance
& ./Tools/V05A/RunPlay.ps1
```

验收 EXE 在 `Builds/Checks`。测试使用独立 GUID 档位。Play Mode 默认从 Unity Hub 标准目录启动，可传入 `-Editor` 指定编辑器路径。项目的 PlayChecks 在异步演出与检查结束后自行退出。

## Windows 三种分辨率与三条路线

```powershell
& ./Tools/V05C/Matrix.ps1
node Tools/V05C/VerifyWindows.cjs
& ./Tools/V05C/CheckOverrides.ps1
$session=Get-Content -LiteralPath "$art/meritSession.txt" -TotalCount 1
unity run . --timeout 1400 --log-file "$logs/Cold-Windows.log" --no-tail -- -executeMethod Gatekeeper.Editor.CampaignRecovery.ReadWindowsRun -saved-session $session
```

- Matrix 分三轮交叉运行，支持 `-Rounds 0` 或 `-Rounds 1,2` 分开执行。第 0 轮复用 V041 的日志位置，后两轮在 V05C/Matrix 中按尺寸和路线保存。每轮均需三个进程通过。自动点击用实际 UI 事件与射线检测，截帧时将同一个 Canvas 临时交给 URP 相机，以窗口像素尺寸绘制到 RenderTexture，随后复原。
- VerifyWindows 校验所有图位、用纸与印记、正文、热区、线索时序和截图尺寸。脚本重建[绑定表](../../Design/V05C/道具与文书绑定表.md)、[Windows.json](../../Design/V05C/Windows.json) 与截图选集。图数校验针对本候选版的 25 张原图和 20 种道具纹理。
- CheckOverrides 仅在验收版副本内放置测试用图并执行热重载。不要把这批测试用图复制进玩家目录。
- 额外验证历史存档时，使用相应旧版本验收 EXE 生成一轮 merit 的隔离存档，将上面命令中的 `$session` 换成该次测试的 GUID。V0.4.1 与 V0.5-A 分别将日志写至 `$art/OldV041.log` 与 `$art/OldV05A.log`。查看是否输出 `PASS cold Windows recovery`。

## 旧版隔离与打包

```powershell
& ./Tools/V04/RunChecks.ps1 formal 1280 720
& ./Tools/V04/RunChecks.ps1 sample 1280 720
$legacy=[guid]::NewGuid()
& ./Tools/V04/RunChecks.ps1 save 1280 720 $legacy
& ./Tools/V04/RunChecks.ps1 load 1280 720 $legacy
& ./Tools/V04/CrossRevision.ps1 -OldProject '../Gatekeeper-V04' | Tee-Object -FilePath "$logs/CrossRevision.txt"

foreach($kind in 'Windows','Development'){
    unity run . --timeout 1400 --log-file "$logs/Candidate-$kind.log" --no-tail -- -executeMethod "Gatekeeper.Editor.ProjectBuild.$kind"
    if($LASTEXITCODE -ne 0){throw "$kind build failed"}
    & ./Tools/PackageWindows.ps1 -Build $kind
    & ./Tools/V04/Smoke.ps1 -Build $kind
    & ./Tools/V04/Smoke.ps1 -Build $kind -FromZip -ArtPreview
}
node Tools/V04/release-check.cjs
node Tools/V04/verify-runs.cjs
& ./Tools/V05C/Distribution.ps1
& ./Tools/V04/Smoke.ps1 -Build Windows -FromDistribution
& ./Tools/V04/Smoke.ps1 -Build Development -FromDistribution -ArtPreview
unity run . --command "console status" --timeout 1400 --log-file "$art/Console-final.log" --no-tail --format json
```

CrossRevision 依赖保留的 V0.4 工程和其验收构建。它复制两版验收 EXE 后在新测试环境中比较存档摘要。日志沿用 V041 标记以指代当前的 StoryV1_1 存档格式。verify-runs 读取实际记录，比对页面、音效、恢复与构建报告，输出 [Runtime.json](../../Design/V05C/Runtime.json)。仓库分发脚本保留本机两个完整 ZIP，将开发版中除 PDB 外的文件按目录分到两包并逐项校验。两包解压到同一空目录即可运行。

本次实现参考了 Unity 的 create-ui、ugui-skill、ui-visual-design、UICanvas、HOWTO-UIMultiResolution、script-CanvasScaler、UIBasicLayout、class-RectTransform、EventSystem、InputModules、script-GraphicRaycaster、TextMeshPro/index，以及 Unity CLI 的 unity-cli-commands、build-run-test、common-workflows、integration-advanced 和 diagnostics-maintenance。
