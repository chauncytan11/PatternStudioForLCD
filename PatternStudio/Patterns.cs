using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PatternStudio;

/// <summary>
/// 跨 Framework / .NET 兼容工具：net45 缺少 Math.Clamp / MathF / IsAsciiLetter，
/// 用本类统一封装，两端共用同一套源码（主项目 net8 与 NET45 版）。
/// </summary>
static class Compat
{
    public static T Clamp<T>(T value, T min, T max) where T : IComparable<T> =>
        value.CompareTo(min) < 0 ? min : value.CompareTo(max) > 0 ? max : value;

    public static float Round(float v) => (float)Math.Round(v);

    public static bool IsAsciiLetter(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
}

/// <summary>图案种类（合并自 PAT_gen_V12.exe 与 Project1.exe 的逆向结果，含扩展）。</summary>
public enum PatKind
{
    ColorBarH,      // Color Bar H
    ColorBarV,      // Color Bar V
    GrayScaleH,     // GrayScale H
    GrayScaleV,     // GrayScale V
    FullGray,       // Full Gray pattern
    RgbGradH,       // RGB 渐变 H（扩展：RGB 过渡画面）
    RgbGradV,       // RGB 渐变 V（扩展：RGB 过渡画面）
    Flicker,        // Flicker pattern
    ColumnInv,      // Column inversion
    Dot1Inv,        // 1-Dot inversion
    Dot2Inv,        // 2-Dot inversion
    TouchPanel,     // Touch panel Pattern
    Window1,        // 1 Window
    Window2,        // 2 Window
    Chessboard,     // Chessboard 棋盘（横/竖格数自定义）
    WrgbGradH,      // WRGB 渐变 H（W/R/G/B 四色带渐变，扩展）
    WrgbGradV,      // WRGB 渐变 V（扩展）
    WrgbGradLong,   // WRGB 长边过渡（渐变沿画面长边，每条带独立满亮→黑，扩展）
    Waku,           // WAKU 边框画面（四边颜色自定义，扩展）
    ColorBarScale,  // ColorBar Scale（8 标准色竖带，每条内部该色灰阶过渡到全黑）
    GammaRampH,     // Gamma 调试：横向灰阶 0-255 + 中轴刻度（移植自 grayscale_chart.py）
    GammaRampV,     // Gamma 调试：竖向灰阶 0-255 + 中轴刻度（移植自 grayscale_chart.py）
    FixedGray,      // 固定灰阶（CLI 用：items= 取第一条渲染，UI 走 FixedGrayGen 多张输出）
    Pixel1,         // 1-Pixel flip（Flicker 系列：单子像素翻转）
    Pixel2          // 2-Pixel flip（Flicker 系列：双子像素翻转）
}

public struct PatParams
{
    public PatParams() { }   // 允许字段初始值设定项
    public int W, H;
    public int GrayLevel;   // Gray level / Full Gray
    public int Pitch;       // 点距 / 条宽
    public int Columns;     // Color Bar 条数
    public int DataGray;    // Project1: Data 灰度（默认 100）
    public int GateGray;    // Project1: Gate 灰度（默认 255）
    public bool Bgr;        // Color Format: RGB / BGR
    public int Channel;         // 0=灰, 1=R, 2=G, 3=B（FullGray / GrayScale 用）
    public int GraySteps;       // GrayScale 阶数（64 / 128 / 256）
    public int WinMarginModeV;  // Window 上下距边：0=1/3, 1=1/4, 2=1/5, 3=自定义像素
    public int WinMarginPxV;    // 自定义上下边距（像素）
    public int WinMarginModeH;  // Window 左右距边：同上
    public int WinMarginPxH;    // 自定义左右边距（像素）
    public int WinGap;          // 2 Window 两窗间距（像素）
    public int FlipGray;        // 1-Pixel / 2-Pixel 翻转子像素灰度
    public int ChessCols;       // Chessboard 横向格数
    public int ChessRows;       // Chessboard 竖向格数
    // Window 颜色自选（-1 = 未设置：底色回退 GrayLevel，窗颜色回退白色）
    public int WinBgR = -1, WinBgG = -1, WinBgB = -1;
    public int WinColorR = -1, WinColorG = -1, WinColorB = -1;
    // WAKU 边框画面：四边颜色（-1 = 未设置）与边框宽度（像素）
    public int WakuTopR = -1, WakuTopG = -1, WakuTopB = -1;
    public int WakuBotR = -1, WakuBotG = -1, WakuBotB = -1;
    public int WakuLeftR = -1, WakuLeftG = -1, WakuLeftB = -1;
    public int WakuRightR = -1, WakuRightG = -1, WakuRightB = -1;
    public int WakuWidth = 20;
    // ColorBar Scale 色序（8 个字母：W/Y/C/G/M/R/B/K，空 = 默认 KBRGWCYM）
    public string ScaleOrder;
    // 固定灰阶条目串（"W255,R137,..."，CLI 用；UI 走 FixedGrayGen.TryParse）
    public string FixedItems;
}

/// <summary>快速像素画布（24bpp，byte 缓冲 + 一次性 Marshal.Copy）。</summary>
sealed class FastBmp : IDisposable
{
    public readonly Bitmap Bmp;
    readonly byte[] _buf;
    readonly int _w, _h;

    public FastBmp(int w, int h)
    {
        _w = w; _h = h;
        Bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        _buf = new byte[w * h * 3];
    }

    public void Set(int x, int y, byte r, byte g, byte b)
    {
        int i = (y * _w + x) * 3;
        _buf[i] = b; _buf[i + 1] = g; _buf[i + 2] = r;
    }

    public void Fill(int x0, int y0, int x1, int y1, byte r, byte g, byte b)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0);
        x1 = Math.Min(_w - 1, x1); y1 = Math.Min(_h - 1, y1);
        for (int y = y0; y <= y1; y++)
        {
            int row = y * _w * 3;
            for (int x = x0; x <= x1; x++)
            {
                int i = row + x * 3;
                _buf[i] = b; _buf[i + 1] = g; _buf[i + 2] = r;
            }
        }
    }

    public void FillAll(byte r, byte g, byte b) => Fill(0, 0, _w - 1, _h - 1, r, g, b);

    public void Commit()
    {
        var rect = new Rectangle(0, 0, _w, _h);
        var d = Bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        Marshal.Copy(_buf, 0, d.Scan0, Math.Min(_buf.Length, d.Stride * _h));
        Bmp.UnlockBits(d);
    }

    public void Dispose() { /* Bitmap 所有权转移给调用者，此处不释放 */ }
}

