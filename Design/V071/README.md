# 《断界：四百与十三》V0.7.1 界面调色

[Windows 程序包](../../Distribution/V0.7.1/Worldsunder-Four-Hundred-and-Thirteen-V0.7.1-Windows-Engine.zip?raw=true)　·　[游戏资源包](../../Distribution/V0.7.1/Worldsunder-Four-Hundred-and-Thirteen-V0.7.1-Windows-Data.zip?raw=true)　·　[色值与界面规范](../../UI_DESIGN.md)

请把两个压缩包解压到同一个空文件夹，合并同名目录，双击 `Worldsunder - Four Hundred and Thirteen.exe`。

### 同一段剧情，调色前后

画面取自埃文篇两版 Windows 验收程序，均为 1280 × 720。左列是 V0.7.0，右列是 V0.7.1。点击图片可以查看原尺寸。以下画面含剧情细节。

| V0.7.0 | V0.7.1 |
| --- | --- |
| [![原主菜单](Screens/Old-00-Menu.png)](Screens/Old-00-Menu.png) | [![手抄本和灰蓝标带](Screens/Current-00-Menu.png)](Screens/Current-00-Menu.png) |
| [![原晨间](Screens/Old-02-Workers.png)](Screens/Old-02-Workers.png) | [![晨间暖灰纸面](Screens/Current-02-Workers.png)](Screens/Current-02-Workers.png) |
| [![原阴天](Screens/Old-09-Dona.png)](Screens/Old-09-Dona.png) | [![阴天纸面与暗红题名](Screens/Current-09-Dona.png)](Screens/Current-09-Dona.png) |
| [![原夜间](Screens/Old-A3_05_L008.png)](Screens/Old-A3_05_L008.png) | [![夜间底纸与墨色](Screens/Current-A3_05_L008.png)](Screens/Current-A3_05_L008.png) |
| [![原尾声](Screens/Old-E_T02_L001.png)](Screens/Old-E_T02_L001.png) | [![尾声的暖色回光](Screens/Current-E_T02_L001.png)](Screens/Current-E_T02_L001.png) |
| [![原两道命令](Screens/Old-Desk-Orders.png)](Screens/Old-Desk-Orders.png) | [![公文印色与确认按钮](Screens/Current-Desk-Orders.png)](Screens/Current-Desk-Orders.png) |
| [![原封印](Screens/Old-Desk-Sealed.png)](Screens/Old-Desk-Sealed.png) | [![木柄、旧铜与封蜡](Screens/Current-Desk-Sealed.png)](Screens/Current-Desk-Sealed.png) |

[设置](Screens/Current-Settings.png)　·　[暂停](Screens/Current-Pause.png)　·　[读档](Screens/Current-Load.png)　·　[选项悬停](Screens/Current-Choice-Hover.png)　·　[文书](Screens/Current-Last-D20.png)　·　[整理附卷](Screens/Current-Desk-Sorting.png)

### 调整依据

原对白板占屏幕下方三分之一。夜里人物和木桌已经转暗，浅黄对白板仍与白天一样亮。新版让底纸沿用场景的光照权重。灰蓝标带取自窗边的铁器，红色按朵娜衣襟和火漆的暗红收敛，边饰金色靠近用旧的黄铜。标题插画与翻动的纸面使用同一套颜色。

第一轮对照后，继续加深夜间小字和人名，压低塔楼蓝印的紫调及印柄的橙色。原有印样和落款保留。各页面的字号、边框、按钮位置和交互动作不变。[工程差异核对](Integrity.txt)包含场景字段、16 张手抄本原始图片、剧情、界面文字和存档代码。

| 光照 | 对话底纸取样 | 正文对比度 | 底部提示对比度 |
| --- | --- | --- | --- |
| 晨间 | `#CFC1AA` | 9.4∶1 | 7.4∶1 |
| 阴天 | `#BDB3A3` | 8.0∶1 | 6.4∶1 |
| 夜晚 | `#A69F93` | 6.3∶1 | 5.0∶1 |
| 尾声 | `#CBB99D` | 8.7∶1 | 6.9∶1 |

[取样数据](Colour.json)来自上表四个时刻。在同一块没有字的纸面取 500 个像素的平均色，配合正文及提示的设定墨色估算相对亮度对比。实际笔画边缘会受抗锯齿及纸面纹理影响，数值仅用于同一台机器上的调色复查。

### 本机验证记录

使用 Unity 6000.7.0f1 批处理构建。调色参考本地 uGUI 2.7.0 的 Canvas、Raw Image、Mask 和 TextMesh Pro 文档。通过四组 [Windows 自动验收](Windows.json)，覆盖 1280 × 720、1440 × 900、1920 × 1080 和 2560 × 1080，包含标准与大字号、指针和键盘、文书、值守桌及三个结局。四轮共 23,794 项断言，包含重复检查。上面的截图来自独立验收程序。

正式版、整包解压版、分包解压版和开发版完成启动与关闭检查，退出码均为 0。六个原有存档文件在启动检查前后内容一致。正式版未进行人工通关或多显示器校色。退出日志仍有上版已有的 ComputeBuffer 和 D3D12 资源释放提示。
