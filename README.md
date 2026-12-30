> **AI 编写声明：本仓库的源代码、工程配置、文档与构建脚本均由 AI（WorkBuddy / Tencent Hunyuan Hy）辅助编写生成，请自行审阅、测试与验证后再用于实际项目或生产环境。**

# Pattern Studio For LCD

LCD 显示模组图案生成与调试工具，采用 C# WinForms 编写，输出纯净 **24bit BMP**（54 字节文件头、DPI=0、无调色板、4 字节行对齐、底向上存储）。

同时提供 **.NET 8** 与 **.NET Framework 4.5** 两套工程，源码共享，并使用荔枝紫 / 草地绿双主题与宿主自绘圆角按钮体系。

---

## 免责协议（Disclaimer）

本软件按「现状（AS IS）」提供，不附带任何明示或暗示的担保，包括但不限于对适销性、特定用途适用性及不侵权的担保。

1. 使用者应自行承担使用本软件及其生成图像所带来的全部风险与责任；作者与贡献者不对任何直接或间接损失（包括但不限于产线停线、屏幕或测试设备损坏、数据丢失、利润损失、第三方索赔）承担责任。
2. 本软件仅供内部工程调试、学习与研究使用；使用前请自行确认不违反所在单位的知识产权、保密或合规要求。
3. 生成图像仅用于显示模组调试与验证，不构成对任何屏幕规格、良率或量产一致性的保证；量产前必须由工程师独立复核。
4. 不得将本软件用于任何违法或侵害他人权益的用途；因违规使用产生的后果由使用者自行承担。
5. 本声明与下方开源协议共同构成使用本仓库的条件；如不接受，请勿使用、复制或分发本软件及源码。

---

## 开源协议（License）

本项目采用 **MIT License** 开源，全文见 [LICENSE](LICENSE)。核心条款：允许自由使用、复制、修改、合并、发布、分发、再授权及出售副本，但须在副本或重要部分中保留版权声明与许可声明；软件按「现状」提供，无担保、无责任。

第三方与运行环境说明：

- 运行时依赖 Microsoft .NET 8 Desktop Runtime 或 .NET Framework 4.5+（由使用者所在系统提供，不在本仓库授权范围内）。
- 界面字体使用 Windows 系统自带 `Microsoft YaHei UI` / `Consolas`，其版权归 Microsoft 所有。

---

## 下载预编译 exe

仓库通过 GitHub Actions 从源码自动编译 .NET 8 与 .NET Framework 4.5 两个版本，并发布到 Releases：

