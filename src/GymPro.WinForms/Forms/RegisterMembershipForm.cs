using GymPro.Business.Dtos;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Đăng ký mới hoặc gia hạn gói tập với phần xem trước thời hạn và kiểm tra trùng lấn.</summary>
public sealed class RegisterMembershipForm : AppDialog
{
    private readonly AppServices _services;
    private readonly int _memberId;
    private readonly int _userId;

    private readonly RoundedPanel _memberCard = new();
    private readonly Label _lblMemberName = new();
    private readonly Label _lblMemberMeta = new();
    private readonly Label _lblCurrentPackage = new();
    private readonly GridSurface _packageGrid = new();
    private readonly DateInput _dtpStart = new();
    private readonly AppCheckBox _chkContinue = new();
    private readonly InputBox _txtAmount = new();
    private readonly AppComboBox _cboPayment = new();
    private readonly InputBox _txtNotes = new();
    private readonly RoundedPanel _previewCard = new();
    private readonly Label _lblPreviewPeriod = new();
    private readonly Label _lblPreviewDays = new();
    private readonly Label _lblPreviewAmount = new();
    private readonly Label _lblPreviewWarning = new();

    private List<MembershipPackage> _packages = new();
    private MembershipDetail? _latest;
    private bool _updating;
    private bool _ready;

    public MembershipDetail? NewMembership { get; private set; }

    public RegisterMembershipForm(AppServices services, User currentUser, int memberId)
        : base("Đăng ký / Gia hạn gói tập", "Tính thời hạn tự động và kiểm tra trùng lấn trước khi lưu", 700, 712, "Xác nhận đăng ký")
    {
        _services = services;
        _memberId = memberId;
        _userId = currentUser.UserId;

        BuildLayout();
        LoadData();
    }

    private void BuildLayout()
    {
        // Thẻ thông tin hội viên
        _memberCard.Location = new Point(0, 0);
        _memberCard.Size = new Size(648, 74);
        _memberCard.CornerRadius = 12;
        _memberCard.FillColor = AppTheme.CardAlt;
        _memberCard.BorderColor = AppTheme.Border;
        _memberCard.Padding = new Padding(0);

        _lblMemberName.AutoSize = true;
        _lblMemberName.Font = AppTheme.Display(12f);
        _lblMemberName.ForeColor = AppTheme.TextPrimary;
        _lblMemberName.BackColor = AppTheme.CardAlt;
        _lblMemberName.Location = new Point(16, 8);
        _lblMemberName.UseCompatibleTextRendering = false;

        _lblMemberMeta.AutoSize = true;
        _lblMemberMeta.Font = AppTheme.Body(8.8f);
        _lblMemberMeta.ForeColor = AppTheme.TextMuted;
        _lblMemberMeta.BackColor = AppTheme.CardAlt;
        _lblMemberMeta.Location = new Point(16, 31);
        _lblMemberMeta.UseCompatibleTextRendering = false;

        _lblCurrentPackage.AutoSize = true;
        _lblCurrentPackage.Font = AppTheme.Body(8.8f, FontStyle.Bold);
        _lblCurrentPackage.ForeColor = AppTheme.TextSecondary;
        _lblCurrentPackage.BackColor = AppTheme.CardAlt;
        _lblCurrentPackage.Location = new Point(16, 49);
        _lblCurrentPackage.UseCompatibleTextRendering = false;

        _memberCard.Controls.Add(_lblMemberName);
        _memberCard.Controls.Add(_lblMemberMeta);
        _memberCard.Controls.Add(_lblCurrentPackage);
        ContentPanel.Controls.Add(_memberCard);

        // Chọn gói tập
        var lblPackages = MakeLabel("Chọn gói tập *", new Point(0, 84));
        ContentPanel.Controls.Add(lblPackages);

        _packageGrid.Location = new Point(0, 106);
        _packageGrid.Size = new Size(648, 146);
        _packageGrid.BackColor = AppTheme.InputBg;
        _packageGrid.Grid.BackgroundColor = AppTheme.InputBg;
        Ui.StyleGrid(_packageGrid.Grid);
        _packageGrid.Grid.BackgroundColor = AppTheme.InputBg;
        _packageGrid.Grid.DefaultCellStyle.BackColor = AppTheme.InputBg;
        _packageGrid.Grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(18, 25, 37);
        _packageGrid.Grid.Columns.AddRange(
            Ui.Col("PackageName", "Gói tập", 300, fill: true),
            Ui.Col("DurationText", "Thời hạn", 150),
            Ui.Col("PriceText", "Giá bán", 150, align: DataGridViewContentAlignment.MiddleRight)
        );
        _packageGrid.Grid.SelectionChanged += (_, _) => OnPackageChanged();
        ContentPanel.Controls.Add(_packageGrid);

        // Ngày bắt đầu + số tiền
        var lblStart = MakeLabel("Ngày bắt đầu *", new Point(0, 264));
        ContentPanel.Controls.Add(lblStart);
        _dtpStart.Location = new Point(0, 286);
        _dtpStart.Size = new Size(196, 40);
        _dtpStart.MinDate = DateTime.Today.AddDays(-30);
        _dtpStart.MaxDate = DateTime.Today.AddYears(2);
        _dtpStart.ValueChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_dtpStart);

