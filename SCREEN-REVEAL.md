# 屏幕揭示模式

> 本文记录上一版 3.2 秒素材的结构和参数。Enable-RevealDemo.ps1 现启用 3.05 秒新版；
> 最新参数、作者工程及验收见 [IMPACT-UPDATE.md](IMPACT-UPDATE.md) 和 [IMPACT-VALIDATION.md](IMPACT-VALIDATION.md)。
> 旧 cubic/.25 淡出仍可显式配置，旧媒体文件继续保留。

本次是现有启动器的增量改造，继续启动原 MSIX Codex，沿用它的账号、Skills、插件和项目记录。
没有修改原应用资源，也没有修改、替换或删除桌面快捷方式。

## 实际结构与改造点

源码和程序在本目录，`%LOCALAPPDATA%\CodexStartup` 仅存配置、日志和现有 MediaProfile。
原选中工坊项目 3297540574 实际是视频，使用内置 WebView2；不是由 Wallpaper Engine 渲染的场景。

| 文件 | 改动 |
| --- | --- |
| source/DwmRevealHost.cs | 独立普通顶层 DWM 目标、窗口发现、几何时间轴、圆角、窗口状态与焦点恢复、全屏视频交接、演示预览 |
| source/WallpaperLibrary.cs | 四个可选配置字段，保存时保留 |
| source/Launcher.cs | 有效视频配置走新流程；旧配置继续原内嵌流程；无窗口时重新激活原应用 |
| source/VideoSurface.cs | 揭示模式报告真实媒体时钟、尺寸、时长、播放结束；旧模式仍 cover 和循环 |
| source/EmbeddedEngineHost.cs | 仅将 --reveal 参数传给视频播放器；Wallpaper Engine 场景命令未改变 |
| source/Bridge.cs | 原就绪检测保持默认行为；另留显式 offscreen 诊断选项 |
| source/SettingsWindow.cs | 保留原预览/保存习惯；同素材保存保留时间轴，换素材清除旧坐标；预览使用同一揭示流程 |
| source/app.manifest、source/Build.ps1 | PerMonitorV2，构建完整现有程序；无新 NuGet 包 |
| tests/Reveal*.cs、tests/Test-Reveal.ps1 | 配置、几何、原生 DWM、失败和完整流程验证 |

## 与提示词的两个必要差异

1. **默认不把真实窗口挪出屏幕。** 本机 GDI 和 WPF 受控窗口移至 -32000 后，DWM 仍注册成功但画面停止更新。为保证实时画面，源窗口保留原来位置，动画和缩略图以不激活的 tool window 遮住它，绝不最小化。`DwmRevealHost(true)` 仍提供屏幕外诊断选项；它不是默认启动方案，也不能保证实时性。
2. **HRGN 之外补了普通遮角窗口。** 本机 DWM 缩略图平面会越过目标 HRGN。目标仍调用 CreateRoundRectRgn / SetWindowRgn，另用非 layered 的普通窗口，仅在四角绘制屏幕边框的深色底，避免露出直角。默认边框色 #181818，与附带视频匹配；非纯色的视频边角不能保证无接缝。独立使用类时可设 `CornerColor`。

源和目标必须是顶层窗口，且目标属于当前进程，见 [Microsoft DWM 文档](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/nf-dwmapi-dwmregisterthumbnail)。HRGN 成功设置后交给 Windows 释放，失败才自行删除，见 [SetWindowRgn](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn)。

## 使用

`Enable-RevealDemo.ps1` 启用本目录原创的 1280×720 演示视频和匹配坐标；保留原壁纸库，并备份原设置到
`%LOCALAPPDATA%\CodexStartup\settings.before-screen-reveal.json`。运行脚本加 `-Restore` 可恢复这份原设置。
脚本只改配置；原入口监听由已有 CodexSettings.exe 中“接入原来的 Codex 入口”开关控制。

设置里仍点击原“预览”按钮。揭示模式的预览使用带实时滚动和时钟的**演示窗口**，不会移动当前 Codex。
交接后可以直接输入，按 Esc 或关窗口返回设置。实际启动的缩略图来源才是真实 Codex。

导入、切换 MP4 / WebM / GIF 与原来一样。每段视频的屏幕坐标不同，切换素材会清除旧揭示时间轴，回到旧内嵌播放。
为新视频启用揭示时，先使用原界面选中它并保存，再在 settings.json 中添加对应的四个字段。
GIF、图片、WE 场景和网页项目继续旧流程；本次不改场景加载逻辑。