/// <summary>测试图案生成器。</summary>
public static class PatternGen
{
    static readonly (byte r, byte g, byte b)[] BarColors =
    {
        (0,0,0),     (0,0,255), (255,0,0),   (0,255,0),
        (255,255,255), (0,255,255), (255,255,0), (255,0,255)
    };   // 顺序：黑/蓝/红/绿/白/青/黄/品红

    /// <summary>ColorBar Scale 默认色序：黑/蓝/红/绿/白/青/黄/品红（与 ColorBar 一致）。</summary>
    public const string DefaultScaleOrder = "KBRGWCYM";

    /// <summary>色序字母 → 颜色（W 白 / Y 黄 / C 青 / G 绿 / M 品红 / R 红 / B 蓝 / K 黑）。</summary>
    static readonly Dictionary<char, (byte r, byte g, byte b)> ScaleColorMap = new()
    {
        ['W'] = (255, 255, 255), ['Y'] = (255, 255, 0), ['C'] = (0, 255, 255),
        ['G'] = (0, 255, 0),     ['M'] = (255, 0, 255), ['R'] = (255, 0, 0),
        ['B'] = (0, 0, 255),     ['K'] = (0, 0, 0),
    };

    /// <summary>
    /// 规范化色序字符串：忽略大小写与分隔符（空格、逗号、斜杠、减号、下划线），
    /// 只保留 W/Y/C/G/M/R/B/K 字母；不足 8 个循环补齐，超过 8 个截断；
    /// 一个有效字母都没有时回退默认序 KBRGWCYM。
    /// </summary>
    public static string NormalizeScaleOrder(string s)
    {
        var sb = new System.Text.StringBuilder(8);
        if (!string.IsNullOrWhiteSpace(s))
            foreach (char ch in s.ToUpperInvariant())
                if (ScaleColorMap.ContainsKey(ch)) sb.Append(ch);
        if (sb.Length == 0) sb.Append(DefaultScaleOrder);
        while (sb.Length < 8) sb.Append(sb.ToString());        // 循环补齐
        return sb.ToString(0, 8);
    }

    /// <summary>色序输入里是否含有无法识别的字符（用于界面提示，不影响生成）。</summary>
    public static bool ScaleOrderHasInvalidChars(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        foreach (char ch in s.ToUpperInvariant())
        {
            if (ScaleColorMap.ContainsKey(ch)) continue;
            if (char.IsWhiteSpace(ch) || ch is ',' or '/' or '-' or '_') continue;
            return true;
        }
        return false;
    }

    /// <summary>通道着色：0=灰（三通道同值）、1=R、2=G、3=B。</summary>
    static (byte r, byte g, byte b) ChannelColor(byte v, int channel) => channel switch
    {
        1 => (v, 0, 0),
        2 => (0, v, 0),
        3 => (0, 0, v),
        _ => (v, v, v),
    };

    /// <summary>Window 距边换算：0=1/3, 1=1/4, 2=1/5, 3=自定义像素。span 为该方向总像素数。</summary>
    static int Margin(int mode, int customPx, int span)
    {
        if (mode == 3) return Compat.Clamp(customPx, 0, Math.Max(0, span / 2 - 1));
        int div = mode switch { 0 => 3, 1 => 4, _ => 5 };
        return span / div;
    }

