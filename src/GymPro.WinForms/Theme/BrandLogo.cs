using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace GymPro.WinForms.Theme;

/// <summary>
/// Bộ nhận diện thương hiệu GymPro: huy hiệu "Phòng tập Thể hình — Bất cứ lúc nào, bất cứ nơi đâu"
/// (nắm tay nâng tạ trong vòng tròn) tách từ ảnh gốc sang dạng nét trắng trên nền trong suốt
/// để hiển thị sắc nét trên nền tối của ứng dụng (đăng nhập, sidebar, thẻ hội viên).
/// Icon ứng dụng dùng huy hiệu trên nền squircle xanh than để nổi trên cả taskbar sáng/lẫn tối.
/// </summary>
public static class BrandLogo
{
    private const string BadgeResource = "GymPro.gympro-badge.png";
    private static readonly object Sync = new();
    private static Bitmap? _badge;
    private static Icon? _appIcon;

    /// <summary>Ảnh huy hiệu gốc (nét trắng, nền trong suốt) nhúng trong assembly.</summary>
    private static Bitmap? Badge
    {
        get
        {
            if (_badge is not null) return _badge;
            lock (Sync)
            {
                if (_badge is not null) return _badge;
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(BadgeResource);
                if (stream is null) return null;
                using var loaded = new Bitmap(stream);
                // Sao chép ra bitmap độc lập để không phụ thuộc vòng đời stream
                _badge = new Bitmap(loaded);
            }
            return _badge;
        }
    }

    /// <summary>Icon ứng dụng (ưu tiên .ico nhúng nhiều kích thước, fallback tự sinh).</summary>
    public static Icon AppIcon
    {
        get
        {
            if (_appIcon is not null) return _appIcon;
            try
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("GymPro.gympro.ico");
                if (stream is not null)
                {
                    _appIcon = new Icon(stream);
                    return _appIcon;
                }
            }
            catch
            {
                // fallback bên dưới
            }
            using var bmp = RenderIcon(64);
            _appIcon = Icon.FromHandle(bmp.GetHicon());
            return _appIcon;
        }
    }

    /// <summary>Vẽ huy hiệu trong hình chữ nhật cho trước (giữ tỉ lệ vuông, canh giữa, tự co giãn theo DPI).</summary>
    public static void DrawMark(Graphics g, RectangleF rect)
    {
        var badge = Badge;
        if (badge is null) return;

        var size = Math.Min(rect.Width, rect.Height);
        if (size < 1f) return;
        var dest = new RectangleF(rect.X + (rect.Width - size) / 2f, rect.Y + (rect.Height - size) / 2f, size, size);

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;

        // Thu ảnh gốc 640px xuống 2× kích thước đích trước rồi mới vẽ vào ô đích:
        // hai bước nội suy giúp nét mảnh và chữ nhỏ trong huy hiệu không bị răng cưa.
        var hi = Math.Max(8, (int)Math.Ceiling(size * 2f));
        using var mid = new Bitmap(hi, hi, PixelFormat.Format32bppPArgb);
        using (var mg = Graphics.FromImage(mid))
        {
            mg.Clear(Color.Transparent);
            mg.CompositingMode = CompositingMode.SourceCopy;
            mg.InterpolationMode = InterpolationMode.HighQualityBicubic;
            mg.PixelOffsetMode = PixelOffsetMode.HighQuality;
            mg.CompositingQuality = CompositingQuality.HighQuality;
            mg.DrawImage(badge, new Rectangle(0, 0, hi, hi));
        }

        g.DrawImage(mid, dest);
        g.Restore(state);
    }

    /// <summary>Ảnh mark nền trong suốt (chỉ huy hiệu).</summary>
    public static Bitmap RenderMark(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        DrawMark(g, new RectangleF(0, 0, size, size));
        return bmp;
    }

    /// <summary>Icon ứng dụng: huy hiệu trắng trên nền squircle xanh than (nhìn rõ trên taskbar sáng và tối).</summary>
    public static Bitmap RenderIcon(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;

        var radius = size * 0.24f;
        using (var bgPath = RoundedPathF(new RectangleF(0.5f, 0.5f, size - 1f, size - 1f), radius))
        using (var bg = new LinearGradientBrush(new RectangleF(0, 0, size, size),
                   Color.FromArgb(30, 41, 59), Color.FromArgb(8, 13, 22), 60f))
        {
            g.FillPath(bg, bgPath);
        }

        // Viền cam mảnh tạo điểm nhấn thương hiệu (chỉ hiện rõ từ 32px trở lên)
        if (size >= 32)
        {
            using var ringPath = RoundedPathF(new RectangleF(1.5f, 1.5f, size - 3f, size - 3f), radius - 1f);
            using var ring = new Pen(Color.FromArgb(120, 249, 115, 22), Math.Max(1f, size * 0.028f));
            g.DrawPath(ring, ringPath);
        }

        var inset = size * 0.10f;
        DrawMark(g, new RectangleF(inset, inset, size - inset * 2, size - inset * 2));
        return bmp;
    }

    /// <summary>Ảnh PNG mark nền trong suốt.</summary>
    public static void SaveMarkPng(string path, int size)
    {
        using var bmp = RenderMark(size);
        bmp.Save(path, ImageFormat.Png);
    }

    /// <summary>Ghi file .ico nhiều kích thước (DIB 32-bit cho ≤64px, PNG cho ≥128px).</summary>
    public static void SaveIco(string path, int[] sizes)
    {
        var entries = new List<(int Size, byte[] Data, bool Png)>();
        foreach (var size in sizes.OrderBy(s => s))
        {
            if (size <= 64)
            {
                entries.Add((size, BuildDib(size), false));
            }
            else
            {
                using var bmp = RenderIcon(size);
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);
                entries.Add((size, ms.ToArray(), true));
            }
        }

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);
        bw.Write((short)0);          // reserved
        bw.Write((short)1);          // type = icon
        bw.Write((short)entries.Count);

        var offset = 6 + 16 * entries.Count;
        foreach (var e in entries)
        {
            bw.Write((byte)(e.Size >= 256 ? 0 : e.Size));
            bw.Write((byte)(e.Size >= 256 ? 0 : e.Size));
            bw.Write((byte)0);       // palette
            bw.Write((byte)0);       // reserved
            bw.Write((short)1);      // planes
            bw.Write((short)32);     // bpp
            bw.Write(e.Data.Length);
            bw.Write(offset);
            offset += e.Data.Length;
        }
        foreach (var e in entries) bw.Write(e.Data);
    }

    private static byte[] BuildDib(int size)
    {
        using var bmp = RenderIcon(size);
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var c = bmp.GetPixel(x, y);
                var dst = ((size - 1 - y) * size + x) * 4; // DIB bottom-up
                pixels[dst] = c.B;
                pixels[dst + 1] = c.G;
                pixels[dst + 2] = c.R;
                pixels[dst + 3] = c.A;
            }
        }

        var maskRow = ((size + 31) / 32) * 4;
        var mask = new byte[maskRow * size];
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(40);                       // biSize
        bw.Write(size);                     // biWidth
        bw.Write(size * 2);                 // biHeight (XOR + AND)
        bw.Write((short)1);                 // biPlanes
        bw.Write((short)32);                // biBitCount
        bw.Write(0);                        // biCompression = BI_RGB
        bw.Write(pixels.Length + mask.Length);
        bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
        bw.Write(pixels);
        bw.Write(mask);
        bw.Flush();
        return ms.ToArray();
    }

    private static GraphicsPath RoundedPathF(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2f;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
