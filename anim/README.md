# 3.05 秒作者工程

`author.html?t=1.234` 精确显示指定时间，无需先播放。用本地 HTTP/HTTPS 打开，点击播放/导出。
WebCodecs 需要安全上下文，推荐自带 `Export.ps1`，使用本机现有 WebView2 Runtime，无新增 NuGet。

```powershell
.\Capture-Viewport.ps1 # 可选：只读当前原版 Codex 客户区和 DPI，刷新加载标志参照
.\Export.ps1
node .\Test-Timeline.cjs
python .\Verify.py
```

输出在 out：startup.webm、screen-keyframes.json、manifest.json、verification.json 和六张分镜 PNG。
视频：1280×720、VP9、60fps、183 帧、3.05 秒。播放默认静音，没有可选音轨。
video/control 坐标由 timeline.js 同源；1.90 秒之后的加速阶段每帧采样，其余至少每 1/30 秒，合计 129 个关键帧。
CSS translate/scale 和 Canvas 编码绘制使用同一个 rect，没有透视、旋转、梯形。

captureStream(0)/requestFrame 本身不会分配精确的编码时间戳，因此仅作为手动帧触发接口。
实际编码使用 `VideoFrame` 的明确微秒时间戳（i/60），用本仓库短小的 VP9 专用 WebM writer 封装。
MediaRecorder 不参与。VideoEncoder 的 realtime 参数只选编码器延迟模式，不按真实时间录制。
帧内容、PTS、帧数和坐标可重现；不保证不同机器编码出的压缩字节完全一致。

导出前要求两层解码验证：WebCodecs 软件解码全部 183 帧、HTML video 软件解码完整播放。
本机硬件解码路径对该有效 VP9 输出报 PIPELINE_ERROR_DECODE；揭示播放器单独使用
RevealMediaProfile 和软件视频解码，原 Codex 与旧 MediaProfile 均不改。

作者渲染固定使用 CPU Canvas（willReadFrequently），避免连续读像素后浏览器自动从 GPU 切换到 CPU、
导致定格段抗锯齿改变。manifest 记录每帧完整像素 SHA256；96–113 帧完全相同，末四帧完全相同且满屏。

加载态依据当前安装包 webview/index.html 的 56px 居中花结、暗色白色 0.68 透明度重建；
这不是“已截取真实冷启动画面”的声称。原包加载页背景透明，作者用现有宿主 #181818。
Capture-Viewport.ps1 只读窗口尺寸，不移动、不激活、不关闭 Codex。此次参照是 991×1080 CSS px、96 DPI；
作者按该客户区分别归一化 56px 的宽高，与 DWM 整个客户区缩放保持一致。因此在 16:9 素材中
标志可能呈椭圆；这是当前窄窗口被 DWM 横向拉伸的对应结果。窗口尺寸/系统缩放改变时需重新采样并导出。
这不能解决把任意比例的窗口拉成全屏的形变，也不能保证恢复非全屏原窗口时没有尺寸跳变。
真实冷启动截图/片尾与实际窗口的一致程度仍需要下一次真正启动时人工验收。

## 分镜限制和已采用取舍

- .62 注册隐藏缩略图，.85 再显示并闪一下，修正文档“提前注册”与“.85 才切真假画面”的冲突。
- 视频里的反光会被 DWM 覆盖，所以真实揭示时用单独的短暂反光/白闪窗口；它们不承载 DWM。
- 若解码器跳过了确切切换帧，白闪在真正显示缩略图时触发一次，持续配置中的 2/60 秒；
  操作系统调度可能产生一帧误差，不能承诺每块显示器都恰为两次刷新。
- 1.60–1.90 素材和镜头所有像素不动；实际 Codex 内容仍保持实时，可能有光标或加载动画。
  不通过截图、冻结原应用或更改原应用渲染设置伪造“实时且完全不动”。
- .85 前的代码画面在 .60 切到包内加载图案。白闪用于降低切到实时内容的观感差异，
  不能保证编辑器已加载完成时仍与假加载页逐像素相同。
- .55→.60 的 .10 秒前冲同样按 60fps 采样；否则在此处只采 30fps 会造成约 15px 插值偏差。
- 跟踪只做线性插值，放大按 expo；末四帧的满屏标记也由关键帧传给 C#，避免重复/不一致缓动。
- 已呈现末尾满屏保持帧时，按照播放开始后的配置截止时刻硬切，不等浏览器可能延迟的 ended 事件。

可回退曲线：RevealEasing="cubic"；可回退淡出：RevealFadeOutSeconds=0.25。
两个字段缺省按新需求为 expo/0，不能同时与文档另一句“不配新字段等于旧揭示视觉”兼容。
四个主 Reveal 字段缺失时，旧内嵌流程保持原状。