- 最新下载页：<https://github.com/chauncytan11/PatternStudioForLCD/releases/latest>
- 直接下载（v1.1.0）：
  - [PatternStudio_net8.exe](https://github.com/chauncytan11/PatternStudioForLCD/releases/download/v1.1.0/PatternStudio_net8.exe)
  - [PatternStudio_net45.exe](https://github.com/chauncytan11/PatternStudioForLCD/releases/download/v1.1.0/PatternStudio_net45.exe)
  - [PatternStudio_net45.exe.config](https://github.com/chauncytan11/PatternStudioForLCD/releases/download/v1.1.0/PatternStudio_net45.exe.config)

| 版本 | 文件 | 大小 | 运行环境 | 说明 |
| --- | --- | --- | --- | --- |
| .NET 8 | `PatternStudio_net8.exe` | 约 264 KB | Windows x64 + .NET 8 Desktop Runtime | 框架依赖单文件，dll/deps/runtimeconfig 全内嵌，无需附带 dll 或 json |
| .NET Framework 4.5 | `PatternStudio_net45.exe` + `.config` | 约 108 KB | Windows + .NET Framework 4.5+（Win7 需先安装） | 零 dll 依赖单 exe，兼容旧工控机 |

> v1.1.0 已适配 Windows 桌面 125% / 150% / 200% 高 DPI 缩放，详见 [v1.1.0 发布说明](docs/RELEASE_NOTES_v1.1.0.md)。

如需本地还原程序图标 `app.ico`（供源码工程编译使用）：

```powershell
python scripts/restore-binaries.py
# 或
powershell -ExecutionPolicy Bypass -File scripts/restore-binaries.ps1
```

---

## 工程结构

```
PatternStudioForLCD/
├── README.md                          # 本文件（含 AI 声明、免责协议、开源协议）
├── LICENSE                            # MIT 开源协议全文
├── .gitignore
├── PatternStudio.sln                  # Visual Studio 解决方案（含两个工程）
├── PatternStudio/                     # .NET 8 WinForms 主工程
│   ├── PatternStudio.csproj
│   ├── Dpi.cs                         # 96 DPI 基准统一缩放层与 WM_DPICHANGED 支持
│   ├── Program.cs                     # 入口与隐藏 CLI 自检接口
│   ├── MainForm.cs                    # 主窗体、四页签、主题与布局
│   ├── Patterns.cs                    # 图案生成核心、固定灰阶、标识图片生成
│   ├── PaintedButtons.cs              # 宿主自绘圆角按钮（消除黑边）
│   ├── RoundedControls.cs             # 圆角面板、色块、九宫格编辑、兼容层
│   ├── Theme.cs                       # 荔枝紫 / 草地绿语义色令牌
│   ├── Output.cs                      # 24bit BMP 写出与自定义分辨率
│   └── app.ico                        # 程序图标（由 scripts/restore-binaries 还原）
├── PatternStudio.Net45/               # .NET Framework 4.5 兼容工程
│   ├── PatternStudio.Net45.csproj     # 链接主工程同一套 *.cs 源码
│   └── Polyfill.cs                    # ValueTuple / TupleElementNames 等兼容层
├── docs/
│   ├── PatternStudio_UI设计规格.md     # 纯界面设计规则（下一个软件的设计输入）
│   └── RELEASE_NOTES_v1.1.0.md        # v1.1.0 高 DPI 适配发布说明
├── binaries/                          # 图标的 base64 文本（预编译 exe 见 Releases）
│   └── app.ico.b64
├── scripts/
│   ├── restore-binaries.py
│   └── restore-binaries.ps1
└── .github/workflows/release.yml      # 自动还原并发布 Release 资产
```

---

## 源码编译

### .NET 8 版（框架依赖单文件）

```powershell
dotnet publish PatternStudio/PatternStudio.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o OUT
```

产物仅 `OUT\PatternStudio.exe`（约 264 KB，无外部 dll/json）。如需免装 .NET 8 的完全自包含版本，把参数改为 `-r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true`（约 66 MB）。

### .NET Framework 4.5 版（零 dll 单 exe）

在装有 .NET Framework 4.5 开发工具或 Visual Studio 的 Windows 环境打开 `PatternStudio.sln`，选择 `PatternStudio.Net45` 工程以 Release 编译；或在还原 `app.ico` 后使用 MSBuild：

```powershell
msbuild PatternStudio.Net45/PatternStudio.Net45.csproj /p:Configuration=Release
```

产物为 `PatternStudio.exe` + `PatternStudio.exe.config`，无需附带 `System.ValueTuple.dll` 等任何依赖。

> 注意：`PatternStudio.Net45.csproj` 通过 `<Compile Include="..\PatternStudio\*.cs" Link="..."/>` 链接主工程源码，修改主工程源文件后两个版本同步生效。

---

## 功能一览

1. **标准图案**：Color Bar（H/V）、GrayScale（H/V，64/128/256 阶、RGB 通道可选）、Full Gray、RGB 渐变（1px 分隔线）、Touch Panel、1/2 Window（上下/左右边距、2 窗间距、窗色与底色自选）、Chessboard、WRGB 渐变（H/V/长边过渡）、WAKU（四边颜色自定义）、ColorBar Scale（8 标准色灰阶过渡，色序可自定义）。
2. **重载画面**：按 9×9 子像素（RGB 竖条）语义生成 1dot / 3dot / 6dot / 12dot / Flicker / 1x1bar 等预设，BGR 与亮度参数可调。
3. **Gamma 调试**：横向 / 竖向 0-255 灰阶定位图与刻度；一键固定灰阶（`W255,R232,...` 格式批量出图，左上角自动标注、阵列预览、一键保存）。
4. **标识图片**：底色 / 字色色块自选、6 种预设（OK 安全绿、NG 警告红橙）、3×3 九宫格位置多选、字号滑轨（下限 10%，上限按整屏完整显示字符动态限制）。

统一输出 24bit BMP，文件名规则为「图案名 + 参数 + 分辨率」。界面视觉与交互规范见 [docs/PatternStudio_UI设计规格.md](docs/PatternStudio_UI设计规格.md)。

---

## 高 DPI 适配（v1.1.0）

界面所有像素几何以 96 DPI 为设计基准统一缩放，并关闭 WinForms 自动缩放避免二次放大；.NET 8 版声明 `PerMonitorV2`，支持运行时跨屏 / 修改系统缩放比例自动重排。在 100% / 125% / 150% / 200% 桌面缩放下标签与输入框、按钮文字、数值输入均无重叠，且图案算法与 BMP 输出像素完全不受桌面缩放影响。.NET Framework 4.5 版共享同一套源码，由 Windows 统一位图缩放，不会重复放大。

完整改动与验证结果见 [docs/RELEASE_NOTES_v1.1.0.md](docs/RELEASE_NOTES_v1.1.0.md)。

### 桌面 150% 缩放下部分控件不显示/被裁切时的系统设置

在部分显示器物理高度较小（如 1920×1080、1600×900）且桌面缩放为 150% 的机器上，`PerMonitorV2` 会把整个界面放大到 1.5 倍，窗口可用高度被压缩后，左栏参数区底部的控件可能超出面板显示范围。已验证的解决办法是勾选「忽略系统中的缩放比例设置」：

1. 右键 `PatternStudio_net8.exe`（或 `PatternStudio_net45.exe`）→ **属性** → **兼容性** → **更改高 DPI 设置**。
2. 在「**程序 DPI**」区域**勾选**「**忽略系统中的缩放比例设置，使用以下设置尝试修复此程序的缩放比例问题**」——这是生效的关键项。
3. 下方的「执行以下操作时使用为主显示器设置的 DPI」**保持默认的「已登录到 Windows」即可，无需修改**；「高 DPI 缩放替代」区域也**保持不勾选**。
4. 点「确定」后重新启动程序。

> 说明：勾选后 Windows 按登录时的主显示器 DPI 处理本程序，不再使用 `PerMonitorV2` 动态放大，150% 桌面下界面即可完整显示。
> 注意：这是 Windows 针对单个 exe 路径保存在本机的兼容性设置，不会随 exe 文件分发。重新下载新版、更换存放路径或换到另一台电脑时，需要重新勾选一次。

---

## 作者与说明

- 作者 / 仓库所有者：ChauncyTan（<https://github.com/chauncytan11>）
- 代码与文档生成方式：AI 辅助编写（WorkBuddy / Tencent Hunyuan Hy）
- 版本：1.1.0.0
- 如有问题或改进建议，欢迎提交 Issue 或 Pull Request。
