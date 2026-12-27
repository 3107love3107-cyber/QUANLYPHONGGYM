using System.Drawing.Drawing2D;
using System.Globalization;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Biểu đồ đường (phần trăm 0-100) cho tỷ lệ hội viên tái đăng ký theo tháng.</summary>
public class LineChartControl : Control
{
    private readonly ToolTip _toolTip = new() { InitialDelay = 0, ReshowDelay = 80, AutoPopDelay = 6000, ShowAlways = true };
    private string[] _labels = Array.Empty<string>();
    private decimal[] _values = Array.Empty<decimal>();
    private string[] _tooltips = Array.Empty<string>();
    private string _seriesName = string.Empty;
    private int _hoverIndex = -1;

    public Color SeriesColor { get; set; } = AppTheme.Accent;
    public decimal MaxValue { get; set; } = 100m;
    public Func<decimal, string> ValueFormatter { get; set; } =
        v => v.ToString("0.#", CultureInfo.GetCultureInfo("vi-VN")) + "%";

    public LineChartControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = AppTheme.Card;
    }

    public void SetData(IList<string> labels, IList<decimal> values, string seriesName, IList<string>? tooltips = null)
    {
        _labels = labels.ToArray();
        _values = values.ToArray();
        _seriesName = seriesName;
        _tooltips = tooltips?.ToArray() ?? Array.Empty<string>();
        _hoverIndex = -1;
        Invalidate();
    }

    private PointF[] BuildPoints(Rectangle plot)
    {
        var count = _values.Length;
        var points = new PointF[count];
        for (var i = 0; i < count; i++)
        {
            var x = count == 1 ? plot.Left + plot.Width / 2f : plot.Left + plot.Width * i / (float)(count - 1);
            var value = Math.Clamp(_values[i], 0m, MaxValue);
            var y = plot.Bottom - (float)(value / MaxValue) * plot.Height;
            points[i] = new PointF(x, y);
        }
        return points;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_values.Length == 0) return;
        var plot = PlotRect();
        var points = BuildPoints(plot);
        var found = -1;
        var best = 26f;
        for (var i = 0; i < points.Length; i++)
        {
            var d = Math.Abs(points[i].X - e.X);
            if (d < best) { best = d; found = i; }
        }
        if (found == _hoverIndex) return;
        _hoverIndex = found;
        Invalidate();
        if (found >= 0)
        {
            var text = found < _tooltips.Length && !string.IsNullOrEmpty(_tooltips[found])
                ? _tooltips[found]
                : $"{_labels[found]}: {ValueFormatter(_values[found])}";
            _toolTip.Show(text, this, e.X + 12, Math.Max(0, e.Y - 36), 5000);
        }
        else
        {
            _toolTip.Hide(this);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _toolTip.Hide(this);
        Invalidate();
    }

    private Rectangle PlotRect() => new(46, 44, Math.Max(40, Width - 60), Math.Max(40, Height - 44 - 30));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_values.Length == 0)
        {
            TextRenderer.DrawText(g, "Chưa có dữ liệu", AppTheme.Body(10f), ClientRectangle, AppTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        // Chú giải
        AppTheme.FillRounded(g, new Rectangle(4, 8, 10, 10), 3, SeriesColor);
        var legendSize = TextRenderer.MeasureText(g, _seriesName, AppTheme.Body(8.5f), new Size(500, 50), TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, _seriesName, AppTheme.Body(8.5f), new Rectangle(20, 4, legendSize.Width + 4, 18), AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var plot = PlotRect();
        var gridFont = AppTheme.Body(8f);

        // Lưới ngang & nhãn trục Y
        for (var i = 0; i <= 4; i++)
        {
            var value = MaxValue * i / 4m;
            var y = plot.Bottom - (int)Math.Round((double)(value / MaxValue) * plot.Height);
            using var pen = new Pen(i == 0 ? AppTheme.BorderLight : AppTheme.GridLine, 1f);
            g.DrawLine(pen, plot.Left, y, plot.Right, y);
            TextRenderer.DrawText(g, ValueFormatter(value), gridFont, new Rectangle(0, y - 9, plot.Left - 8, 18), AppTheme.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        var points = BuildPoints(plot);

        // Vùng tô mờ dưới đường
        if (points.Length >= 2)
        {
            using var area = new GraphicsPath();
            area.AddLines(points);
            area.AddLine(points[^1], new PointF(points[^1].X, plot.Bottom));
            area.AddLine(new PointF(points[^1].X, plot.Bottom), new PointF(points[0].X, plot.Bottom));
            area.CloseFigure();
            using var brush = new LinearGradientBrush(new Rectangle(plot.Left, plot.Top, plot.Width, plot.Height),
                Color.FromArgb(70, SeriesColor), Color.FromArgb(4, SeriesColor), 90f);
            g.FillPath(brush, area);
        }

        // Đường nối
        if (points.Length >= 2)
        {
            using var linePen = new Pen(SeriesColor, 2.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(linePen, points);
        }

        // Điểm & nhãn giá trị
        var slot = points.Length > 1 ? plot.Width / (float)(points.Length - 1) : plot.Width;
        var labelStep = slot >= 34 ? 1 : slot >= 22 ? 2 : 3;
        var valueFont = AppTheme.Body(7.8f, FontStyle.Bold);

        for (var i = 0; i < points.Length; i++)
        {
            var p = points[i];
            if (i == _hoverIndex)
            {
                using var guide = new Pen(Color.FromArgb(90, AppTheme.TextMuted), 1f) { DashStyle = DashStyle.Dash };
                g.DrawLine(guide, p.X, plot.Top, p.X, plot.Bottom);
            }

            var r = _hoverIndex == i ? 6 : 4;
            using (var fill = new SolidBrush(SeriesColor))
                g.FillEllipse(fill, p.X - r, p.Y - r, r * 2, r * 2);
            using (var border = new Pen(AppTheme.Card, 2f))
                g.DrawEllipse(border, p.X - r, p.Y - r, r * 2, r * 2);

            var valueText = ValueFormatter(_values[i]);
            var valueRect = new Rectangle((int)p.X - 30, (int)p.Y - 24, 60, 16);
            if (p.Y - 24 > plot.Top - 6)
            {
                TextRenderer.DrawText(g, valueText, valueFont, valueRect, AppTheme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            if (i % labelStep == 0 || i == points.Length - 1)
            {
                var labelRect = new Rectangle((int)p.X - 28, plot.Bottom + 8, 56, 18);
                TextRenderer.DrawText(g, _labels[i], AppTheme.Body(8.2f), labelRect, AppTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
