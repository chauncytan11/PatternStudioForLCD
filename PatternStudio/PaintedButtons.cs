using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PatternStudio;

/// <summary>宿主内绘制的按钮定义（不是控件，只是绘制数据）。</summary>
class PaintedButton
{
    public string Text = "";
    public object Tag;
    public bool Selected;
    public bool Outline;
    public int Radius = 12;
    public Rectangle Rect;
    public Action Click;
}

/// <summary>
/// 终极方案：按钮宿主。一个控件内部自绘所有按钮（圆角路径 + 文字），
/// 整个区域只有一次纯色背景填充，按钮圆角直接画在这层底色上 ——
/// 没有子控件、没有逐控件背景复制、没有双缓冲透明，结构上不存在
/// 圆角外露黑边/暗角的任何可能。
/// </summary>
class PaintedButtonHost : Control
{
    public readonly List<PaintedButton> Items = new();
    int _hover = -1, _down = -1;

    public PaintedButtonHost()
    {
        // 注意：不能加 ControlStyles.Opaque —— 它会让 WinForms 跳过 OnPaintBackground，
        // 底色不铺、双缓冲位图未初始化就会露出黑底。
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        Cursor = Cursors.Hand;
        Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
        TabStop = false;
    }

    /// <summary>加入一个按钮（布局坐标由调用方通过 Rect 指定）。</summary>
    public PaintedButton Add(string text, Action onClick, object tag = null,
                             bool outline = false, int radius = 12)
    {
        var b = new PaintedButton
        {
            Text = text, Click = onClick, Tag = tag, Outline = outline, Radius = radius,
        };
        Items.Add(b);
        return b;
    }

    /// <summary>按 Flow 布局排布（每行 columns 个，尺寸 cellW x cellH）。</summary>
    public void LayoutFlow(int columns, int cellW, int cellH, int gapX, int gapY)
    {
        int w = Dpi.S(cellW), h = Dpi.S(cellH), gx = Dpi.S(gapX), gy = Dpi.S(gapY), pad = Dpi.S(2);
        for (int i = 0; i < Items.Count; i++)
        {
            int col = i % columns, row = i / columns;
            Items[i].Rect = new Rectangle(pad + col * (w + gx), pad + row * (h + gy), w, h);
        }
        Invalidate();
    }

    public void RefreshTheme() => Invalidate();

    int HitTest(Point pt)
    {
        for (int i = Items.Count - 1; i >= 0; i--)
            if (Items[i].Rect.Contains(pt)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != _hover)
        {
            int old = _hover;
            _hover = h;
            if (old >= 0) Invalidate(Items[old].Rect);
            if (h >= 0) Invalidate(Items[h].Rect);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover >= 0) Invalidate(Items[_hover].Rect);
        _hover = -1;
        _down = -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int h = HitTest(e.Location);
        if (h >= 0) { _down = h; Invalidate(Items[h].Rect); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_down >= 0) { Invalidate(Items[_down].Rect); _down = -1; }
        int h = HitTest(e.Location);
        if (h >= 0) Items[h].Click?.Invoke();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
        => e.Graphics.Clear(BackColor);   // 唯一一次底色填充，按钮圆角画在其上

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        // 防御性铺底：无论背景绘制是否被跳过，始终保持纯色底，绝不露黑底
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i];
            var rf = new RectangleF(it.Rect.X + 0.5f, it.Rect.Y + 0.5f, it.Rect.Width - 1f, it.Rect.Height - 1f);
            using var path = Rounded.Path(rf, it.Radius);

            Color fill = it.Selected ? Theme.Primary
                       : it.Outline ? Theme.Surface
                       : _hover == i ? Theme.PrimaryHover : Theme.Primary;
            if (it.Outline && _hover == i) fill = Theme.Border;
            if (_down == i) fill = it.Selected ? Theme.PrimaryDark : ControlPaint.Dark(fill, 0.08f);

            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            if (it.Outline)
                using (var pen = new Pen(Theme.Border, Dpi.SF(1f))) g.DrawPath(pen, path);

            Color fore = it.Selected || !it.Outline ? Color.White : Theme.TextMain;
            TextRenderer.DrawText(g, it.Text, Font, it.Rect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}
