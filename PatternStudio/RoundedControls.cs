using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PatternStudio;

/// <summary>圆弧化工具：生成圆角矩形路径。</summary>
static class Rounded
{
    public static GraphicsPath Path(RectangleF r, int radius)
    {
        radius = Dpi.S(radius);
        var p = new GraphicsPath();
        if (radius <= 0 || r.Width <= 0 || r.Height <= 0)
        {
            p.AddRectangle(r);
            return p;
        }
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>
/// 父级精确复制铺底：让父控件把自己的背景与前景绘制到本控件坐标系上，
/// 圆角外每个像素与按钮周围的真实内容逐像素一致（包括嵌套圆角面板的过渡）。
/// 注意必须调用父控件自身的 OnPaintBackground/OnPaint（.NET 8 中
/// InvokePaintBackground/InvokePaint 为 protected，经反射调用）——
/// 若传入子控件会回调自身导致无限递归。
/// </summary>
static class ParentPaint
{
    static readonly System.Reflection.MethodInfo InvokeBg =
        typeof(Control).GetMethod("InvokePaintBackground",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static readonly System.Reflection.MethodInfo InvokePaint =
        typeof(Control).GetMethod("InvokePaint",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    public static void Fill(Control c, PaintEventArgs e, Color fallback)
    {
        var p = c.Parent;
        if (p == null || p.IsDisposed || InvokeBg == null || InvokePaint == null)
        {
            e.Graphics.Clear(fallback);
            return;
        }
        var g = e.Graphics;
        var state = g.Save();
        g.TranslateTransform(-c.Left, -c.Top);
        var args = new PaintEventArgs(g, new Rectangle(c.Left, c.Top, c.Width, c.Height));
        InvokeBg.Invoke(p, new object[] { p, args });   // → p.OnPaintBackground(args)
        InvokePaint.Invoke(p, new object[] { p, args }); // → p.OnPaint(args)
        g.Restore(state);
    }
}

/// <summary>圆弧化按钮（可作开关按钮）。整体抗锯齿重绘，不用 Region，杜绝黑边。</summary>
class RoundedButton : Button
{
    public int Radius { get; set; } = 14;
    public bool Selected { get; set; }
    public bool Outline { get; set; } // 描边样式（次级按钮）
    bool _hover, _down;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        TabStop = false;
        Cursor = Cursors.Hand;
        Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _down = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }

    // 圆角外区域用父级真实绘制内容精确铺底（不用 Transparent BackColor —— 它与
    // OptimizedDoubleBuffer 组合在双缓冲位图上会残留暗色像素，形成四角暗边）
    protected override void OnPaintBackground(PaintEventArgs e)
        => ParentPaint.Fill(this, e, Theme.Surface);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Rounded.Path(rf, Radius);

        Color fill = Selected ? Theme.Primary
                   : Outline ? Theme.Surface
                   : _hover ? Theme.PrimaryHover : Theme.Primary;
        if (Outline && _hover) fill = Theme.Border;
        if (_down) fill = Selected ? Theme.PrimaryDark : ControlPaint.Dark(fill, 0.08f);

        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        // 仅描边式按钮画边框（浅色 Border），实心按钮不描边——
        // 深色描边在圆角抗锯齿处会与浅背景混出"黑边"，悬停变色时尤其明显
        if (Outline)
            using (var pen = new Pen(Theme.Border, Dpi.SF(1f))) g.DrawPath(pen, path);

        Color fore = Selected || !Outline ? Color.White : Theme.TextMain;
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    public void RefreshTheme() => Invalidate();
}

/// <summary>抗锯齿圆角面板：不用 Region，先铺父级底色再画圆角，过渡平滑无黑边。</summary>
class SmoothPanel : Control
{
    public int Radius { get; set; } = 16;
    public bool DrawBorder { get; set; } = true;

    public SmoothPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // 父级真实绘制内容精确铺底（嵌套圆角面板的角部过渡也逐像素一致）
        ParentPaint.Fill(this, e, Theme.Background);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Rounded.Path(rf, Radius);
        using (var b = new SolidBrush(BackColor)) g.FillPath(b, path);
        if (DrawBorder)
            using (var pen = new Pen(Theme.Border, Dpi.SF(1f))) g.DrawPath(pen, path);
        // 必须调用基类以触发 Paint 事件（预览绘制依赖它）
        base.OnPaint(e);
    }
}

/// <summary>颜色自选色板：显示当前颜色，点击弹出 ColorDialog 选择。</summary>
class ColorSwatch : Control
{
    public Color Value { get; set; } = Color.White;
    public event Action ColorPicked;

    public ColorSwatch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Width = Dpi.S(70); Height = Dpi.S(26);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
        => ParentPaint.Fill(this, e, Theme.Surface);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Rounded.Path(rf, 9);
        using (var b = new SolidBrush(Value)) g.FillPath(b, path);
        using (var pen = new Pen(Theme.Border, Dpi.SF(1f))) g.DrawPath(pen, path);
        // 左侧深/浅自适应叠加一个勾选提示色块，便于辨认当前色
        using var font = new Font("Microsoft YaHei UI", 8.5f);
        string hex = $"#{Value.R:X2}{Value.G:X2}{Value.B:X2}";
        var lum = (Value.R * 299 + Value.G * 587 + Value.B * 114) / 1000;
        using var tb = new SolidBrush(lum > 140 ? Color.FromArgb(60, 60, 60) : Color.White);
        g.DrawString(hex, font, tb, Dpi.SF(8), (Height - Dpi.SF(14)) / 2f);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        using var dlg = new ColorDialog { Color = Value, FullOpen = true };
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Value = dlg.Color;
            Invalidate();
            ColorPicked?.Invoke();
        }
    }
}

