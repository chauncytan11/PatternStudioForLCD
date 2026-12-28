using System.Drawing;

namespace PatternStudio;

/// <summary>配色方案：荔枝紫 / 草地绿 两种主题。</summary>
static class Theme
{
    public static bool Purple = true;

    public static Color Primary;      // 主色
    public static Color PrimaryDark;  // 深（按下）
    public static Color PrimaryHover; // 悬停
    public static Color Surface;      // 面板底色
    public static Color Background;   // 窗体底色
    public static Color TextMain;     // 主文字
    public static Color TextSub;      // 次文字
    public static Color Border;       // 描边
    public static Color PreviewBg;    // 预览区底色

    public static string Name => Purple ? "荔枝紫" : "草地绿";

    public static void Apply(bool purple)
    {
        Purple = purple;
        if (purple)
        {
            // 荔枝紫：果壳的紫褐色系
            Primary      = Color.FromArgb(0x8B, 0x4A, 0x9C);
            PrimaryDark  = Color.FromArgb(0x6C, 0x33, 0x7D);
            PrimaryHover = Color.FromArgb(0xA3, 0x5F, 0xB4);
            Surface      = Color.FromArgb(0xF3, 0xEA, 0xF8);
            Background   = Color.FromArgb(0xFA, 0xF5, 0xFD);
            TextMain     = Color.FromArgb(0x39, 0x1F, 0x45);
            TextSub      = Color.FromArgb(0x7D, 0x66, 0x8A);
            Border       = Color.FromArgb(0xD9, 0xC2, 0xE6);
            PreviewBg    = Color.FromArgb(0x2A, 0x1A, 0x33);
        }
        else
        {
            // 草地绿：草皮的青绿系
            Primary      = Color.FromArgb(0x4C, 0x9A, 0x2A);
            PrimaryDark  = Color.FromArgb(0x35, 0x73, 0x1B);
            PrimaryHover = Color.FromArgb(0x5F, 0xB0, 0x3C);
            Surface      = Color.FromArgb(0xEA, 0xF4, 0xE3);
            Background   = Color.FromArgb(0xF6, 0xFB, 0xF2);
            TextMain     = Color.FromArgb(0x1E, 0x3D, 0x12);
            TextSub      = Color.FromArgb(0x5F, 0x77, 0x53);
            Border       = Color.FromArgb(0xC6, 0xE0, 0xB4);
            PreviewBg    = Color.FromArgb(0x16, 0x28, 0x0E);
        }
    }
}
