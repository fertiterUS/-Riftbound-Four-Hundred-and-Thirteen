# 《断界：四百与十三》埃文篇音频版 V0.6.1

2026 年 12 月 16 日 · Windows x64 · Unity 6000.7.0f1

[玩家 ZIP](../../Distribution/V0.6.1/Worldsunder-Four-Hundred-and-Thirteen-V0.6.1-Windows.zip)　·　[校验值](../../Distribution/V0.6.1/SHA256SUMS.txt)　·　[原版 V0.6.0](../../Distribution/V0.6.0/Worldsunder-Four-Hundred-and-Thirteen-V0.6.0-Windows.zip)　·　[成品署名清单](THIRD-PARTY-AUDIO.txt)

完整解压到新目录，双击 **Worldsunder - Four Hundred and Thirteen.exe**。在本机工程内也可直接运行 [Builds/Windows 里的程序](<../../Builds/Windows/Worldsunder - Four Hundred and Thirteen.exe>)。新版与 V0.6.0 沿用相同的埃文篇存档和偏好目录。在两版间切换时，请留意自动存档可能被后一次游玩更新。

## 这次听什么

- **值守室**。先听门外人声，再听人群退去后的墙内余响。桌上的杯底、抽屉、印面、纸张分别有独立的接触声。
- **急靴与铃声**。铃声在文件开头让出约 80 毫秒。原来的同时触发仍然保留。
- **新锁三击**。前两下偏闷，第三下带金属颤音。首击、第二击、末击分别靠近 0、0.31 和 0.80 秒。1.50 秒文件直接包含静拍，绕过旧版针对 1.32 秒占位素材的延迟处理。
- **四段音乐**。记账时是低音轮擦弦和竖琴空五度，到访时换成拨弦短句与低弓。室内段把音与音隔开，尾声由大提琴重述动机，三个结局沿用相同处理。

本地完整工程内可打开[新旧声音对照页](../AudioAudit-V060/00-选材确认.html)。上方播放器为 V0.6.0 原文件，下方为音频版，选材草稿不改变游戏。浏览器只比较独立母带，游戏内还会应用分轨音量和转场。GitHub 网页只展示 HTML 源文件。

## 范围与声音处理

共 40 条游戏音频，替换 23 条剧情拟音、2 条共享界面音、7 条环境循环和 4 段配乐。其余 music、echo、wind、clue 为旧版专用，文件及导入参数与 V0.6.0 相同。旧版若调用共享的 click 或 page，也会听见新版。没有新增剧情音、配音或电子提示蜂鸣。

保持 40 个资源名、GUID 和 [SoundDesk](../../Assets/Scripts/SoundDesk.cs) 接口。音乐继续使用原双通道淡入淡出，同曲复用播放位置。环境音仍是单轨换声，淡出人群采用稳定的远声循环，换轨处没有引入额外交叉淡化。纸声按原触发复用，不加全局节流。场景和界面数据仅同步版本号。正式剧情、人物及美术内容未改动。

由本地记录复核下载时的 40 份 Freesound 来源，均标记为 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。使用作品页公开的高质量 MP3，未取得需登录下载的原始无损文件。保留了作者、作品页、实际下载地址、抓取时间、文件哈希和作品页哈希。无付费交易，未采用其他备选库及署名成曲。部分器乐素材由上传者作为样本发布，实际演奏或采样链条无法逐项独立证明。许可标记限于相应来源，游戏和编曲另行管理。

[第三方音频授权台账](第三方音频授权台账.json)逐条区分采用与备选。[下载证据索引](sources.json)载明下载时标与 SHA-256，[母带加工记录](masters.json)包含采样来源时间段、速度、滤波和替换前后哈希。网页快照和下载原件留在独立备份，不在游戏包中。正式与开发版的可执行文件旁均附同一份授权清单。

## 36 条成品

短音效为 48 kHz、16 bit 单声道 PCM，加载时解码并预载。环境和音乐为 32 kHz、16 bit 双声道母带，在 Unity 使用 Vorbis 流式读取，质量参数分别为 0.22 和 0.36。下表给出离线母带测量，短音效显示真峰值，长音轨另列整体响度。原始触发场景见[替换前审查](../AudioAudit-V060/01-当前音频资源审查报告.md)，方向与备选见[替换清单](../AudioAudit-V060/02-正式音效替换清单.md)及[采购对照表](../AudioAudit-V060/03-音效素材下载链接及授权表.md)。