    public static Bitmap Generate(PatKind kind, PatParams p)
    {
        var fb = new FastBmp(p.W, p.H);
        byte gl = (byte)Compat.Clamp(p.GrayLevel, 0, 255);
        int pitch = Math.Max(1, p.Pitch);

        switch (kind)
        {
            case PatKind.ColorBarH:
            case PatKind.ColorBarV:
            {
                // Bar count 参数已移除：固定 8 条标准色
                const int n = 8;
                for (int i = 0; i < n; i++)
                {
                    var (r, g, b) = BarColors[i * BarColors.Length / n];
                    if (p.Bgr) (r, b) = (b, r);
                    if (kind == PatKind.ColorBarH)
                    {
                        int y0 = i * p.H / n, y1 = (i + 1) * p.H / n - 1;
                        fb.Fill(0, y0, p.W - 1, y1, r, g, b);
                    }
                    else
                    {
                        int x0 = i * p.W / n, x1 = (i + 1) * p.W / n - 1;
                        fb.Fill(x0, 0, x1, p.H - 1, r, g, b);
                    }
                }
                break;
            }
            case PatKind.GrayScaleH:
            case PatKind.GrayScaleV:
            {
                // N 阶 = N 条等宽条带，灰度按 255/(N-1) 等差覆盖 0~255（首黑/尾白精确到达）：
                // 64 阶 → 0,4,8,...,255；128 阶 → 0,2,4,...,255；256 阶 → 0..255 逐级
                // N > 方向长度时条带合并，首尾仍 0/255（中间均匀跳级）
                int steps = p.GraySteps is 64 or 128 or 256 ? p.GraySteps : 64;
                bool alongY = kind == PatKind.GrayScaleH;
                int span = alongY ? p.H : p.W;
                for (int t = 0; t < span; t++)
                {
                    // floor 精确等分：每份严格 span/steps 像素（余数均匀摊入相邻份）
                    int band = Math.Min(steps - 1, (int)((long)t * steps / span));
                    byte v = (byte)Math.Round(band * 255.0 / (steps - 1));
                    var (r, g, b) = ChannelColor(v, p.Channel);
                    if (alongY) fb.Fill(0, t, p.W - 1, t, r, g, b);
                    else fb.Fill(t, 0, t, p.H - 1, r, g, b);
                }
                break;
            }
            case PatKind.FullGray:
            {
                var (r, g, b) = ChannelColor(gl, p.Channel);
                if (p.Bgr) (r, b) = (b, r);
                fb.FillAll(r, g, b);
                break;
            }
            case PatKind.RgbGradH:
            case PatKind.RgbGradV:
            {
                // RGB 过渡画面：R/G/B 三个色带各自沿渐变方向 0→255，带间以 1px 黑色间隔线区分
                // H = 渐变沿水平、色带上下堆叠；V = 渐变沿垂直、色带左右堆叠
                bool horiz = kind == PatKind.RgbGradH;
                int bandSpan = horiz ? p.H : p.W;              // 堆叠方向总长
                int rampLen = Math.Max(1, (horiz ? p.W : p.H) - 1);
                int bandH = Math.Max(1, (bandSpan - 2) / 3);   // 每带高度（扣除 2 条 1px 线）
                int sep1 = bandH, sep2 = bandH * 2 + 1;        // 两条 1px 间隔线位置

                for (int t = 0; t < bandSpan; t++)
                {
                    if (t == sep1 || t == sep2)
                    {
                        if (horiz) fb.Fill(0, t, p.W - 1, t, 0, 0, 0);
                        else fb.Fill(t, 0, t, p.H - 1, 0, 0, 0);
                        continue;
                    }
                    for (int u = 0; u < (horiz ? p.W : p.H); u++)
                    {
                        byte v = (byte)Math.Round(u * 255.0 / rampLen);
                        byte r = 0, g = 0, b = 0;
                        if (t < sep1) r = v;
                        else if (t < sep2) g = v;
                        else b = v;
                        if (p.Bgr) (r, b) = (b, r);
                        if (horiz) fb.Set(u, t, r, g, b);
                        else fb.Set(t, u, r, g, b);
                    }
                }
                break;
            }

            case PatKind.Flicker:
                for (int x = 0; x < p.W; x++)
                {
                    byte v = ((x / pitch) % 2 == 0) ? gl : (byte)(255 - gl);
                    fb.Fill(x, 0, x, p.H - 1, v, v, v);
                }
                break;

            case PatKind.ColumnInv:
                for (int x = 0; x < p.W; x++)
                {
                    byte v = ((x / pitch) % 2 == 0) ? (byte)0 : (byte)255;
                    fb.Fill(x, 0, x, p.H - 1, v, v, v);
                }
                break;

            case PatKind.Dot1Inv:
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                    {
                        byte v = ((x / pitch + y / pitch) % 2 == 0) ? (byte)255 : (byte)0;
                        fb.Set(x, y, v, v, v);
                    }
                break;

            case PatKind.Dot2Inv:
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                    {
                        byte v = ((x / (pitch * 2) + y / (pitch * 2)) % 2 == 0) ? (byte)255 : (byte)0;
                        fb.Set(x, y, v, v, v);
                    }
                break;

            case PatKind.TouchPanel:
            {
                // 纯网格：所有分割线（含外框）统一 1px 宽，无中心十字 / 四角 L 形定位标记
                fb.FillAll(255, 255, 255);
                for (int x = 0; x < p.W; x += pitch) fb.Fill(x, 0, x, p.H - 1, 0, 0, 0);
                for (int y = 0; y < p.H; y += pitch) fb.Fill(0, y, p.W - 1, y, 0, 0, 0);
                // 补右侧 / 底部边界线（1px，与内部分隔线同宽）
                fb.Fill(p.W - 1, 0, p.W - 1, p.H - 1, 0, 0, 0);
                fb.Fill(0, p.H - 1, p.W - 1, p.H - 1, 0, 0, 0);
                break;
            }
            case PatKind.Window1:
            case PatKind.Window2:
            {
                // 底色 / 窗颜色：未自定义时回退为 GrayLevel 灰底 + 白窗
                byte bgR = p.WinBgR < 0 ? gl : (byte)Compat.Clamp(p.WinBgR, 0, 255);
                byte bgG = p.WinBgG < 0 ? gl : (byte)Compat.Clamp(p.WinBgG, 0, 255);
                byte bgB = p.WinBgB < 0 ? gl : (byte)Compat.Clamp(p.WinBgB, 0, 255);
                byte wR = p.WinColorR < 0 ? (byte)255 : (byte)Compat.Clamp(p.WinColorR, 0, 255);
                byte wG = p.WinColorG < 0 ? (byte)255 : (byte)Compat.Clamp(p.WinColorG, 0, 255);
                byte wB = p.WinColorB < 0 ? (byte)255 : (byte)Compat.Clamp(p.WinColorB, 0, 255);
                fb.FillAll(bgR, bgG, bgB);
                // 上下 / 左右距边独立定义：1/3、1/4、1/5 或自定义像素
                int mY = Margin(p.WinMarginModeV, p.WinMarginPxV, p.H);
                int mX = Margin(p.WinMarginModeH, p.WinMarginPxH, p.W);
                void Win(int x0, int y0, int x1, int y1)
                    => fb.Fill(x0, y0, x1, y1, wR, wG, wB);
                if (kind == PatKind.Window1)
                {
                    Win(mX, mY, p.W - 1 - mX, p.H - 1 - mY);
                }
                else
                {
                    // 两窗左右排列，间距独立可调
                    int gap = Compat.Clamp(p.WinGap, 0, Math.Max(0, p.W - 2 * mX - 2));
                    int wW = (p.W - 2 * mX - gap) / 2;
                    if (wW > 0)
                    {
                        Win(mX, mY, mX + wW - 1, p.H - 1 - mY);
                        Win(p.W - mX - wW, mY, p.W - 1 - mX, p.H - 1 - mY);
                    }
                }
                break;
            }
            case PatKind.Chessboard:
            {
                // 棋盘：横向 ChessCols × 竖向 ChessRows 格，黑白交替（左上角为白）
                int cx = Compat.Clamp(p.ChessCols, 1, 4096);
                int cy = Compat.Clamp(p.ChessRows, 1, 4096);
                for (int j = 0; j < cy; j++)
                    for (int i = 0; i < cx; i++)
                    {
                        byte v = (i + j) % 2 == 0 ? (byte)255 : (byte)0;
                        int x0 = i * p.W / cx, x1 = (i + 1) * p.W / cx - 1;
                        int y0 = j * p.H / cy, y1 = (j + 1) * p.H / cy - 1;
                        fb.Fill(x0, y0, x1, y1, v, v, v);
                    }
                break;
            }
            case PatKind.WrgbGradH:
            case PatKind.WrgbGradV:
            {
                // WRGB 过渡画面：W/R/G/B 四个色带各自沿渐变方向 0→255，带间 1px 黑色间隔线
                // H = 渐变沿水平、色带上下堆叠；V = 渐变沿垂直、色带左右堆叠
                bool horiz = kind == PatKind.WrgbGradH;
                int bandSpan = horiz ? p.H : p.W;
                int rampLen = Math.Max(1, (horiz ? p.W : p.H) - 1);
                int bandH = Math.Max(1, (bandSpan - 3) / 4);       // 每带高度（扣除 3 条 1px 线）
                int s1 = bandH, s2 = bandH * 2 + 1, s3 = bandH * 3 + 2;

                for (int t = 0; t < bandSpan; t++)
                {
                    if (t == s1 || t == s2 || t == s3)
                    {
                        if (horiz) fb.Fill(0, t, p.W - 1, t, 0, 0, 0);
                        else fb.Fill(t, 0, t, p.H - 1, 0, 0, 0);
                        continue;
                    }
                    for (int u = 0; u < (horiz ? p.W : p.H); u++)
                    {
                        byte v = (byte)Math.Round(u * 255.0 / rampLen);
                        byte r, g, b;
                        if (t < s1) { r = v; g = v; b = v; }   // W
                        else if (t < s2) { r = v; g = 0; b = 0; }   // R
                        else if (t < s3) { r = 0; g = v; b = 0; }   // G
                        else { r = 0; g = 0; b = v; }               // B
                        if (p.Bgr && t >= s1) (r, b) = (b, r);
                        if (horiz) fb.Set(u, t, r, g, b);
                        else fb.Set(t, u, r, g, b);
                    }
                }
                break;
            }
            case PatKind.WrgbGradLong:
            {
                // WRGB 长边过渡：W/R/G/B 四条色带的长轴平行于画面长边，渐变沿长边方向，
                // 每条带从长边起点侧满亮 → 带末全黑（各自独立 255→0），带间 1px 黑色间隔线
                bool alongY = p.H > p.W;                     // 竖屏长边 = Y（横带），横屏长边 = X（竖带）
                int bandSpan = alongY ? p.H : p.W;
                int bandH = Math.Max(1, (bandSpan - 3) / 4); // 每带长度（扣除 3 条 1px 线）
                int s1 = bandH, s2 = bandH * 2 + 1, s3 = bandH * 3 + 2;
                (byte r, byte g, byte b)[] cols =
                    { (255,255,255), (255,0,0), (0,255,0), (0,0,255) };

                for (int t = 0; t < bandSpan; t++)
                {
                    if (t == s1 || t == s2 || t == s3)
                    {
                        if (alongY) fb.Fill(0, t, p.W - 1, t, 0, 0, 0);
                        else fb.Fill(t, 0, t, p.H - 1, 0, 0, 0);
                        continue;
                    }
                    // 定位所在带及带内局部坐标（起点 0 → 带末 len-1）
                    int bIdx, local, len;
                    if (t < s1)      { bIdx = 0; local = t;             len = s1; }
                    else if (t < s2) { bIdx = 1; local = t - (s1 + 1);  len = bandH; }
                    else if (t < s3) { bIdx = 2; local = t - (s2 + 1);  len = bandH; }
                    else             { bIdx = 3; local = t - (s3 + 1);  len = bandSpan - (s3 + 1); }
                    len = Math.Max(1, len);
                    byte v = (byte)Math.Round(255.0 * (len - 1 - Math.Min(local, len - 1)) / Math.Max(1, len - 1));
                    var (cr, cg, cb) = cols[bIdx];
                    if (p.Bgr) (cr, cb) = (cb, cr);
                    byte r = (byte)Math.Round(cr * v / 255.0);
                    byte g = (byte)Math.Round(cg * v / 255.0);
                    byte b = (byte)Math.Round(cb * v / 255.0);
                    if (alongY) fb.Fill(0, t, p.W - 1, t, r, g, b);
                    else fb.Fill(t, 0, t, p.H - 1, r, g, b);
                }
                break;
            }
            case PatKind.Waku:
            {
                // WAKU 边框画面：中心灰 128，四边颜色各自定义（-1 = 默认 红/绿/蓝/白）
                fb.FillAll(128, 128, 128);
                int bw = Compat.Clamp(p.WakuWidth, 1, Math.Max(1, Math.Min(p.W, p.H) / 2 - 1));
                (byte r, byte g, byte b) C(int rr, int gg, int bb, byte dr, byte dg, byte db)
                    => rr < 0 ? (dr, dg, db) : ((byte)Compat.Clamp(rr, 0, 255), (byte)Compat.Clamp(gg, 0, 255), (byte)Compat.Clamp(bb, 0, 255));
                var (tr, tg, tb) = C(p.WakuTopR, p.WakuTopG, p.WakuTopB, 255, 0, 0);
                var (br, bg2, bb2) = C(p.WakuBotR, p.WakuBotG, p.WakuBotB, 0, 255, 0);
                var (lr, lg, lb) = C(p.WakuLeftR, p.WakuLeftG, p.WakuLeftB, 0, 0, 255);
                var (kr, kg, kb) = C(p.WakuRightR, p.WakuRightG, p.WakuRightB, 255, 255, 255);
                fb.Fill(0, 0, p.W - 1, bw - 1, tr, tg, tb);                     // 上
                fb.Fill(0, p.H - bw, p.W - 1, p.H - 1, br, bg2, bb2);           // 下
                fb.Fill(0, bw, bw - 1, p.H - 1 - bw, lr, lg, lb);               // 左
                fb.Fill(p.W - bw, bw, p.W - 1, p.H - 1 - bw, kr, kg, kb);       // 右
                break;
            }
            case PatKind.ColorBarScale:
            {
                // ColorBar Scale = 8 个标准色等宽竖带（默认 黑/蓝/红/绿/白/青/黄/品红，客户可自定义色序），
                // 每条内部沿竖直方向做该色的灰阶过渡：顶端满亮 → 底端全黑（0~255 线性衰减）
                string order = NormalizeScaleOrder(p.ScaleOrder);
                int span = Math.Max(1, p.H - 1);
                for (int i = 0; i < 8; i++)
                {
                    int x0 = i * p.W / 8;                     // floor 等分，末条精确落到 W-1
                    int x1 = (i + 1) * p.W / 8 - 1;
                    var (br, bg, bb) = ScaleColorMap[order[i]];
                    if (p.Bgr) (br, bb) = (bb, br);
                    for (int y = 0; y < p.H; y++)
                    {
                        double f = (double)(p.H - 1 - y) / span;   // 顶 1.0 → 底 0.0
                        fb.Fill(x0, y, x1, y,
                            (byte)Math.Round(br * f),
                            (byte)Math.Round(bg * f),
                            (byte)Math.Round(bb * f));
                    }
                }
                break;
            }
            case PatKind.GammaRampH:
            case PatKind.GammaRampV:
                // Gamma 调试画面：0-255 连续灰阶底图 + 中轴刻度（移植自 grayscale_chart.py）
                return GenerateGammaRamp(fb, kind == PatKind.GammaRampH, p.W, p.H);
            case PatKind.FixedGray:
                // 固定灰阶（CLI 单张通道）：items= 取第一条渲染；UI 多张走 FixedGrayGen
            {
                var ok = FixedGrayGen.TryParse(p.FixedItems, out var its, out _);
                return FixedGrayGen.Render(ok ? its[0] : new FixedGrayItem("W255", 255, 255, 255), p.W, p.H);
            }
            case PatKind.Pixel1:
            case PatKind.Pixel2:
            {
                // 1-Pixel / 2-Pixel：周期内暗灭 1 / 2 个 R/G/B 子像素（9 子像素列 × 9 像素行）
                // UI 预设已移除，仅保留 CLI --gen 通道
                const int per = 9;
                var c = new bool[per, per];
                c[4, 4] = true;
                if (kind == PatKind.Pixel2) c[5, 4] = true;
                return GenerateArrangement(c, p, false);
            }
        }

        fb.Commit();
        return fb.Bmp;
    }

