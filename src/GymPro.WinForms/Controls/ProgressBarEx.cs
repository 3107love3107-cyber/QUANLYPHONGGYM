using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Thanh tiến độ bo góc (giá trị 0-100).</summary>
public class ProgressBarEx : Control
{
    private double _value;
    private Color _barColor = AppTheme.Primary;
    private Color _trackColor = Color.FromArgb(35, 46, 63);

    public double Value
    {
        get => _value;
        set { _value = Math.Clamp(value, 0, 100); Invalidate(); }
    }

    public Color BarColor
    {
        get => _barColor;
        set { _barColor = value; Invalidate(); }
    }

    public Color TrackColor
    {
        get => _trackColor;
        set { _trackColor = value; Invalidate(); }
    }

    public ProgressBarEx()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        Height = 8;
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Card);

        var radius = Math.Max(1, Height / 2);
        var track = new Rectangle(0, 0, Width - 1, Height - 1);
        AppTheme.FillRounded(g, track, radius, _trackColor);

        var fillWidth = (int)Math.Round((Width - 1) * _value / 100.0);
        if (fillWidth > 1)
        {
            fillWidth = Math.Max(fillWidth, Height);
            var fill = new Rectangle(0, 0, Math.Min(Width - 1, fillWidth), Height - 1);
            AppTheme.FillRounded(g, fill, radius, _barColor);
        }
    }
}
