using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Drawing.Text;
using GymPro.Domain.Models;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Helpers;

/// <summary>Vẽ biên nhận thanh toán (khổ A5 dọc, 760×1000 px) và cấu hình in qua PrintDocument.</summary>
public static class PaymentReceipt
{
    public const int ReceiptWidth = 760;
    public const int ReceiptHeight = 1000;

    public static Bitmap Render(PaymentDetail p)
    {
        var bmp = new Bitmap(ReceiptWidth, ReceiptHeight, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.White);

        const float margin = 46f;
        var right = ReceiptWidth - margin;
        var contentWidth = right - margin;

        using var navy = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var orange = new SolidBrush(Color.FromArgb(234, 88, 12));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var body = new SolidBrush(Color.FromArgb(51, 65, 85));
        using var red = new SolidBrush(Color.FromArgb(185, 28, 28));
        using var green = new SolidBrush(Color.FromArgb(21, 128, 61));
        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near };
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };

        using var brandFont = new Font("Bahnschrift", 34f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var titleFont = new Font("Bahnschrift", 25f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var tagFont = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var subFont = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var labelFont = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var valueFont = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var nameFont = new Font("Segoe UI", 23f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var amountFont = new Font("Bahnschrift", 46f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var smallFont = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var pillFont = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel);

        // ----- Thương hiệu + tiêu đề -----
        using (var icon = BrandLogo.RenderIcon(54))
            g.DrawImage(icon, margin, 40, 54, 54);
        g.DrawString("GYM", brandFont, navy, margin + 64, 40, near);
        var gymW = g.MeasureString("GYM", brandFont).Width;
        g.DrawString("PRO", brandFont, orange, margin + 64 + gymW - 2, 40, near);
        g.DrawString("F I T N E S S   C L U B", tagFont, muted, margin + 66, 80, near);

        g.DrawString("BIÊN NHẬN THANH TOÁN", titleFont, navy, new RectangleF(right - 360, 40, 360, 30), far);
        g.DrawString($"Số: {p.PaymentCode}", subFont, muted, new RectangleF(right - 360, 74, 360, 22), far);

        // Nhãn trạng thái
        var pillText = p.IsRefunded ? "ĐÃ HOÀN TIỀN" : "ĐÃ THANH TOÁN";
        var pillW = p.IsRefunded ? 128f : 142f;
        var pillRect = new RectangleF(right - pillW, 102, pillW, 26);
        using (var pillPath = RoundRect(pillRect, 13))
        {
            using var pillFill = new SolidBrush(p.IsRefunded ? Color.FromArgb(254, 226, 226) : Color.FromArgb(220, 252, 231));
            using var pillBorder = new Pen(p.IsRefunded ? Color.FromArgb(252, 165, 165) : Color.FromArgb(134, 239, 172), 1.2f);
            g.FillPath(pillFill, pillPath);
            g.DrawPath(pillBorder, pillPath);
        }
        g.DrawString(pillText, pillFont, p.IsRefunded ? red : green, new RectangleF(pillRect.X, pillRect.Y + 5, pillRect.Width, 18), center);

        using (var divider = new Pen(Color.FromArgb(226, 232, 240), 1.5f))
            g.DrawLine(divider, margin, 136, right, 136);

        // ----- Hội viên -----
        g.DrawString("HỘI VIÊN", tagFont, muted, margin, 152, near);
        g.DrawString(p.MemberName, nameFont, navy, new RectangleF(margin, 172, contentWidth, 34), near);
        g.DrawString($"Mã hội viên: {p.MemberCode}", subFont, muted, margin, 212, near);

        // ----- Chi tiết giao dịch -----
        var rows = new (string Label, string Value)[]
        {
            ("Loại giao dịch", p.PaymentTypeText),
            ("Nội dung", p.Description),
            ("Phương thức thanh toán", p.PaymentMethodText),
            ("Thời điểm thu", p.PaidAtText),
            ("Người thu", string.IsNullOrWhiteSpace(p.CreatedByName) ? "—" : p.CreatedByName)
        };

        var y = 254f;
        for (var i = 0; i < rows.Length; i++)
        {
            if (i % 2 == 0)
            {
                using var rowPath = RoundRect(new RectangleF(margin - 12, y, contentWidth + 24, 40), 8);
                using var rowFill = new SolidBrush(Color.FromArgb(248, 250, 252));
                g.FillPath(rowFill, rowPath);
            }
            g.DrawString(rows[i].Label, labelFont, muted, margin, y + 11, near);
            g.DrawString(rows[i].Value, valueFont, navy, new RectangleF(margin + 186, y + 9, contentWidth - 190, 24), near);
            y += 42;
        }

        // ----- Số tiền -----
        y += 14;
        var amountRect = new RectangleF(margin, y, contentWidth, 108);
        using (var amountPath = RoundRect(amountRect, 16))
        {
            using var amountFill = new SolidBrush(Color.FromArgb(255, 247, 237));
            using var amountBorder = new Pen(Color.FromArgb(253, 186, 116), 1.5f);
            g.FillPath(amountFill, amountPath);
            g.DrawPath(amountBorder, amountPath);
        }
        g.DrawString("SỐ TIỀN ĐÃ THU", tagFont, orange, margin + 24, y + 16, near);
        g.DrawString(p.AmountText, amountFont, orange, new RectangleF(margin + 24, y + 38, contentWidth - 48, 60), near);
        y += 124;

        // ----- Khối hoàn tiền (nếu có) -----
        if (p.IsRefunded)
        {
            var refundRect = new RectangleF(margin, y, contentWidth, 120);
            using (var refundPath = RoundRect(refundRect, 14))
            {
                using var refundFill = new SolidBrush(Color.FromArgb(254, 242, 242));
                using var refundBorder = new Pen(Color.FromArgb(252, 165, 165), 1.5f);
                g.FillPath(refundFill, refundPath);
                g.DrawPath(refundBorder, refundPath);
            }
            g.DrawString("GIAO DỊCH ĐÃ ĐƯỢC HOÀN TIỀN", tagFont, red, margin + 20, y + 14, near);
            g.DrawString($"Thời gian hoàn: {p.RefundedAtText}", labelFont, body, margin + 20, y + 40, near);
            g.DrawString($"Số tiền hoàn: {p.RefundAmountText}", labelFont, body, margin + 20, y + 62, near);
            g.DrawString($"Người hoàn: {(string.IsNullOrWhiteSpace(p.RefundedByName) ? "—" : p.RefundedByName)}", labelFont, body, margin + 20, y + 84, near);
            g.DrawString($"Lý do: {p.RefundReasonDisplay}", labelFont, body, new RectangleF(margin + 300, y + 40, contentWidth - 320, 22), near);
            y += 134;
        }

        if (!string.IsNullOrWhiteSpace(p.Notes))
        {
            g.DrawString($"Ghi chú: {p.Notes}", labelFont, body, new RectangleF(margin, y + 4, contentWidth, 44), near);
        }

        // ----- Chân biên nhận -----
        using (var footerLine = new Pen(Color.FromArgb(226, 232, 240), 1.5f))
            g.DrawLine(footerLine, margin, ReceiptHeight - 178, right, ReceiptHeight - 178);
        g.DrawString("Cảm ơn quý khách đã tập luyện cùng GymPro!", valueFont, navy, new RectangleF(margin, ReceiptHeight - 162, contentWidth, 24), center);

        var signY = ReceiptHeight - 122;
        g.DrawString("Người nộp tiền", labelFont, muted, new RectangleF(margin, signY, contentWidth / 2, 22), center);
        g.DrawString("Người thu tiền", labelFont, muted, new RectangleF(margin + contentWidth / 2, signY, contentWidth / 2, 22), center);
        using (var signPen = new Pen(Color.FromArgb(203, 213, 225), 1.2f) { DashStyle = DashStyle.Dash })
        {
            var lineW = 170f;
            var cx1 = margin + contentWidth * 0.25f;
            var cx2 = margin + contentWidth * 0.75f;
            g.DrawLine(signPen, cx1 - lineW / 2, ReceiptHeight - 74, cx1 + lineW / 2, ReceiptHeight - 74);
            g.DrawLine(signPen, cx2 - lineW / 2, ReceiptHeight - 74, cx2 + lineW / 2, ReceiptHeight - 74);
        }
        g.DrawString("Hotline 1900 0000  •  gympro.vn", smallFont, muted, new RectangleF(margin, ReceiptHeight - 48, contentWidth, 20), center);

        // Viền ngoài
        using (var borderPath = RoundRect(new RectangleF(22, 22, ReceiptWidth - 44, ReceiptHeight - 44), 18))
        using (var borderPen = new Pen(Color.FromArgb(203, 213, 225), 1.5f))
            g.DrawPath(borderPen, borderPath);

        return bmp;
    }

    /// <summary>Gắn sự kiện in ảnh biên nhận vừa vặn trong lề trang (mặc định A5/A4 đều tự co).</summary>
    public static void ConfigurePrint(PrintDocument document, PaymentDetail payment, Bitmap bitmap)
    {
        document.DocumentName = $"Bien nhan {payment.PaymentCode}";
        document.PrintPage += (_, e) =>
        {
            if (e.Graphics is null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var bounds = e.MarginBounds;
            var ratio = Math.Min((double)bounds.Width / ReceiptWidth, (double)bounds.Height / ReceiptHeight);
            var w = (int)Math.Round(ReceiptWidth * ratio);
            var h = (int)Math.Round(ReceiptHeight * ratio);
            var rect = new Rectangle(bounds.Left + (bounds.Width - w) / 2, bounds.Top, w, h);
            e.Graphics.DrawImage(bitmap, rect);
            e.HasMorePages = false;
        };
    }

    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2f;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
