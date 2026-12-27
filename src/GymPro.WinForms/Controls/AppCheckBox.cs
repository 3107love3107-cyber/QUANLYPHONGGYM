using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>CheckBox vẽ hoàn toàn theo theme tối (ô vuông bo góc + dấu tích).</summary>
public class AppCheckBox : CheckBox
{
    private bool _hover;

    public AppCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        AutoSize = false;
        BackColor = Color.Transparent;
        Font = AppTheme.Body(9.6f);
        Height = 24;
        Cursor = Cursors.Hand;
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

    protected override void OnCheckedChanged(EventArgs e)
    {
        Invalidate();
        base.OnCheckedChanged(e);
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

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Bg);

        const int boxSize = 18;
        var box = new Rectangle(1, Math.Max(0, (Height - boxSize) / 2), boxSize, boxSize);
        var fill = Checked ? (Enabled ? AppTheme.Primary : Color.FromArgb(120, 80, 45)) : AppTheme.InputBg;
        var border = Checked ? fill : (_hover && Enabled ? AppTheme.BorderLight : AppTheme.Border);
        AppTheme.DrawRounded(g, box, 5, fill, border, 1.3f);

        if (Checked)
        {
            var glyphColor = Enabled ? AppTheme.OnPrimary : AppTheme.TextMuted;
            TextRenderer.DrawText(g, "\uE73E", AppTheme.Icon(8.2f), box, glyphColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        if (Focused && Enabled)
        {
            using var pen = new Pen(Color.FromArgb(160, AppTheme.Primary), 1f) { DashStyle = DashStyle.Dot };
            using var path = AppTheme.RoundedPath(new Rectangle(0, Math.Max(0, (Height - 22) / 2), 22, 22), 6);
            g.DrawPath(pen, path);
        }

        var textRect = new Rectangle(28, 0, Math.Max(0, Width - 30), Height);
        var textColor = Enabled ? AppTheme.TextSecondary : AppTheme.TextDim;
        TextRenderer.DrawText(g, Text, Font, textRect, textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }
}
