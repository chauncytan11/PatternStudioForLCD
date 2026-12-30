using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PatternStudio;

public class MainForm : Form
{
    float _layoutScale = 1f;   // 构建布局时的 DPI 缩放系数，供运行时 DPI 变化重排

    // ---- 顶部栏 ----
    SmoothPanel _topBar;
    Label _title;
    PaintedButtonHost _topBtns;              // 页签/主题/退出（宿主自绘）
    PaintedButton _itPageStd, _itPageFlk, _itPageGamma, _itPageMark, _itTheme, _itExit;

    // ---- 左侧面板 ----
    SmoothPanel _leftPanel;
    ComboBox _presetCombo;
    PaintedButtonHost _presetOps;            // 分辨率 ＋/－
    PaintedButton _itAddPreset, _itDelPreset;
    RoundedNumericHost _numW, _numH;
    SmoothPanel _pageStd, _pageFlk, _pageGamma, _pageMark;
    PaintedButtonHost _patternGrid, _arrGrid, _gammaGrid, _fxGrid, _markGrid, _markOps; // 宿主自绘按钮组
    RoundedNumericHost _numGray, _numPitch, _numColumns;
    CheckBox _chkBgr;
    ComboBox _comboChannel, _comboSteps;
    ComboBox _comboWinMarginV, _comboWinMarginH;
    RoundedNumericHost _numWinPxV, _numWinPxH, _numWinGap;
    RoundedNumericHost _numChessC, _numChessR;
    RoundedNumericHost _numPeriod, _numBright, _numFlip;
    CheckBox _chkBgrFlk;
    ColorSwatch _swWinColor, _swWinBg;
    ColorSwatch _swWakuT, _swWakuB, _swWakuL, _swWakuR;
    RoundedNumericHost _numWakuW;
    TextBox _txtSeq;                          // ColorBar Scale 色序输入（W/Y/C/G/M/R/B/K）
    Label _lblSeqHint;                        // 色序字母说明
    readonly Dictionary<string, (Label lbl, Control ctl)> _paramMap = new();
    CellGridEditor _editor;

    // ---- 底部操作栏 ----
    SmoothPanel _bottomBar;
    PaintedButtonHost _bottomBtns;
    PaintedButton _itGenerate, _itSave;
    Label _lblStatus;

    // ---- 预览 ----
    SmoothPanel _previewPanel;
    Bitmap _preview;
    Label _lblFileName;    // 预览区底部：预计输出文件名

    static readonly (int w, int h)[] DefaultPresets =
    {
        (128, 128), (128, 160), (176, 220), (240, 320), (320, 240), (480, 640),
    };

    static readonly (PatKind kind, string name)[] PatternList =
    {
        (PatKind.ColorBarH, "Color Bar H"), (PatKind.ColorBarV, "Color Bar V"),
        (PatKind.GrayScaleH, "GrayScale H"), (PatKind.GrayScaleV, "GrayScale V"),
        (PatKind.FullGray, "Full Gray"), (PatKind.RgbGradH, "RGB 渐变 H"),
        (PatKind.RgbGradV, "RGB 渐变 V"), (PatKind.WrgbGradH, "WRGB 渐变 H"),
        (PatKind.WrgbGradV, "WRGB 渐变 V"), (PatKind.WrgbGradLong, "WRGB 长边过渡"),
        (PatKind.Waku, "WAKU 边框"),
        (PatKind.ColorBarScale, "ColorBar Scale"),
        (PatKind.TouchPanel, "Touch panel"),
        (PatKind.Window1, "1 Window"), (PatKind.Window2, "2 Window"),
        (PatKind.Chessboard, "Chessboard"),
        // Column / 1-Dot / 2-Dot inversion 与 Flicker 系列重复，已移除（CLI --gen 仍保留）
    };

    PatKind _current = PatKind.ColorBarH;
    bool _flickerPage;                 // true = 重载画面页
    bool _gammaPage;                   // true = Gamma 调试页（与 _flickerPage 互斥）
    PatKind _gammaKind = PatKind.GammaRampH;   // Gamma 页当前方向
    bool _fixedGray;                   // Gamma 页固定灰阶模式
    List<FixedGrayItem> _fixedItems;   // 最近一次解析成功的固定灰阶条目
    TextBox _txtFixedGray;
    // ---- 标识图片页 ----
    ColorSwatch _swMarkBg, _swMarkFg;
    TextBox _txtMarkText;
    TrackBar _tbMarkSize;
    Label _lblMarkSize;
    bool _markSizeLock;                // 同步动态上限时避免递归生成
    PaintedButtonHost _markPresetGrid;
    string _markPreset;                  // 当前选中的预设名（null = 自定义）
    bool[] _markCells = { true, false, false, false, false, false, false, false, false }; // 默认仅左上角
    bool _markPage;
    /// <summary>预设标识图片：OK 用安全绿，NG 用警告红/橙。</summary>
    static readonly (string Name, Color Bg, Color Fg)[] MarkPresets =
    {
        ("OTP_OK",     Color.FromArgb(0, 176, 80),   Color.White),
        ("OTP_NG",     Color.FromArgb(229, 57, 53),  Color.White),
        ("Flicker_NG", Color.FromArgb(255, 87, 34),  Color.White),
        ("Times_NG",   Color.FromArgb(255, 152, 0),  Color.Black),
        ("TP_OK",      Color.FromArgb(0, 176, 80),   Color.White),
        ("TP_NG",      Color.FromArgb(211, 47, 47),  Color.White),
    };
    bool _presetLock;                  // 选预设时抑制校验/生成
    CustomPresets _customPresets = CustomPresets.Load();

