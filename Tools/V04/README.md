# V0.4.1 正式剧情转换与验收

在候选工程根目录运行。使用本机 Node.js 24 的标准库，无需安装依赖。默认从工程内 `Narrative` 读四份 v1.1 交付和 v1.0 IR。原稿锁见 [Sources.lock.json](../../Design/V041/Sources.lock.json)。任何字节变化都会中止转换。审批新稿后应更新工具内的锁、计数和回归基准，不要直接修改执行文件。

## 导出与独立复核

```powershell
node Tools/V04/convert.cjs 4
node Tools/V04/audit.cjs
```

1. [convert.cjs](convert.cjs) 调用 [source-check.cjs](source-check.cjs) 锁定五个文件的 SHA-256，并逐项核对 215 处旧值、新值和插入顺序。逐项验证目标、条件语法、变量值域、资源和原文 ID。布尔值在源层只收 true 或 false，在旧字符串变量系统编码成 1 和 0。枚举逐值核对。组合条件编译为后缀式，运行时用受限栈解释。
2. 仅构造运行 DTO。普通对白和反馈原 ID 直接成为稳定页，选择连到原生 set、condition、sound、portrait 等事件。名册和文书按当前授权展开，历史只保留已形成版本的块 ID。菜单、终端、片尾有独立的允许字段。作者字段、原始设计说明和映射表不进入 StreamingAssets。
3. 生成 Assets/StreamingAssets/campaign.json 和 Design/V041 下的 Mapping.json、Resources.json、Changes.json、Sources.lock.json。原工程及旧 formal.json 均不是输出目标。正式文件为 stage 4。参数 1、2、3 会在当前副本生成阶段性数据用于隔离测试，带临时终点，不可打包。不要在交付副本上运行中间阶段。
4. [audit.cjs](audit.cjs) 独立运行源条件树与原生图，对照显示顺序、选择集、反馈、变量、文书块、阅读顺序、结果、结局及归并计数，写入 [Coverage.json](../../Design/V041/Coverage.json)。它不启动 Unity。
5. 临时立绘和音频已随工程提供。仅重制临时资源时执行 `& ./Tools/V04/Portraits.ps1` 或给转换命令追加 `--audio`。这两种操作会重新生成对应占位文件。精制资源接入后不要执行占位生成。

## 编译、测试和打包

Unity 6000.7.0f1。用 Unity CLI 执行批处理时以本工程为项目路径。以下命令均在候选工程根目录运行。请先创建 `Builds/Verification/V041` 保存日志。全新验收建议在独立副本完成，Windows、Development、Checks 是各自的输出目录。

```powershell
unity run . --timeout 1400 -- -executeMethod Gatekeeper.Editor.CampaignChecks.Run
unity run . --timeout 1400 -- -executeMethod Gatekeeper.Editor.ProjectBuild.Acceptance
& ./Tools/V04/RunChecks.ps1 merit 1280 720
& ./Tools/V04/RunChecks.ps1 testimony 1920 1080
& ./Tools/V04/RunChecks.ps1 copy 1440 900
& ./Tools/V04/RunChecks.ps1 formal 1280 720
& ./Tools/V04/RunChecks.ps1 sample 1280 720
$id = [guid]::NewGuid()
& ./Tools/V04/RunChecks.ps1 save 1280 720 $id
& ./Tools/V04/RunChecks.ps1 load 1280 720 $id
```

验收程序只写临时测试目录。用 merit 完成日志中的会话 GUID 替换下面的占位值，可在新进程检查实际磁盘上的反馈、读页和结局状态。不要使用玩家存档。

```powershell
unity run . -- -executeMethod Gatekeeper.Editor.CampaignRecovery.ReadWindowsRun -saved-session <GUID>
```

Play 模式走工程原有 PlayChecks.Run。这里由测试代码结束 Editor，命令行不加 -quit。可对三个路由分别执行。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
foreach ($route in 'merit','testimony','copy') {
    $id = [guid]::NewGuid().ToString('N')
    $argsText = "-batchmode -projectPath `"$($PWD.Path)`" -executeMethod Gatekeeper.Editor.PlayChecks.Run -v04-test $id -$route -logFile `"$($PWD.Path)\Builds\Verification\V041\play-$route.log`""
    $process = Start-Process -FilePath $editor -ArgumentList $argsText -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Play mode failed $route" }
}
```

通过剧情和回归门槛后执行下列发布检查。打包脚本会比较内容与文件散列并验证 ZIP 每个条目。编译输出中的旧样例和调试材料移入 Builds/Verification，玩家分发只取 Windows 目录或 ZIP。只有开发版带调试面板。请先确认目录为本次候选输出。

```powershell
unity run . --timeout 1400 -- -executeMethod Gatekeeper.Editor.ProjectBuild.Windows
unity run . --timeout 1400 -- -executeMethod Gatekeeper.Editor.ProjectBuild.Development
& ./Tools/PackageWindows.ps1 -Build Windows
& ./Tools/PackageWindows.ps1 -Build Development
node Tools/V04/release-check.cjs
& ./Tools/V04/Smoke.ps1 Windows
& ./Tools/V04/Smoke.ps1 Development
```

[release-check.cjs](release-check.cjs) 查运行字段、旧数据、发布目录、源稿敏感片段和运行文件哈希。字节探针是附加检查，主要防线是按允许字段构造、把原稿及设计目录留在 Assets 之外、将验收代码排除在玩家构建之外。

## v1.1 证据复核

在 Builds/Verification/V041 内保留控制台输出和运行明细。命令行编译时将 `--log-file` 指向该目录的 QA2.log、Cold-Windows.log、Candidate-Windows.log、Candidate-Development.log，对应验收版编译、跨进程恢复、玩家版编译和开发版编译。验收编译若使用其他日志名，可在 verify-runs.cjs 后追加这个文件名。

三个常规 Windows 用例使用快捷转场。额外对照一次常速转场时，先将 Windows-merit 快捷转场的证据复制为 Windows-merit-1280，再执行 `& ./Tools/V04/RunChecks.ps1 merit 1600 900 -NativeTiming`。同一剧情路线的快速和常速用例共用截图名称，不能同时启动。

[CrossRevision.ps1](CrossRevision.ps1) 的 OldProject 参数指向保有 V0.4 验收版 Builds/Checks 和对应 campaign.json 的旧工程备份。脚本使用两份临时副本和新的测试用户目录，先跑旧版，再在同一目录启动新版。用 `Tee-Object -FilePath Builds/Verification/V041/CrossRevision.txt` 保存输出。

最后执行 `node Tools/V04/verify-runs.cjs`。它会从 Unity 日志和按钮回放明细交叉核对两种运行环境的 44 个事件、存档、文书、结局、分辨率、冷恢复、旧版回归和构建记录，汇总至 [Runtime.json](../../Design/V041/Runtime.json)。静态图检查单独运行，人工首玩单独记录。
