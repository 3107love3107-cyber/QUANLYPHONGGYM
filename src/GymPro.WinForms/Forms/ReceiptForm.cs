using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Xem trước, in hoặc lưu ảnh biên nhận thanh toán của một giao dịch.</summary>
public sealed class ReceiptForm : AppWindow
{
    private readonly AppServices _services;
    private readonly int _paymentId;
    private readonly PictureBox _preview = new();
    private readonly Label _lblInfo = new();
    private readonly Label _lblHint = new();
    private readonly AppButton _btnPrint = new();
    private readonly AppButton _btnSave = new();
    private Bitmap? _bitmap;
    private PaymentDetail? _payment;

    public ReceiptForm(AppServices services, User currentUser, int paymentId)
        : base("Biên nhận thanh toán", "Xem trước, in hoặc lưu ảnh biên nhận của giao dịch", 640, 720)
    {
        _services = services;
        _paymentId = paymentId;
        BuildLayout();
        LoadPayment();
    }

    private void BuildLayout()
    {
        var previewCard = new RoundedPanel
        {
            Location = new Point(0, 0),
            Size = new Size(588, 470),
            CornerRadius = 16,
            FillColor = AppTheme.CardAlt,
            BorderColor = AppTheme.Border,
            Padding = new Padding(14)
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
        _lblInfo.Location = new Point(0, 482);
        _lblInfo.Size = new Size(588, 22);
        _lblInfo.UseCompatibleTextRendering = false;

        _lblHint.Font = AppTheme.Body(8.6f);
        _lblHint.ForeColor = AppTheme.TextMuted;
        _lblHint.BackColor = AppTheme.Bg;
        _lblHint.AutoSize = false;
        _lblHint.Location = new Point(0, 506);
        _lblHint.Size = new Size(588, 36);
        _lblHint.UseCompatibleTextRendering = false;

        _btnSave.Text = "Lưu ảnh PNG";
        _btnSave.IconGlyph = "\uE74E";
        _btnSave.Style = AppButtonStyle.Secondary;
        _btnSave.Size = new Size(148, 42);
        _btnSave.Click += (_, _) => SavePng();

        _btnPrint.Text = "In biên nhận";
        _btnPrint.IconGlyph = "\uE749";
        _btnPrint.Style = AppButtonStyle.Primary;
        _btnPrint.Size = new Size(148, 42);
        _btnPrint.Click += (_, _) => PrintReceipt();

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

    private void LoadPayment()
    {
        try
        {
            _payment = _services.Payments.GetById(_paymentId)
                ?? throw new InvalidOperationException("Không tìm thấy giao dịch thanh toán.");
            _bitmap?.Dispose();
            _bitmap = PaymentReceipt.Render(_payment);
            _preview.Image = _bitmap;
            _lblInfo.Text = $"{_payment.PaymentCode}  •  {_payment.MemberName}  •  {_payment.AmountText}  •  {_payment.PaymentStatusText}";
            _lblHint.Text = "Biên nhận khổ A5 dọc: in qua hộp thoại xem trước của Windows hoặc lưu ảnh PNG để gửi cho hội viên. " +
                            "Nếu giao dịch đã hoàn tiền, biên nhận hiển thị rõ trạng thái hoàn tiền.";
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Không thể tạo biên nhận: " + ex.Message;
            _btnPrint.Enabled = false;
            _btnSave.Enabled = false;
        }
    }

    private void SavePng()
    {
        if (_bitmap is null || _payment is null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Lưu ảnh biên nhận",
            Filter = "Ảnh PNG|*.png",
            FileName = $"BienNhan_{_payment.PaymentCode}.png",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _bitmap.Save(dialog.FileName, ImageFormat.Png);
            Toast.Show(this, "Đã lưu ảnh biên nhận: " + Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể lưu ảnh biên nhận: " + ex.Message, success: false);
        }
    }

    private void PrintReceipt()
    {
        if (_bitmap is null || _payment is null) return;
        try
        {
            using var document = new PrintDocument();
            PaymentReceipt.ConfigurePrint(document, _payment, _bitmap);

            using var preview = new PrintPreviewDialog
            {
                Document = document,
                Width = 920,
                Height = 760,
                StartPosition = FormStartPosition.CenterParent,
                Text = $"Xem trước khi in biên nhận — {_payment.PaymentCode}"
            };
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể in biên nhận: " + ex.Message, success: false);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _preview.Image = null;
        _bitmap?.Dispose();
        _bitmap = null;
        base.OnFormClosed(e);
    }
}
