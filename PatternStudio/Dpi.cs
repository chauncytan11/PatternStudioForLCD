using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PatternStudio;

/// <summary>
/// DPI 缩放工具：以 96 DPI 为设计基准，将代码中所有硬编码像素几何等比放大。
/// WinForms 中以 Point 为单位的字体由 GDI 按屏幕 DPI 自动放大，而像素坐标不会；
/// 两者不同步正是桌面 125% 缩放下文字变大、控件重叠的根因。
/// 对于 DPI 无感知进程（例如未声明清单的 NET45 版），GetDeviceCaps 返回虚拟化后的
/// 96 DPI，Factor = 1，由 Windows 统一位图缩放，不会重复放大。
/// </summary>
static class Dpi
{
    const int LOGPIXELSX = 88;
    const int LOGPIXELSY = 90;
    const int DesignDpi = 96;

    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    static extern int GetDeviceCaps(IntPtr hDC, int nIndex);

    static float _factor = 1f;

    /// <summary>当前 DPI 相对 96 DPI 设计基准的缩放系数（125% = 1.25）。</summary>
    public static float Factor => _factor;

    /// <summary>必须在设置进程 DPI 感知模式之后调用（如 ApplicationConfiguration.Initialize 之后）。</summary>
    public static void Refresh()
    {
        IntPtr hdc = GetDC(IntPtr.Zero);
        try
        {
            if (hdc == IntPtr.Zero) { _factor = 1f; return; }
            int x = GetDeviceCaps(hdc, LOGPIXELSX);
            int y = GetDeviceCaps(hdc, LOGPIXELSY);
            int dpi = x > 0 ? x : (y > 0 ? y : DesignDpi);
            Set(dpi);
        }
        finally
        {
            if (hdc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    /// <summary>由 WM_DPICHANGED 直接设置当前显示器 DPI。</summary>
    public static void Set(int dpi) => _factor = Math.Max(0.5f, dpi / (float)DesignDpi);

    public static int S(int v) => (int)Math.Round(v * _factor);

    public static float SF(float v) => v * _factor;

    public static Size S(Size s) => new Size(S(s.Width), S(s.Height));

    public static Rectangle S(Rectangle r) => new Rectangle(S(r.X), S(r.Y), S(r.Width), S(r.Height));

    /// <summary>按给定比例缩放矩形（用于运行时 DPI 变化时的重排）。</summary>
    public static Rectangle Scale(Rectangle r, float ratio) => new Rectangle(
        (int)Math.Round(r.X * ratio), (int)Math.Round(r.Y * ratio),
        (int)Math.Round(r.Width * ratio), (int)Math.Round(r.Height * ratio));
}
