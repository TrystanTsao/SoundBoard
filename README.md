# 音效板 · SoundBoard

**中文** | [English](README.en.md)

Windows 上一键播放音效的小工具：单个 exe、免安装，全局热键在任何程序前台都管用。界面全自绘，深色 / 浅色 / 跟随系统。

![主界面](screenshots/main.png)

## 功能

- **导入与热键**：wav / mp3 / flac / m4a / aac / wma / aiff，拖入或用「导入」；每条音效一个全局热键
- **分组与同播**：切组换整套热键；多条音效可叠播、单停、一键全停
- **列表里直接改**：点「时长」设秒数、点「热键」绑键、点「轮盘」选格位；拖动排序、搜索过滤
- **轮盘**：长按唤出，光标推向格位松手即播；格数 2–8、直径、不透明度可调
- **手柄**：XInput 手柄也能唤出轮盘，弹出键与摇杆可选
- **托盘与窗口**：可收进托盘、关闭行为可切换、开机自启、窗口置顶
- **主题与语言**：深色 / 浅色 / 跟随系统；中文 / English，重启生效
- **无障碍**：Tab 可聚焦、纯键盘可操作、UI Automation 可读出名称与数值

## 截图

轮盘：长按唤出、光标移入扇区、松手播放（蓝色可播，红色是「全停」）：

![轮盘](screenshots/wheel.png)

设置集中在一处，界面中英可切：

![设置面板](screenshots/settings.png)

![英文界面](screenshots/main_en.png)

![英文设置面板](screenshots/settings_en.png)

播放中行首按钮变停止、整行高亮；浅色只是换配色：

![播放状态](screenshots/main_playing.png)

![浅色界面](screenshots/main_light.png)

## 快速上手

1. 双击 `SoundBoard_v1.5.8.exe`（或从 Releases 下载），配置存 exe 同目录的 `soundboard.cfg`
2. 点「导入」或多选文件拖进窗口，双击条目可试听
3. 点列表里的「未设置」虚线圈或热键键帽 → 按 F1（推荐 F1–F12 或 Ctrl / Alt 组合键）
4. 用轮盘：设置 →「唤出键」→ 按一个不常用的键（默认长按 Alt）

## 运行环境

Windows 7 SP1 及以上；.NET Framework 4.0+（Windows 10 / 11 自带）；手柄功能依赖系统 XInput。

## 已知限制

- 单键热键会占用该键的普通输入（设成 A 就按不出 a），建议 F1–F12 或组合键
- 热键被别的程序占用时注册失败，状态栏会点名提示
- 轮盘靠读取鼠标位置，全屏游戏锁定光标时需用窗口化 / 无边框模式
- 中文输入法激活时按字母键也能正确记录（已做兼容）

## 技术实现

- C# / WinForms，控件全部自绘，不依赖第三方 UI 库；设计取舍见 [`DESIGN.md`](DESIGN.md)
- 音频用 NAudio 1.8.5 内嵌进 exe（多路混音 + `AudioFileReader`），运行时从内存加载，所以只有一个文件
- 热键用 `RegisterHotKey` + `MOD_NOREPEAT`；轮盘用 `WH_KEYBOARD_LL` 只观察 + 置顶不抢焦点窗 + 35ms 轮询
- 主题是一张语义色表，每个色键配深、浅两个值，切换只重映射颜色

## 自行编译

```powershell
# 需要 NAudio 1.8.5 的 NAudio.dll（NuGet 包里的 lib/net35/NAudio.dll）
csc /target:winexe /optimize+ /codepage:65001 `
    /out:SoundBoard_v1.5.8.exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:NAudio.dll /resource:NAudio.dll,NAudio.dll `
    SoundBoard.cs
```

csc 在 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`；加 `/win32icon:app.ico` 可带图标。产物约 624 KB，单个 exe。

## 配置与数据

分组、路径、热键、时长、轮盘参数、语言与主题都存在 exe 同目录的 `soundboard.cfg`，换机器连文件一起带走（音频路径要有效）。上传仓库时请忽略它，里面有本机路径。详细操作见 [`使用说明.txt`](使用说明.txt)。

## 许可证

[MIT](LICENSE) © 2026 Tsao Zheng