| 成品 WAV | 秒 | dBTP | LUFS-I | 采用的 Freesound 作品 | 处理 |
|---|---:|---:|---:|---|---|
| [新锁三击](../../Assets/Resources/Audio/sfx_lock_iron.wav) | 1.500 | -7.99 | — | [F386130](https://freesound.org/people/ldezem/sounds/386130/)、[F321889](https://freesound.org/people/Duasun/sounds/321889/) | 三次铁件实击，末击叠加短颤音，静段置于第二和第三击之间 |
| [临时落闸](../../Assets/Resources/Audio/sfx_gate_temp.wav) | 2.040 | -9.99 | — | [F410560](https://freesound.org/people/MichelleGrobler/sounds/410560/)、[F167917](https://freesound.org/people/ani_music/sounds/167917/) | 链条收紧后落座 |
| [桥上传来的两声闷响](../../Assets/Resources/Audio/sfx_distant_impact.wav) | 0.930 | -12.99 | — | [F857862](https://freesound.org/people/unfa/sounds/857862/) | 木梁落地两次，第二次弱约三分贝 |
| [点灯](../../Assets/Resources/Audio/sfx_lamp_light.wav) | 0.674 | -16.00 | — | [F365037](https://freesound.org/people/dpusetic/sounds/365037/) | 火苗擦过灯芯，略去火柴盒声 |
| [急靴奔近](../../Assets/Resources/Audio/sfx_run.wav) | 1.160 | -11.99 | — | [F273117](https://freesound.org/people/sturmankin/sounds/273117/) | 靴底石上奔跑，早段压低 |
| [窗外短铃](../../Assets/Resources/Audio/sfx_bell_short.wav) | 1.140 | -11.98 | — | [F648960](https://freesound.org/people/IENBA/sounds/648960/) | 钟体移低，给第一步留空 |
| [封蜡松裂](../../Assets/Resources/Audio/sfx_wax.wav) | 0.375 | -13.98 | — | [F342546](https://freesound.org/people/timbreknight/sounds/342546/)、[F759526](https://freesound.org/people/Cerise_Virtuelle/sounds/759526/) | 碎裂和印面脱离的复合拟音 |
| [递纸与展页](../../Assets/Resources/Audio/sfx_paper.wav) | 0.552 | -17.00 | — | [F550862](https://freesound.org/people/DrDufus/sounds/550862/) | 纸页平移，起音给同帧事件让位 |
| [界面轻触](../../Assets/Resources/Audio/click.wav) | 0.089 | -17.96 | — | [F831981](https://freesound.org/people/bassimat/sounds/831981/) | 指尖短触 |
| [文书翻页](../../Assets/Resources/Audio/page.wav) | 0.545 | -15.96 | — | [F749880](https://freesound.org/people/Beussa/sounds/749880/) | 单页翻落 |
| [陶杯落木](../../Assets/Resources/Audio/sfx_cup.wav) | 0.327 | -13.99 | — | [F839346](https://freesound.org/people/haus.the.child/sounds/839346/) | 杯底接木 |
| [入闸木牌](../../Assets/Resources/Audio/sfx_wood_tags.wav) | 0.663 | -12.95 | — | [F245919](https://freesound.org/people/sophiehall3535/sounds/245919/) | 薄木片散落 |
| [旧抽屉](../../Assets/Resources/Audio/sfx_drawer.wav) | 0.937 | -12.99 | — | [F383157](https://freesound.org/people/Davor/sounds/383157/) | 抽屉短行程 |
| [桥务印落纸](../../Assets/Resources/Audio/sfx_stamp.wav) | 0.377 | -11.94 | — | [F362622](https://freesound.org/people/kermite607/sounds/362622/) | 截下印章第一下接触 |
| [拉近木椅](../../Assets/Resources/Audio/sfx_chair.wav) | 0.873 | -13.99 | — | [F784217](https://freesound.org/people/OverlookHotelRecords/sounds/784217/) | 木椅脚短拖 |
| [厚账簿](../../Assets/Resources/Audio/sfx_ledger.wav) | 0.779 | -13.99 | — | [F478743](https://freesound.org/people/timothyd4y/sounds/478743/) | 书封与厚页两个动作 |
| [湿靴停步](../../Assets/Resources/Audio/sfx_wet_boot.wav) | 1.220 | -12.99 | — | [F376809](https://freesound.org/people/Alex_hears_things/sounds/376809/) | 雨靴踏过湿地 |
| [夜班交钥匙](../../Assets/Resources/Audio/sfx_key.wav) | 0.824 | -13.97 | — | [F574101](https://freesound.org/people/TRP/sounds/574101/) | 旧钥匙近景 |
| [干手套压桌](../../Assets/Resources/Audio/sfx_glove.wav) | 0.607 | -16.94 | — | [F704770](https://freesound.org/people/Err0rC0de/sounds/704770/)、[F567861](https://freesound.org/people/ValentinPetiteau/sounds/567861/) | 皮革与木面 |
| [头盔放地](../../Assets/Resources/Audio/sfx_helmet.wav) | 0.767 | -12.99 | — | [F634135](https://freesound.org/people/Erbsland-Music/sounds/634135/)、[F567861](https://freesound.org/people/ValentinPetiteau/sounds/567861/) | 空腔钝放与木面 |
| [布包和帆布](../../Assets/Resources/Audio/sfx_cloth.wav) | 0.721 | -17.00 | — | [F481075](https://freesound.org/people/khenshom/sounds/481075/) | 布料折擦 |
| [扎紧封卷绳](../../Assets/Resources/Audio/sfx_string.wav) | 0.715 | -14.99 | — | [F137711](https://freesound.org/people/dansotak/sounds/137711/) | 束绳抽紧 |
| [副页装袋](../../Assets/Resources/Audio/sfx_envelope.wav) | 0.756 | -16.91 | — | [F468035](https://freesound.org/people/buzzatsea/sounds/468035/) | 纸页进入袋内，给印声留空间 |
| [修稳的小椅](../../Assets/Resources/Audio/sfx_chair_steady.wav) | 0.458 | -16.00 | — | [F465687](https://freesound.org/people/WilliamJMeyer/sounds/465687/)、[F567861](https://freesound.org/people/ValentinPetiteau/sounds/567861/) | 稳固短触，无拉椅长鸣 |
| [远处钥匙](../../Assets/Resources/Audio/sfx_key_far.wav) | 0.860 | -19.99 | — | [F574101](https://freesound.org/people/TRP/sounds/574101/) | 另取同串钥匙，减少直达高频 |
| [值守室底噪](../../Assets/Resources/Audio/amb_room.wav) | 80.000 | -22.07 | -36.99 | [F744447](https://freesound.org/people/callmethefoo/sounds/744447/) | 木屋气息，五秒等功率交叠 |
| [桥头人群](../../Assets/Resources/Audio/amb_crowd.wav) | 72.000 | -13.36 | -30.0 | [F867051](https://freesound.org/people/IENBA/sounds/867051/)、[F766658](https://freesound.org/people/blaastaal/sounds/766658/)、[F521590](https://freesound.org/people/Fission9/sounds/521590/) | 两层人群与稀疏靴步，去除清晰语音频段 |
| [人群退远](../../Assets/Resources/Audio/amb_crowd_fade.wav) | 80.000 | -18.86 | -34.0 | [F766658](https://freesound.org/people/blaastaal/sounds/766658/)、[F744447](https://freesound.org/people/callmethefoo/sounds/744447/) | 稳定循环的远处残声，保留房间底噪 |
| [散场后的值守室](../../Assets/Resources/Audio/amb_room_after_crowd.wav) | 80.000 | -21.21 | -36.0 | [F744447](https://freesound.org/people/callmethefoo/sounds/744447/)、[F766658](https://freesound.org/people/blaastaal/sounds/766658/) | 稳定循环的远处残声，保留房间底噪 |
| [窗隙风](../../Assets/Resources/Audio/amb_wind.wav) | 92.000 | -18.07 | -34.0 | [F557380](https://freesound.org/people/Tonmeister88/sounds/557380/) | 关窗听风，截去低频震动与高啸 |
| [檐雨](../../Assets/Resources/Audio/amb_rain.wav) | 128.000 | -21.58 | -32.0 | [F845591](https://freesound.org/people/AderuMoro/sounds/845591/) | 檐雨，七秒衔接，刻意不加雷声 |
| [远处工务](../../Assets/Resources/Audio/amb_hammer_distant.wav) | 80.000 | -16.68 | -35.0 | [F744447](https://freesound.org/people/callmethefoo/sounds/744447/)、[F540139](https://freesound.org/people/aidansamuel/sounds/540139/) | 木料远响，隔墙短反射，单击与双击相间 |
| [晨班主题](../../Assets/Resources/Audio/mus_routine.wav) | 96.000 | -9.96 | -24.0 | [F205624](https://freesound.org/people/missionariojose/sounds/205624/)、[F365423](https://freesound.org/people/tarane468/sounds/365423/) | 值守。轮擦弦托住低声部，竖琴以 D、A 和高一层的回句记拍。 |
| [短暂松弛](../../Assets/Resources/Audio/mus_arrival.wav) | 80.000 | -9.92 | -25.0 | [F415394](https://freesound.org/people/luckylittleraven/sounds/415394/)、[F159109](https://freesound.org/people/cms4f/sounds/159109/) | 来客。以门外拨弦的短句应答低弓，回到悬置的五度。 |
| [午休家常](../../Assets/Resources/Audio/mus_home.wav) | 84.000 | -5.58 | -26.01 | [F365423](https://freesound.org/people/tarane468/sounds/365423/)、[F415389](https://freesound.org/people/luckylittleraven/sounds/415389/) | 室内。延长两个拨弦音之间的空隙，另一侧以细弱弦鸣作答。 |
| [三尾声共用主题](../../Assets/Resources/Audio/mus_after.wav) | 108.000 | -7.08 | -25.0 | [F159109](https://freesound.org/people/cms4f/sounds/159109/)、[F205624](https://freesound.org/people/missionariojose/sounds/205624/) | 余音。弓弦重述空五度，最后的 E 音接回下一轮的 D。 |

## 叠放与循环

同一组合使用相同的触发偏移，按 48 kHz 混合后四倍过采样测量。默认采用音效 0.64 和环境 0.52 的总增益。试算覆盖下列事件，不含持续配乐或系统输出增益。极端快速输入与所有可能的音乐相位仍需结合实机听感判断。

| 事件 | 上版满推 dBTP | 本版满推 dBTP | 本版默认 dBTP |
|---|---:|---:|---:|
| A2_01 | -0.94 | -11.67 | -15.54 |
| A3_01 | -10.77 | -12.41 | -16.29 |
| A4_01 | -2.15 | -13.98 | -17.86 |
| E_M01 | -5.19 | -11.94 | -15.82 |
| E_T02 | -11.11 | -14.80 | -18.67 |
| E_C01 | -8.43 | -11.72 | -15.60 |
| E_C02 | -9.33 | -16.82 | -20.69 |
| 翻页 | -6.61 | -15.96 | -19.84 |
| 连按 | -6.61 | -17.96 | -21.84 |
| 人群+冲门 | -0.94 | -10.47 | -14.56 |
| 风+远响 | -10.53 | -12.19 | -16.11 |
| 雨+湿靴 | -4.09 | -13.04 | -16.93 |
| 雨+钥匙 | -6.42 | -13.79 | -17.91 |

11 条长音轨的首尾采样差均在邻近波形的变化范围内，离线响度与目标最大相差 0.01 LU。三击指定窗口峰值分别为 0.348、0.327、0.398，0.63 至 0.77 秒静段峰值为 0。[完整测量](levels.json)和[测试偏移](cases.json)可复核。成品经过片段抽听，未用多套硬件从头到尾人工听完全部循环。

## 验收和回退

- 对照 [V0.6.0 归档](https://github.com/fertiterUS/-Riftbound-Four-Hundred-and-Thirteen/tree/archive/evan-v0.6.0-before-audio)，复核资源 GUID、旧音频、剧情、美术和运行时音频代码。剧情 SHA-256 仍为 fe55e6d83582bb5c6f60a4237662bc426292bbaa9c14ae2b9c5aa6fcb9f2893e。
- 原项目的剧情审查覆盖 26,624 条路径，41 个声音事件与 205 个恢复点通过编辑器检查。九组独立 Windows 验收使用临时存档，覆盖三条路线、三种分辨率和 56 个选项，共 49,943 项检查。包括三击暂停恢复、静音、跳过和片尾音乐。详见 [Windows 验收](../Evan/Windows.json)与[构建摘要](checks.json)。
- 正式、开发及验收构建结果均为 0 错误、0 警告。正式包 216 个文件、本地开发包 354 个文件逐个核对。仓库开发包分 Engine、Data 两个 ZIP，移除调试符号后有 220 个文件。三份构建音频索引均有 40 条，25 个短音效与 PCM 母带逐字节相同，11 条长音轨核验了编码、采样数与流式标记。三版中的 36 条成品音频数据逐条哈希相同。详见[成品核验](windows-audio.json)。
- 直接运行及解压后运行的正式版、开发版均已启动并正常退出。启动与退出日志仍有 D3D12 和 ComputeBuffer 清理提示，未在音频阶段改动图形系统。完整点击回归使用独立验收版。
- 回退时完整解压 V0.6.0 到另一个文件夹。保留原版配套目录与 DLL，避免跨版本混拷。该版的发行校验文件见[上版 SHA-256](../../Distribution/V0.6.0/SHA256SUMS.txt)。

## 重制与检查

1. 用 [render.py](../../Tools/Audio/render.py) 从与下载证据哈希匹配的编号 MP3 渲染到工程外的新目录。参数依次为源目录、输出目录、FFmpeg 路径。本次使用 NumPy 2.3.5、SciPy 1.16.3 及 FFmpeg 9.0.2。没有这些原件时，已有 WAV 足以重新构建游戏。旧剧情工具已禁用覆盖正式音频的 `--audio` 选项。
2. 在项目根目录运行 `python Tools/Audio/verify.py ffmpeg` 核对母带与叠放。通过 [EvanAudioBuild.All](../../Assets/Editor/EvanAudioBuild.cs) 导入并构建，保留原有游戏接口。工程常规复验入口见[项目说明](../../README.md)。
3. 两个本地版本分别执行打包，再执行 `Tools/V05C/Distribution.ps1`。随后运行 `python Tools/Audio/package_check.py` 比对 Unity 6000.7 Windows 包的索引、音频容器和发行 ZIP。
