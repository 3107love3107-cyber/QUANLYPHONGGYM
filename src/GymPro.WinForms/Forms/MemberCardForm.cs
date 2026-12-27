using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Drawing.Text;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;
using QRCoder;

namespace GymPro.WinForms.Forms;

/// <summary>Xem trước, lưu PNG và in thẻ hội viên kèm mã QR (QR chứa CardCode để quét tại quầy điểm danh).</summary>
public sealed class MemberCardForm : AppWindow
{
    private const int CardW = 1012;
    private const int CardH = 638;

    private readonly AppServices _services;
    private readonly int _memberId;
    private readonly PictureBox _preview = new();
    private readonly Label _lblInfo = new();
    private readonly Label _lblHint = new();
    private readonly AppButton _btnPrint = new();
    private readonly AppButton _btnSave = new();
    private Bitmap? _cardBitmap;
    private MemberOverview? _member;

    public MemberCardForm(AppServices services, User currentUser, int memberId)
        : base("Thẻ hội viên & mã QR", "In thẻ hoặc lưu ảnh PNG — mã QR chứa mã thẻ dùng để quét tại quầy điểm danh", 760, 690)
    {
        _services = services;
        _memberId = memberId;

        BuildLayout();
        LoadMember();
    }

    private void BuildLayout()
    {
        var previewCard = new RoundedPanel
        {
            Location = new Point(0, 0),
            Size = new Size(708, 404),
            CornerRadius = 16,
            FillColor = AppTheme.CardAlt,
            BorderColor = AppTheme.Border,
            Padding = new Padding(16)
        };

        _preview.Dock = DockStyle.Fill;
        _preview.BackColor = AppTheme.CardAlt;
        _preview.SizeMode = PictureBoxSizeMode.Zoom;
        previewCard.Controls.Add(_preview);
        ContentPanel.Controls.Add(previewCard);

        _lblInfo.Font = AppTheme.Body(9.2f, FontStyle.Bold);
        _lblInfo.ForeColor = AppTheme.TextSecondary;
        _lblInfo.BackColor = AppTheme.Bg;
        _lblInfo.AutoSize = false;
        _lblInfo.AutoEllipsis = true;
        _lblInfo.Location = new Point(0, 418);
        _lblInfo.Size = new Size(708, 22);
        _lblInfo.UseCompatibleTextRendering = false;

        _lblHint.Font = AppTheme.Body(8.7f);
        _lblHint.ForeColor = AppTheme.TextMuted;
        _lblHint.BackColor = AppTheme.Bg;
        _lblHint.AutoSize = false;
        _lblHint.Location = new Point(0, 442);
        _lblHint.Size = new Size(708, 40);
        _lblHint.UseCompatibleTextRendering = false;

        _btnSave.Text = "Lưu ảnh PNG";
        _btnSave.IconGlyph = "\uE74E";
        _btnSave.Style = AppButtonStyle.Secondary;
        _btnSave.Size = new Size(148, 42);
        _btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _btnSave.Click += (_, _) => SavePng();

        _btnPrint.Text = "In thẻ";
        _btnPrint.IconGlyph = "\uE749";
        _btnPrint.Style = AppButtonStyle.Primary;
        _btnPrint.Size = new Size(128, 42);
        _btnPrint.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _btnPrint.Click += (_, _) => PrintCard();

        ContentPanel.Controls.Add(_lblInfo);
        ContentPanel.Controls.Add(_lblHint);
        ContentPanel.Controls.Add(_btnSave);
        ContentPanel.Controls.Add(_btnPrint);

        void LayoutButtons()
        {
            var w = ContentPanel.ClientSize.Width - ContentPanel.Padding.Right;
            var h = ContentPanel.ClientSize.Height - ContentPanel.Padding.Bottom;
            _btnPrint.Location = new Point(Math.Max(0, w - _btnPrint.Width), Math.Max(0, h - _btnPrint.Height));
            _btnSave.Location = new Point(Math.Max(0, _btnPrint.Left - _btnSave.Width - 10), _btnPrint.Top);
        }
        ContentPanel.Resize += (_, _) => LayoutButtons();
        Shown += (_, _) => LayoutButtons();
        LayoutButtons();
    }

    private void LoadMember()
    {
        try
        {
            _member = _services.Members.GetOverview(_memberId)
                ?? throw new InvalidOperationException("Không tìm thấy hội viên.");
            _cardBitmap?.Dispose();
            _cardBitmap = RenderCard(_member);
            _preview.Image = _cardBitmap;
            _lblInfo.Text = $"{_member.FullName}  •  Mã HV: {_member.MemberCode}  •  Mã thẻ (QR): {_member.CardCode}";
            _lblHint.Text = "Đầu đọc mã vạch/QR hoạt động như bàn phím: đặt con trỏ ở ô tìm kiếm trang Điểm danh, quét mã trên thẻ để tra cứu và điểm danh. " +
                            "Kích thước thẻ chuẩn 85.6 × 54 mm (tỉ lệ như thẻ ngân hàng).";
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Không thể tạo thẻ hội viên: " + ex.Message;
            _btnPrint.Enabled = false;
            _btnSave.Enabled = false;
        }
    }

