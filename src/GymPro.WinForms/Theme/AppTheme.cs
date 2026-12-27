using System.Drawing.Drawing2D;

namespace GymPro.WinForms.Theme;

/// <summary>
/// Design system "Vibrant &amp; Block-based" cho GymPro:
/// nền tối than, cam năng lượng #F97316, xanh lá #22C55E, font Bahnschrift + Segoe UI.
/// </summary>
public static class AppTheme
{
    // Nền & bề mặt
    public static readonly Color Bg = Color.FromArgb(14, 18, 26);          // #0E121A
    public static readonly Color Sidebar = Color.FromArgb(10, 14, 21);     // #0A0E15
    public static readonly Color Card = Color.FromArgb(24, 31, 44);        // #181F2C
    public static readonly Color CardHover = Color.FromArgb(31, 41, 57);   // #1F2939
    public static readonly Color CardAlt = Color.FromArgb(20, 27, 39);     // #141B27
    public static readonly Color InputBg = Color.FromArgb(14, 20, 30);     // #0E141E
    public static readonly Color Border = Color.FromArgb(40, 52, 70);      // #283446
    public static readonly Color BorderLight = Color.FromArgb(58, 74, 98); // #3A4A62
    public static readonly Color GridLine = Color.FromArgb(34, 45, 62);

    // Màu nhấn
    public static readonly Color Primary = Color.FromArgb(249, 115, 22);   // #F97316
    public static readonly Color PrimaryHover = Color.FromArgb(251, 146, 60);
    public static readonly Color PrimaryPressed = Color.FromArgb(234, 88, 12);
    public static readonly Color OnPrimary = Color.FromArgb(15, 23, 42);   // #0F172A
    public static readonly Color Accent = Color.FromArgb(34, 197, 94);     // #22C55E
    public static readonly Color AccentHover = Color.FromArgb(74, 222, 128);
    public static readonly Color OnAccent = Color.FromArgb(5, 46, 22);
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);
    public static readonly Color Info = Color.FromArgb(56, 189, 248);
    public static readonly Color Purple = Color.FromArgb(167, 139, 250);

    // Chữ
    public static readonly Color TextPrimary = Color.FromArgb(248, 250, 252);
    public static readonly Color TextSecondary = Color.FromArgb(203, 213, 225);
    public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
    public static readonly Color TextDim = Color.FromArgb(100, 116, 139);

    public const string DisplayFamily = "Bahnschrift";
    public const string BodyFamily = "Segoe UI";
    public const string IconFamily = "Segoe MDL2 Assets";

    public static Font Display(float size, FontStyle style = FontStyle.Bold) => new(DisplayFamily, size, style, GraphicsUnit.Point);
    public static Font Body(float size, FontStyle style = FontStyle.Regular) => new(BodyFamily, size, style, GraphicsUnit.Point);
    public static Font Icon(float size = 11f) => new(IconFamily, size, FontStyle.Regular, GraphicsUnit.Point);

    public static Color Alpha(Color color, int alpha) => Color.FromArgb(alpha, color);

    public static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, Rectangle bounds, int radius, Color color)
    {
        using var path = RoundedPath(bounds, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void DrawRounded(Graphics g, Rectangle bounds, int radius, Color fill, Color border, float borderWidth = 1f)
    {
        using var path = RoundedPath(bounds, radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (borderWidth > 0)
        {
            using var pen = new Pen(border, borderWidth);
            g.DrawPath(pen, path);
        }
    }
}
