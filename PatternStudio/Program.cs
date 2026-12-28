using System.Drawing;

namespace PatternStudio;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--gen")
            return RunGen(args);
        if (args.Length > 0 && args[0] == "--arr")
            return RunArr(args);
        if (args.Length > 1 && args[0] == "--ui-test")
        {
            int w = args.Length > 3 && int.TryParse(args[3], out var tw) ? tw : 0;
            int h = args.Length > 4 && int.TryParse(args[4], out var th) ? th : 0;
            bool green = args.Any(a => a.Equals("green", StringComparison.OrdinalIgnoreCase));
            string kind = args.FirstOrDefault(a =>
                a.StartsWith("kind=", StringComparison.OrdinalIgnoreCase)) is { } ks ? ks.Substring(5) : null;
            return RunUiTest(args[1], args.Length > 2 ? args[2] : null, w, h, green, kind);
        }

#if NET45
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#else
        ApplicationConfiguration.Initialize();
#endif
        Application.Run(new MainForm());
        return 0;
    }

    /// <summary>
    /// 隐藏 CLI：--arr name=1dot w=320 h=240 [bright=127] [dark=0] [interlace] out=x.bmp
    /// 按 Flicker 排列预设（《对于重载画面的理解》标准画面）直接出图，供像素级断言。
    /// </summary>
    static int RunArr(string[] args)
    {
        try
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in args.Skip(1))
            {
                int i = a.IndexOf('=');
                if (i > 0) map[a.Substring(0, i).Trim()] = a.Substring(i + 1).Trim();
            }
            if (!map.TryGetValue("name", out var name))
            {
                Console.Error.WriteLine("缺少 name=<预设名>。可用: " + string.Join(", ", ArrPresets.All.Select(p => p.Name)));
                return 2;
            }
            var pr = PatternGen.FindPreset(name);
            if (pr == null)
            {
                Console.Error.WriteLine("预设不存在: " + name);
                return 2;
            }
            int Get(string k, int def) =>
                map.TryGetValue(k, out var s) && int.TryParse(s, out var v) ? v : def;

            var p = new PatParams
            {
                W = Get("w", 320),
                H = Get("h", 240),
                GateGray = Get("bright", pr.Bright),
                FlipGray = Get("dark", pr.Dark),
            };
            using var bmp = PatternGen.GenerateArrangement(pr.Cells, p,
                args.Any(a => a.Equals("interlace", StringComparison.OrdinalIgnoreCase)));
            Bmp24.Save(bmp, map.TryGetValue("out", out var o) ? o : "arr.bmp");
            Console.WriteLine($"OK {pr.Title} {pr.Period} 子像素列 × {pr.Period} 像素行 亮{p.GateGray}/暗{p.FlipGray} -> {o}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("生成失败: " + ex.Message);
            return 1;
        }
    }

    /// <summary>隐藏 CLI：--ui-test out.png [flicker|预设名] [w] [h] [green] [kind=PatKind] —— 离屏渲染主窗体成 PNG（界面自检用）。</summary>
    static int RunUiTest(string outPath, string page = null, int w = 0, int h = 0, bool green = false, string kind = null)
    {
        try
        {
#if NET45
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#else
            ApplicationConfiguration.Initialize();
#endif
            using var f = new MainForm();
            if (green) f.TestTheme(false);
            if (page == "gamma")
            {
                var gk = kind != null && Enum.TryParse<PatKind>(kind, true, out var kg)
                    ? kg : PatKind.GammaRampH;
                f.ShowGammaPage(gk);
            }
            else if (kind != null)
            {
                if (!Enum.TryParse<PatKind>(kind, true, out var k))
                {
                    Console.Error.WriteLine("kind 无效: " + kind);
                    return 2;
                }
                f.TestSelect(k);
            }
            else if (page == "mark")
            {
                var cli = Environment.GetCommandLineArgs();
                string bg = cli.FirstOrDefault(a =>
                    a.StartsWith("bg=", StringComparison.OrdinalIgnoreCase)) is { } bs ? bs.Substring(3) : null;
                string tx = cli.FirstOrDefault(a =>
                    a.StartsWith("text=", StringComparison.OrdinalIgnoreCase)) is { } ts ? ts.Substring(5) : null;
                f.ShowMarkPage(bg, tx);
                string pr = cli.FirstOrDefault(a =>
                    a.StartsWith("preset=", StringComparison.OrdinalIgnoreCase)) is { } ps ? ps.Substring(7) : null;
                if (!string.IsNullOrEmpty(pr)) f.TestMarkPreset(pr);
                int? sz = cli.FirstOrDefault(a =>
                    a.StartsWith("size=", StringComparison.OrdinalIgnoreCase)) is { } ss &&
                    int.TryParse(ss.Substring(5), out int sp) ? sp : (int?)null;
                if (sz.HasValue) f.ShowMarkPage(sizePct: sz);
            }
            else if (page == "fixedgray") f.TestFixedGray();
            else if (page == "flicker") f.ShowFlickerPage();
            else if (page != null) f.ShowFlickerPage(page);
            if (w > 0 && h > 0) f.Size = new Size(w, h);
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000, -32000);
            f.Show();                   // 屏幕外显示，让子控件完成绘制
            Application.DoEvents();
            f.Refresh();
            Application.DoEvents();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            Console.WriteLine("UI-TEST OK -> " + outPath);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ui-test 失败: " + ex);
            return 1;
        }
    }

    /// <summary>
    /// 隐藏 CLI：PatternStudio --gen kind=FullGray w=320 h=240 gray=128 ch=1 out=D:\x.bmp
    /// kind 同枚举名（含 Pixel1/Pixel2）。参数：pitch cols steps(64/128/256) dark bright flip
    /// winmodev/winmodeh(0=1/3,1=1/4,2=1/5,3=自定义) winpxv/winpxh wingap；winmode/winpx 同时作用于两方向。
    /// </summary>
    static int RunGen(string[] args)
    {
        try
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in args.Skip(1))
            {
                int i = a.IndexOf('=');
                if (i > 0) map[a.Substring(0, i).Trim()] = a.Substring(i + 1).Trim();
                else if (!a.StartsWith("-")) map[a.Trim()] = "true";   // 裸旗标（如 bgr）
            }

            if (!map.TryGetValue("kind", out var kindStr) ||
                !Enum.TryParse<PatKind>(kindStr, true, out var kind))
            {
                Console.Error.WriteLine("kind 无效。可用: " +
                    string.Join(", ", Enum.GetNames(typeof(PatKind))));
                return 2;
            }
            if (!map.TryGetValue("out", out var outPath))
            {
                Console.Error.WriteLine("缺少 out=<路径.bmp>");
                return 2;
            }

            int Get(string k, int def) =>
                map.TryGetValue(k, out var s) && int.TryParse(s, out var v) ? v : def;

            int winMode = Get("winmode", 0), winPx = Get("winpx", 50);
            var p = new PatParams
            {
                W = Get("w", 320),
                H = Get("h", 240),
                GrayLevel = Get("gray", 128),
                Pitch = Get("pitch", 4),
                Columns = Get("cols", 8),
                DataGray = Get("dark", 100),
                GateGray = Get("bright", 255),
                Channel = Get("ch", 0),
                GraySteps = Get("steps", 64),
                WinMarginModeV = Get("winmodev", winMode),
                WinMarginPxV = Get("winpxv", winPx),
                WinMarginModeH = Get("winmodeh", winMode),
                WinMarginPxH = Get("winpxh", winPx),
                WinGap = Get("wingap", 50),
                FlipGray = Get("flip", 127),
                ChessCols = Get("chesscols", 8),
                ChessRows = Get("chessrows", 8),
                Bgr = map.ContainsKey("bgr"),
                // ColorBar Scale 色序：order=KBRGWCYM（可含分隔符，非法字符被忽略）
                ScaleOrder = map.TryGetValue("order", out var ord) ? ord : null,
                // 固定灰阶条目：items=W255,R137,...（kind=FixedGray 时取第一条渲染）
                FixedItems = map.TryGetValue("items", out var fit) ? fit : null,
            };

            // Window 颜色自选：winclr=窗颜色 / winbg=底色，格式 "R,G,B" 或 "#RRGGBB"；
            // 未指定时窗颜色=白、底色=gray（与旧版行为一致）
            (int r, int g, int b)? ParseColor(string s)
            {
                if (string.IsNullOrEmpty(s)) return null;
                s = s.TrimStart('#');
                if (s.Length == 6 && int.TryParse(s.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out var rr) &&
                    int.TryParse(s.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var gg) &&
                    int.TryParse(s.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var bb))
                    return (rr, gg, bb);
                var parts = s.Split(',');
                if (parts.Length == 3 && int.TryParse(parts[0], out var cr) &&
                    int.TryParse(parts[1], out var cg) && int.TryParse(parts[2], out var cb))
                    return (cr, cg, cb);
                return null;
            }
            if (map.TryGetValue("winclr", out var wc))
            {
                var c = ParseColor(wc) ?? throw new ArgumentException("winclr 格式无效（应为 R,G,B 或 #RRGGBB）");
                (p.WinColorR, p.WinColorG, p.WinColorB) = (c.r, c.g, c.b);
            }
            else { p.WinColorR = 255; p.WinColorG = 255; p.WinColorB = 255; }
            if (map.TryGetValue("winbg", out var wb))
            {
                var c = ParseColor(wb) ?? throw new ArgumentException("winbg 格式无效（应为 R,G,B 或 #RRGGBB）");
                (p.WinBgR, p.WinBgG, p.WinBgB) = (c.r, c.g, c.b);
            }
            else { p.WinBgR = p.GrayLevel; p.WinBgG = p.GrayLevel; p.WinBgB = p.GrayLevel; }

            // WAKU 边框：wakut/wakub/wakul/wakur="R,G,B"或"#RRGGBB"（默认 红/绿/蓝/白），wakuw=边框宽度px
            if (map.TryGetValue("wakuw", out var wwStr) && int.TryParse(wwStr, out var ww))
                p.WakuWidth = ww;
            void SetWaku(string key, Action<int, int, int> set)
            {
                if (!map.TryGetValue(key, out var s)) return;
                var c = ParseColor(s) ?? throw new ArgumentException($"{key} 格式无效（应为 R,G,B 或 #RRGGBB）");
                set(c.r, c.g, c.b);
            }
            SetWaku("wakut", (r, g, b) => (p.WakuTopR, p.WakuTopG, p.WakuTopB) = (r, g, b));
            SetWaku("wakub", (r, g, b) => (p.WakuBotR, p.WakuBotG, p.WakuBotB) = (r, g, b));
            SetWaku("wakul", (r, g, b) => (p.WakuLeftR, p.WakuLeftG, p.WakuLeftB) = (r, g, b));
            SetWaku("wakur", (r, g, b) => (p.WakuRightR, p.WakuRightG, p.WakuRightB) = (r, g, b));

            using var bmp = PatternGen.Generate(kind, p);
            Bmp24.Save(bmp, outPath);
            Console.WriteLine($"OK {kind} {p.W}x{p.H} -> {outPath}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("生成失败: " + ex.Message);
            return 1;
        }
    }
}
