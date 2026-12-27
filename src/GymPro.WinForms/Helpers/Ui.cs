using System.Drawing.Drawing2D;
using System.Globalization;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Helpers;

public enum BadgeKind
{
    Success,
    Warning,
    Danger,
    Info,
    Neutral,
    Purple,
    Orange
}

/// <summary>Tiện ích dùng chung cho bảng dữ liệu, badge, thẻ nội dung và định dạng.</summary>
public static class Ui
{
    public static (Color bg, Color fg) BadgeColors(BadgeKind kind) => kind switch
    {
        BadgeKind.Success => (Color.FromArgb(20, 61, 43), Color.FromArgb(74, 222, 128)),
        BadgeKind.Warning => (Color.FromArgb(74, 52, 19), Color.FromArgb(251, 191, 36)),
        BadgeKind.Danger => (Color.FromArgb(74, 29, 29), Color.FromArgb(252, 165, 165)),
        BadgeKind.Info => (Color.FromArgb(20, 54, 77), Color.FromArgb(125, 211, 252)),
        BadgeKind.Purple => (Color.FromArgb(43, 42, 94), Color.FromArgb(196, 181, 253)),
        BadgeKind.Orange => (Color.FromArgb(74, 40, 16), Color.FromArgb(253, 186, 116)),
        _ => (Color.FromArgb(42, 52, 69), Color.FromArgb(203, 213, 225))
    };

    public static BadgeKind ForMemberStatus(string? status) => status switch
    {
        "Active" => BadgeKind.Success,
        "Locked" => BadgeKind.Warning,
        "Inactive" => BadgeKind.Neutral,
        _ => BadgeKind.Neutral
    };

    public static BadgeKind ForMembershipStatus(string? status) => status switch
    {
        "Active" => BadgeKind.Success,
        "Upcoming" => BadgeKind.Info,
        "Expired" => BadgeKind.Danger,
        "Cancelled" => BadgeKind.Neutral,
        _ => BadgeKind.Neutral
    };

    public static BadgeKind ForTrainerStatus(string? status) => status switch
    {
        "Active" => BadgeKind.Success,
        "OnLeave" => BadgeKind.Warning,
        "Inactive" => BadgeKind.Neutral,
        _ => BadgeKind.Neutral
    };

    public static BadgeKind ForPtStatus(string? status) => status switch
    {
        "Active" => BadgeKind.Success,
        "Completed" => BadgeKind.Purple,
        "Expired" => BadgeKind.Danger,
        "Cancelled" => BadgeKind.Neutral,
        _ => BadgeKind.Neutral
    };

    public static BadgeKind ForAttendance(bool isOpen) => isOpen ? BadgeKind.Success : BadgeKind.Neutral;

    public static BadgeKind ForScheduleStatus(string? status, bool overdue = false)
    {
        if (status == "Scheduled") return overdue ? BadgeKind.Warning : BadgeKind.Success;
        return status switch
        {
            "Completed" => BadgeKind.Purple,
            "Cancelled" => BadgeKind.Neutral,
            _ => BadgeKind.Neutral
        };
    }

    public static BadgeKind ForEmailStatus(string? status) => status switch
    {
        "Sent" => BadgeKind.Success,
        "Simulated" => BadgeKind.Info,
        "Failed" => BadgeKind.Danger,
        _ => BadgeKind.Neutral
    };