/// <summary>圆弧化数值输入容器：抗锯齿圆角外框 + 无边框 NumericUpDown。</summary>
class RoundedNumericHost : SmoothPanel
{
    public readonly NumericUpDown Inner;

    public RoundedNumericHost()
    {
        Radius = 10;
        DrawBorder = true;
        Inner = new NumericUpDown
        {
            BorderStyle = BorderStyle.None,
            Font = new Font("Microsoft YaHei UI", 9.5f),
            TextAlign = HorizontalAlignment.Center,
        };
        Controls.Add(Inner);
        Resize += (_, _) => LayoutInner();
        LayoutInner();
    }

    void LayoutInner()
    {
        Inner.Width = Math.Max(1, Width - Dpi.S(16));
        Inner.Height = Math.Max(Dpi.S(19), Inner.GetPreferredSize(Size.Empty).Height);
        Inner.Left = (Width - Inner.Width) / 2;
        Inner.Top = Math.Max(0, (Height - Inner.Height) / 2);
    }

    public decimal Value { get => Inner.Value; set => Inner.Value = value; }
    public decimal Minimum { get => Inner.Minimum; set => Inner.Minimum = value; }
    public decimal Maximum { get => Inner.Maximum; set => Inner.Maximum = value; }
    public event EventHandler ValueChanged
    {
        add => Inner.ValueChanged += value;
        remove => Inner.ValueChanged -= value;
    }
}

/// <summary>
/// 子像素排列编辑器（Project1 功能：点选子像素暗灭）。
/// 网格为子像素级：横向每 3 格构成 1 个像素（RGBRGBRGB 竖条排列），
/// 每格按其子像素列位置显示真实颜色（R/G/B），点击切换该子像素亮/暗灭。
/// </summary>
class CellGridEditor : SmoothPanel
{
    public bool[,] Cells { get; private set; } = new bool[9, 9];
    int _period = 9;
    public event Action Changed;

    /// <summary>BGR 色彩格式：子像素列顺序 B,G,R（影响示意着色）。</summary>
    public bool BgrMode
    {
        get => _bgr;
        set { if (_bgr == value) return; _bgr = value; Invalidate(); }
    }
    bool _bgr;