    // ==================== Gamma 调试画面（0-255 灰阶 + 中轴刻度，规则与 grayscale_chart.py 一致） ====================

    const int GammaLevels = 256;          // 灰阶总数（0-255）
    const int GammaBigStep = 4;           // 每 4 阶一个大刻度
    const int GammaFineMin = 512;         // 灰阶方向 <512px 时不画每阶小刻度
    const int GammaMinFont = 9;           // 数字最小字号，低于则抽稀标注

    /// <summary>最近一次 Gamma 生成使用的数字标注间隔（每 N 阶一个数字）。</summary>
    public static int GammaLabelStep { get; private set; }

    /// <summary>
    /// 0-255 灰阶底图 + 中轴刻度。horizontal = 横向灰阶（渐变沿 X，刻度在中轴横线上，
    /// 数字读在上方）；否则竖向灰阶（渐变沿 Y，中轴竖线，数字读在右侧）。
    /// 返回完成绘制的 Bitmap（内部已 Commit + GDI 叠加数字）。
    /// </summary>
    static Bitmap GenerateGammaRamp(FastBmp fb, bool horizontal, int W, int H)
    {
        int unit = Math.Min(W, H);
        int axisLen = horizontal ? W : H;

        // ---- 底图：每阶等宽/等高，0 与 255 精确出现（v = x*256/W，封顶 255） ----
        if (horizontal)
        {
            for (int x = 0; x < W; x++)
            {
                byte v = (byte)Math.Min(255, x * GammaLevels / W);
                fb.Fill(x, 0, x, H - 1, v, v, v);
            }
        }
        else
        {
            for (int y = 0; y < H; y++)
            {
                byte v = (byte)Math.Min(255, y * GammaLevels / H);
                fb.Fill(0, y, W - 1, y, v, v, v);
            }
        }
        fb.Commit();                                   // 底图先落入 Bitmap，刻度/数字用 GDI 叠加

        // ---- 排版参数（与 py calc_layout / draw_ruler 同比例） ----
        int labelStep = GammaChooseLabelStep(W, H);
        GammaLabelStep = labelStep;
        int smallLen = Math.Max(7, (int)Compat.Round(unit * 0.022f));   // 小刻度长度
        int bigLen = Math.Max(13, (int)Compat.Round(unit * 0.055f));    // 大刻度长度
        int gap = Math.Max(3, (int)Compat.Round(unit * 0.007f));        // 刻度与数字间距
        int pad = Math.Max(2, (int)Compat.Round(unit * 0.005f));        // 画面边缘留白

        bool fine = axisLen >= GammaFineMin;
        float stepPx = axisLen / (float)GammaLevels * (fine ? 1 : GammaBigStep);
        int smallTh = Math.Max(1, (int)Compat.Round(stepPx * 0.13f));   // 小刻度粗细（1px 级）
        int bigTh = Math.Max(2, Math.Min(3, (int)Compat.Round(stepPx * 0.26f)));  // 大刻度 ≤3px
        int axis = (horizontal ? H : W) / 2;

        using var g = Graphics.FromImage(fb.Bmp);
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
        using var tmp = new Bitmap(1, 1);
        using var gm = Graphics.FromImage(tmp);
        int fsize = Math.Max(6, GammaCalcFontSize(gm, W, H, !horizontal, labelStep));
        using var font = new Font("Consolas", fsize, GraphicsUnit.Pixel);
        var sf = StringFormat.GenericTypographic;
        using var inkBlack = new SolidBrush(Color.Black);
        using var inkWhite = new SolidBrush(Color.White);

        for (int n = 0; n < GammaLevels; n++)
        {
            bool isBig = n % GammaBigStep == 0;
            if (!fine && !isBig) continue;             // 空间不够时最小刻度直接不画
            int length = isBig ? bigLen : smallLen;
            int thick = isBig ? bigTh : smallTh;
            bool labeled = isBig && n % labelStep == 0;
            var ink = n > 127 ? inkBlack : inkWhite;   // 墨色随本阶灰阶自动反转（127 分界）
            int half = length / 2;

            if (horizontal)
            {
                int cx = (int)((n + 0.5) * W / GammaLevels);
                g.FillRectangle(ink, cx - thick / 2, axis - half, thick, length);
                if (labeled)
                {
                    var sz = g.MeasureString(n.ToString(), font, PointF.Empty, sf);
                    float tx = Math.Min(Math.Max(cx - sz.Width / 2, pad), W - sz.Width - pad);
                    float ty = Math.Min(Math.Max(axis - bigLen / 2f - gap - sz.Height, pad), H - sz.Height - pad);
                    g.DrawString(n.ToString(), font, ink, tx, ty, sf);
                }
            }
            else
            {
                int cy = (int)((n + 0.5) * H / GammaLevels);
                g.FillRectangle(ink, axis - half, cy - thick / 2, length, thick);
                if (labeled)
                {
                    var sz = g.MeasureString(n.ToString(), font, PointF.Empty, sf);
                    float tx = Math.Min(Math.Max(axis + bigLen / 2f + gap, pad), W - sz.Width - pad);
                    float ty = Math.Min(Math.Max(cy - sz.Height / 2, pad), H - sz.Height - pad);
                    g.DrawString(n.ToString(), font, ink, tx, ty, sf);
                }
            }
        }
        return fb.Bmp;
    }

