using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Thẻ KPI: icon + tiêu đề + giá trị lớn + dòng mô tả / xu hướng.</summary>
public class StatCard : RoundedPanel
{
    private string _title = string.Empty;
    private string _value = string.Empty;
    private string _subtitle = string.Empty;
    private string _iconGlyph = string.Empty;
    private Color _accent = AppTheme.Primary;
    private Color _subtitleColor = AppTheme.TextMuted;

    public string Title { get => _title; set { _title = value; Invalidate(); } }
    public string Value { get => _value; set { _value = value; Invalidate(); } }
    public string Subtitle { get => _subtitle; set { _subtitle = value; Invalidate(); } }
    public string IconGlyph { get => _iconGlyph; set { _iconGlyph = value; Invalidate(); } }
    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }
    public Color SubtitleColor { get => _subtitleColor; set { _subtitleColor = value; Invalidate(); } }

    public StatCard()
    {
        CornerRadius = 16;
        FillColor = AppTheme.Card;
        BorderColor = AppTheme.Border;
        Padding = new Padding(0);
        Margin = new Padding(0);
    }

    public void SetData(string title, string value, string subtitle, string iconGlyph, Color accent, Color? subtitleColor = null)
    {
        _title = title;
        _value = value;
        _subtitle = subtitle;
        _iconGlyph = iconGlyph;
        _accent = accent;
        _subtitleColor = subtitleColor ?? AppTheme.TextMuted;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var tall = Height >= 124;

        // Ô icon
        var iconSize = tall ? 38 : 34;
        var iconTop = tall ? 14 : 10;
        var iconRect = new Rectangle(18, iconTop, iconSize, iconSize);
        AppTheme.FillRounded(g, iconRect, 11, Color.FromArgb(42, _accent));
        TextRenderer.DrawText(g, string.IsNullOrEmpty(_iconGlyph) ? "\uE9D2" : _iconGlyph, AppTheme.Icon(tall ? 12.5f : 11.5f), iconRect, _accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Tiêu đề (cho phép xuống 2 dòng)
        var titleRect = new Rectangle(66, iconTop - 2, Math.Max(10, Width - 80), iconSize + 6);
        TextRenderer.DrawText(g, _title, AppTheme.Body(8.8f, FontStyle.Bold), titleRect, AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        // Giá trị lớn
        var valueY = tall ? 54 : 44;
        var valueRect = new Rectangle(18, valueY, Math.Max(10, Width - 32), tall ? 38 : 34);
        TextRenderer.DrawText(g, _value, AppTheme.Display(tall ? 22.5f : 20f), valueRect, AppTheme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        // Mô tả / xu hướng
        var subY = tall ? Height - 32 : Height - 30;
        var subRect = new Rectangle(18, subY, Math.Max(10, Width - 32), 20);
        TextRenderer.DrawText(g, _subtitle, AppTheme.Body(8.4f), subRect, _subtitleColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
