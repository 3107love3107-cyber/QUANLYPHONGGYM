using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại xác nhận hoàn tiền một giao dịch thanh toán (chỉ Admin).</summary>
public sealed class RefundPaymentForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly PaymentDetail _payment;
    private readonly InputBox _txtReason = new();

    public bool Refunded { get; private set; }

    public RefundPaymentForm(AppServices services, User currentUser, PaymentDetail payment)
        : base("Hoàn tiền giao dịch", $"Giao dịch {payment.PaymentCode} • {payment.MemberName}", 560, 486, "Xác nhận hoàn tiền")
    {
        _services = services;
        _currentUser = currentUser;
        _payment = payment;
        BuildFields();
    }

    private void BuildFields()
    {
        const int width = 508;

        var infoCard = new RoundedPanel
        {
            Location = new Point(0, 0),
            Size = new Size(width, 118),
            CornerRadius = 12,
            FillColor = AppTheme.CardAlt,
            BorderColor = AppTheme.Border,
            Padding = new Padding(0)
        };

        var lblTitle = new Label
        {
            Text = $"{_payment.PaymentCode}  •  {_payment.PaymentTypeText}",
            Font = AppTheme.Display(11.5f),
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.CardAlt,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(16, 12),
            Size = new Size(width - 32, 24),
            UseCompatibleTextRendering = false
        };
        var lblDesc = new Label
        {
            Text = $"{_payment.MemberName} ({_payment.MemberCode})  •  {_payment.Description}",
            Font = AppTheme.Body(8.8f),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.CardAlt,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(16, 38),
            Size = new Size(width - 32, 20),
            UseCompatibleTextRendering = false
        };
        var lblMeta = new Label
        {
            Text = $"{_payment.PaidAtText}  •  {_payment.PaymentMethodText}  •  Thu bởi {_payment.CreatedByName}",
            Font = AppTheme.Body(8.5f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.CardAlt,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(16, 60),
            Size = new Size(width - 32, 20),
            UseCompatibleTextRendering = false
        };
        var lblAmount = new Label
        {
            Text = _payment.AmountText,
            Font = AppTheme.Display(15f),
            ForeColor = AppTheme.Primary,
            BackColor = AppTheme.CardAlt,
            AutoSize = true,
            Location = new Point(16, 82),
            UseCompatibleTextRendering = false
        };
        infoCard.Controls.Add(lblTitle);
        infoCard.Controls.Add(lblDesc);
        infoCard.Controls.Add(lblMeta);
        infoCard.Controls.Add(lblAmount);
        ContentPanel.Controls.Add(infoCard);

        var warning = new Label
        {
            Text = "Hoàn toàn bộ số tiền đã thu: giao dịch chuyển sang trạng thái Đã hoàn tiền và không còn được tính vào doanh thu báo cáo. " +
                   "Gói tập / hợp đồng PT liên quan KHÔNG tự động hủy — hãy hủy ở màn hình tương ứng nếu cần.",
            Font = AppTheme.Body(8.5f),
            ForeColor = Color.FromArgb(253, 186, 116),
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(0, 130),
            Size = new Size(width, 56),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(warning);

        var lblReason = new Label
        {
            Text = "Lý do hoàn tiền",
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(0, 196),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(lblReason);

        _txtReason.Location = new Point(0, 217);
        _txtReason.Size = new Size(width, 40);
        _txtReason.MaxLength = 300;
        _txtReason.PlaceholderText = "VD: hội viên chuyển công tác, hoàn tiền theo thỏa thuận...";
        _txtReason.TextChanged += (_, _) => _txtReason.SetError(false);
        ContentPanel.Controls.Add(_txtReason);

        var lblActor = new Label
        {
            Text = $"Người thực hiện: {_currentUser.FullName} ({_currentUser.RoleText})  •  {DateTime.Now:HH:mm dd/MM/yyyy}",
            Font = AppTheme.Body(8.4f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(0, 270),
            Size = new Size(width, 20),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(lblActor);
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtReason.SetError(false);

        try
        {
            Cursor = Cursors.WaitCursor;
            _services.Payments.Refund(_payment.PaymentId, _txtReason.Text, _currentUser.UserId);
            Refunded = true;
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field == "Reason" ? _txtReason : (Control?)_txtReason;
            ShowError(ex.Message, focus);
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Không thể hoàn tiền: " + ex.Message);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
