using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

public enum AppButtonStyle
{
    Primary,
    Secondary,
    Ghost,
    Outline,
    Danger,
    Success
}

/// <summary>Nút bo góc với đầy đủ trạng thái hover / pressed / disabled / focus và icon vector font.</summary>
public class AppButton : Button
{
    private bool _hover;
    private bool _pressed;

    public AppButtonStyle Style { get; set; } = AppButtonStyle.Primary;
    public string IconGlyph { get; set; } = string.Empty;
    public int CornerRadius { get; set; } = 10;
    public float IconSize { get; set; } = 10f;

    public AppButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        Font = AppTheme.Body(10f, FontStyle.Bold);
        ForeColor = AppTheme.TextPrimary;
        Height = 40;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        TabStop = true;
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
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left) _pressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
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

    private (Color bg, Color fg, Color? border) Palette()
    {
        if (!Enabled)
        {
            return Style is AppButtonStyle.Ghost or AppButtonStyle.Outline
                ? (Color.Transparent, AppTheme.TextDim, Style == AppButtonStyle.Outline ? AppTheme.Border : (Color?)null)
                : (Color.FromArgb(38, 48, 64), AppTheme.TextDim, null);
        }

        return Style switch
        {
            AppButtonStyle.Primary => (_pressed ? AppTheme.PrimaryPressed : _hover ? AppTheme.PrimaryHover : AppTheme.Primary, AppTheme.OnPrimary, null),
            AppButtonStyle.Success => (_pressed ? Color.FromArgb(22, 163, 74) : _hover ? AppTheme.AccentHover : AppTheme.Accent, AppTheme.OnAccent, null),
            AppButtonStyle.Secondary => (_pressed ? Color.FromArgb(26, 35, 49) : _hover ? Color.FromArgb(45, 57, 77) : Color.FromArgb(35, 45, 61), AppTheme.TextPrimary, AppTheme.BorderLight),
            AppButtonStyle.Danger => (_pressed ? Color.FromArgb(64, 28, 34) : _hover ? Color.FromArgb(84, 38, 45) : Color.FromArgb(52, 26, 32), Color.FromArgb(252, 165, 165), Color.FromArgb(110, 44, 52)),
            AppButtonStyle.Outline => (_pressed ? Color.FromArgb(30, 39, 54) : _hover ? Color.FromArgb(35, 45, 61) : Color.Transparent, AppTheme.TextPrimary, AppTheme.BorderLight),
            _ => (_pressed ? Color.FromArgb(24, 33, 47) : _hover ? Color.FromArgb(31, 41, 57) : Color.Transparent, AppTheme.TextSecondary, null)
        };
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Card);

        var palette = Palette();
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);

        if (palette.bg.A > 0)
            AppTheme.FillRounded(g, rect, CornerRadius, palette.bg);
        if (palette.border.HasValue)
            AppTheme.DrawRounded(g, rect, CornerRadius, Color.Transparent, palette.border.Value, 1f);

        if (Focused && Enabled)
        {
            var focusRect = new Rectangle(2, 2, Width - 5, Height - 5);
            using var focusPath = AppTheme.RoundedPath(focusRect, Math.Max(2, CornerRadius - 2));
            using var focusPen = new Pen(Color.FromArgb(150, AppTheme.TextPrimary), 1f) { DashStyle = DashStyle.Dot };
            g.DrawPath(focusPen, focusPath);
        }

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        var hasIcon = !string.IsNullOrEmpty(IconGlyph);
        var hasText = !string.IsNullOrEmpty(Text);

        if (!hasIcon && !hasText) return;

        var iconFont = AppTheme.Icon(IconSize);
        var iconSize = hasIcon ? TextRenderer.MeasureText(g, IconGlyph, iconFont, new Size(100, 100), TextFormatFlags.NoPadding) : Size.Empty;
        var textSize = hasText ? TextRenderer.MeasureText(g, Text, Font, new Size(Width, Height), TextFormatFlags.NoPadding) : Size.Empty;
        const int gap = 8;

        var contentWidth = (hasIcon ? iconSize.Width : 0) + (hasIcon && hasText ? gap : 0) + (hasText ? textSize.Width : 0);
        var x = Math.Max(6, (Width - contentWidth) / 2);
        var iconWidthUsed = Math.Min(iconSize.Width, 24);

        if (hasIcon)
        {
            var iconRect = new Rectangle(x, 0, iconWidthUsed, Height);
            TextRenderer.DrawText(g, IconGlyph, iconFont, iconRect, palette.fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x += iconWidthUsed + (hasText ? gap : 0);
        }

        if (hasText)
        {
            var textRect = new Rectangle(x, 0, Math.Max(0, Width - x - 6), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, palette.fg, flags | TextFormatFlags.Left);
        }
    }
}
