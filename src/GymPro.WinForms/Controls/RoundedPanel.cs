using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Panel bo góc, có viền — dùng làm nền cho thẻ nội dung (card).</summary>
public class RoundedPanel : Panel
{
    private int _cornerRadius = 16;
    private Color _fillColor = AppTheme.Card;
    private Color _borderColor = AppTheme.Border;
    private float _borderThickness = 1f;

    public int CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; UpdateRegion(); Invalidate(); }
    }

    public Color FillColor
    {
        get => _fillColor;
        set { _fillColor = value; BackColor = value; Invalidate(); }
    }

    public Color BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public float BorderThickness
    {
        get => _borderThickness;
        set { _borderThickness = value; Invalidate(); }
    }

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = _fillColor;
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        UpdateRegion();
    }

    private void UpdateRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), _cornerRadius);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = AppTheme.RoundedPath(rect, _cornerRadius);
        using var pen = new Pen(_borderColor, _borderThickness) { Alignment = PenAlignment.Inset };
        e.Graphics.DrawPath(pen, path);
    }
}