    /// <summary>数字标注间隔自适应：优先 4 阶，放不下依次放宽到 8 / 16 / 32（要求横竖两向字号均 ≥9）。</summary>
    static int GammaChooseLabelStep(int W, int H)
    {
        using var tmp = new Bitmap(1, 1);
        using var g = Graphics.FromImage(tmp);
        foreach (int step in new[] { GammaBigStep, 8, 16, 32 })
        {
            if (GammaCalcFontSize(g, W, H, false, step) >= GammaMinFont &&
                GammaCalcFontSize(g, W, H, true, step) >= GammaMinFont)
                return step;
        }
        return 32;
    }

    /// <summary>按 py fit_font 规则计算某方向的数字字号（像素）：能容纳最宽数字 "252" 的最大字号。</summary>
    static int GammaCalcFontSize(Graphics g, int W, int H, bool vertical, int step)
    {
        float slot = (float)(vertical ? H : W) / GammaLevels * step;   // 相邻两个数字的间距
        float maxW, maxH;
        if (vertical) { maxW = W * 0.10f; maxH = slot * 0.78f; }       // 数字堆叠在竖轴上
        else { maxW = slot * 0.86f; maxH = Math.Min(slot * 0.95f, H * 0.05f); }

        for (int size = Math.Max(6, (int)maxH); size > 6; size--)
        {
            using var f = new Font("Consolas", size, GraphicsUnit.Pixel);
            var sz = g.MeasureString("252", f, PointF.Empty, StringFormat.GenericTypographic);
            if (sz.Width <= maxW && sz.Height <= maxH) return size;
        }
        return 6;
    }