        var lblAmount = MakeLabel("Số tiền thanh toán (đ) *", new Point(212, 264));
        ContentPanel.Controls.Add(lblAmount);
        _txtAmount.Location = new Point(212, 286);
        _txtAmount.Size = new Size(196, 40);
        _txtAmount.PlaceholderText = "Để trống = giá niêm yết";
        _txtAmount.TextChanged += (_, _) =>
        {
            _txtAmount.SetError(false);
            UpdatePreview();
        };
        ContentPanel.Controls.Add(_txtAmount);

        var lblPayment = MakeLabel("Phương thức thanh toán *", new Point(424, 264));
        ContentPanel.Controls.Add(lblPayment);
        _cboPayment.Location = new Point(424, 288);
        _cboPayment.Size = new Size(224, 36);
        _cboPayment.Items.AddRange(new object[]
        {
            new ComboItem<string>("Cash", "Tiền mặt"),
            new ComboItem<string>("BankTransfer", "Chuyển khoản"),
            new ComboItem<string>("Card", "Thẻ ngân hàng"),
            new ComboItem<string>("EWallet", "Ví điện tử")
        });
        _cboPayment.SelectedIndex = 0;
        ContentPanel.Controls.Add(_cboPayment);

        _chkContinue.Text = "Gia hạn nối tiếp sau ngày kết thúc của gói hiện tại (nếu gói còn hiệu lực)";
        _chkContinue.Location = new Point(0, 334);
        _chkContinue.Size = new Size(648, 24);
        _chkContinue.CheckedChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_chkContinue);

        var lblNotes = MakeLabel("Ghi chú", new Point(0, 368));
        ContentPanel.Controls.Add(lblNotes);
        _txtNotes.Location = new Point(0, 389);
        _txtNotes.Size = new Size(648, 40);
        _txtNotes.PlaceholderText = "Ví dụ: thanh toán chuyển khoản, tặng kèm 1 buổi PT...";
        _txtNotes.MaxLength = 300;
        ContentPanel.Controls.Add(_txtNotes);

        // Thẻ xem trước
        _previewCard.Location = new Point(0, 438);
        _previewCard.Size = new Size(648, 114);
        _previewCard.CornerRadius = 12;
        _previewCard.FillColor = Color.FromArgb(22, 31, 45);
        _previewCard.BorderColor = Color.FromArgb(52, 70, 95);
        _previewCard.Padding = new Padding(0);

        var lblPreviewTitle = new Label
        {
            Text = "XEM TRƯỚC THỜI HẠN GÓI",
            Font = AppTheme.Body(7.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextMuted,
            BackColor = Color.FromArgb(22, 31, 45),
            AutoSize = true,
            Location = new Point(16, 12),
            UseCompatibleTextRendering = false
        };
        _lblPreviewPeriod.Font = AppTheme.Display(13f);
        _lblPreviewPeriod.ForeColor = AppTheme.TextPrimary;
        _lblPreviewPeriod.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewPeriod.AutoSize = true;
        _lblPreviewPeriod.Location = new Point(16, 32);
        _lblPreviewPeriod.UseCompatibleTextRendering = false;

        _lblPreviewDays.Font = AppTheme.Body(9f);
        _lblPreviewDays.ForeColor = AppTheme.TextSecondary;
        _lblPreviewDays.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewDays.AutoSize = true;
        _lblPreviewDays.Location = new Point(16, 62);
        _lblPreviewDays.UseCompatibleTextRendering = false;

        _lblPreviewAmount.Font = AppTheme.Display(13f);
        _lblPreviewAmount.ForeColor = AppTheme.Primary;
        _lblPreviewAmount.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewAmount.AutoSize = true;
        _lblPreviewAmount.Location = new Point(410, 32);
        _lblPreviewAmount.UseCompatibleTextRendering = false;

        _lblPreviewWarning.Font = AppTheme.Body(8.8f, FontStyle.Bold);
        _lblPreviewWarning.ForeColor = AppTheme.Accent;
        _lblPreviewWarning.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewWarning.AutoSize = false;
        _lblPreviewWarning.Location = new Point(16, 86);
        _lblPreviewWarning.Size = new Size(616, 24);
        _lblPreviewWarning.AutoEllipsis = true;
        _lblPreviewWarning.UseCompatibleTextRendering = false;

        _previewCard.Controls.Add(lblPreviewTitle);
        _previewCard.Controls.Add(_lblPreviewPeriod);
        _previewCard.Controls.Add(_lblPreviewDays);
        _previewCard.Controls.Add(_lblPreviewAmount);
        _previewCard.Controls.Add(_lblPreviewWarning);
        ContentPanel.Controls.Add(_previewCard);

        SaveButton.Enabled = false;
    }

    private static Label MakeLabel(string text, Point location) => new()
    {
        Text = text,
        Font = AppTheme.Body(8.8f, FontStyle.Bold),
        ForeColor = AppTheme.TextSecondary,
        BackColor = AppTheme.Bg,
        AutoSize = true,
        Location = location,
        UseCompatibleTextRendering = false
    };

    private void LoadData()
    {
        _updating = true;
        try
        {
            var member = _services.Members.GetOverview(_memberId)
                ?? throw new BusinessException("Không tìm thấy hội viên.");
            _lblMemberName.Text = $"{member.FullName}  •  {member.MemberCode}";
            _lblMemberMeta.Text = $"{member.Phone}  •  {member.Gender}  •  {member.Age} tuổi  •  {member.MemberStatusText}";

            _latest = _services.Memberships.GetLatest(_memberId);
            _lblCurrentPackage.Text = _latest switch
            {
                null => "Chưa có gói tập nào — đây sẽ là gói đầu tiên của hội viên.",
                { EffectiveStatus: "Active" } => $"Gói hiện tại: {_latest.PackageName} • còn {_latest.DaysRemaining} ngày (hết hạn {_latest.EndDate:dd/MM/yyyy})",
                { EffectiveStatus: "Upcoming" } => $"Gói sắp bắt đầu: {_latest.PackageName} từ {_latest.StartDate:dd/MM/yyyy}",
                { EffectiveStatus: "Expired" } => $"Gói gần nhất: {_latest.PackageName} • đã hết hạn {_latest.EndDate:dd/MM/yyyy}",
                _ => $"Gói gần nhất: {_latest.PackageName} • {_latest.EffectiveStatusText}"
            };

            var hasCurrent = _latest is not null && _latest.StoredStatus == "Active" && _latest.EndDate >= DateTime.Today;
            _chkContinue.Checked = hasCurrent;
            _chkContinue.Enabled = hasCurrent;
            if (!hasCurrent)
                _chkContinue.Text = "Không có gói hiện hành để gia hạn nối tiếp";

            _packages = _services.Packages.GetActive();
            _packageGrid.Bind(_packages, "Chưa có gói tập nào đang kinh doanh.\nHãy tạo hoặc bật bán gói tập ở trang Gói tập.");
            if (_packages.Count > 0)
            {
                _packageGrid.Grid.Rows[0].Selected = true;
                _packageGrid.Grid.CurrentCell = _packageGrid.Grid.Rows[0].Cells[0];
            }
        }
        finally
        {
            _updating = false;
        }

        _ready = true;
        OnPackageChanged();
    }

    private MembershipPackage? SelectedPackage()
    {
        return _packageGrid.Grid.CurrentRow?.DataBoundItem as MembershipPackage;
    }

    private void OnPackageChanged()
    {
        if (_updating || !_ready) return;
        var package = SelectedPackage();
        if (package is not null)
        {
            _updating = true;
            _txtAmount.Text = package.Price.ToString("0");
            _txtAmount.SetError(false);
            _updating = false;
        }
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_updating || !_ready) return;

        var package = SelectedPackage();
        if (package is null)
        {
            _lblPreviewPeriod.Text = "—";
            _lblPreviewDays.Text = "Vui lòng chọn một gói tập.";
            _lblPreviewAmount.Text = string.Empty;
            _lblPreviewWarning.ForeColor = AppTheme.Warning;
            _lblPreviewWarning.Text = "Chưa chọn gói tập.";
            SaveButton.Enabled = false;
            return;
        }

        decimal? amount = null;
        if (!string.IsNullOrWhiteSpace(_txtAmount.Text))
        {
            if (!Ui.TryParseMoney(_txtAmount.Text, out var parsed))
            {
                _lblPreviewWarning.ForeColor = AppTheme.Danger;
                _lblPreviewWarning.Text = "Số tiền thanh toán không hợp lệ.";
                SaveButton.Enabled = false;
                return;
            }
            amount = parsed;
        }

        try
        {
            var preview = _services.Memberships.BuildPreview(_memberId, package.PackageId, _dtpStart.Value.Date, _chkContinue.Checked);
            _lblPreviewPeriod.Text = preview.PeriodText;
            _lblPreviewDays.Text = preview.IsExtended
                ? $"{preview.TotalDays} ngày • nối tiếp sau {preview.PreviousEndDate:dd/MM/yyyy}"
                : $"{preview.TotalDays} ngày • bắt đầu từ ngày đã chọn";
            _lblPreviewAmount.Text = StatusText.Money(amount ?? preview.Price);

            if (!preview.IsValid)
            {
                _lblPreviewWarning.ForeColor = Color.FromArgb(252, 165, 165);
                _lblPreviewWarning.Text = preview.ConflictMessage ?? "Không thể đăng ký gói này.";
                SaveButton.Enabled = false;
            }
            else
            {
                _lblPreviewWarning.ForeColor = AppTheme.Accent;
                _lblPreviewWarning.Text = preview.IsExtended
                    ? "Hợp lệ — gói mới sẽ được cộng nối tiếp thời hạn."
                    : "Hợp lệ — sẵn sàng đăng ký.";
                SaveButton.Enabled = true;
            }
        }
        catch (BusinessException ex)
        {
            _lblPreviewPeriod.Text = "—";
            _lblPreviewDays.Text = string.Empty;
            _lblPreviewAmount.Text = string.Empty;
            _lblPreviewWarning.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewWarning.Text = ex.Message;
            SaveButton.Enabled = false;
        }
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        var package = SelectedPackage();
        if (package is null)
        {
            ShowError("Vui lòng chọn gói tập.");
            return false;
        }

        decimal? amount = null;
        if (!string.IsNullOrWhiteSpace(_txtAmount.Text))
        {
            if (!Ui.TryParseMoney(_txtAmount.Text, out var parsed))
            {
                ShowError("Số tiền thanh toán không hợp lệ.", _txtAmount);
                return false;
            }
            amount = parsed;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var paymentMethod = (_cboPayment.SelectedItem as ComboItem<string>)?.Value ?? "Cash";
            NewMembership = _services.Memberships.Register(
                _memberId, package.PackageId, _dtpStart.Value.Date, _chkContinue.Checked,
                amount, paymentMethod, _txtNotes.Text, _userId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "AmountPaid" => (Control)_txtAmount,
                "StartDate" => _dtpStart,
                _ => _txtAmount
            };
            if (focus is InputBox input) input.SetError(true);
            ShowError(ex.Message, focus);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
