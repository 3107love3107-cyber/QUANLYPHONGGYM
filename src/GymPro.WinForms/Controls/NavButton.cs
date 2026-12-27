using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Nút điều hướng bên trái (sidebar) với thanh nhấn màu cam khi active.</summary>
public class NavButton : Button
{
    private bool _active;
    private bool _hover;

    public string IconGlyph { get; set; } = string.Empty;

    public bool Active
    {
        get => _active;
        set { _active = value; Invalidate(); }
    }

    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = AppTheme.Sidebar;
        Height = 46;
        Width = 220;
        Cursor = Cursors.Hand;
        TabStop = true;
        Font = AppTheme.Body(10.5f);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AppTheme.Sidebar);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        var bg = _active ? Color.FromArgb(29, 38, 54) : _hover ? Color.FromArgb(21, 29, 42) : AppTheme.Sidebar;
        AppTheme.FillRounded(g, rect, 10, bg);

        if (_active)
        {
            var bar = new Rectangle(0, 11, 3, Height - 23);
            AppTheme.FillRounded(g, bar, 2, AppTheme.Primary);
        }

        if (Focused)
        {
            using var pen = new Pen(Color.FromArgb(140, AppTheme.Primary), 1f) { DashStyle = DashStyle.Dot };
            using var path = AppTheme.RoundedPath(new Rectangle(2, 2, Width - 5, Height - 5), 8);
            g.DrawPath(pen, path);
        }

        var iconColor = _active ? AppTheme.Primary : AppTheme.TextMuted;
        var textColor = _active ? AppTheme.TextPrimary : AppTheme.TextSecondary;
        var iconRect = new Rectangle(16, 0, 24, Height);
        TextRenderer.DrawText(g, IconGlyph, AppTheme.Icon(11.5f), iconRect, iconColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var textRect = new Rectangle(48, 0, Width - 58, Height);
        TextRenderer.DrawText(g, Text, _active ? AppTheme.Body(10.5f, FontStyle.Bold) : AppTheme.Body(10.5f), textRect, textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
