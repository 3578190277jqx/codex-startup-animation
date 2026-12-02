# 3.05 秒启动动画更新

这是原 Codex-InPlace 的增量更新。没有修改原 Codex 包、桌面 .lnk、Skills/插件/聊天数据或 Wallpaper Engine 场景命令。

## 文件改造清单

| 文件 | 作用 |
| --- | --- |
| anim/author.html、author.js、timeline.js | 可按 ?t= 指定帧的作者页；动态代码/diff、轴对齐后拉、定格、前冲、Expo 推入 |
| anim/loading-reference.js、Capture-Viewport.ps1 | 从当前安装包复刻 56px 加载标志；只读真实客户区和 DPI 后归一化 |
| anim/webm.js、Export.cs、Export.ps1 | 显式 PTS 的 VP9 导出、WebM 封装、原始帧与实际视频双重解码验证 |
| anim/Verify.py、Test-Timeline.cjs | 独立解析容器和帧时钟，检查像素定格、分镜变化、关键帧插值 |
| DwmRevealHost.cs | 线性跟踪、expo/cubic、硬切/可选淡出、先注册后显示、独立白闪/反光、截止时刻交接 |
| VideoSurface.cs、EmbeddedEngineHost.cs | 第 0 帧准备完毕后才显示播放；使用呈现帧的 mediaTime；揭示模式单独软件解码 |
| WallpaperLibrary.cs、SettingsWindow.cs | 新配置字段保存/加载；界面交互不变，换素材清除旧坐标和效果配置 |
| Enable-RevealDemo.ps1 | 从同源 manifest 写入完整配置，保留素材库和备份恢复 |

## 配置

运行 Enable-RevealDemo.ps1 即启用导出的动画和匹配关键帧。素材仍可由原设置页面导入/替换，
换素材会清除旧坐标，避免把本片坐标错误套到任意壁纸。旧媒体文件继续保留。
完整新示例见 settings.impact.example.json，关键帧详见 anim/out/screen-keyframes.json。

新增选项：

- RevealEasing：默认 expo；cubic 可恢复旧曲线。仅用于放大，跟踪一律线性。
- RevealFadeOutSeconds：默认 0，硬切；显式 0.25 恢复旧淡出，范围 0–2 秒。
- RevealContentStartSeconds：缺省等于 RevealWaitSeconds；本片 .85，与 .62 的注册分开。
- RevealFlashSeconds：默认无；本片 2/60 秒，配合切换触发一次。此参数是持续时间而非全屏闪烁频率。
- RevealSweepStartSeconds / RevealSweepEndSeconds：默认无；本片 .9–1.6。

四个主字段仍是 RevealWaitSeconds、RevealStartSeconds、RevealEndSeconds 和 ScreenKeyframes。
删除主时间字段或无效关键帧即关闭新模式，保留旧内嵌流程。新默认 expo/硬切按本次明确需求生效。
所有时间参数都从配置读取，C# 未硬编码本片分镜时间。

## 分镜复核与验收边界

全部镜头可用 DWM 的轴对齐矩形表达，无透视或旋转。文档中不能同时满足的部分与替代实现
详见 anim/README.md：精确编码时钟、.62/.85 的先后关系、素材定格与实时窗口、实际冷启截图。

手工验收：

- [ ] 对照 anim/out 六帧，检查 0/.30/.85/1.60/2/3.05 节奏。
- [ ] 实际预览检查 .85 切换、白闪和冷色反光，不能仅看离线视频。
- [ ] 2.00–3.05 检查洞口与画面边缘，不以坐标测试代替显示器实际观感。
- [ ] 交接硬切，没有 Opacity 淡出，交接后可直接输入；Esc 无残留。
- [ ] 原入口真正冷启动十次，检查窗口与 GDI/USER 稳定。
- [ ] 125%/150% 实际系统缩放和多显示器检查。
- [ ] 删除主 Reveal 字段恢复旧内嵌，再设 cubic/.25 检查可选视觉回退。

自动验收日志及本轮结果见 IMPACT-VALIDATION.md。没有主动关闭当前 Codex 聊天做冷启动，
所以不能将受控窗口的测试当作真实冷启动十次已经完成。
