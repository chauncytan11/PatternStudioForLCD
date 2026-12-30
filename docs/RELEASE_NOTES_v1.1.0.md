# Pattern Studio For LCD v1.1.0 发布说明

发布日期：2026-12-30

## 本次更新重点：高 DPI 缩放适配

修复 Windows 桌面缩放 **125% / 150% / 200%** 下控件重叠、文字溢出、数字输入框裁剪及控件越出面板的问题。

### 问题根因

界面几何全部按 96 DPI 以像素硬编码，而字体使用 `Point` 单位。.NET 8 版声明 DPI 感知后，GDI 会按屏幕 DPI 放大字体（125% → 1.25 倍），像素几何却保持不变，导致标签压到相邻输入框、按钮文字溢出、`NumericUpDown` 数字被裁剪。

### 修复内容

- 新增 `PatternStudio/Dpi.cs`：以 96 DPI 为设计基准的统一缩放层（`Dpi.S` / `Dpi.SF`），在进程 DPI 感知设置完成后通过 `GetDeviceCaps` 计算缩放系数。
- `.NET 8` 工程显式声明 `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>`；主窗体设置 `AutoScaleMode.None`，避免自动缩放与统一缩放层叠加产生二次放大。
- `MainForm` 中所有静态几何（坐标、尺寸、行距、自绘按钮 `Rect`、参数列间距）统一走 `Dpi.S`，并放宽参数列间距；初始窗口尺寸按当前工作区钳制。
- 处理 `WM_DPICHANGED`，拖动窗口跨不同缩放显示器或系统实时修改缩放比例时自动等比重排，锚定控件同步显式重排防止二次放大。
- 自绘按钮 `PaintedButtonHost.LayoutFlow` / `RoundedControls`（圆角半径、描边线宽、色块、九宫格、数值输入容器）同步缩放；`RoundedNumericHost` 内部输入框按字体首选高度自适应并垂直居中，数字不再裁剪。
- `.NET Framework 4.5` 版共享同一套源码：无 DPI 感知清单，`GetDeviceCaps` 返回虚拟化后的 96 DPI、缩放系数为 1，由 Windows 统一位图缩放，不会重复放大。

### 兼容性与不变项

- 图案生成、BMP 导出与主题配色逻辑未改动；相同参数生成的 24bit BMP 在 100% 与高 DPI 下宽高及像素内容完全一致。
- 两个目标框架（net8.0-windows / net45）均保持可编译与兼容。

### 验证结果

- .NET 8 单文件与 .NET Framework 4.5 两版 Release 编译通过，0 警告、0 错误。
- 100% / 125% / 150% / 200% 缩放下，标准图案、重载画面、Gamma 调试、标识图片及 WAKU / ColorBar Scale / 2 Window 等参数页静态几何校验均为 0 处重叠、0 处越界。
- `--ui-test` 逐页离屏渲染检查正常；修复前后 `--gen` 输出的 BMP 逐字节一致。

## 下载资产

| 文件 | 适用环境 | 说明 |
| --- | --- | --- |
| `PatternStudio_net8.exe` | Windows x64 + .NET 8 Desktop Runtime | 框架依赖单文件，内嵌 dll/deps/runtimeconfig |
| `PatternStudio_net45.exe` + `PatternStudio_net45.exe.config` | Windows + .NET Framework 4.5+ | 零 dll 依赖单 exe，兼容旧工控机 |

> 本软件由 AI 辅助编写，按「现状」提供，详见 [README.md](../README.md) 中的免责协议与 MIT 开源协议。
