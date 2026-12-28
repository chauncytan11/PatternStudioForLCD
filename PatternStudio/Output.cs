using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
#if !NET45
using System.Text.Json;
#else
using System.Text.RegularExpressions;
#endif

namespace PatternStudio;

/// <summary>
/// 24bit BMP 纯净输出：仅 BITMAPFILEHEADER(14) + BITMAPINFOHEADER(40) + 像素数据，
/// 无调色板、无 ICC、无附加块，DPI 字段为 0。
/// </summary>
public static class Bmp24
{
    public static void Save(Bitmap src, string path)
    {
        var rect = new Rectangle(0, 0, src.Width, src.Height);
        var d = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = (src.Width * 3 + 3) / 4 * 4; // 4 字节对齐
            int dataLen = stride * src.Height;
            var file = new byte[54 + dataLen];

            // BITMAPFILEHEADER
            file[0] = (byte)'B'; file[1] = (byte)'M';
            W32(file, 2, (uint)(54 + dataLen));   // bfSize
            W32(file, 10, 54);                    // bfOffBits
            // BITMAPINFOHEADER
            W32(file, 14, 40);                    // biSize
            W32(file, 18, (uint)src.Width);       // biWidth
            W32(file, 22, (uint)src.Height);      // biHeight（正 = 自底向上）
            file[26] = 1;                         // biPlanes
            file[28] = 24;                        // biBitCount
            W32(file, 30, 0);                     // biCompression = BI_RGB
            W32(file, 34, (uint)dataLen);         // biSizeImage
            // biX/YPelsPerMeter、biClrUsed、biClrImportant 均为 0

            int w3 = src.Width * 3;
            var row = new byte[w3];
            for (int y = 0; y < src.Height; y++)
            {
                Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, w3);
                int dst = 54 + (src.Height - 1 - y) * stride; // 自底向上
                Buffer.BlockCopy(row, 0, file, dst, w3);
                // 补齐字节保持 0
            }
            File.WriteAllBytes(path, file);
        }
        finally
        {
            src.UnlockBits(d);
        }
    }

    static void W32(byte[] b, int off, uint v)
    {
        b[off] = (byte)v; b[off + 1] = (byte)(v >> 8);
        b[off + 2] = (byte)(v >> 16); b[off + 3] = (byte)(v >> 24);
    }
}

/// <summary>用户自定义常用分辨率（持久化到 exe 同目录 JSON）。</summary>
public class CustomPresets
{
    public List<int[]> presets { get; set; } = new();

    public static string FilePath =>
        Path.Combine(
#if NET45
            AppDomain.CurrentDomain.BaseDirectory,
#else
            AppContext.BaseDirectory,
#endif
            "PatternStudio.presets.json");

    public static CustomPresets Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new();
#if NET45
            // net45 无 System.Text.Json：手写解析 {"presets":[[w,h],...]}（与 net8 版格式互通）
            var obj = new CustomPresets();
            string json = File.ReadAllText(FilePath);
            var block = Regex.Match(json, "\"presets\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
            if (block.Success)
                foreach (Match pair in Regex.Matches(block.Groups[1].Value, "\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]"))
                    obj.presets.Add(new[] { int.Parse(pair.Groups[1].Value), int.Parse(pair.Groups[2].Value) });
            return obj;
#else
            return JsonSerializer.Deserialize<CustomPresets>(File.ReadAllText(FilePath)) ?? new();
#endif
        }
        catch { /* 损坏则重置 */ }
        return new();
    }

    public void Save()
    {
#if NET45
        // 与 System.Text.Json(WriteIndented=true) 同格式，两个版本可共用一份配置
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine("  \"presets\": [");
        for (int i = 0; i < presets.Count; i++)
        {
            sb.Append("    [ ").Append(presets[i][0]).Append(",").Append(presets[i][1]).Append(" ]");
            sb.AppendLine(i < presets.Count - 1 ? "," : "");
        }
        sb.AppendLine("  ]");
        sb.AppendLine("}");
        File.WriteAllText(FilePath, sb.ToString());
#else
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
#endif
    }

    public IEnumerable<(int w, int h)> Items =>
        presets.Where(p => p is { Length: 2 }).Select(p => (p[0], p[1]));

    public bool Add(int w, int h)
    {
        if (presets.Any(p => p is { Length: 2 } && p[0] == w && p[1] == h)) return false;
        presets.Add([w, h]);
        return true;
    }

    public bool Remove(int w, int h) =>
        presets.RemoveAll(p => p is { Length: 2 } && p[0] == w && p[1] == h) > 0;
}