    private static Bitmap RenderCard(MemberOverview m)
    {
        var bmp = new Bitmap(CardW, CardH, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var cardRect = new Rectangle(0, 0, CardW, CardH);
        using var cardPath = AppTheme.RoundedPath(cardRect, 44);
        g.SetClip(cardPath);

        // Nền gradient + họa tiết hình học
        using (var bg = new LinearGradientBrush(cardRect, Color.FromArgb(15, 23, 42), Color.FromArgb(30, 41, 59), 35f))
            g.FillRectangle(bg, cardRect);

        using (var glow = new SolidBrush(Color.FromArgb(28, AppTheme.Primary)))
            g.FillEllipse(glow, CardW - 470, CardH - 260, 520, 520);
        for (var i = 0; i < 4; i++)
        {
            using var stripe = new Pen(Color.FromArgb(22, AppTheme.Primary), 20f);
            var x = 36 + i * 58;
            g.DrawLine(stripe, x, CardH, x + 210, 360);
        }

        // Logo thương hiệu (mark vector)
        BrandLogo.DrawMark(g, new RectangleF(46, 27, 64, 64));

        using var brandFont = new Font("Bahnschrift", 36f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brandSubFont = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var whiteBrush = new SolidBrush(Color.FromArgb(248, 250, 252));
        using var orangeBrush = new SolidBrush(AppTheme.Primary);
        using var secondaryBrush = new SolidBrush(Color.FromArgb(203, 213, 225));
        using var mutedBrush = new SolidBrush(Color.FromArgb(148, 163, 184));
        using var dimBrush = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var leftFormat = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        g.DrawString("GYM", brandFont, whiteBrush, 122, 27, leftFormat);
        var gymWidth = g.MeasureString("GYM", brandFont).Width;
        g.DrawString("PRO", brandFont, orangeBrush, 122 + gymWidth - 3, 27, leftFormat);
        g.DrawString("F I T N E S S   C L U B", brandSubFont, mutedBrush, 123, 73, leftFormat);

        // Trạng thái gói (góc phải trên)
        var (statusText, statusColor) = m.MembershipStatus switch
        {
            "Active" => ("ĐANG HIỆU LỰC", Color.FromArgb(74, 222, 128)),
            "Upcoming" => ("SẮP HIỆU LỰC", Color.FromArgb(125, 211, 252)),
            "Expired" => ("HẾT HẠN", Color.FromArgb(252, 165, 165)),
            _ => ("CHƯA CÓ GÓI", Color.FromArgb(203, 213, 225))
        };
        using (var statusFont = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            var size = g.MeasureString(statusText, statusFont);
            var pill = new RectangleF(CardW - 46 - size.Width - 34, 42, size.Width + 34, 34);
            using var pillBg = new SolidBrush(Color.FromArgb(46, statusColor));
            using var pillPath = AppTheme.RoundedPath(Rectangle.Round(pill), 17);
            g.FillPath(pillBg, pillPath);
            using var statusBrush = new SolidBrush(statusColor);
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(statusText, statusFont, statusBrush, pill, center);
        }

        // Thông tin hội viên
        using var tinyFont = new Font("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString("HỘI VIÊN", tinyFont, mutedBrush, 48, 142, leftFormat);

        var nameSize = 44f;
        var nameFont = new Font("Bahnschrift", nameSize, FontStyle.Bold, GraphicsUnit.Pixel);
        while (g.MeasureString(m.FullName, nameFont).Width > 560 && nameSize > 26)
        {
            nameFont.Dispose();
            nameSize -= 4;
            nameFont = new Font("Bahnschrift", nameSize, FontStyle.Bold, GraphicsUnit.Pixel);
        }
        g.DrawString(m.FullName, nameFont, whiteBrush, 46, 160, leftFormat);
        nameFont.Dispose();

        using (var codeFont = new Font("Segoe UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var sepBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
        {
            g.DrawString($"{m.MemberCode}   •   Thẻ: {m.CardCode}", codeFont, secondaryBrush, 48, 228, leftFormat);
        }

        using (var divider = new Pen(Color.FromArgb(51, 65, 85), 2f))
            g.DrawLine(divider, 48, 276, CardW - 300, 276);

        // Gói tập & thời hạn
        g.DrawString("GÓI TẬP", tinyFont, mutedBrush, 48, 294, leftFormat);
        using var pkgFont = new Font("Bahnschrift", 30f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var packageBrush = new SolidBrush(Color.FromArgb(253, 186, 116));
        g.DrawString(m.PackageName ?? "Chưa đăng ký gói", pkgFont, packageBrush, 46, 312, leftFormat);

        using var infoFont = new Font("Segoe UI", 19f, FontStyle.Regular, GraphicsUnit.Pixel);
        var expiryLine = m.MembershipStatus switch
        {
            "Active" => $"Hiệu lực đến {m.MembershipEndDate:dd/MM/yyyy}  •  còn {Math.Max(0, m.DaysRemaining ?? 0)} ngày",
            "Upcoming" => $"Bắt đầu từ {m.MembershipStartDate:dd/MM/yyyy}",
            "Expired" => $"Đã hết hạn ngày {m.MembershipEndDate:dd/MM/yyyy}",
            _ => "Chưa có gói tập hiệu lực"
        };
        g.DrawString(expiryLine, infoFont, secondaryBrush, 48, 358, leftFormat);
        using var smallFont = new Font("Segoe UI", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
        g.DrawString($"Thành viên từ {m.JoinDate:dd/MM/yyyy}  •  {m.Phone}", smallFont, mutedBrush, 48, 392, leftFormat);

        // Khối QR
        var qrPanel = new Rectangle(CardW - 280, 146, 232, 232);
        AppTheme.FillRounded(g, qrPanel, 20, Color.White);
        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(m.CardCode, QRCodeGenerator.ECCLevel.Q);
            using var qr = new QRCode(data);
            using var qrBitmap = qr.GetGraphic(12, Color.FromArgb(15, 23, 42), Color.White, true);
            g.DrawImage(qrBitmap, new Rectangle(qrPanel.X + 14, qrPanel.Y + 14, qrPanel.Width - 28, qrPanel.Height - 28));
        }
        catch
        {
            using var errFont = new Font("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("QR", errFont, Brushes.Black, qrPanel, center);
        }

        using var cardCodeFont = new Font("Consolas", 23f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(m.CardCode, cardCodeFont, whiteBrush, new RectangleF(CardW - 300, 388, 272, 28), centerFormat);
        g.DrawString("Quét mã để điểm danh", smallFont, mutedBrush, new RectangleF(CardW - 300, 416, 272, 22), centerFormat);

        // Chân thẻ
        using (var bottomLine = new Pen(Color.FromArgb(40, 55, 75), 1.5f))
            g.DrawLine(bottomLine, 48, CardH - 62, CardW - 48, CardH - 62);
        g.DrawString("Hotline 1900 0000  •  gympro.vn", smallFont, mutedBrush, 48, CardH - 50, leftFormat);
        using var footerFont = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var rightFormat = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near };
        g.DrawString("Thẻ thành viên GymPro", footerFont, dimBrush, CardW - 48, CardH - 49, rightFormat);

        g.ResetClip();
        using var border = new Pen(Color.FromArgb(71, 85, 105), 3f);
        g.DrawPath(border, cardPath);

        return bmp;
    }

    private void SavePng()
    {
        if (_cardBitmap is null || _member is null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Lưu ảnh thẻ hội viên",
            Filter = "Ảnh PNG|*.png",
            FileName = $"TheHoiVien_{_member.MemberCode}_{_member.CardCode}.png",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _cardBitmap.Save(dialog.FileName, ImageFormat.Png);
            Toast.Show(this, "Đã lưu ảnh thẻ hội viên: " + Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể lưu ảnh thẻ: " + ex.Message, success: false);
        }
    }

    private void PrintCard()
    {
        if (_cardBitmap is null || _member is null) return;
        try
        {
            using var document = new PrintDocument();
            document.DocumentName = $"The hoi vien {_member.MemberCode}";
            document.PrintPage += (_, e) =>
            {
                if (e.Graphics is null) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // Kích thước thẻ chuẩn 85.6 x 54 mm, đơn vị PrintDocument là 1/100 inch
                var width = (int)Math.Round(85.6 / 25.4 * 100);
                var height = (int)Math.Round(54.0 / 25.4 * 100);
                var rect = new Rectangle(e.MarginBounds.Left, e.MarginBounds.Top, width, height);
                e.Graphics.DrawImage(_cardBitmap, rect);
                e.HasMorePages = false;
            };

            using var preview = new PrintPreviewDialog
            {
                Document = document,
                Width = 920,
                Height = 680,
                StartPosition = FormStartPosition.CenterParent,
                Text = $"Xem trước khi in thẻ — {_member.FullName} ({_member.CardCode})"
            };
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể in thẻ: " + ex.Message, success: false);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _preview.Image = null;
        _cardBitmap?.Dispose();
        _cardBitmap = null;
        base.OnFormClosed(e);
    }
}
