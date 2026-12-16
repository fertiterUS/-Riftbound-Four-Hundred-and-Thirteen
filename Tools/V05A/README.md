# V0.5-A 构建与复验

只看画面可直接解压 [Windows 玩家版](../../Distribution/V0.5-A/Riftbound-V0.5-A-Windows.zip)，双击 Gatekeeper.exe，在标题按 F6。预览或外置同 ID 图片无需运行以下工具。参见[换图规范](../../Design/V05A/美术资源规范.md)。

## 在新副本构建

在独立工程根目录使用 Windows、PowerShell 7、Node.js 24、Unity CLI 及带 Windows 构建模块的 Unity 6000.7.0f1。先关闭该副本的编辑器。若新工程首次打开出现 Unity Search 索引初始化异常，先让编辑器完成一次导入与搜索索引初始化。RunPlay 默认使用 Unity Hub 标准安装位置，可用 -Editor 指定路径。各构建会更新本副本下的 Builds 目录。保留旧构建和检查日志时请换用新副本。

```powershell
$ErrorActionPreference = 'Stop'
$oldLogs = Join-Path $PWD 'Builds/Verification/V041'
$artLogs = Join-Path $PWD 'Builds/Verification/V05A'
New-Item -ItemType Directory -Path $oldLogs,$artLogs -Force | Out-Null
node Tools/V04/audit.cjs
unity run . --timeout 1400 --log-file "$artLogs/QA3.log" --no-tail -- -executeMethod Gatekeeper.Editor.ProjectBuild.Acceptance
& ./Tools/V05A/RunPlay.ps1
```

- `audit.cjs` 用原稿与运行数据做逻辑比对。美术接入无需调用转换器或占位资源生成器。
- Unity 在导入时应用 RoomArtImporter。批量换图后可选用菜单 **Gatekeeper → Room art → Reimport** 重新导入并校验。
- Acceptance 创建 `Builds/Checks/Gatekeeper.exe`。自动验收只写 GUID 隔离的测试档。测试器保存的 V041 日志目录名与旧测试命令保持一致。
- 每个原生命令均需确认退出码为 0。出现失败时先查看相应日志，避免将上一次的输出误用为本轮证据。

## 三线、画面、冷启动和旧版

```powershell
$session = [guid]::NewGuid()
& ./Tools/V04/RunChecks.ps1 merit 1280 720 $session
& ./Tools/V04/RunChecks.ps1 testimony 1920 1080
& ./Tools/V04/RunChecks.ps1 copy 1440 900
unity run . --timeout 1400 --log-file "$oldLogs/Cold-Windows.log" --no-tail -- -executeMethod Gatekeeper.Editor.CampaignRecovery.ReadWindowsRun -saved-session $session
& ./Tools/V05A/CheckOverrides.ps1
& ./Tools/V04/RunChecks.ps1 formal 1280 720
& ./Tools/V04/RunChecks.ps1 sample 1280 720
$legacy = [guid]::NewGuid()
& ./Tools/V04/RunChecks.ps1 save 1280 720 $legacy
& ./Tools/V04/RunChecks.ps1 load 1280 720 $legacy
```

完整重现本轮常速转场检查时，先另存 1280×720 的验收文件夹。以下命令适用于尚未创建该存档目录的新副本。仅做三线可跳过此段。

```powershell
if (Test-Path -LiteralPath "$oldLogs/Windows-merit-1280") { throw '已有 1280 证据，请先保留旧副本' }
Copy-Item -LiteralPath "$oldLogs/Windows-merit" -Destination "$oldLogs/Windows-merit-1280" -Recurse
& ./Tools/V04/RunChecks.ps1 merit 1600 900 -NativeTiming
```

如需单独检查预览，在空的验收副本运行 `& ./Tools/V04/RunChecks.ps1 merit 1280 720 -PreviewOnly`，它会写同名路线日志。默认使用实际窗口尺寸的 URP 离屏读回，隐藏窗口直接截屏可能得到黑帧。CheckOverrides 在隔离的验收程序副本测试正确和错误同 ID 图的优先级。

跨 V0.4 检查需要 V0.4 工程带有当时的 Builds/Checks。将下面的旧路径改为对应本机路径。另可指定本机旧 V0.4.1 的功绩验收 GUID，单独调用上面的 ReadWindowsRun，输出到不同的日志。切勿将玩家存档填入这些命令。

```powershell
& ./Tools/V04/CrossRevision.ps1 -OldProject 'G:\work\Gatekeeper-V04' | Tee-Object -FilePath "$oldLogs/CrossRevision.txt"
```

## 玩家版和开发版

```powershell
foreach ($kind in 'Windows','Development') {
    unity run . --timeout 1400 --log-file "$oldLogs/Candidate-$kind.log" --no-tail -- -executeMethod "Gatekeeper.Editor.ProjectBuild.$kind"
    if ($LASTEXITCODE -ne 0) { throw "$kind 构建失败" }
    & ./Tools/PackageWindows.ps1 -Build $kind
    & ./Tools/V04/Smoke.ps1 -Build $kind
    & ./Tools/V04/Smoke.ps1 -Build $kind -FromZip -ArtPreview
}
node Tools/V04/release-check.cjs
& ./Tools/V05A/CheckFrames.ps1
node Tools/V04/verify-runs.cjs
```

- 打包脚本分别核对两个 ZIP 内的所有条目。Smoke 检查窗口、版本和退出状态。打包结果在 Builds 下，仓库的 Distribution 仅保存本次交付的玩家包和校验值。
- CheckFrames 校验三种分辨率、视口和光照，原样复制选定 PNG 到 Design/V05A/Screens 并写入 Frames.json。
- verify-runs 需要完整三线、Play Mode、冷启动、早期样例、跨版本和各构建日志。它复核实际页序和音效序列，更新 Design/V05A/Runtime.json。缺少旧工程时仍可单独运行构建与画面测试，但不能据此宣称跨版本验证通过。
- 完整执行结果见[开发报告](../../V0.5-A_开发报告.md)。
