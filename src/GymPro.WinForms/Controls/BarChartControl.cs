using System.Drawing.Drawing2D;
using GymPro.Domain.Models;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Biểu đồ cột (hỗ trợ 1 chuỗi hoặc 2 chuỗi xếp chồng) vẽ bằng GDI+.</summary>
public class BarChartControl : Control
{
    private readonly ToolTip _toolTip = new() { InitialDelay = 0, ReshowDelay = 80, AutoPopDelay = 6000, ShowAlways = true };
    private readonly List<(Rectangle Rect, int Index)> _barRects = new();
    private string[] _labels = Array.Empty<string>();
    private decimal[] _seriesA = Array.Empty<decimal>();
    private decimal[] _seriesB = Array.Empty<decimal>();
    private string _nameA = string.Empty;
    private string _nameB = string.Empty;
    private int _hoverIndex = -1;

    public Color SeriesAColor { get; set; } = AppTheme.Primary;
    public Color SeriesBColor { get; set; } = AppTheme.Accent;
    public Func<decimal, string> ValueFormatter { get; set; } = StatusText.MoneyShort;
    public Func<int, decimal, decimal, string>? TooltipFormatter { get; set; }
    public bool ShowTotals { get; set; } = true;

    public BarChartControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = AppTheme.Card;
        Font = AppTheme.Body(8.5f);
    }

    public void SetData(IList<string> labels, IList<decimal> seriesA, IList<decimal>? seriesB, string nameA, string? nameB = null)
    {
        _labels = labels.ToArray();
        _seriesA = seriesA.ToArray();
        _seriesB = seriesB?.ToArray() ?? Array.Empty<decimal>();
        _nameA = nameA;
        _nameB = nameB ?? string.Empty;
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var found = -1;
        foreach (var (rect, index) in _barRects)
        {
            if (rect.Contains(e.Location)) { found = index; break; }
        }

        if (found == _hoverIndex) return;
        _hoverIndex = found;
        if (found >= 0)
        {
            var a = found < _seriesA.Length ? _seriesA[found] : 0;
            var b = found < _seriesB.Length ? _seriesB[found] : 0;
            var text = TooltipFormatter?.Invoke(found, a, b)
                       ?? BuildDefaultTooltip(found, a, b);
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
    }

    private string BuildDefaultTooltip(int index, decimal a, decimal b)
    {
        var label = index < _labels.Length ? _labels[index] : string.Empty;
        if (string.IsNullOrEmpty(_nameB))
            return $"{label}: {ValueFormatter(a)}";
        return $"{label}\n• {_nameA}: {ValueFormatter(a)}\n• {_nameB}: {ValueFormatter(b)}\nTổng: {ValueFormatter(a + b)}";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        _barRects.Clear();

        if (_labels.Length == 0)
        {
            DrawCentered(g, "Chưa có dữ liệu để hiển thị");
            return;
        }

        var count = _labels.Length;
        var hasB = _seriesB.Length > 0 && _seriesB.Any(v => v > 0);
        var maxTotal = 0m;
        for (var i = 0; i < count; i++)
        {
            var a = i < _seriesA.Length ? _seriesA[i] : 0m;
            var b = hasB && i < _seriesB.Length ? _seriesB[i] : 0m;
            maxTotal = Math.Max(maxTotal, a + b);
        }

        // Chú giải
        var legendX = 4;
        var legendY = 6;
        legendX = DrawLegend(g, legendX, legendY, SeriesAColor, _nameA);
        if (hasB) DrawLegend(g, legendX, legendY, SeriesBColor, _nameB);

        if (maxTotal <= 0)
        {
            DrawCentered(g, "Chưa phát sinh dữ liệu trong khoảng thời gian này");
            return;
        }

        var left = 58;
        var right = 12;
        var top = 36;
        var bottom = 30;
        var plot = new Rectangle(left, top, Math.Max(40, Width - left - right), Math.Max(40, Height - top - bottom));

        var niceMax = NiceMax(maxTotal, out var step);
        var gridFont = AppTheme.Body(8f);

        for (var i = 0; i <= 4; i++)
        {
            var value = step * i;
            var y = plot.Bottom - (int)Math.Round((double)(value / niceMax) * plot.Height);
            using var pen = new Pen(i == 0 ? AppTheme.BorderLight : AppTheme.GridLine, 1f);
            g.DrawLine(pen, plot.Left, y, plot.Right, y);

            var labelRect = new Rectangle(0, y - 9, left - 8, 18);
            TextRenderer.DrawText(g, ValueFormatter(value), gridFont, labelRect, AppTheme.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        var slotWidth = plot.Width / (float)count;
        var barWidth = Math.Clamp((int)(slotWidth * 0.46f), 5, 38);
        var labelStep = slotWidth >= 36 ? 1 : slotWidth >= 22 ? 2 : 3;
        var valueFont = AppTheme.Body(7.6f, FontStyle.Bold);

        for (var i = 0; i < count; i++)
        {
            var a = i < _seriesA.Length ? _seriesA[i] : 0m;
            var b = hasB && i < _seriesB.Length ? _seriesB[i] : 0m;
            var total = a + b;

            var slotX = plot.Left + i * slotWidth;
            var x = (int)Math.Round(slotX + (slotWidth - barWidth) / 2f);

            var hA = (int)Math.Round((double)(a / niceMax) * plot.Height);
            var hB = (int)Math.Round((double)(b / niceMax) * plot.Height);
            if (a > 0 && hA < 2) hA = 2;
            if (b > 0 && hB < 2) hB = 2;

            var yCursor = plot.Bottom;
            if (hA > 0)
            {
                var rectA = new Rectangle(x, yCursor - hA, barWidth, hA);
                AppTheme.FillRounded(g, rectA, Math.Min(4, barWidth / 2), SeriesAColor);
                yCursor -= hA;
            }
            if (hB > 0)
            {
                var rectB = new Rectangle(x, yCursor - hB, barWidth, hB);
                AppTheme.FillRounded(g, rectB, Math.Min(4, barWidth / 2), SeriesBColor);
                yCursor -= hB;
            }

            if (total > 0)
            {
                var topY = plot.Bottom - hA - hB;
                _barRects.Add((new Rectangle((int)slotX, topY, (int)Math.Ceiling(slotWidth), plot.Bottom - topY), i));

                if (ShowTotals && slotWidth >= 28 && topY - 18 > top - 4)
                {
                    var text = ValueFormatter(total);
                    var textRect = new Rectangle((int)slotX - 16, topY - 18, (int)Math.Ceiling(slotWidth) + 32, 16);
                    TextRenderer.DrawText(g, text, valueFont, textRect, AppTheme.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }

            if (i % labelStep == 0)
            {
                var labelRect = new Rectangle((int)slotX, plot.Bottom + 8, (int)Math.Ceiling(slotWidth), 18);
                TextRenderer.DrawText(g, _labels[i], AppTheme.Body(8.2f), labelRect, AppTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    private static int DrawLegend(Graphics g, int x, int y, Color color, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return x;
        AppTheme.FillRounded(g, new Rectangle(x, y + 2, 10, 10), 3, color);
        var size = TextRenderer.MeasureText(g, text, AppTheme.Body(8.5f), new Size(500, 50), TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, text, AppTheme.Body(8.5f), new Rectangle(x + 16, y - 2, size.Width + 4, 18), AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        return x + 16 + size.Width + 18;
    }

    private void DrawCentered(Graphics g, string text)
    {
        TextRenderer.DrawText(g, text, AppTheme.Body(10f), ClientRectangle, AppTheme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    private static decimal NiceMax(decimal max, out decimal step)
    {
        if (max <= 0) { step = 1; return 4; }
        var rough = max / 4m;
        var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)rough)));
        decimal chosen = 10m;
        foreach (var candidate in new[] { 1m, 2m, 2.5m, 5m, 10m })
        {
            if (rough <= candidate * magnitude) { chosen = candidate * magnitude; break; }
        }
        step = chosen;
        return step * 4m;
    }
}
