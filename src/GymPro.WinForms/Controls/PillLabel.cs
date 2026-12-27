using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Nhãn dạng viên thuốc (pill badge) để hiển thị trạng thái.</summary>
public class PillLabel : Label
{
    private Color _pillColor = Color.FromArgb(20, 61, 43);
    private Color _pillTextColor = Color.FromArgb(74, 222, 128);

    public Color PillColor
    {
        get => _pillColor;
        set { _pillColor = value; Invalidate(); }
    }

    public Color PillTextColor
    {
        get => _pillTextColor;
        set { _pillTextColor = value; Invalidate(); }
    }

    public int CornerRadius { get; set; } = 11;

    public PillLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        AutoSize = true;
        BackColor = Color.Transparent;
        Font = AppTheme.Body(8.5f, FontStyle.Bold);
        Padding = new Padding(11, 4, 11, 4);
        UseCompatibleTextRendering = false;
        TextAlign = ContentAlignment.MiddleCenter;
    }

    public void SetBadge(string text, Color bg, Color fg)
    {
        Text = text;
        _pillColor = bg;
        _pillTextColor = fg;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Card);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        AppTheme.FillRounded(g, rect, Math.Min(CornerRadius, Height / 2), _pillColor);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height - 1), _pillTextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