    /// <summary>生成反相图（用于 Flicker BMP 双帧输出，源自 Project1）。</summary>
    public static Bitmap Invert(Bitmap src)
    {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, src.Width, src.Height);
        var sd = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var dd = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        int bytes = Math.Min(sd.Stride * src.Height, dd.Stride * src.Height);
        var buf = new byte[bytes];
        Marshal.Copy(sd.Scan0, buf, 0, bytes);
        for (int i = 0; i < bytes; i++) buf[i] = (byte)(255 - buf[i]);
        Marshal.Copy(buf, 0, dd.Scan0, bytes);
        src.UnlockBits(sd);
        dst.UnlockBits(dd);
        return dst;
    }

    public static string Title(PatKind k) => k switch
    {
        PatKind.ColorBarH => "Color Bar H",
        PatKind.ColorBarV => "Color Bar V",
        PatKind.GrayScaleH => "GrayScale H",
        PatKind.GrayScaleV => "GrayScale V",
        PatKind.FullGray => "Full Gray pattern",
        PatKind.RgbGradH => "RGB Gradient H",
        PatKind.RgbGradV => "RGB Gradient V",
        PatKind.Flicker => "Flicker pattern",
        PatKind.ColumnInv => "Column inversion",
        PatKind.Dot1Inv => "1-Dot inversion",
        PatKind.Dot2Inv => "2-Dot inversion",
        PatKind.TouchPanel => "Touch panel Pattern",
        PatKind.Window1 => "1 Window",
        PatKind.Window2 => "2 Window",
        PatKind.Chessboard => "Chessboard",
        PatKind.WrgbGradH => "WRGB 渐变 H",
        PatKind.WrgbGradV => "WRGB 渐变 V",
        PatKind.WrgbGradLong => "WRGB 长边过渡",
        PatKind.GammaRampH => "Gamma 横向灰阶",
        PatKind.GammaRampV => "Gamma 竖向灰阶",
        PatKind.FixedGray => "固定灰阶",
        PatKind.Waku => "WAKU 边框",
        PatKind.ColorBarScale => "ColorBar Scale",
        PatKind.Pixel1 => "1-Pixel flip",
        PatKind.Pixel2 => "2-Pixel flip",
        _ => "?"
    };

    /// <summary>
    /// Project1（Flicker 系列）：按<b>子像素</b>排列方式（true = 暗灭）平铺整屏生成图案。
    /// cells 网格：<b>横轴 = 子像素列</b>（每 3 个构成 1 个像素，R|G|B 竖条，RGBRGBRGB…），
    /// <b>纵轴 = 像素行</b>（RGB 竖条排列下每行子像素不细分，一行格子即 1 像素高）。
    /// 暗子像素灰度 = FlipGray（0=完全暗灭 / 127=半亮），亮子像素灰度 = GateGray（255=满亮）；
    /// 像素颜色由 3 个子像素各自的灰度按通道合成，故 127/0 交替即呈现紫/绿棋盘。
    /// interlace = 极性隔行块反转（模拟帧翻转闪烁）。
    /// </summary>
    public static Bitmap GenerateArrangement(bool[,] cells, PatParams p, bool interlace)
    {
        int perX = cells.GetLength(0);   // 子像素列周期（3 的倍数 = 完整像素周期）
        int perY = cells.GetLength(1);
        byte bright = (byte)Compat.Clamp(p.GateGray, 0, 255);
        byte dark = (byte)Compat.Clamp(p.FlipGray, 0, 255);
        var fb = new FastBmp(p.W, p.H);
        var sub = new byte[3];           // 按通道 R,G,B 的子像素灰度
        for (int y = 0; y < p.H; y++)
        {
            bool flip = interlace && (y / perY) % 2 == 1;
            int sy = y % perY;
            for (int x = 0; x < p.W; x++)
            {
                for (int s = 0; s < 3; s++)
                {
                    int sx = (x * 3 + s) % perX;
                    bool d = cells[sx, sy];
                    if (flip) d = !d;
                    sub[s] = d ? dark : bright;
                }
                byte r = sub[0], g = sub[1], b = sub[2];
                if (p.Bgr) (r, b) = (b, r);
                fb.Set(x, y, r, g, b);
            }
        }
        fb.Commit();
        return fb.Bmp;
    }

    /// <summary>常用排列预设（对应 Project1 的像素排列选择）。网格为子像素级（横向 RGBRGBRGB）。</summary>
    public static bool[,] PresetArrangement(string name, int period)
    {
        var preset = FindPreset(name);
        if (preset != null) return (bool[,])preset.Cells.Clone();
        var c = new bool[period, period];   // false = 亮；未匹配 → 全亮
        return c;
    }

    public static ArrPreset FindPreset(string name) =>
        ArrPresets.All.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Flicker 系列排列预设。《对于重载画面的理解》定义：
/// 1dot(dotCheck127)=子像素级点翻转；3dot(pixel check 127)=整像素翻转；
/// 6dot=2 像素块翻转(2MUX)；12dot=4 像素块翻转(3MUX)；
/// Flicker=紫绿列翻转；1×1 bar=一行黑一行白。
/// 网格横轴 = 子像素列（每 3 个 = 1 像素，RGB 竖条），纵轴 = 像素行。
/// </summary>
public sealed class ArrPreset
{
    public string Name = "";        // 按钮文字
    public string Title = "";       // 完整名称（状态栏）
    public string Desc = "";        // 技术说明（悬停提示）
    public int Period = 9;          // 子像素列周期（3 的倍数）
    public int Bright = 127;        // 亮子像素灰度
    public int Dark;                // 暗子像素灰度
    public bool[,] Cells = new bool[0, 0];   // true = 暗灭
}

public static class ArrPresets
{
    public static readonly ArrPreset[] All = Build();