## 配置说明

完整有效 JSON 示例见 settings.reveal.example.json；不要把占位 AssetPath 原样复制。
以下四字段默认均为 null/不存在，**缺任一 Reveal 时间字段或关键帧无效即关闭新模式**：

- RevealWaitSeconds：DWM 注册开始时间，附带视频为 0.6 秒；从此处找源窗口每 100ms 重试，最多 5 秒。
- RevealStartSeconds：从视频中的屏幕区域开始放大，附带视频为 2 秒。
- RevealEndSeconds：全屏交接点，附带视频为 3.2 秒；必须大于开始时间，不超过 60 秒，不得超出视频时长。
- ScreenKeyframes：按 t 严格递增的数组，rect 是 [x,y,width,height] 视频像素坐标。放大前跟踪这些坐标，放大阶段从起点用 easeInOutCubic 扩到全屏。

实际尺寸从视频 metadata 取得，不需要手填。揭示模式视频使用 fill，按屏幕物理尺寸分别缩放 X/Y，严格对应像素坐标；旧播放模式仍用 cover。视频与屏幕比例不同会拉伸，建议用相同比例的素材。
DurationSeconds / Fullscreen 继续只控制旧预览；揭示预览始终按完整时间轴全屏播放。
就绪状态会保留到放大结束；未就绪可多等最多 12 秒。媒体准备、播放停滞、异常均有超时。
无窗口时保留原日志文案并正常激活原 Codex；注册失败记录 HRESULT，直接淡出；Esc 拆除本进程资源并交还原应用。

## 完整类接口

可编译完整实现见 source/DwmRevealHost.cs，暴露：

```csharp
bool Start(IntPtr realWindow, System.Drawing.Rectangle screenRect);
void UpdateFrame(System.Drawing.Rectangle screenRect);
void Complete();
void Abort();
```

Complete/Abort 可重复调用。顺序为：注销 DWM → 销毁遮角及缩略图窗口 → 恢复保存的 WINDOWPLACEMENT → 请求前台焦点 → 淡出 Splash 约 250ms → 关闭播放器。
焦点被前台锁拒绝时尝试 AttachThreadInput，并在 finally 中解除；无法保证系统在所有环境下允许抢前台。

## 验证与边界

已自动验证配置缺省/无效/保存、125%/150% 的物理坐标计算、负坐标显示器原点、DWM 真实变化像素、圆角像素、非 layered 顶层样式、正常/最大化状态恢复。
普通和最大化源分别十轮创建/缩放/销毁，检查 GDI/USER 对象没有持续增长。
完整视频流覆盖正常交接、直接输入、Esc、无窗口、短视频、解码失败和 WPF 设置环境中的演示预览。

**未据此声称真实冷启动或实机 125%/150% 缩放已验收。** 自动完整流使用受控窗口；没有关闭当前 Codex 会话。坐标计算测试不等于变更系统 DPI 的实机测试。
另外，全屏缩略图交回原来的普通小窗口时，尺寸会发生变化；保留原状态与全屏完全无缝不能同时保证。建议原 Codex 最大化使用。
DWM 不支持斜放屏幕的透视变形。

## 手动验收

- [ ] 设置中点预览，视频中显示的是实时滚动/时钟，交接后立即输入，Esc 返回设置。
- [ ] 完整退出 Codex 后从原入口启动，揭示中的画面为真实 Codex，就绪后交接，没有残留小窗口。
- [ ] 揭示中按 Esc，原 Codex 仍可操作，日志记 user skipped。
- [ ] 用匹配坐标的素材检查四角、放大和片尾衔接；普通窗口/最大化分别检查。
- [ ] 分别在 125% 和 150% 系统缩放下重启测试；多显示器检查动画跟随真实窗口所在屏幕。
- [ ] 连续启动十次，观察 GDI/USER 对象及任务管理器，无持续增长或遗留播放器。
- [ ] 删除 RevealWaitSeconds / RevealStartSeconds / RevealEndSeconds / ScreenKeyframes，恢复原内嵌流程。

复现命令（从本目录运行）：

```powershell
.\source\Build.ps1
.\tests\Test.ps1
.\tests\Test-Reveal.ps1
.\tests\Test-Reveal.ps1 -Native
.\tests\Test-Reveal.ps1 -Flow
```
