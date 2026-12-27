using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

public sealed class DonutSegment
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public Color Color { get; set; }
}

/// <summary>Biểu đồ vòng (donut) kèm chú giải tỷ trọng.</summary>
public class DonutChartControl : Control
{
    private List<DonutSegment> _segments = new();
    private string _centerTitle = string.Empty;
    private string? _centerValueOverride;

    public Color TrackColor { get; set; } = Color.FromArgb(35, 46, 63);
    public string CenterValueFormatter { get; set; } = "N0";

    public DonutChartControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = AppTheme.Card;
    }

    public void SetData(IEnumerable<DonutSegment> segments, string centerTitle, string? centerValue = null)
    {
        _segments = segments.Where(s => s.Value > 0).ToList();
        _centerTitle = centerTitle;
        _centerValueOverride = centerValue;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var total = _segments.Sum(s => s.Value);
        if (total <= 0 || _segments.Count == 0)
        {
            TextRenderer.DrawText(g, "Chưa có dữ liệu", AppTheme.Body(10f), ClientRectangle, AppTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var d = Math.Min(Height - 14, Math.Max(110, (int)(Width * 0.40)));
        d = Math.Min(d, Width - 140);
        if (d < 90) d = Math.Max(70, Math.Min(Height - 10, Width - 10));

        var donutRect = new Rectangle(8, (Height - d) / 2, d, d);
        var thickness = Math.Max(14, (int)(d * 0.17f));
        var ringRect = Rectangle.Inflate(donutRect, -thickness / 2 - 1, -thickness / 2 - 1);

        using (var trackPen = new Pen(TrackColor, thickness))
            g.DrawEllipse(trackPen, ringRect);

        var start = -90f;
        foreach (var seg in _segments)
        {
            var sweep = (float)(seg.Value / total * 360m);
            var drawSweep = _segments.Count == 1 ? 359.9f : Math.Max(1f, sweep - 2.5f);
            using var pen = new Pen(seg.Color, thickness) { StartCap = LineCap.Flat, EndCap = LineCap.Flat };
            g.DrawArc(pen, ringRect, start, drawSweep);
            start += sweep;
        }

        // Giá trị giữa vòng
        var centerValue = _centerValueOverride ?? total.ToString(CenterValueFormatter);
        var centerRect = new Rectangle(donutRect.X, donutRect.Y + d / 2 - 26, d, 30);
        TextRenderer.DrawText(g, centerValue, AppTheme.Display(20f), centerRect, AppTheme.TextPrimary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        var titleRect = new Rectangle(donutRect.X, donutRect.Y + d / 2 + 4, d, 20);
        TextRenderer.DrawText(g, _centerTitle, AppTheme.Body(8.5f), titleRect, AppTheme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);

        // Chú giải
        var legendX = donutRect.Right + 12;
        var legendWidth = Width - legendX - 4;
        if (legendWidth < 80) return;

        var rowHeight = Math.Min(30, Math.Max(22, (Height - 12) / Math.Max(1, _segments.Count)));
        var totalLegendHeight = rowHeight * _segments.Count;
        var y = (Height - totalLegendHeight) / 2;

        foreach (var seg in _segments)
        {
            AppTheme.FillRounded(g, new Rectangle(legendX, y + rowHeight / 2 - 5, 10, 10), 3, seg.Color);

            var percent = seg.Value / total * 100m;
            var percentText = percent.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + "%";
            var pctSize = TextRenderer.MeasureText(g, percentText, AppTheme.Body(8.8f, FontStyle.Bold), new Size(200, 30), TextFormatFlags.NoPadding);
            var pctRect = new Rectangle(Width - pctSize.Width - 4, y, pctSize.Width + 2, rowHeight);
            TextRenderer.DrawText(g, percentText, AppTheme.Body(8.8f, FontStyle.Bold), pctRect, AppTheme.TextPrimary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var labelRect = new Rectangle(legendX + 16, y, Math.Max(10, legendWidth - 16 - pctSize.Width - 10), rowHeight);
            TextRenderer.DrawText(g, seg.Label, AppTheme.Body(8.8f), labelRect, AppTheme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            y += rowHeight;
        }
    }
}