    static ArrPreset[] Build()
    {
        var list = new List<ArrPreset>();

        ArrPreset Add(string name, string title, string desc, int period, int bright, int dark,
            Func<int, int, bool> darkAt)
        {
            var c = new bool[period, period];
            for (int y = 0; y < period; y++)
                for (int x = 0; x < period; x++)
                    c[x, y] = darkAt(x, y);
            var pr = new ArrPreset
            {
                Name = name, Title = title, Desc = desc,
                Period = period, Bright = bright, Dark = dark, Cells = c,
            };
            list.Add(pr);
            return pr;
        }

        // ---- 标准重载画面（按 PPT 定义，127 灰 / 0 黑）----
        Add("1dot", "1dot · dotCheck127",
            "点翻转（RGB 点）：相邻子像素极性相反，127 / 0，紫绿棋盘",
            6, 127, 0, (x, y) => (x + y) % 2 == 1);

        Add("3dot", "3dot · pixel check 127",
            "一个 RGB 同时翻转：整像素 127 / 0 棋盘",
            6, 127, 0, (x, y) => (x / 3 + y) % 2 == 1);

        Add("6dot", "6dot · 2MUX",
            "两个 RGB 同时翻转：2 像素块 127 / 0 棋盘",
            12, 127, 0, (x, y) => (x / 6 + y) % 2 == 1);

        Add("12dot", "12dot · 3MUX",
            "三个 RGB 同时翻转：4 像素块 127 / 0 棋盘",
            24, 127, 0, (x, y) => (x / 12 + y) % 2 == 1);

        Add("Flicker", "Flicker · 紫绿列翻转",
            "列翻转：子像素列交替 127 / 0，行方向恒定，紫绿竖条",
            6, 127, 0, (x, y) => x % 2 == 1);

        Add("1x1bar", "1×1 bar · 一行黑一行白",
            "1×1 bar：一行满白 255、一行黑 0",
            3, 255, 0, (x, y) => y % 2 == 1);

        // ---- 自定义 / 基础排列 ----
        Add("全亮", "全亮", "所有子像素满亮", 9, 255, 0, (x, y) => false);
        Add("全暗", "全暗", "所有子像素暗灭", 9, 255, 0, (x, y) => true);

        return list.ToArray();
    }
}

/// <summary>固定灰阶单条目：字母通道 + 灰阶值（如 W255、R137）。</summary>
public readonly struct FixedGrayItem
{
    public readonly string Label;
    public readonly byte R, G, B;
    public FixedGrayItem(string label, byte r, byte g, byte b)
    {
        Label = label; R = r; G = g; B = b;
    }
}

/// <summary>
/// 固定灰阶画面：每条目生成一张纯色全屏 BMP，左上角 (10,10) 处标注条目字符
/// （暗画面白色字体 / 亮画面黑色字体，亮度分界同 py 的 127）。
/// </summary>
public static class FixedGrayGen
{
    /// <summary>
    /// 解析 "W255,W232,R232,R137,G123,G219,B186,B192"。
    /// 分隔符支持逗号 / 分号 / 空格 / 斜杠 / 制表符，字母不区分大小写；
    /// 通道字母：W 白 / K 黑 / R / G / B / Y 黄 / C 青 / M 品红（其余通道为 0）。
    /// </summary>
    public static bool TryParse(string input, out List<FixedGrayItem> items, out string error)
    {
        items = null; error = null;
        if (string.IsNullOrWhiteSpace(input)) { error = "输入为空（格式如 W255,R137）"; return false; }
        var tokens = input.Split(new[] { ',', ';', '，', '；', ' ', '/', '\t', '\n', '\r' },
            StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim()).ToArray();   // TrimEntries 为 .NET5+，手动 Trim 兼容 net45
        var list = new List<FixedGrayItem>();
        foreach (var raw in tokens)
        {
            string t = raw.ToUpperInvariant();
            if (t.Length < 2 || !Compat.IsAsciiLetter(t[0]) ||
                !int.TryParse(t.Substring(1), out int v) || v < 0 || v > 255)
            {
                error = $"无法识别条目: {raw}（格式如 W255 / R137，0~255）";
                return false;
            }
            byte b = (byte)v, r = 0, g = 0, bl = 0;
            switch (t[0])
            {
                case 'W': r = g = bl = b; break;
                case 'K': break;
                case 'R': r = b; break;
                case 'G': g = b; break;
                case 'B': bl = b; break;
                case 'Y': r = g = b; break;
                case 'C': g = bl = b; break;
                case 'M': r = bl = b; break;
                default:
                    error = $"不支持的通道字母: {t[0]}（可用 W/K/R/G/B/Y/C/M）";
                    return false;
            }
            list.Add(new FixedGrayItem(t, r, g, bl));
        }
        if (list.Count == 0) { error = "未识别到有效条目"; return false; }
        items = list;
        return true;
    }

    /// <summary>实际输出 BMP 的标注字号：随分辨率自适应（min(W,H)/10，夹在 12~160px）。</summary>
    public static int LabelFontSize(int w, int h) => Compat.Clamp(Math.Min(w, h) / 10, 12, 160);

    /// <summary>亮度（ITU-R 601）：&gt;127 视为亮画面 → 黑字，否则白字。</summary>
    static bool IsBright(FixedGrayItem it) => (it.R * 299 + it.G * 587 + it.B * 114) / 1000 > 127;

    /// <summary>渲染单张固定灰阶 BMP：纯色底 + 左上角 10px 处标注。</summary>
    public static Bitmap Render(FixedGrayItem it, int w, int h)
    {
        if (w < 16 || h < 16) throw new ArgumentException("尺寸过小（>=16）");
        using var fb = new FastBmp(w, h);
        fb.FillAll(it.R, it.G, it.B);
        fb.Commit();                                       // 纯色先落入 Bitmap，文字 GDI 叠加

        using var g = Graphics.FromImage(fb.Bmp);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
        using var font = new Font("Consolas", LabelFontSize(w, h), GraphicsUnit.Pixel);
        using var ink = new SolidBrush(IsBright(it) ? Color.Black : Color.White);
        g.DrawString(it.Label, font, ink, 10, 10);         // 距左上边缘 10px
        return fb.Bmp;
    }

    /// <summary>
    /// 预览阵列合成图：cols = ceil(√n)（4→2x2、8/9→3x3、16→4x4...），
    /// 每格按分辨率比例缩放绘制纯色 + 标注，格子间 4px 灰色缝。
    /// </summary>
    public static Bitmap RenderArray(IReadOnlyList<FixedGrayItem> items, int w, int h, int areaW, int areaH)
    {
        areaW = Math.Max(120, areaW); areaH = Math.Max(90, areaH);
        int n = items.Count;
        int cols = (int)Math.Ceiling(Math.Sqrt(n));
        int rows = (n + cols - 1) / cols;
        const int gap = 4;
        int cellW = Math.Max(8, (areaW - (cols - 1) * gap) / cols);
        int cellH = Math.Max(6, (areaH - (rows - 1) * gap) / rows);

        var bmp = new Bitmap(areaW, rows * cellH + (rows - 1) * gap, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.FromArgb(96, 96, 96));               // 格子缝隙底色
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        float scale = Math.Min(cellW / (float)w, cellH / (float)h);   // 真实图 → 格子的缩放比
        int margin = Math.Max(1, (int)Compat.Round(10 * scale));       // 10px 边距等比缩放
        float fs = Math.Max(7, LabelFontSize(w, h) * scale);          // 字号等比缩放
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            int cx = (i % cols) * (cellW + gap), cy = (i / cols) * (cellH + gap);
            using (var br = new SolidBrush(Color.FromArgb(it.R, it.G, it.B)))
                g.FillRectangle(br, cx, cy, cellW, cellH);
            using var font = new Font("Consolas", fs, GraphicsUnit.Pixel);
            using var ink = new SolidBrush(IsBright(it) ? Color.Black : Color.White);
            g.DrawString(it.Label, font, ink, cx + margin, cy + margin);
        }
        return bmp;
    }
}

