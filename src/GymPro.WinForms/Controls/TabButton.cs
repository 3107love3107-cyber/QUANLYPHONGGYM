using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Tab phẳng nằm trong thẻ nội dung: chữ + gạch chân cam khi được chọn.</summary>
public class TabButton : Button
{
    private bool _active;
    private bool _hover;

    public bool Active
    {
        get => _active;
        set { _active = value; Invalidate(); }
    }

    public TabButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = AppTheme.Card;
        Height = 44;
        Width = 150;
        Cursor = Cursors.Hand;
        Font = AppTheme.Body(9.8f, FontStyle.Bold);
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
        g.Clear(AppTheme.Card);

        if (_hover && !_active)
            AppTheme.FillRounded(g, new Rectangle(6, 6, Width - 12, Height - 14), 8, AppTheme.CardHover);

        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height - 4),
            _active ? AppTheme.TextPrimary : AppTheme.TextSecondary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        if (_active)
        {
            var line = new Rectangle(22, Height - 4, Width - 44, 3);
            AppTheme.FillRounded(g, line, 2, AppTheme.Primary);
        }

        if (Focused)
        {
            using var pen = new Pen(Color.FromArgb(130, AppTheme.Primary), 1f) { DashStyle = DashStyle.Dot };
            using var path = AppTheme.RoundedPath(new Rectangle(4, 4, Width - 9, Height - 12), 8);
            g.DrawPath(pen, path);
        }
    }
}