    public MainForm()
    {
        Text = "Pattern Studio";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        AutoScaleMode = AutoScaleMode.None;
        Dpi.Refresh();
        _layoutScale = Dpi.Factor;
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, int.MaxValue, int.MaxValue);
        int maxW = Math.Max(Dpi.S(700), work.Width - Dpi.S(40));
        int maxH = Math.Max(Dpi.S(680), work.Height - Dpi.S(40));
        MinimumSize = new Size(Math.Min(Dpi.S(900), maxW), Math.Min(Dpi.S(880), maxH));
        Size = new Size(Math.Min(Dpi.S(1250), maxW), Math.Min(Dpi.S(890), maxH));
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9.5f);

        BuildTopBar();
        BuildLeftPanel();
        BuildBottomBar();
        BuildPreview();

        Theme.Apply(true);
        RebuildPresets();
        ApplyTheme();
        SelectPattern(PatKind.ColorBarH);
        Generate();
        DoLayout();
    }

    // ================= 显式布局：窗口变化时精确重排，杜绝重叠 =================

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        DoLayout();
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_DPICHANGED = 0x02E0;
        if (m.Msg == WM_DPICHANGED)
        {
            var prevSize = Size;
            base.WndProc(ref m);
            int dpi = m.WParam.ToInt32() & 0xFFFF;
            Dpi.Set(dpi);
            float ratio = Dpi.Factor / _layoutScale;
            if (Math.Abs(ratio - 1f) > 0.001f)
            {
                _layoutScale = Dpi.Factor;
                MinimumSize = new Size(Dpi.S(900), Dpi.S(880));
                var work = Screen.FromHandle(Handle).WorkingArea;
                int maxW = Math.Max(Dpi.S(700), work.Width - Dpi.S(40));
                int maxH = Math.Max(Dpi.S(680), work.Height - Dpi.S(40));
                MinimumSize = new Size(Math.Min(MinimumSize.Width, maxW), Math.Min(MinimumSize.Height, maxH));
                Size = new Size(
                    Math.Min(maxW, Math.Max(MinimumSize.Width, (int)Math.Round(prevSize.Width * ratio))),
                    Math.Min(maxH, Math.Max(MinimumSize.Height, (int)Math.Round(prevSize.Height * ratio))));
                ScaleControls(this, ratio);
                DoLayout();
                ApplyTheme();
                Invalidate(true);
            }
            return;
        }
        base.WndProc(ref m);
    }

    static void ScaleControls(Control parent, float ratio)
    {
        if (parent is RoundedNumericHost) return;
        foreach (Control c in parent.Controls)
        {
            if (c is PaintedButtonHost host)
                foreach (var it in host.Items)
                    it.Rect = Dpi.Scale(it.Rect, ratio);
            c.Bounds = Dpi.Scale(c.Bounds, ratio);
            ScaleControls(c, ratio);
        }
    }

    void DoLayout()
    {
        if (_topBar == null || _leftPanel == null || _previewPanel == null || _bottomBar == null) return;
        int cw = ClientSize.Width, ch = ClientSize.Height;
        _topBar.Bounds = new Rectangle(Dpi.S(12), Dpi.S(10), Math.Max(Dpi.S(200), cw - Dpi.S(24)), Dpi.S(56));

        int top = Dpi.S(74), bottomH = Dpi.S(56), gap = Dpi.S(10);
        int panelH = Math.Max(Dpi.S(400), ch - top - bottomH - gap * 2);
        _leftPanel.Bounds = new Rectangle(Dpi.S(12), top, Dpi.S(330), panelH);
        _previewPanel.Bounds = new Rectangle(Dpi.S(354), top, Math.Max(Dpi.S(200), cw - Dpi.S(366)), panelH);
        _bottomBar.Bounds = new Rectangle(Dpi.S(12), ch - bottomH - gap, Math.Max(Dpi.S(200), cw - Dpi.S(24)), bottomH);

        // 锚定控件在 WM_DPICHANGED 后可能已被 WinForms 缩放一次，显式重排防止二次放大
        _topBtns.Bounds = new Rectangle(Dpi.S(235), Dpi.S(8),
            Math.Max(Dpi.S(200), _topBar.Width - Dpi.S(269)), Dpi.S(40));
        _lblStatus.Bounds = new Rectangle(Dpi.S(330), Dpi.S(18),
            Math.Max(Dpi.S(100), _bottomBar.Width - Dpi.S(346)), Dpi.S(24));

        int pageH = panelH - Dpi.S(150);
        _pageStd.Height = _pageFlk.Height = _pageGamma.Height = _pageMark.Height = pageH;
        foreach (Control c in _previewPanel.Controls)
            if (c is Label) c.Top = _previewPanel.Height - Dpi.S(30);
    }

    // ================= 通用小部件 =================

    Label GroupLabel(string text, int x, int y) => new()
    {
        Text = text, Left = Dpi.S(x), Top = Dpi.S(y), AutoSize = true,
        Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold),
    };

    Label ParamLabel(string text, int x, int y) => new()
    {
        Text = text, Left = Dpi.S(x), Top = Dpi.S(y), AutoSize = true,
    };

    RoundedNumericHost Num(int x, int y, int w, decimal min, decimal max, decimal val)
    {
        var n = new RoundedNumericHost { Left = Dpi.S(x), Top = Dpi.S(y), Width = Dpi.S(w), Height = Dpi.S(30) };
        n.Minimum = min; n.Maximum = max; n.Value = val;
        n.ValueChanged += (_, _) => OnInputChanged();
        return n;
    }

    // ================= UI 构建 =================

    void BuildTopBar()
    {
        _topBar = new SmoothPanel { Left = Dpi.S(12), Top = Dpi.S(10), Width = Dpi.S(1210), Height = Dpi.S(56), Radius = 18 };

        _title = new Label
        {
            Text = "◈ Pattern Studio",
            Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold),
            AutoSize = true, Left = Dpi.S(20), Top = Dpi.S(13),
        };

        // 页签/主题/退出：宿主自绘按钮（单绘制表面，无子控件黑边可能）
        _topBtns = new PaintedButtonHost { Left = Dpi.S(235), Top = Dpi.S(8), Width = Dpi.S(940), Height = Dpi.S(40), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
        _itPageStd = _topBtns.Add("标准图案", () => SwitchTo(0), tag: "std");
        _itPageFlk = _topBtns.Add("重载画面", () => SwitchTo(1), tag: "flk");
        _itPageGamma = _topBtns.Add("Gamma 调试", () => SwitchTo(2), tag: "gamma");
        _itPageMark = _topBtns.Add("标识图片", () => SwitchTo(3), tag: "mark");
        _itTheme = _topBtns.Add("主题：荔枝紫", DoSwitchTheme);
        _itExit = _topBtns.Add("退出", Close, outline: true);
        _itPageStd.Selected = true;
        _topBtns.Resize += (_, _) => LayoutTopButtons();
        _topBtns.ParentChanged += (_, _) => LayoutTopButtons();

        _topBar.Controls.AddRange(new Control[] { _title, _topBtns });
        Controls.Add(_topBar);
    }

    void LayoutTopButtons()
    {
        int w = _topBtns.Width;
        _itPageStd.Rect = new Rectangle(0, Dpi.S(3), Dpi.S(100), Dpi.S(34));
        _itPageFlk.Rect = new Rectangle(Dpi.S(106), Dpi.S(3), Dpi.S(96), Dpi.S(34));
        _itPageGamma.Rect = new Rectangle(Dpi.S(208), Dpi.S(3), Dpi.S(108), Dpi.S(34));
        _itPageMark.Rect = new Rectangle(Dpi.S(322), Dpi.S(3), Dpi.S(96), Dpi.S(34));
        _itExit.Rect = new Rectangle(Math.Max(Dpi.S(430), w - Dpi.S(70)), Dpi.S(3), Dpi.S(70), Dpi.S(34));
        _itTheme.Rect = new Rectangle(Math.Max(Dpi.S(430), w - Dpi.S(70)) - Dpi.S(142), Dpi.S(3), Dpi.S(130), Dpi.S(34));
        _topBtns.Invalidate();
    }

    void DoSwitchTheme()
    {
        Theme.Apply(!Theme.Purple);
        _itTheme.Text = $"主题：{Theme.Name}";
        ApplyTheme();
        _previewPanel.Invalidate();
    }

    void BuildLeftPanel()
    {
        _leftPanel = new SmoothPanel { Left = Dpi.S(12), Top = Dpi.S(74), Width = Dpi.S(330), Height = Dpi.S(700), Radius = 18 };
        Controls.Add(_leftPanel);

        // ---- 分辨率（两页共用） ----
        _leftPanel.Controls.Add(GroupLabel("分辨率 / Resolution Selection", 18, 12));
        _presetCombo = new ComboBox
        {
            Left = Dpi.S(18), Top = Dpi.S(38), Width = Dpi.S(232), Height = Dpi.S(28),
            DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9.5f),
        };
        _presetCombo.SelectedIndexChanged += (_, _) => OnPresetSelected();
        _presetOps = new PaintedButtonHost { Left = Dpi.S(254), Top = Dpi.S(37), Width = Dpi.S(72), Height = Dpi.S(30) };
        _itAddPreset = _presetOps.Add("＋", AddCustomPreset, outline: true, radius: 9);
        _itDelPreset = _presetOps.Add("－", RemoveCustomPreset, outline: true, radius: 9);
        _itAddPreset.Rect = new Rectangle(0, 0, Dpi.S(34), Dpi.S(30));
        _itDelPreset.Rect = new Rectangle(Dpi.S(38), 0, Dpi.S(34), Dpi.S(30));
        _presetOps.Invalidate();

        _numW = Num(126, 74, 110, 16, 16384, 320);
        _numH = Num(126, 108, 110, 16, 16384, 240);
        _leftPanel.Controls.Add(ParamLabel("宽 W", 24, 80));
        _leftPanel.Controls.Add(ParamLabel("高 H", 24, 114));
        _leftPanel.Controls.AddRange(new Control[] { _presetCombo, _presetOps, _numW, _numH });

        // ---- 页面容器（同一位置切换） ----
        _pageStd = new SmoothPanel { Left = 0, Top = Dpi.S(150), Width = Dpi.S(330), Height = Dpi.S(550), Radius = 0, DrawBorder = false };
        _pageFlk = new SmoothPanel { Left = 0, Top = Dpi.S(150), Width = Dpi.S(330), Height = Dpi.S(550), Radius = 0, DrawBorder = false };
        _pageGamma = new SmoothPanel { Left = 0, Top = Dpi.S(150), Width = Dpi.S(330), Height = Dpi.S(550), Radius = 0, DrawBorder = false };
        _pageMark = new SmoothPanel { Left = 0, Top = Dpi.S(150), Width = Dpi.S(330), Height = Dpi.S(550), Radius = 0, DrawBorder = false };
        _pageFlk.Visible = false;
        _pageGamma.Visible = false;
        _pageMark.Visible = false;
        _leftPanel.Controls.AddRange(new Control[] { _pageStd, _pageFlk, _pageGamma, _pageMark });

        BuildPageStandard();
        BuildPageFlicker();
        BuildPageGamma();
        BuildPageMark();
    }

    void BuildPageStandard()
    {
        _pageStd.Controls.Add(GroupLabel("图案 / Pattern Selection", 18, 6));
        // 图案网格：宿主自绘（2 列，16+ 图案 = 9 行，行高 26 压缩以避免侵入参数区）
        _patternGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(32), Width = Dpi.S(306), Height = Dpi.S(256) };
        foreach (var (k, name) in PatternList)
            _patternGrid.Add(name, () => SelectPattern(k), tag: k, outline: true);
        _patternGrid.LayoutFlow(2, 146, 26, 4, 2);
        _pageStd.Controls.Add(_patternGrid);

        // 参数区：按所选图案动态显示（LayoutParams），只出现当前图案相关的控件
        _pageStd.Controls.Add(GroupLabel("参数 / Parameters", 18, 290));
        ComboBox Combo(int w, object[] items, int sel, EventHandler onChanged)
        {
            var c = new ComboBox
            {
                Width = Dpi.S(w), Height = Dpi.S(28),
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9f),
            };
            c.Items.AddRange(items);
            c.SelectedIndex = sel;
            c.SelectedIndexChanged += onChanged;
            return c;
        }

        void P(string key, string label, Control ctl)
        {
            var lb = ParamLabel(label, 18, 314);
            ctl.Left = Dpi.S(104); ctl.Top = Dpi.S(310);
            _paramMap[key] = (lb, ctl);
            _pageStd.Controls.Add(lb);
            _pageStd.Controls.Add(ctl);
        }

        _numGray = Num(0, 0, 70, 0, 255, 128);
        P("gray", "Gray level", _numGray);
        _numPitch = Num(0, 0, 70, 1, 200, 4);
        P("pitch", "Pitch (px)", _numPitch);
        _numColumns = Num(0, 0, 70, 2, 32, 8);
        P("cols", "Bar count", _numColumns);
        _comboSteps = Combo(70, new object[] { "64 阶", "128 阶", "256 阶" }, 0, (_, _) => Generate());
        P("steps", "灰阶数", _comboSteps);
        _comboChannel = Combo(70, new object[] { "灰", "红 R", "绿 G", "蓝 B" }, 0, (_, _) => Generate());
        P("channel", "颜色通道", _comboChannel);
        _chkBgr = new CheckBox { Text = "BGR 反转", AutoSize = true };
        _chkBgr.CheckedChanged += (_, _) => Generate();
        P("bgr", "", _chkBgr);

        _comboWinMarginV = Combo(70, new object[] { "1/3", "1/4", "1/5", "自定义" }, 0,
            (_, _) => { _numWinPxV.Enabled = _comboWinMarginV.SelectedIndex == 3; Generate(); });
        P("winmv", "上下距边", _comboWinMarginV);
        _comboWinMarginH = Combo(70, new object[] { "1/3", "1/4", "1/5", "自定义" }, 0,
            (_, _) => { _numWinPxH.Enabled = _comboWinMarginH.SelectedIndex == 3; Generate(); });
        P("winmh", "左右距边", _comboWinMarginH);
        _numWinPxV = Num(0, 0, 70, 0, 8192, 50);
        _numWinPxV.Enabled = false;
        P("winpv", "自定义上", _numWinPxV);
        _numWinPxH = Num(0, 0, 70, 0, 8192, 50);
        _numWinPxH.Enabled = false;
        P("winph", "自定义左", _numWinPxH);
        _numWinGap = Num(0, 0, 70, 0, 8192, 50);
        P("wingap", "2窗间距", _numWinGap);
        _swWinColor = new ColorSwatch { Value = Color.White };
        _swWinColor.ColorPicked += () => Generate();
        P("wincolor", "窗颜色", _swWinColor);
        _swWinBg = new ColorSwatch { Value = Color.FromArgb(128, 128, 128) };
        _swWinBg.ColorPicked += () => Generate();
        P("winbg", "底色", _swWinBg);

        _numChessC = Num(0, 0, 70, 1, 4096, 8);
        P("chessc", "棋盘横向格", _numChessC);
        _numChessR = Num(0, 0, 70, 1, 4096, 8);
        P("chessr", "棋盘竖向格", _numChessR);

        // WAKU 边框：四边颜色 + 边框宽度（中心固定灰 128）
        _swWakuT = new ColorSwatch { Value = Color.Red };
        _swWakuT.ColorPicked += () => Generate();
        P("wakut", "上边颜色", _swWakuT);
        _swWakuB = new ColorSwatch { Value = Color.Lime };
        _swWakuB.ColorPicked += () => Generate();
        P("wakub", "下边颜色", _swWakuB);
        _swWakuL = new ColorSwatch { Value = Color.Blue };
        _swWakuL.ColorPicked += () => Generate();
        P("wakul", "左边颜色", _swWakuL);
        _swWakuR = new ColorSwatch { Value = Color.White };
        _swWakuR.ColorPicked += () => Generate();
        P("wakur", "右边颜色", _swWakuR);
        _numWakuW = Num(0, 0, 70, 1, 4096, 20);
        P("wakuw", "边框宽度(px)", _numWakuW);

        // ColorBar Scale：8 条色的排列顺序（客户可自行修改，字母 W/Y/C/G/M/R/B/K）
        _txtSeq = new TextBox
        {
            Width = Dpi.S(212), Height = Dpi.S(26),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 10f),
            MaxLength = 40,
            Text = PatternGen.DefaultScaleOrder,
        };
        _txtSeq.TextChanged += (_, _) => Generate();
        P("seq", "色序", _txtSeq);
        _lblSeqHint = new Label
        {
            Text = "按左→右填写 8 条色，字母：W 白 / Y 黄 / C 青 / G 绿 / M 品红 / R 红 / B 蓝 / K 黑\n"
                 + "可加空格或逗号分隔；不足 8 个自动循环补齐，多余字符自动忽略。",
            Left = Dpi.S(18), Top = Dpi.S(380), Width = Dpi.S(300), Height = Dpi.S(42), AutoSize = false,
            Font = new Font("Microsoft YaHei UI", 8f),
            Visible = false,
        };
        _pageStd.Controls.Add(_lblSeqHint);

        LayoutParams();
    }

    /// <summary>各图案对应的参数单元（顺序即显示顺序，两列排布）。</summary>
    static string[] ParamsForKind(PatKind k) => k switch
    {
        // ColorBar 固定 8 条，Bar count 参数已移除
        PatKind.ColorBarH or PatKind.ColorBarV => new[] { "bgr" },
        PatKind.GrayScaleH or PatKind.GrayScaleV => new[] { "steps", "channel" },
        PatKind.FullGray => new[] { "gray", "channel", "bgr" },
        PatKind.RgbGradH or PatKind.RgbGradV => new[] { "bgr" },
        PatKind.WrgbGradH or PatKind.WrgbGradV or PatKind.WrgbGradLong => new[] { "bgr" },
        PatKind.ColorBarScale => new[] { "seq", "bgr" },
        PatKind.Waku => new[] { "wakuw", "wakut", "wakub", "wakul", "wakur" },
        PatKind.TouchPanel => new[] { "pitch" },
        PatKind.Window1 => new[] { "winmv", "winmh", "winpv", "winph", "winbg", "wincolor" },
        PatKind.Window2 => new[] { "winmv", "winmh", "winpv", "winph", "wingap", "winbg", "wincolor" },
        PatKind.Chessboard => new[] { "chessc", "chessr" },
        _ => new string[0],
    };

    /// <summary>按当前图案隐藏无关参数，仅显示相关项（两列，自上而下；"seq" 独占整行）。</summary>
    void LayoutParams()
    {
        foreach (var (lb, ctl) in _paramMap.Values)
        {
            lb.Visible = false;
            ctl.Visible = false;
        }
        if (_lblSeqHint != null) _lblSeqHint.Visible = _current == PatKind.ColorBarScale && !_flickerPage;

        var keys = ParamsForKind(_current);
        int row = 0, col = 0;
        int rowH = Dpi.S(30);
        foreach (var k in keys)
        {
            if (!_paramMap.TryGetValue(k, out var unit)) continue;
            bool fullRow = k == "seq";                       // 色序输入独占整行
            if (fullRow && col != 0) { row++; col = 0; }
            int y = Dpi.S(314) + row * rowH;
            unit.lbl.Visible = true;
            unit.ctl.Visible = true;
            if (fullRow)
            {
                unit.lbl.Left = Dpi.S(18);
                unit.lbl.Top = y + Dpi.S(6);
                unit.ctl.Left = Dpi.S(104);
                unit.ctl.Top = y;
                unit.ctl.Width = Dpi.S(220);
                row++;
                col = 0;
            }
            else
            {
                unit.lbl.Left = col == 0 ? Dpi.S(18) : Dpi.S(178);
                unit.lbl.Top = y + Dpi.S(6);
                unit.ctl.Left = col == 0 ? Dpi.S(104) : Dpi.S(248);
                unit.ctl.Top = y;
                col++;
                if (col == 2) { col = 0; row++; }
            }
        }
    }

    void BuildPageFlicker()
    {
        _pageFlk.Controls.Add(GroupLabel("排列周期", 18, 8));
        _numPeriod = Num(112, 2, 80, 3, 24, 9);
        _numPeriod.ValueChanged += (_, _) =>
        {
            int v = (int)_numPeriod.Value;
            _editor.Period = v;
            if ((int)_numPeriod.Value != _editor.Period) _numPeriod.Value = _editor.Period;
            _lblArrDesc.Text = "自定义排列 · " + PatternText();
            Generate();
        };
        _pageFlk.Controls.Add(_numPeriod);
        var lblPeriod = ParamLabel("子像素列 × 像素行", 200, 10);
        _pageFlk.Controls.Add(lblPeriod);

        _editor = new CellGridEditor { Left = Dpi.S(18), Top = Dpi.S(36), Width = Dpi.S(294), Height = Dpi.S(176), Radius = 12 };
        _editor.Changed += () =>
        {
            if (!_presetLock)
                _lblArrDesc.Text = $"自定义排列｜{PatternText()}｜亮 {_numBright.Value} / 暗 {_numFlip.Value}";
            Generate();
        };
        _pageFlk.Controls.Add(_editor);

        // 当前画面技术说明（按《对于重载画面的理解》的术语）：加高显示区，保证长句完整显示
        _lblArrDesc = new Label
        {
            Left = Dpi.S(20), Top = Dpi.S(214), Width = Dpi.S(290), Height = Dpi.S(58), AutoEllipsis = false,
            Font = new Font("Microsoft YaHei UI", 8.5f),
        };
        _pageFlk.Controls.Add(_lblArrDesc);

        _pageFlk.Controls.Add(GroupLabel("排列预设 / Arrangement", 18, 280));
        // 预设网格：宿主自绘（3 列 × 96x30）
        _arrGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(304), Width = Dpi.S(306), Height = Dpi.S(104) };
        foreach (var pr in ArrPresets.All)
            _arrGrid.Add(pr.Name, () => ApplyArrangement(pr), tag: pr, outline: true);
        _arrGrid.LayoutFlow(3, 96, 30, 4, 4);
        _pageFlk.Controls.Add(_arrGrid);

        _numFlip = Num(146, 416, 112, 0, 255, 0);
        _numBright = Num(146, 448, 112, 0, 255, 127);
        _pageFlk.Controls.Add(ParamLabel("暗子像素灰度", 24, 422));
        _pageFlk.Controls.Add(ParamLabel("亮子像素灰度", 24, 454));
        _chkBgrFlk = new CheckBox { Text = "BGR 反转", Left = Dpi.S(20), Top = Dpi.S(480), AutoSize = true };
        _chkBgrFlk.CheckedChanged += (_, _) => Generate();
        _pageFlk.Controls.Add(_chkBgrFlk);
        _pageFlk.Controls.AddRange(new Control[] { _numFlip, _numBright });

        ApplyArrangement(ArrPresets.All[0], false);   // 默认 1dot（127 / 0）
    }

    /// <summary>Gamma 调试页：灰阶调试画面（横向/竖向）与一键固定灰阶两块功能区错开布局。</summary>
    void BuildPageGamma()
    {
        // ---- 区块一：灰阶调试画面（0-255 连续灰阶 + 中轴刻度，规则同 grayscale_chart.py） ----
        _pageGamma.Controls.Add(GroupLabel("灰阶调试画面 / Gamma Ramp", 18, 6));
        _gammaGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(32), Width = Dpi.S(306), Height = Dpi.S(72) };
        _gammaGrid.Add("横向灰阶 0-255", () => SelectGamma(PatKind.GammaRampH), tag: PatKind.GammaRampH, outline: true);
        _gammaGrid.Add("竖向灰阶 0-255", () => SelectGamma(PatKind.GammaRampV), tag: PatKind.GammaRampV, outline: true);
        _gammaGrid.Add("保存横+竖两张", SaveGammaBoth, outline: true);
        _gammaGrid.LayoutFlow(2, 146, 32, 4, 4);
        _pageGamma.Controls.Add(_gammaGrid);
        _gammaGrid.Items[0].Selected = true;          // 默认横向
        _pageGamma.Controls.Add(new Label
        {
            Text = "· 每阶 1 小刻度、每 4 阶 1 大刻度并标数字；<512px 省略小刻度\n"
                 + "· 「保存横+竖两张」输出 灰阶_横向/竖向_0-255_宽x高.bmp",
            Left = Dpi.S(18), Top = Dpi.S(112), Width = Dpi.S(300), Height = Dpi.S(40), AutoSize = false,
            Font = new Font("Microsoft YaHei UI", 8f),
        });

        // ---- 区块二：一键固定灰阶（每条目一张纯色画面，与上方调试画面错开） ----
        _pageGamma.Controls.Add(GroupLabel("一键固定灰阶 / Fixed Gray", 18, 162));
        _fxGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(188), Width = Dpi.S(306), Height = Dpi.S(36) };
        _fxGrid.Add("一键生成", SelectFixedGray, tag: "gen", outline: true);
        _fxGrid.Add("一键保存", SaveFixedGrayFolder, tag: "save", outline: true);
        _fxGrid.LayoutFlow(2, 146, 32, 4, 4);
        _pageGamma.Controls.Add(_fxGrid);

        var tip = new Label
        {
            Text = "格式: W255,R232,R137,G123,B186（字母+灰阶，逗号分隔）",
            Left = Dpi.S(18), Top = Dpi.S(232), Width = Dpi.S(300), Height = Dpi.S(18), AutoSize = false,
            Font = new Font("Microsoft YaHei UI", 8f),
        };
        _pageGamma.Controls.Add(tip);
        _txtFixedGray = new TextBox { Left = Dpi.S(18), Top = Dpi.S(252), Width = Dpi.S(288), Text = "W255,W232,R232,R137,G123,G219,B186,B192" };
        _txtFixedGray.TextChanged += (_, _) => { if (_fixedGray) Generate(); };
        _pageGamma.Controls.Add(_txtFixedGray);
        _pageGamma.Controls.Add(new Label
        {
            Text = "· 每条目一张全屏 24bit BMP，左上角距边 10px 标注（字号随分辨率自适应）\n"
                 + "· 暗画面白字 / 亮画面黑字（亮度 127 分界）\n"
                 + "· 预览按条目数自动排成 2x2 / 3x3 / 4x4 阵列\n"
                 + "· 一键保存文件名: 条目_宽x高.bmp（如 G127_1268x360.bmp）",
            Left = Dpi.S(18), Top = Dpi.S(284), Width = Dpi.S(300), Height = Dpi.S(76), AutoSize = false,
            Font = new Font("Microsoft YaHei UI", 8f),
        });
    }

    /// <summary>标识图片页：底色/字色色块 + 字符 + 预设 + 3×3 九宫格位置选择。</summary>
    void BuildPageMark()
    {
        _pageMark.Controls.Add(GroupLabel("标识图片 / Mark Image", 18, 6));

        // 底色与字色同一行：直接点击色块弹颜色对话框，无右侧输入框
        _pageMark.Controls.Add(ParamLabel("底色", 18, 40));
        _swMarkBg = new ColorSwatch { Value = Color.White, Left = Dpi.S(54), Top = Dpi.S(33), Width = Dpi.S(110) };
        _swMarkBg.ColorPicked += () => { ClearMarkPreset(); Generate(); };
        _pageMark.Controls.Add(_swMarkBg);

        _pageMark.Controls.Add(ParamLabel("字色", 176, 40));
        _swMarkFg = new ColorSwatch { Value = Color.Black, Left = Dpi.S(212), Top = Dpi.S(33), Width = Dpi.S(106) };
        _swMarkFg.ColorPicked += () => { ClearMarkPreset(); Generate(); };
        _pageMark.Controls.Add(_swMarkFg);

        _pageMark.Controls.Add(ParamLabel("字符", 18, 75));
        _txtMarkText = new TextBox
        {
            Left = Dpi.S(62), Top = Dpi.S(68), Width = Dpi.S(242), Height = Dpi.S(28), Text = "A",
            Font = new Font("Microsoft YaHei UI", 10f),
        };
        _txtMarkText.TextChanged += (_, _) => { if (!_presetLock) ClearMarkPreset(); Generate(); };
        _pageMark.Controls.Add(_txtMarkText);

        // 字号滑轨：最小 10%，最大由字符与分辨率动态限制为「整屏能完整显示字符」的上限
        _pageMark.Controls.Add(ParamLabel("字号", 18, 110));
        _tbMarkSize = new TrackBar
        {
            Left = Dpi.S(62), Top = Dpi.S(102), Width = Dpi.S(196), Height = Dpi.S(28),
            Maximum = 90, Minimum = 10, Value = (int)Math.Round(MarkImageGen.DefaultSizeRatio * 100),
            TickFrequency = 10, LargeChange = 10, SmallChange = 1,
        };
        _lblMarkSize = new Label
        {
            Left = Dpi.S(264), Top = Dpi.S(110), Width = Dpi.S(44), Height = Dpi.S(20), AutoSize = false,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Consolas", 9f),
        };
        _lblMarkSize.Text = _tbMarkSize.Value + "%";
        _tbMarkSize.ValueChanged += (_, _) =>
        {
            if (_markSizeLock) return;
            _lblMarkSize.Text = _tbMarkSize.Value + "%";
            Generate();
        };
        _pageMark.Controls.AddRange(new Control[] { _tbMarkSize, _lblMarkSize });

        // 预设标识图片：OK 安全色 / NG 警告色
        _pageMark.Controls.Add(GroupLabel("预设 / Presets", 18, 140));
        _markPresetGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(162), Width = Dpi.S(306), Height = Dpi.S(96) };
        foreach (var pr in MarkPresets)
            _markPresetGrid.Add(pr.Name, () => ApplyMarkPreset(pr.Name), tag: pr.Name, outline: true);
        _markPresetGrid.LayoutFlow(2, 146, 28, 4, 4);
        _pageMark.Controls.Add(_markPresetGrid);
        RefreshMarkPresets();

        // 3×3 位置选择（默认仅左上角）
        _pageMark.Controls.Add(GroupLabel("九宫格位置 / 3×3", 18, 266));
        string[] posNames = { "左上", "中上", "右上", "左中", "中心", "右中", "左下", "中下", "右下" };
        _markGrid = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(288), Width = Dpi.S(306), Height = Dpi.S(138) };
        for (int i = 0; i < 9; i++)
        {
            int idx = i;
            _markGrid.Add(posNames[i], () =>
            {
                _markCells[idx] = !_markCells[idx];
                ApplyMarkGrid();
                Generate();
            }, outline: true);
        }
        _markGrid.LayoutFlow(3, 98, 42, 4, 4);
        _pageMark.Controls.Add(_markGrid);
        ApplyMarkGrid();

        _markOps = new PaintedButtonHost { Left = Dpi.S(12), Top = Dpi.S(434), Width = Dpi.S(306), Height = Dpi.S(34) };
        _markOps.Add("全选", () => { SetMarkCells(true); Generate(); }, outline: true, radius: 9);
        _markOps.Add("清空", () => { SetMarkCells(false); Generate(); }, outline: true, radius: 9);
        _markOps.Add("生成标识图片", Generate, radius: 9);
        _markOps.Items[0].Rect = new Rectangle(0, 0, Dpi.S(68), Dpi.S(32));
        _markOps.Items[1].Rect = new Rectangle(Dpi.S(76), 0, Dpi.S(68), Dpi.S(32));
        _markOps.Items[2].Rect = new Rectangle(Dpi.S(152), 0, Dpi.S(152), Dpi.S(32));
        _pageMark.Controls.Add(_markOps);
        _markOps.Invalidate();

        _pageMark.Controls.Add(new Label
        {
            Text = "· 点击色块选底色/字色；位置默认仅左上角\n"
                 + "· 字号下限 10%，上限自动限制为整屏完整显示",
            Left = Dpi.S(18), Top = Dpi.S(474), Width = Dpi.S(300), Height = Dpi.S(34), AutoSize = false,
            Font = new Font("Microsoft YaHei UI", 8f),
        });
    }

    void ClearMarkPreset()
    {
        _markPreset = null;
        RefreshMarkPresets();
    }

    void RefreshMarkPresets()
    {
        if (_markPresetGrid == null) return;
        foreach (var it in _markPresetGrid.Items)
            it.Selected = it.Tag is string s && s == _markPreset;
        _markPresetGrid.RefreshTheme();
    }

    void ApplyMarkPreset(string name)
    {
        var pr = MarkPresets.FirstOrDefault(x => x.Name == name);
        if (pr.Name == null) return;
        _presetLock = true;
        _swMarkBg.Value = pr.Bg;
        _swMarkFg.Value = pr.Fg;
        _txtMarkText.Text = pr.Name;
        _presetLock = false;
        _markPreset = name;
        RefreshMarkPresets();
        Generate();
    }

    void ApplyMarkGrid()
    {
        for (int i = 0; i < 9; i++) _markGrid.Items[i].Selected = _markCells[i];
        _markGrid.RefreshTheme();
    }

    void SetMarkCells(bool v)
    {
        for (int i = 0; i < 9; i++) _markCells[i] = v;
        ApplyMarkGrid();
    }

    void SelectGamma(PatKind k)
    {
        _gammaKind = k;
        _fixedGray = false;
        foreach (var it in _gammaGrid.Items)
            it.Selected = it.Tag is PatKind pk && pk == k;
        foreach (var it in _fxGrid.Items)
            it.Selected = false;
        _gammaGrid.RefreshTheme();
        _fxGrid.RefreshTheme();
        Generate();
    }

    /// <summary>切换到固定灰阶模式：按输入串生成多张画面，预览显示阵列。</summary>
    void SelectFixedGray()
    {
        _fixedGray = true;
        foreach (var it in _gammaGrid.Items)
            it.Selected = false;
        foreach (var it in _fxGrid.Items)
            it.Selected = it.Tag as string == "gen";
        _gammaGrid.RefreshTheme();
        _fxGrid.RefreshTheme();
        Generate();
    }

    /// <summary>一键保存固定灰阶：选目录后每条目存一张 BMP（文件名 条目_宽x高.bmp）。</summary>
    void SaveFixedGrayFolder()
    {
        if (!FixedGrayGen.TryParse(_txtFixedGray?.Text, out var items, out var err))
        {
            _lblStatus.Text = "固定灰阶: " + err;
            return;
        }
        _fixedItems = items;
        using var fbd = new FolderBrowserDialog
        {
            Description = $"选择保存目录（将保存 {items.Count} 张 24bit BMP，文件名如 G127_1268x360.bmp）",
            ShowNewFolderButton = true,
        };
        if (fbd.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var p = CurrentParams();
            int saved = 0;
            foreach (var it in items)
            {
                using var bmp = FixedGrayGen.Render(it, p.W, p.H);
                Bmp24.Save(bmp, Path.Combine(fbd.SelectedPath, $"{it.Label}_{p.W}x{p.H}.bmp"));
                saved++;
            }
            _lblStatus.Text = $"已保存 {saved} 张 24bit BMP 到 {fbd.SelectedPath}";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "保存失败: " + ex.Message;
        }
    }

    /// <summary>一次保存横向 + 竖向两张 Gamma 调试 BMP（同目录，文件名与 py 一致）。</summary>
    void SaveGammaBoth()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "保存 Gamma 调试 BMP（选第一张，另一张自动存同目录）",
            Filter = "Bitmap (*.bmp)|*.bmp",
            FileName = BuildFileName(),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        string dir = Path.GetDirectoryName(dlg.FileName);
        try
        {
            int saved = 0;
            foreach (var k in new[] { PatKind.GammaRampH, PatKind.GammaRampV })
            {
                var p = CurrentParams();
                using var bmp = PatternGen.Generate(k, p);
                Bmp24.Save(bmp, Path.Combine(dir, GammaFileName(k, p)));
                saved++;
            }
            _lblStatus.Text = $"已保存 {saved} 张 24bit BMP（横向 + 竖向）";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "保存失败: " + ex.Message;
        }
    }

    Label _lblArrDesc;
    ArrPreset _arrPreset = ArrPresets.All[0];

    /// <summary>当前排列的文字描述（周期 子像素列 × 像素行）。</summary>
    string PatternText()
    {
        int per = _editor?.Period ?? 9;
        return $"{per} 子像素列 × {per} 像素行（{per / 3} 像素宽）";
    }

    /// <summary>BGR 反转按当前页取值（标准页 / Flicker 页各自独立）。</summary>
    bool BgrChecked => _flickerPage ? _chkBgrFlk.Checked : _chkBgr.Checked;

    /// <summary>
    /// 应用排列预设：按预设自带周期、亮/暗灰度重建网格。
    /// 标准画面（1dot/3dot/6dot/12dot/Flicker/1×1 bar）的灰度与极性来自
    /// 《对于重载画面的理解》：点翻转类 127/0，1×1 bar 为 255/0。
    /// </summary>
    void ApplyArrangement(ArrPreset pr, bool regenerate = true)
    {
        _arrPreset = pr;
        _presetLock = true;
        _numPeriod.Value = pr.Period;
        _editor.Period = pr.Period;
        _numBright.Value = pr.Bright;
        _numFlip.Value = pr.Dark;
        _editor.Apply(pr.Cells);
        _presetLock = false;

        _lblArrDesc.Text = $"{pr.Title}｜{pr.Desc}";
        if (regenerate) Generate();
    }

    /// <summary>按名字应用预设（CLI 自检用）。</summary>
    void ApplyArrangement(string name)
    {
        var pr = ArrPresets.All.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (pr != null) ApplyArrangement(pr);
    }

    void BuildBottomBar()
    {
        _bottomBar = new SmoothPanel
        {
            Left = Dpi.S(12), Top = Dpi.S(782), Width = Dpi.S(1210), Height = Dpi.S(56), Radius = 16,
        };
        _bottomBtns = new PaintedButtonHost { Left = Dpi.S(16), Top = Dpi.S(11), Width = Dpi.S(294), Height = Dpi.S(34) };
        _itGenerate = _bottomBtns.Add("生成图案  Generate", () => Generate());
        _itSave = _bottomBtns.Add("保存 BMP", () => SaveBmp(), outline: true);
        _itGenerate.Rect = new Rectangle(0, 0, Dpi.S(175), Dpi.S(34));
        _itSave.Rect = new Rectangle(Dpi.S(184), 0, Dpi.S(110), Dpi.S(34));
        _bottomBtns.Invalidate();
        _lblStatus = new Label
        {
            Left = Dpi.S(330), Top = Dpi.S(18), Width = Dpi.S(760), Height = Dpi.S(24), AutoEllipsis = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };
        _bottomBar.Controls.AddRange(new Control[] { _bottomBtns, _lblStatus });
        Controls.Add(_bottomBar);
    }

    void BuildPreview()
    {
        _previewPanel = new SmoothPanel
        {
            Left = Dpi.S(354), Top = Dpi.S(74), Width = Dpi.S(868), Height = Dpi.S(700), Radius = 18, DrawBorder = false,
        };
        _previewPanel.Paint += PreviewPaint;
        Controls.Add(_previewPanel);

        var note = _lblFileName = new Label
        {
            Text = "",
            AutoSize = true, Left = Dpi.S(16),
        };
        _previewPanel.Controls.Add(note);
        _previewPanel.Resize += (_, _) => note.Top = _previewPanel.Height - Dpi.S(30);
        note.Top = _previewPanel.Height - Dpi.S(30);
    }

    // ================= 主题 =================

    void ApplyTheme()
    {
        BackColor = Theme.Background;

        foreach (var p in new[] { _topBar, _leftPanel, _bottomBar, _pageStd, _pageFlk, _pageGamma, _pageMark })
            p.BackColor = Theme.Surface;

        _previewPanel.BackColor = Theme.PreviewBg;
        _title.ForeColor = Theme.TextMain;
        _lblStatus.ForeColor = Theme.TextSub;
        _presetCombo.BackColor = Theme.Surface;
        _presetCombo.ForeColor = Theme.TextMain;

        // 宿主按钮：底色 = Surface，单色铺底与父面板内部完全一致
        foreach (var h in new[] { _topBtns, _presetOps, _patternGrid, _arrGrid, _gammaGrid, _fxGrid, _markPresetGrid, _markGrid, _markOps, _bottomBtns })
        {
            if (h == null) continue;
            h.BackColor = Theme.Surface;
            h.RefreshTheme();
        }

        foreach (Control c in _leftPanel.Controls)
            StyleChild(c);
        foreach (var page in new[] { _pageStd, _pageFlk, _pageGamma })
            foreach (Control c in page.Controls)
                StyleChild(c);

        _itPageStd.Selected = !_flickerPage && !_gammaPage && !_markPage;
        _itPageFlk.Selected = _flickerPage;
        _itPageGamma.Selected = _gammaPage;
        _itPageMark.Selected = _markPage;
        _topBtns.RefreshTheme();

        foreach (Control c in _previewPanel.Controls)
            if (c is Label l) { l.ForeColor = Theme.TextSub; l.BackColor = Color.Transparent; }

        Invalidate(true);
    }

    void StyleChild(Control c)
    {
        switch (c)
        {
            case Label l:
                l.ForeColor = l.Font.Bold ? Theme.PrimaryDark : Theme.TextMain;
                break;
            case CheckBox chk:
                chk.ForeColor = Theme.TextMain;
                chk.BackColor = chk.Parent?.BackColor ?? Theme.Surface;
                break;
            case ComboBox cb:
                cb.BackColor = Theme.Surface;
                cb.ForeColor = Theme.TextMain;
                break;
            case TextBox tb:
                tb.BackColor = Theme.Surface;
                tb.ForeColor = Theme.TextMain;
                break;
            case TrackBar tr:
                tr.BackColor = Theme.Surface;
                break;
            case RoundedNumericHost h:
                h.BackColor = Theme.Background;
                h.Inner.BackColor = Theme.Background;
                h.Inner.ForeColor = Theme.TextMain;
                break;
        }
    }

    // ================= 页面切换 =================

    void SwitchPage(bool flicker) => SwitchTo(flicker ? 1 : 0);

    /// <summary>页签切换：0 = 标准图案，1 = 重载画面，2 = Gamma 调试。</summary>
    void SwitchTo(int mode)
    {
        _flickerPage = mode == 1;
        _gammaPage = mode == 2;
        _markPage = mode == 3;
        _pageStd.Visible = mode == 0;
        _pageFlk.Visible = mode == 1;
        _pageGamma.Visible = _gammaPage;
        _pageMark.Visible = _markPage;
        ApplyGammaResolutionLock();
        ApplyTheme();
        Generate();
    }

    /// <summary>Gamma 页分辨率按 py 设定放宽到 16~20000；其余页 16~16384（超限自动回落）。</summary>
    void ApplyGammaResolutionLock()
    {
        int max = _gammaPage ? 20000 : 16384;
        _numW.Maximum = max;
        _numH.Maximum = max;
    }

    /// <summary>供 CLI 自检：切到 Flicker 系列页，可同时应用排列预设。</summary>
    public void ShowFlickerPage(string preset = null)
    {
        SwitchTo(1);
        if (preset != null) ApplyArrangement(preset);
    }

    /// <summary>供 CLI 自检：切到 Gamma 调试页（可指定方向图案）。</summary>
    public void ShowGammaPage(PatKind kind = PatKind.GammaRampH)
    {
        SwitchTo(2);
        SelectGamma(kind);
    }

    /// <summary>供 CLI 自检：切到标识图片页（可指定底色/字符）。</summary>
    public void ShowMarkPage(string bg = null, string text = null, int? sizePct = null)
    {
        SwitchTo(3);
        if (!string.IsNullOrEmpty(bg) && MarkImageGen.TryParseBg(bg, out var r, out var g, out var b))
        {
            ClearMarkPreset();
            _swMarkBg.Value = Color.FromArgb(r, g, b);
        }
        if (text != null) { ClearMarkPreset(); _txtMarkText.Text = text; }
        SyncMarkSizeLimit(CurrentParams());
        if (sizePct.HasValue) _tbMarkSize.Value = Compat.Clamp(sizePct.Value, _tbMarkSize.Minimum, _tbMarkSize.Maximum);
        Generate();
    }

    /// <summary>供 CLI 自检：直接应用某个标识预设。</summary>
    public void TestMarkPreset(string name) => ApplyMarkPreset(name);

    /// <summary>供 CLI 自检：切到 Gamma 页固定灰阶模式。</summary>
    public void TestFixedGray()
    {
        SwitchTo(2);
        SelectFixedGray();
    }

    /// <summary>供 CLI 自检：直接切换主题。</summary>
    public void TestTheme(bool purple)
    {
        Theme.Apply(purple);
        _itTheme.Text = $"主题：{Theme.Name}";
        ApplyTheme();
        _previewPanel.Invalidate();
    }

    /// <summary>供 CLI 自检：回到标准页并选中指定图案（触发参数动态布局）。</summary>
    public void TestSelect(PatKind k)
    {
        SwitchPage(false);
        SelectPattern(k);
    }

    // ================= 分辨率预设 =================

    void RebuildPresets()
    {
        _presetLock = true;
        int keep = _presetCombo.SelectedIndex;
        _presetCombo.Items.Clear();
        _presetCombo.Items.Add("自定义 (W/H ≥ 240)");
        foreach (var (w, h) in DefaultPresets) _presetCombo.Items.Add($"{w} x {h}");
        foreach (var (w, h) in _customPresets.Items) _presetCombo.Items.Add($"{w} x {h}  ★");
        _presetCombo.SelectedIndex = Math.Max(0, Math.Min(keep, _presetCombo.Items.Count - 1));
        _presetLock = false;
    }

    void OnPresetSelected()
    {
        if (_presetLock) return;
        int i = _presetCombo.SelectedIndex;
        if (i <= 0) return;
        (int w, int h) = i <= DefaultPresets.Length
            ? DefaultPresets[i - 1]
            : _customPresets.Items.ElementAt(i - DefaultPresets.Length - 1);
        _presetLock = true;
        _numW.Value = w;
        _numH.Value = h;
        _presetLock = false;
        Generate();
    }

    void AddCustomPreset()
    {
        int w = (int)_numW.Value, h = (int)_numH.Value;
        if (w < 240 || h < 240)
        {
            _lblStatus.Text = "Please input correct resolution!! H>=240 and W>=240";
            return;
        }
        if (_customPresets.Add(w, h))
        {
            _customPresets.Save();
            RebuildPresets();
            _lblStatus.Text = $"已添加常用分辨率 {w} x {h}";
        }
        else
        {
            _lblStatus.Text = "该分辨率已存在";
        }
    }

    void RemoveCustomPreset()
    {
        int i = _presetCombo.SelectedIndex;
        if (i <= DefaultPresets.Length)
        {
            _lblStatus.Text = "请先选中一个 ★ 自定义分辨率再删除";
            return;
        }
        var (w, h) = _customPresets.Items.ElementAt(i - DefaultPresets.Length - 1);
        _customPresets.Remove(w, h);
        _customPresets.Save();
        RebuildPresets();
        _lblStatus.Text = $"已删除常用分辨率 {w} x {h}";
    }

    // ================= 输出文件名 =================

    /// <summary>预计输出文件名：图案名称 + 参数 + 分辨率.bmp（与 SaveBmp 对话框一致）。</summary>
    string BuildFileName()
    {
        int w = _numW != null ? (int)_numW.Value : 0;
        int h = _numH != null ? (int)_numH.Value : 0;
        string name, param;

        if (_markPage)
        {
            var c = _swMarkBg?.Value ?? Color.White;
            string bg = $"{c.R:X2}{c.G:X2}{c.B:X2}";
            string txt = (_txtMarkText?.Text ?? "").Trim().Replace(' ', '_');
            name = "标识";
            var parts = new List<string>();
            parts.Add("bg" + bg);
            if (txt.Length > 0) parts.Add("txt" + txt);
            param = string.Join("_", parts);
        }
        else if (_gammaPage)
        {
            // Gamma 调试：文件名与 grayscale_chart.py 一致；固定灰阶显示条目汇总
            name = _fixedGray ? (_fixedItems is { Count: > 0 }
                        ? $"FixedGray_{_fixedItems[0].Label}_等{_fixedItems.Count}张"
                        : "FixedGray")
                   : GammaFileName(_gammaKind, null);
            param = "";
        }
        else if (_flickerPage)
        {
            // Flicker：预设名 + 亮/暗灰度 + 排列周期（子像素列）
            name = _arrPreset.Name.Replace('×', 'x').Replace(' ', '-');
            param = $"b{_numBright.Value}-d{_numFlip.Value}_p{_editor.Period}";
        }
        else
        {
            string bgr = BgrChecked ? "_BGR" : "";
            switch (_current)
            {
                case PatKind.ColorBarH: name = "ColorBarH"; param = bgr; break;   // 固定 8 条，无 Bar count
                case PatKind.ColorBarV: name = "ColorBarV"; param = bgr; break;
                case PatKind.GrayScaleH:
                case PatKind.GrayScaleV:
                    name = _current == PatKind.GrayScaleH ? "GrayScaleH" : "GrayScaleV";
                    param = $"{_comboSteps.SelectedItem?.ToString()?.Split(' ')[0]}gray_ch{ChannelName()}";
                    break;
                case PatKind.FullGray: name = "FullGray"; param = $"gl{_numGray.Value}_ch{ChannelName()}{bgr}"; break;
                case PatKind.RgbGradH: name = "RGBGradientH"; param = BgrChecked ? "BGR" : ""; break;
                case PatKind.RgbGradV: name = "RGBGradientV"; param = BgrChecked ? "BGR" : ""; break;
                case PatKind.WrgbGradH: name = "WRGBGradientH"; param = BgrChecked ? "BGR" : ""; break;
                case PatKind.WrgbGradV: name = "WRGBGradientV"; param = BgrChecked ? "BGR" : ""; break;
                case PatKind.WrgbGradLong: name = "WRGBGradientLong"; param = BgrChecked ? "BGR" : ""; break;
                case PatKind.Waku: name = "WAKU"; param = ""; break;   // 文件名不含四边颜色
                case PatKind.ColorBarScale:
                {
                    name = "ColorBarScale";
                    // 自定义色序才写入文件名（默认 KBRGWCYM 省略）
                    string seq = PatternGen.NormalizeScaleOrder(_txtSeq?.Text);
                    var parts = new List<string>();
                    if (seq != PatternGen.DefaultScaleOrder) parts.Add(seq);
                    if (BgrChecked) parts.Add("BGR");
                    param = string.Join("_", parts);
                    break;
                }
                case PatKind.TouchPanel: name = "TouchPanel"; param = $"pitch{_numPitch.Value}"; break;
                case PatKind.Window1:
                    name = "1Window";
                    param = $"top{WinModeText(_comboWinMarginV.SelectedIndex, (int)_numWinPxV.Value)}_left{WinModeText(_comboWinMarginH.SelectedIndex, (int)_numWinPxH.Value)}";
                    break;
                case PatKind.Window2:
                    name = "2Window";
                    param = $"top{WinModeText(_comboWinMarginV.SelectedIndex, (int)_numWinPxV.Value)}_left{WinModeText(_comboWinMarginH.SelectedIndex, (int)_numWinPxH.Value)}_gap{_numWinGap.Value}";
                    break;
                case PatKind.Chessboard: name = "Chessboard"; param = $"{_numChessC.Value}x{_numChessR.Value}"; break;
                default: name = PatternGen.Title(_current).Replace(' ', '_'); param = ""; break;
            }
        }
        return string.IsNullOrEmpty(param)
            ? $"{name}_{w}x{h}.bmp"
            : $"{name}_{param}_{w}x{h}.bmp";
    }

    /// <summary>Gamma 图案文件名（横向/竖向 0-255，与 grayscale_chart.py 输出命名一致）。分辨率可由 params 传入。</summary>
    string GammaFileName(PatKind k, PatParams? p)
    {
        int w = p?.W ?? (_numW != null ? (int)_numW.Value : 0);
        int h = p?.H ?? (_numH != null ? (int)_numH.Value : 0);
        return k == PatKind.GammaRampH
            ? $"灰阶_横向_0-255_{w}x{h}"
            : $"灰阶_竖向_0-255_{w}x{h}";
    }

    string ChannelName() => new[] { "gray", "R", "G", "B" }[Math.Max(0, _comboChannel?.SelectedIndex ?? 0)];

    static string WinModeText(int mode, int px) => mode switch
    {
        0 => "1-3", 1 => "1-4", 2 => "1-5", _ => $"px{px}",
    };

    // ================= 生成 =================

    void OnInputChanged()
    {
        if (_presetLock) return;
        ValidateCustomSize();
        if (_flickerPage && _lblArrDesc != null)
            _lblArrDesc.Text = $"自定义排列｜{PatternText()}｜亮 {_numBright.Value} / 暗 {_numFlip.Value}";
        Generate();
    }

    void ValidateCustomSize()
    {
        if (_presetCombo.SelectedIndex != 0) return;
        if (_gammaPage)
        {
            // Gamma 页按 py 规则：边长 <256px 仅提示灰阶合并，不阻断
            if (_numW.Value < 256 || _numH.Value < 256)
                _lblStatus.Text = "边长 < 256px：部分灰阶会被合并（仍可生成）";
            return;
        }
        if (_numW.Value < 240 || _numH.Value < 240)
            _lblStatus.Text = "Please input correct resolution!! H>=240 and W>=240";
    }

    PatParams CurrentParams() => new()
    {
        W = (int)_numW.Value,
        H = (int)_numH.Value,
        GrayLevel = (int)_numGray.Value,
        Pitch = (int)_numPitch.Value,
        Columns = (int)_numColumns.Value,
        DataGray = (int)_numFlip.Value,     // 兼容保留：排列路径实际使用 FlipGray
        GateGray = (int)_numBright.Value,
        Bgr = _chkBgr.Checked,
        Channel = Math.Max(0, _comboChannel.SelectedIndex),
        GraySteps = new[] { 64, 128, 256 }[Math.Max(0, _comboSteps.SelectedIndex)],
        WinMarginModeV = Math.Max(0, _comboWinMarginV.SelectedIndex),
        WinMarginPxV = (int)_numWinPxV.Value,
        WinMarginModeH = Math.Max(0, _comboWinMarginH.SelectedIndex),
        WinMarginPxH = (int)_numWinPxH.Value,
        WinGap = (int)_numWinGap.Value,
        FlipGray = (int)_numFlip.Value,
        ChessCols = (int)_numChessC.Value,
        ChessRows = (int)_numChessR.Value,
        WinBgR = _swWinBg.Value.R, WinBgG = _swWinBg.Value.G, WinBgB = _swWinBg.Value.B,
        WinColorR = _swWinColor.Value.R, WinColorG = _swWinColor.Value.G, WinColorB = _swWinColor.Value.B,
        WakuTopR = _swWakuT.Value.R, WakuTopG = _swWakuT.Value.G, WakuTopB = _swWakuT.Value.B,
        WakuBotR = _swWakuB.Value.R, WakuBotG = _swWakuB.Value.G, WakuBotB = _swWakuB.Value.B,
        WakuLeftR = _swWakuL.Value.R, WakuLeftG = _swWakuL.Value.G, WakuLeftB = _swWakuL.Value.B,
        WakuRightR = _swWakuR.Value.R, WakuRightG = _swWakuR.Value.G, WakuRightB = _swWakuR.Value.B,
        WakuWidth = (int)_numWakuW.Value,
        ScaleOrder = _txtSeq?.Text,
    };

    void SelectPattern(PatKind k)
    {
        _current = k;
        foreach (var it in _patternGrid.Items)
            it.Selected = (PatKind)it.Tag == k;
        _patternGrid.RefreshTheme();
        LayoutParams();
        Generate();
    }

    void Generate()
    {
        if (_previewPanel == null || _lblStatus == null) return;
        var p = CurrentParams();
        if (p.W < 16 || p.H < 16) { _lblStatus.Text = "尺寸过小"; return; }
        if (!_gammaPage && _presetCombo.SelectedIndex == 0 && (p.W < 240 || p.H < 240))
        {
            _lblStatus.Text = "Please input correct resolution!! H>=240 and W>=240";
            return;
        }
        try
        {
            Bitmap bmp;
            string what;
            if (_flickerPage)
            {
                _editor.BgrMode = BgrChecked;
                bmp = PatternGen.GenerateArrangement(_editor.Cells, p, false);
                what = $"{_arrPreset.Title}｜亮 {p.GateGray} / 暗 {p.FlipGray}｜{p.W} x {p.H}";
            }
            else if (_markPage)
            {
                SyncMarkSizeLimit(p);
                bmp = CurrentMarkBitmap(p);
                if (bmp == null) return;                   // 底色无效：保留上次预览
                int count = _markCells.Count(v => v);
                var mbg = _swMarkBg.Value;
                what = $"标识图片｜底色 #{mbg.R:X2}{mbg.G:X2}{mbg.B:X2}｜字符 {_txtMarkText.Text.Trim()}｜{count} 格｜{p.W} x {p.H}";
            }
            else if (_gammaPage)
            {
                if (_fixedGray)
                {
                    // 一键固定灰阶：每条目一张，预览显示自适应阵列（2x2 / 3x3 / 4x4...）
                    if (!FixedGrayGen.TryParse(_txtFixedGray?.Text, out var items, out var err))
                    {
                        _lblStatus.Text = "固定灰阶: " + err;
                        return;                        // 保留上次预览
                    }
                    _fixedItems = items;
                    var area = PreviewAreaRect();
                    _preview?.Dispose();
                    _preview = FixedGrayGen.RenderArray(items, p.W, p.H, area.Width, area.Height);
                    _previewPanel.Invalidate();
                    _lblFileName.Text = "输出文件名: " + BuildFileName();
                    _lblStatus.Text = $"固定灰阶 {items.Count} 张（{string.Join(" ", items.Select(i => i.Label))}）｜"
                                    + $"{p.W} x {p.H}｜左上角标注，暗底白字 / 亮底黑字";
                    return;
                }
                bmp = PatternGen.Generate(_gammaKind, p);
                bool horiz = _gammaKind == PatKind.GammaRampH;
                what = $"Gamma 调试（{(horiz ? "横向" : "竖向")}） {p.W} x {p.H}"
                     + $"｜数字间隔 {PatternGen.GammaLabelStep} 阶";
                int axisLen = horiz ? p.W : p.H;
                if (axisLen < 512) what += "｜小刻度已省略（<512px）";
                if (Math.Min(p.W, p.H) < 256) what += "｜部分灰阶已合并（<256px）";
            }
            else
            {
                bmp = PatternGen.Generate(_current, p);
                what = $"{PatternGen.Title(_current)}  {p.W} x {p.H}";
            }
            _preview?.Dispose();
            _preview = bmp;
            _previewPanel.Invalidate();
            _lblFileName.Text = "输出文件名: " + BuildFileName();
            _lblStatus.Text = "已生成 " + what;
            if (!_gammaPage && !_flickerPage && _current == PatKind.ColorBarScale &&
                PatternGen.ScaleOrderHasInvalidChars(_txtSeq?.Text))
            {
                _lblStatus.Text = $"色序含未识别字符，已忽略后生成（{PatternGen.NormalizeScaleOrder(_txtSeq?.Text)}）；"
                                + "可用字母：W/Y/C/G/M/R/B/K";
            }
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "生成失败: " + ex.Message;
        }
    }

    Rectangle PreviewAreaRect() =>
        new(Dpi.S(12), Dpi.S(12), Math.Max(Dpi.S(120), _previewPanel.Width - Dpi.S(24)),
            Math.Max(Dpi.S(90), _previewPanel.Height - Dpi.S(52)));

    void PreviewPaint(object sender, PaintEventArgs e)
    {
        if (_preview == null) return;
        var g = e.Graphics;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; // 像素风格缩放
        g.PixelOffsetMode = PixelOffsetMode.Half;

        var area = PreviewAreaRect();
        float scale = Math.Min((float)area.Width / _preview.Width, (float)area.Height / _preview.Height);
        int w = Math.Max(1, (int)(_preview.Width * scale));
        int h = Math.Max(1, (int)(_preview.Height * scale));
        var dest = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
        g.DrawImage(_preview, dest);
    }

    // ================= 保存 =================

    /// <summary>按当前字符与分辨率动态约束字号滑轨上限，确保最大档仍能完整显示字符。</summary>
    void SyncMarkSizeLimit(PatParams p)
    {
        if (_tbMarkSize == null || _lblMarkSize == null || _markSizeLock) return;
        double maxRatio = MarkImageGen.MaxSizeRatio(_txtMarkText?.Text, p.W, p.H);
        int maxPct = Compat.Clamp((int)Math.Floor(maxRatio * 100), _tbMarkSize.Minimum, 90);
        _markSizeLock = true;
        try
        {
            if (_tbMarkSize.Maximum != maxPct) _tbMarkSize.Maximum = maxPct;
            if (_tbMarkSize.Value > maxPct) _tbMarkSize.Value = maxPct;
            _lblMarkSize.Text = _tbMarkSize.Value + "%";
        }
        finally { _markSizeLock = false; }
    }

    /// <summary>标识图片：按所选底色与字色渲染。</summary>
    Bitmap CurrentMarkBitmap(PatParams p)
    {
        var bg = _swMarkBg?.Value ?? Color.White;
        var fg = _swMarkFg?.Value ?? Color.Black;
        double ratio = (_tbMarkSize?.Value ?? 15) / 100.0;
        return MarkImageGen.Render(bg.R, bg.G, bg.B, fg, _txtMarkText?.Text, _markCells, p.W, p.H, ratio);
    }

    Bitmap CurrentBitmapForSave()
    {
        if (_markPage)
            return CurrentMarkBitmap(CurrentParams());
        if (_gammaPage)
            return PatternGen.Generate(_gammaKind, CurrentParams());
        if (_flickerPage)
        {
            _editor.BgrMode = BgrChecked;
            return PatternGen.GenerateArrangement(_editor.Cells, CurrentParams(), false);
        }
        return _preview != null ? (Bitmap)_preview.Clone() : null;
    }

    void SaveBmp()
    {
        // 固定灰阶模式走区块二的「一键保存」（每条目一张、文件名 条目_宽x高.bmp）
        if (_gammaPage && _fixedGray)
        {
            _lblStatus.Text = "固定灰阶请使用「一键保存」按钮（每条目一张，存到所选目录）";
            return;
        }

        using var src = CurrentBitmapForSave();
        if (src == null) { _lblStatus.Text = "请先生成图案"; return; }
        using var dlg = new SaveFileDialog
        {
            Title = "保存 BMP（24bit）",
            Filter = "Bitmap (*.bmp)|*.bmp",
            FileName = BuildFileName(),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Bmp24.Save(src, dlg.FileName);
            _lblStatus.Text = "已保存 24bit BMP";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "保存失败: " + ex.Message;
        }
    }
}