    public static void StyleGrid(AppGrid grid)
    {
        grid.BackgroundColor = AppTheme.Card;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = AppTheme.GridLine;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AllowUserToResizeColumns = false;
        grid.AllowUserToOrderColumns = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AutoGenerateColumns = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersHeight = 42;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ScrollBars = ScrollBars.Vertical;
        grid.RowTemplate.Height = 46;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Card,
            ForeColor = AppTheme.TextMuted,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            SelectionBackColor = AppTheme.Card,
            SelectionForeColor = AppTheme.TextMuted,
            WrapMode = DataGridViewTriState.False
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Card,
            ForeColor = AppTheme.TextPrimary,
            Font = AppTheme.Body(9.8f),
            SelectionBackColor = Color.FromArgb(53, 38, 27),
            SelectionForeColor = AppTheme.TextPrimary,
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            WrapMode = DataGridViewTriState.False
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(21, 28, 40),
            ForeColor = AppTheme.TextPrimary,
            SelectionBackColor = Color.FromArgb(53, 38, 27),
            SelectionForeColor = AppTheme.TextPrimary
        };
    }

    public static DataGridViewTextBoxColumn Col(string property, string header, int width, bool fill = false,
        DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, string? format = null)
    {
        var col = new DataGridViewTextBoxColumn
        {
            Name = property,
            DataPropertyName = property,
            HeaderText = header,
            Width = width,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None
        };
        col.DefaultCellStyle.Alignment = align;
        col.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        if (!string.IsNullOrEmpty(format)) col.DefaultCellStyle.Format = format;
        return col;
    }

    public static void PaintBadge(DataGridViewCellPaintingEventArgs e, string? text, BadgeKind kind)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        e.PaintBackground(e.ClipBounds, true);
        e.Handled = true;

        if (string.IsNullOrWhiteSpace(text)) return;

        var (bg, fg) = BadgeColors(kind);
        if (e.Graphics is null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var font = AppTheme.Body(8.4f, FontStyle.Bold);
        var measured = TextRenderer.MeasureText(g, text, font, new Size(1000, 100), TextFormatFlags.NoPadding);
        var height = 26;
        var width = Math.Min(e.CellBounds.Width - 12, measured.Width + 22);
        if (width < 10) return;

        var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - height) / 2, width, height);
        AppTheme.FillRounded(g, rect, 13, bg);
        TextRenderer.DrawText(g, text, font, rect, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    public static Label MakeLabel(string text, Font font, Color color, bool autoSize = true) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoSize = autoSize,
        UseMnemonic = false,
        UseCompatibleTextRendering = false
    };

    /// <summary>Tạo thanh tiêu đề thẻ (title + subtitle + control bên phải).</summary>
    public static Panel CardHeader(string title, string? subtitle = null, Control? right = null)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = AppTheme.Card };
        var lblTitle = MakeLabel(title, AppTheme.Display(12.5f), AppTheme.TextPrimary);
        lblTitle.Name = "headerTitle";
        lblTitle.Location = new Point(0, subtitle is null ? 14 : 2);
        panel.Controls.Add(lblTitle);

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var lblSub = MakeLabel(subtitle!, AppTheme.Body(8.8f), AppTheme.TextMuted);
            lblSub.Name = "headerSubtitle";
            lblSub.Location = new Point(0, 27);
            panel.Controls.Add(lblSub);
        }

        if (right is not null)
        {
            right.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            panel.Controls.Add(right);
            void Place() => right.Location = new Point(Math.Max(0, panel.Width - right.Width), (panel.Height - right.Height) / 2);
            panel.Resize += (_, _) => Place();
            Place();
        }

        return panel;
    }

    public static void SetHeaderText(Panel header, string? title = null, string? subtitle = null)
    {
        if (title is not null && header.Controls["headerTitle"] is Label titleLabel) titleLabel.Text = title;
        if (subtitle is not null && header.Controls["headerSubtitle"] is Label subLabel) subLabel.Text = subtitle;
    }

    /// <summary>Ghép header + nội dung theo chiều dọc, tự co giãn theo thẻ cha.</summary>
    public static TableLayoutPanel CardBody(Control header, Control content)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = AppTheme.Card,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        header.Dock = DockStyle.Fill;
        content.Dock = DockStyle.Fill;
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(content, 0, 1);
        return layout;
    }

    public static RoundedPanel Card(Padding? padding = null) => new()
    {
        Dock = DockStyle.Fill,
        Padding = padding ?? new Padding(18, 14, 18, 14),
        BackColor = AppTheme.Card,
        FillColor = AppTheme.Card,
        BorderColor = AppTheme.Border
    };

    public static string Initials(string? fullName)
    {
        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
        return (parts[^2][..1] + parts[^1][..1]).ToUpperInvariant();
    }

    public static string MoneyShort(decimal value) => StatusText.MoneyShort(value);

    public static bool TryParseMoney(string? raw, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var cleaned = raw.Trim().ToLowerInvariant().Replace("đ", "").Replace("vnd", "").Replace(" ", "")
            .Replace(".", "").Replace(",", "");
        return decimal.TryParse(cleaned, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public static void ApplyCircle(Control control)
    {
        if (control.Width <= 0 || control.Height <= 0) return;
        using var path = new GraphicsPath();
        path.AddEllipse(0, 0, control.Width - 1, control.Height - 1);
        var old = control.Region;
        control.Region = new Region(path);
        old?.Dispose();
    }

    public static void ApplyRoundedRegion(Control control, int radius)
    {
        if (control.Width <= 0 || control.Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius);
        var old = control.Region;
        control.Region = new Region(path);
        old?.Dispose();
    }

    public static void StyleCheckBox(CheckBox cb)
    {
        cb.FlatStyle = FlatStyle.Flat;
        cb.BackColor = Color.Transparent;
        cb.ForeColor = AppTheme.TextSecondary;
        cb.Font = AppTheme.Body(9.8f);
        cb.FlatAppearance.BorderColor = AppTheme.BorderLight;
        cb.FlatAppearance.CheckedBackColor = AppTheme.Primary;
        cb.Cursor = Cursors.Hand;
        cb.UseVisualStyleBackColor = false;
    }
}
