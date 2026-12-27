using GymPro.Business.Dtos;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Nâng cấp gói tập đang hiệu lực lên gói cao hơn (giá hoặc thời hạn), thu phí chênh lệch.</summary>
public sealed class UpgradePackageForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int _memberId;

    private readonly RoundedPanel _memberCard = new();
    private readonly Label _lblMemberName = new();
    private readonly Label _lblMemberMeta = new();
    private readonly Label _lblCurrentPackage = new();
    private readonly GridSurface _packageGrid = new();
    private readonly InputBox _txtFee = new();
    private readonly AppComboBox _cboPayment = new();
    private readonly InputBox _txtNotes = new();
    private readonly RoundedPanel _previewCard = new();
    private readonly Label _lblPreviewPeriod = new();
    private readonly Label _lblPreviewInfo = new();
    private readonly Label _lblPreviewWarning = new();

    private MembershipDetail? _current;
    private List<MembershipPackage> _eligible = new();
    private readonly Dictionary<int, UpgradePreview> _previews = new();
    private bool _updating;
    private bool _ready;

    public MembershipDetail? NewMembership { get; private set; }
    public string? OldPackageName { get; private set; }

    public UpgradePackageForm(AppServices services, User currentUser, int memberId)
        : base("Nâng cấp gói tập", "Chuyển sang gói cao hơn — gói hiện tại được đóng lại, gói mới có hiệu lực từ hôm nay", 700, 694, "Xác nhận nâng cấp")
    {
        _services = services;
        _currentUser = currentUser;
        _memberId = memberId;

        BuildLayout();
        LoadData();
    }

    private void BuildLayout()
    {
        // Thẻ hội viên + gói hiện tại
        _memberCard.Location = new Point(0, 0);
        _memberCard.Size = new Size(648, 80);
        _memberCard.CornerRadius = 12;
        _memberCard.FillColor = AppTheme.CardAlt;
        _memberCard.BorderColor = AppTheme.Border;
        _memberCard.Padding = new Padding(0);

        _lblMemberName.Font = AppTheme.Display(12f);
        _lblMemberName.ForeColor = AppTheme.TextPrimary;
        _lblMemberName.BackColor = AppTheme.CardAlt;
        _lblMemberName.AutoSize = true;
        _lblMemberName.Location = new Point(16, 8);
        _lblMemberName.UseCompatibleTextRendering = false;

        _lblMemberMeta.Font = AppTheme.Body(8.8f);
        _lblMemberMeta.ForeColor = AppTheme.TextMuted;
        _lblMemberMeta.BackColor = AppTheme.CardAlt;
        _lblMemberMeta.AutoSize = true;
        _lblMemberMeta.Location = new Point(16, 31);
        _lblMemberMeta.UseCompatibleTextRendering = false;

        _lblCurrentPackage.Font = AppTheme.Body(8.9f, FontStyle.Bold);
        _lblCurrentPackage.ForeColor = AppTheme.TextSecondary;
        _lblCurrentPackage.BackColor = AppTheme.CardAlt;
        _lblCurrentPackage.AutoSize = true;
        _lblCurrentPackage.Location = new Point(16, 50);
        _lblCurrentPackage.UseCompatibleTextRendering = false;

        _memberCard.Controls.Add(_lblMemberName);
        _memberCard.Controls.Add(_lblMemberMeta);
        _memberCard.Controls.Add(_lblCurrentPackage);
        ContentPanel.Controls.Add(_memberCard);

        ContentPanel.Controls.Add(MakeLabel("Chọn gói nâng cấp *", 0, 90));

        _packageGrid.Location = new Point(0, 112);
        _packageGrid.Size = new Size(648, 126);
        _packageGrid.BackColor = AppTheme.InputBg;
        _packageGrid.Grid.BackgroundColor = AppTheme.InputBg;
        Ui.StyleGrid(_packageGrid.Grid);
        _packageGrid.Grid.BackgroundColor = AppTheme.InputBg;
        _packageGrid.Grid.DefaultCellStyle.BackColor = AppTheme.InputBg;
        _packageGrid.Grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(18, 25, 37);
        _packageGrid.Grid.RowTemplate.Height = 38;
        _packageGrid.Grid.Columns.AddRange(
            Ui.Col("PackageName", "Gói nâng cấp", 280, fill: true),
            Ui.Col("DurationText", "Thời hạn", 150),
            Ui.Col("PriceText", "Giá niêm yết", 150, align: DataGridViewContentAlignment.MiddleRight)
        );
        _packageGrid.Grid.SelectionChanged += (_, _) => OnPackageChanged();
        ContentPanel.Controls.Add(_packageGrid);

        ContentPanel.Controls.Add(MakeLabel("Phí nâng cấp (đ) *", 0, 248));
        _txtFee.Location = new Point(0, 269);
        _txtFee.Size = new Size(250, 40);
        _txtFee.PlaceholderText = "Mặc định = giá mới - giá cũ";
        _txtFee.TextChanged += (_, _) => { _txtFee.SetError(false); UpdatePreview(); };
        ContentPanel.Controls.Add(_txtFee);

        ContentPanel.Controls.Add(MakeLabel("Phương thức thanh toán *", 270, 248));
        _cboPayment.Location = new Point(270, 271);
        _cboPayment.Size = new Size(378, 36);
        _cboPayment.Items.AddRange(new object[]
        {
            new ComboItem<string>("Cash", "Tiền mặt"),
            new ComboItem<string>("BankTransfer", "Chuyển khoản"),
            new ComboItem<string>("Card", "Thẻ ngân hàng"),
            new ComboItem<string>("EWallet", "Ví điện tử")
        });
        _cboPayment.SelectedIndex = 0;
        ContentPanel.Controls.Add(_cboPayment);

        var hint = new Label
        {
            Text = "Gói hiện tại sẽ được đánh dấu Đã hủy; gói mới hiệu lực từ hôm nay. Phí mặc định = chênh lệch giá niêm yết.",
            Font = AppTheme.Body(8.4f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(0, 316),
            Size = new Size(648, 24),
            AutoEllipsis = true,
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(hint);

        ContentPanel.Controls.Add(MakeLabel("Ghi chú", 0, 344));
        _txtNotes.Location = new Point(0, 365);
        _txtNotes.Size = new Size(648, 40);
        _txtNotes.MaxLength = 300;
        _txtNotes.PlaceholderText = "VD: khách bù chênh lệch, tặng kèm 1 buổi PT...";
        ContentPanel.Controls.Add(_txtNotes);

        // Xem trước
        _previewCard.Location = new Point(0, 418);
        _previewCard.Size = new Size(648, 110);
        _previewCard.CornerRadius = 12;
        _previewCard.FillColor = Color.FromArgb(22, 31, 45);
        _previewCard.BorderColor = Color.FromArgb(52, 70, 95);
        _previewCard.Padding = new Padding(0);

        var lblTitle = new Label
        {
            Text = "XEM TRƯỚC NÂNG CẤP",
            Font = AppTheme.Body(7.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextMuted,
            BackColor = Color.FromArgb(22, 31, 45),
            AutoSize = true,
            Location = new Point(16, 10),
            UseCompatibleTextRendering = false
        };
        _lblPreviewPeriod.Font = AppTheme.Display(12.5f);
        _lblPreviewPeriod.ForeColor = AppTheme.TextPrimary;
        _lblPreviewPeriod.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewPeriod.AutoSize = false;
        _lblPreviewPeriod.AutoEllipsis = true;
        _lblPreviewPeriod.Location = new Point(16, 28);
        _lblPreviewPeriod.Size = new Size(616, 26);
        _lblPreviewPeriod.UseCompatibleTextRendering = false;

        _lblPreviewInfo.Font = AppTheme.Body(8.8f);
        _lblPreviewInfo.ForeColor = AppTheme.TextSecondary;
        _lblPreviewInfo.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewInfo.AutoSize = false;
        _lblPreviewInfo.AutoEllipsis = true;
        _lblPreviewInfo.Location = new Point(16, 55);
        _lblPreviewInfo.Size = new Size(616, 20);
        _lblPreviewInfo.UseCompatibleTextRendering = false;

        _lblPreviewWarning.Font = AppTheme.Body(8.7f, FontStyle.Bold);
        _lblPreviewWarning.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewWarning.AutoSize = false;
        _lblPreviewWarning.AutoEllipsis = true;
        _lblPreviewWarning.Location = new Point(16, 78);
        _lblPreviewWarning.Size = new Size(616, 24);
        _lblPreviewWarning.UseCompatibleTextRendering = false;

        _previewCard.Controls.Add(lblTitle);
        _previewCard.Controls.Add(_lblPreviewPeriod);
        _previewCard.Controls.Add(_lblPreviewInfo);
        _previewCard.Controls.Add(_lblPreviewWarning);
        ContentPanel.Controls.Add(_previewCard);

        SaveButton.Enabled = false;
    }

    private static Label MakeLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = AppTheme.Body(8.8f, FontStyle.Bold),
        ForeColor = AppTheme.TextSecondary,
        BackColor = AppTheme.Bg,
        AutoSize = true,
        Location = new Point(x, y),
        UseCompatibleTextRendering = false
    };

    private void LoadData()
    {
        _updating = true;
        try
        {
            var member = _services.Members.GetOverview(_memberId)
                ?? throw new BusinessException("Không tìm thấy hội viên.");
            _lblMemberName.Text = $"{member.FullName}  •  {member.MemberCode}  •  {member.Phone}";
            _lblMemberMeta.Text = $"{member.Gender}  •  {member.Age} tuổi  •  {member.MemberStatusText}  •  Thẻ {member.CardCode}";

            _current = _services.Memberships.GetLatest(_memberId);
            if (_current is null || _current.EffectiveStatus != "Active")
            {
                _lblCurrentPackage.Text = "Không có gói tập đang hiệu lực để nâng cấp.";
                _packageGrid.Bind(Array.Empty<MembershipPackage>(),
                    "Chỉ có thể nâng cấp gói tập đang trong thời gian hiệu lực.\nHãy đăng ký hoặc gia hạn gói trước.");
                SaveButton.Enabled = false;
                Shown += (_, _) => ShowError(_current is null
                    ? "Hội viên chưa có gói tập để nâng cấp."
                    : $"Gói gần nhất đang ở trạng thái {_current.EffectiveStatusText}; chỉ nâng cấp được gói đang hiệu lực.");
                return;
            }

            OldPackageName = _current.PackageName;
            _lblCurrentPackage.Text = $"Gói hiện tại: {_current.PackageName}  •  {_current.PeriodText}  •  còn {Math.Max(0, _current.DaysRemaining)} ngày";

            var active = _services.Packages.GetActive();
            var firstConflict = (string?)null;
            foreach (var package in active)
            {
                var preview = _services.Memberships.GetUpgradePreview(_current.MembershipId, package.PackageId);
                if (preview.IsValid)
                {
                    _eligible.Add(package);
                    _previews[package.PackageId] = preview;
                }
                else if (firstConflict is null)
                {
                    firstConflict = preview.ConflictMessage;
                }
            }

            _packageGrid.Bind(_eligible, _eligible.Count == 0
                ? (firstConflict ?? "Không có gói nào cao hơn gói hiện tại về giá hoặc thời hạn.") + "\nHãy tạo gói cao hơn ở trang Gói tập nếu cần."
                : string.Empty);

            if (_eligible.Count > 0)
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

    private MembershipPackage? SelectedPackage() => _packageGrid.Grid.CurrentRow?.DataBoundItem as MembershipPackage;

    private void OnPackageChanged()
    {
        if (_updating || !_ready) return;
        var package = SelectedPackage();
        if (package is not null && _previews.TryGetValue(package.PackageId, out var preview))
        {
            _updating = true;
            _txtFee.Text = preview.DefaultFee.ToString("0");
            _txtFee.SetError(false);
            _updating = false;
        }
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_updating || !_ready) return;
        if (_current is null)
        {
            SaveButton.Enabled = false;
            return;
        }

        var package = SelectedPackage();
        if (package is null || !_previews.TryGetValue(package.PackageId, out var preview) || !preview.IsValid)
        {
            _lblPreviewPeriod.Text = "—";
            _lblPreviewInfo.Text = string.Empty;
            _lblPreviewWarning.ForeColor = AppTheme.Warning;
            _lblPreviewWarning.Text = "Vui lòng chọn một gói nâng cấp hợp lệ.";
            SaveButton.Enabled = false;
            return;
        }

        _lblPreviewPeriod.Text = $"{preview.NewPackageName}  •  {preview.NewPeriodText}  •  {preview.NewDurationDays} ngày";
        _lblPreviewInfo.Text = $"Giá gói cũ {StatusText.Money(preview.OldPrice)}  →  giá gói mới {StatusText.Money(preview.NewPrice)}  •  phí mặc định {StatusText.Money(preview.DefaultFee)}";

        if (!Ui.TryParseMoney(_txtFee.Text, out var fee))
        {
            _lblPreviewWarning.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewWarning.Text = "Phí nâng cấp không hợp lệ. Vui lòng nhập số tiền (VD: 1000000).";
            SaveButton.Enabled = false;
            return;
        }

        _lblPreviewWarning.ForeColor = AppTheme.Accent;
        _lblPreviewWarning.Text = $"Hợp lệ — thu {StatusText.Money(fee)} (giá gói mới {StatusText.Money(preview.NewPrice)}), gói cũ \"{preview.OldPackageName}\" sẽ đóng lại.";
        SaveButton.Enabled = true;
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtFee.SetError(false);

        if (_current is null)
        {
            ShowError("Không có gói tập đang hiệu lực để nâng cấp.");
            return false;
        }
        var package = SelectedPackage();
        if (package is null)
        {
            ShowError("Vui lòng chọn gói nâng cấp.");
            return false;
        }
        if (!Ui.TryParseMoney(_txtFee.Text, out var fee))
        {
            _txtFee.SetError(true);
            ShowError("Phí nâng cấp không hợp lệ. Vui lòng nhập số tiền (VD: 1000000).", _txtFee);
            return false;
        }
        var paymentMethod = (_cboPayment.SelectedItem as ComboItem<string>)?.Value ?? "Cash";

        try
        {
            Cursor = Cursors.WaitCursor;
            NewMembership = _services.Memberships.Upgrade(_current.MembershipId, package.PackageId, fee, paymentMethod, _txtNotes.Text, _currentUser.UserId);
            return true;
        }
        catch (BusinessException ex)
        {
            if (ex.Field == "AmountPaid") _txtFee.SetError(true);
            ShowError(ex.Message, ex.Field == "AmountPaid" ? _txtFee : null);
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Không thể nâng cấp gói: " + ex.Message);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