    public int Period
    {
        get => _period;
        set
        {
            // 横轴是子像素列，必须是 3 的倍数才能与像素边界对齐；上限 24 = 8 像素（容纳 12dot）
            int p = Compat.Clamp(value, 3, 24);
            p = Math.Max(3, (int)Math.Round(p / 3.0) * 3);
            if (p == _period && Cells.GetLength(0) == p) return;
            _period = p;
            Cells = new bool[_period, _period];
            Invalidate();
            Changed?.Invoke();
        }
    }

    public CellGridEditor() { Cursor = Cursors.Hand; }

    public void SetAll(bool v)
    {
        for (int y = 0; y < _period; y++)
            for (int x = 0; x < _period; x++) Cells[x, y] = v;
        Invalidate();
        Changed?.Invoke();
    }

    public void Apply(bool[,] src)
    {
        int p = src.GetLength(0);
        Period = p;
        for (int y = 0; y < p; y++)
            for (int x = 0; x < p; x++) Cells[x, y] = src[x, y];
        Invalidate();
        Changed?.Invoke();
    }

    float CellPx()
    {
        int inner = Math.Min(Width - Dpi.S(20), Height - Dpi.S(20));
        return Math.Max(Dpi.SF(6), Math.Min(inner / (float)_period, Dpi.SF(24)));
    }

    /// <summary>第 x 列子像素的颜色（0=R 红,1=G 绿,2=B 蓝；BGR 时 R/B 互换）。</summary>
    Color SubColor(int x)
    {
        int s = x % 3;
        if (BgrMode) s = s == 0 ? 2 : s == 2 ? 0 : 1;
        return s switch
        {
            0 => Color.FromArgb(0xD0, 0x30, 0x30),   // R
            1 => Color.FromArgb(0x30, 0xC0, 0x30),   // G
            _ => Color.FromArgb(0x30, 0x50, 0xD0),   // B
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float c = CellPx();
        float gw = c * _period;
        float ox = (Width - gw) / 2f, oy = (Height - gw) / 2f;

        using (var dark = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33)))
        {
            for (int y = 0; y < _period; y++)
                for (int x = 0; x < _period; x++)
                {
                    float cx = ox + x * c, cy = oy + y * c;
                    if (Cells[x, y])
                        g.FillRectangle(dark, cx, cy, c, c);       // 暗灭子像素
                    else
                        using (var b = new SolidBrush(SubColor(x)))
                            g.FillRectangle(b, cx, cy, c, c);      // 亮子像素：显示真实 R/G/B 色
                }
        }
        // 细网格线；仅横向每 3 列画一条像素边界粗线（纵向每格本身即 1 像素行，不分组）
        using (var thin = new Pen(Theme.Border, Dpi.SF(1f)))
        {
            for (int i = 0; i <= _period; i++)
            {
                if (i % 3 == 0) continue;
                g.DrawLine(thin, ox + i * c, oy, ox + i * c, oy + gw);
            }
            for (int i = 1; i < _period; i++)
                g.DrawLine(thin, ox, oy + i * c, ox + gw, oy + i * c);
        }
        using (var pixel = new Pen(Theme.TextSub, Dpi.SF(2f)))
        {
            for (int i = 0; i <= _period; i += 3)
            {
                float px = ox + Math.Min(i, _period) * c;
                g.DrawLine(pixel, px, oy, px, oy + gw);
            }
        }
        using var outer = new Pen(Theme.TextSub, Dpi.SF(1f));
        g.DrawRectangle(outer, ox, oy, gw, gw);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        float c = CellPx();
        float gw = c * _period;
        float ox = (Width - gw) / 2f, oy = (Height - gw) / 2f;
        int cx = (int)((e.X - ox) / c), cy = (int)((e.Y - oy) / c);
        if (cx < 0 || cy < 0 || cx >= _period || cy >= _period) return;
        Cells[cx, cy] = !Cells[cx, cy];
        Invalidate();
        Changed?.Invoke();
    }
}
