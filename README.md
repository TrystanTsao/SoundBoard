# 音效板 · SoundBoard

**中文** | [English](README.en.md)

Windows 上一键播放音效的小工具。深色“录音台”界面、单文件 exe、免安装 —— 把常用的音效挂在全局热键上，按一下就出声，游戏、语音、直播软件在前台时照样管用。

![主界面](screenshots/main.png)

## 功能

- **导入本地音频**：wav / mp3 / flac / m4a / aac / wma / aiff，点「导入」或多选文件直接拖进窗口
- **每条音效独立热键**：全局生效，不挑前台程序
- **分组**：按场景分「游戏音效」「队友语音」等，切组就换一整套音效和热键
- **多路同播**：多条音效可以叠着响、互不打断；能单独停某一条，也能一键全停
- **限时播放**：给某条音效设「最多播几秒」，到点自动停，适合循环的梗音
- **轮盘**：长按一个键弹出圆盘，把光标推到某一格松手就播那一格。格数 2–8、直径、不透明度都能调；每条音效可以指定放进第几格，也可以让「全停」不占格子
- **手柄**：XInput 手柄同样能唤出轮盘，弹出键可自定义，选格用左摇杆或右摇杆
- **托盘与窗口**：可以收进托盘不占任务栏；点关闭按钮是「收起到托盘」还是「直接退出」可切换；支持开机自启、窗口置顶
- **界面（v1.2 重新设计）**：全自绘的深色录音台。分层卡片、语义色、统一的字阶与图标；底部「快捷触发」演奏垫为每个音效绘制独立声纹，播放时变成流动的绿色电平
- **无障碍与键盘**：所有主要控件可 Tab 聚焦并显示焦点环；按钮、分组、列表、演奏垫、开关、滑块都能纯键盘操作；Windows UI Automation 可读出按钮名称、滑块数值与开关状态
- **中英双语界面**：设置面板里一键切换中文 / English，重启后整个界面（按钮、菜单、状态栏、轮盘文字、提示）全部换语言；导入的音频名和分组名照原样显示

## 截图

长按轮盘键 → 光标移入扇区 → 松手播放（示例里蓝色高亮的是「艾许」，红色扇区是「全停」）：

![轮盘](screenshots/wheel.png)

所有参数集中在一个「设置」面板里：

![设置面板](screenshots/settings.png)

界面支持中文 / English 切换（设置 → 语言，重启后生效）：

![英文界面](screenshots/main_en.png)

![英文设置面板](screenshots/settings_en.png)

演奏时，列表中的播放按钮会变成停止按钮，选中的行保持蓝色选择态，底部对应的音符卡片亮起绿色电平；如果 Windows 关闭了显示动画，电平保持静态：

![播放状态](screenshots/main_playing.png)

## 快速上手

1. 双击本目录的 `SoundBoard_v1.2.0.exe` 运行（已编译好的单文件版，仓库同样提供）。免安装，配置写在 exe 同目录的 `soundboard.cfg`；在本机回退时，原来的 `SoundBoard_v1.1.1.exe` 仍保留
2. 点「导入」选音频，或把文件直接拖进窗口；双击列表里的条目可以先试听
3. 点列表里的「未设置」虚线圈或已绑定的热键键帽，或右键选「设置热键…」→ 按下 F1（建议用 F1–F12，或带 Ctrl / Alt 的组合键）
4. 想用轮盘：点「设置」→ 点「唤出键」→ 按一个不常用的键（默认是长按 Alt）

## 运行环境

- Windows 7 SP1 及以上
- .NET Framework 4.0+（Windows 10 / 11 自带，不用另外装）
- 手柄功能依赖系统 XInput（xinput1_4 / 1_3 / 9_1_0 任一即可）

## 已知限制

- 单键热键会抢占该键的普通输入（比如设成 A，平时打字就按不出 a），推荐 F1–F12 或组合键
- 热键被别的程序先占用时会注册失败，程序会在状态栏点名提示
- 轮盘靠读取鼠标位置选格，全屏游戏若把光标锁定，需要在窗口化 / 无边框模式下使用
- 中文输入法激活时按字母键也能正确记录成该字母（已做兼容，不会被记成无效键）

## 技术实现

- C# / WinForms，控件全部自绘，不依赖第三方 UI 库
- 界面基于 Apple HIG 的方法重新设计：语义色、字阶、分组、焦点与状态反馈；配色对比度、设计取舍和实测记录见 [`DESIGN.md`](DESIGN.md)
- 音频：NAudio 1.8.5（`WaveOutEvent` 多路混音 + `AudioFileReader`），以资源形式内嵌进 exe，运行时从内存加载，所以只有一个文件
- 全局热键：`RegisterHotKey` + `MOD_NOREPEAT`
- 轮盘：`WH_KEYBOARD_LL` 只观察不拦截 + 不抢焦点的置顶窗口 + 35ms 轮询光标命中的扇区
- 产物约 616 KB，单个 exe

## 自行编译

```powershell
# 1. 准备 NAudio 1.8.5 的 NAudio.dll（NuGet 包 NAudio 1.8.5 → lib/net35/NAudio.dll）
# 2. 用系统自带的 csc 编译，不需要装 Visual Studio
csc /target:winexe /optimize+ /codepage:65001 `
    /out:SoundBoard_v1.2.0.exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:NAudio.dll /resource:NAudio.dll,NAudio.dll `
    SoundBoard.cs
```

（csc 一般在 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，加 `/win32icon:app.ico` 还能带上图标。）

## 配置与数据

- 分组、音效路径、热键、播放时长、轮盘参数都保存在 exe 同目录的 `soundboard.cfg`
- 换机器时连同这个文件一起带走即可（音效文件路径要保持有效）
- **上传仓库时请忽略 `soundboard.cfg`**：里面有本机文件路径，属于个人数据

详细操作说明见 [`使用说明.txt`](使用说明.txt)（十四节，含轮盘、手柄的排查方法）。

## 许可证

[MIT](LICENSE) © 2026 Tsao Zheng