/// <summary>
/// 标识图片生成：用户指定底色 + 显示字符 + 3×3 九等分中的若干位置，
/// 在选中格子的中央绘制字符，字色按底色亮度自动黑/白（亮度 127 分界）。
/// </summary>
public static class MarkImageGen
{
    /// <summary>解析底色输入：#RRGGBB / RRGGBB / R,G,B / 单值灰阶（如 128）。</summary>
    public static bool TryParseBg(string input, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;
        string s = input.Trim().TrimStart('#').Trim();
        if (s.Length == 6 &&
            int.TryParse(s.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out int hr) &&
            int.TryParse(s.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out int hg) &&
            int.TryParse(s.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out int hb))
        { r = (byte)hr; g = (byte)hg; b = (byte)hb; return true; }
        var parts = s.Split(new[] { ',', '，', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3 &&
            int.TryParse(parts[0], out int cr) && int.TryParse(parts[1], out int cg) && int.TryParse(parts[2], out int cb) &&
            cr >= 0 && cr <= 255 && cg >= 0 && cg <= 255 && cb >= 0 && cb <= 255)
        { r = (byte)cr; g = (byte)cg; b = (byte)cb; return true; }
        if (parts.Length == 1 && int.TryParse(parts[0], out int v) && v >= 0 && v <= 255)
        { r = g = b = (byte)v; return true; }
        return false;
    }

    /// <summary>亮度（ITU-R 601）：&gt;127 视为亮底 → 黑字，否则白字。</summary>
    static bool IsBright(byte r, byte g, byte b) => (r * 299 + g * 587 + b * 114) / 1000 > 127;

    /// <summary>标识字号默认占画面短边比例：15%（约等于旧版 0.46 × 单格短边）。</summary>
    public const double DefaultSizeRatio = 0.15;

    /// <summary>字库：测量与绘制必须使用同一字体，保证上限计算与实际渲染一致。</summary>
    const string FontName = "Microsoft YaHei UI";
    const double MinRatio = 0.10;
    const double HardMaxRatio = 0.90;
    const float CellMargin = 4f;

    /// <summary>按字符尺寸与整屏可用空间，求「整屏能完整显示字符」的最大字号比例（0.10 ~ 0.90）。</summary>
    public static double MaxSizeRatio(string text, int w, int h)
    {
        if (string.IsNullOrWhiteSpace(text)) return HardMaxRatio;
        int len = Math.Max(1, text.Trim().Length);
        int minWH = Math.Min(w, h);
        // 以整屏为界，四周留 CellMargin（4px）边距
        double availW = Math.Max(1.0, w - CellMargin * 2);
        double availH = Math.Max(1.0, h - CellMargin * 2);
        using var probe = new Bitmap(1, 1);
        using var g = Graphics.FromImage(probe);
        double lo = MinRatio, hi = HardMaxRatio;
        for (int k = 0; k < 14; k++)
        {
            double mid = (lo + hi) / 2;
            float fs = (float)(minWH * mid / Math.Sqrt(len));
            if (fs < 1f) { lo = mid; continue; }
            using var font = new Font(FontName, fs, FontStyle.Bold, GraphicsUnit.Pixel);
            var sz = g.MeasureString(text, font);
            if (sz.Width <= availW && sz.Height <= availH) lo = mid; else hi = mid;
        }
        return Compat.Clamp(lo, MinRatio, HardMaxRatio);
    }

    /// <summary>
    /// 渲染整张标识图：画面按 3×3 floor 等分，cells[0..8] 为 true 的格子中央绘制 text。
    /// 未指定字色时按底色亮度自动黑/白（127 分界）。
    /// </summary>
    public static Bitmap Render(byte br, byte bg, byte bb, string text, bool[] cells, int w, int h)
        => Render(br, bg, bb, null, text, cells, w, h, DefaultSizeRatio);

    /// <summary>指定字色的重载：inkColor 非空时直接使用用户所选字体颜色。</summary>
    public static Bitmap Render(byte br, byte bg, byte bb, Color? inkColor, string text, bool[] cells, int w, int h)
        => Render(br, bg, bb, inkColor, text, cells, w, h, DefaultSizeRatio);

    /// <summary>
    /// 完整重载：sizeRatio 为字号占画面短边比例，上限按 MaxSizeRatio 动态限制为
    ///「整屏能完整显示字符」的最大比例；按字符数长度开方缩放，保证长字符不至于过宽。
    /// </summary>
    public static Bitmap Render(byte br, byte bg, byte bb, Color? inkColor, string text, bool[] cells, int w, int h, double sizeRatio)
    {
        if (w < 16 || h < 16) throw new ArgumentException("尺寸过小（>=16）");
        var fb = new FastBmp(w, h);
        fb.FillAll(br, bg, bb);
        fb.Commit();
        if (string.IsNullOrWhiteSpace(text)) return fb.Bmp;

        double ratio = Compat.Clamp(sizeRatio, MinRatio, MaxSizeRatio(text, w, h));
        using var g = Graphics.FromImage(fb.Bmp);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Color ink = inkColor ?? (IsBright(br, bg, bb) ? Color.Black : Color.White);
        using var brush = new SolidBrush(ink);
        int len = Math.Max(1, text.Trim().Length);
        float fs = (float)(Math.Min(w, h) * ratio / Math.Sqrt(len));
        using var font = new Font(FontName, fs, FontStyle.Bold, GraphicsUnit.Pixel);
        var size = g.MeasureString(text, font);
        for (int i = 0; i < 9; i++)
        {
            if (cells == null || i >= cells.Length || !cells[i]) continue;
            int cx = i % 3, cy = i / 3;
            int x0 = cx * w / 3, x1 = (cx + 1) * w / 3 - 1;
            int y0 = cy * h / 3, y1 = (cy + 1) * h / 3 - 1;
            // 以所选格子中心为基准，夹回整屏内，保证字符完整显示且不被边界裁切
            float midX = (x0 + x1 + 1) / 2f, midY = (y0 + y1 + 1) / 2f;
            float dx = Compat.Clamp(midX - size.Width / 2f, CellMargin, Math.Max(CellMargin, w - size.Width - CellMargin));
            float dy = Compat.Clamp(midY - size.Height / 2f, CellMargin, Math.Max(CellMargin, h - size.Height - CellMargin));
            g.DrawString(text, font, brush, dx, dy);
        }
        return fb.Bmp;
    }
}
