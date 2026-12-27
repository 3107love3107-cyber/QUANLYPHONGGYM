using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại thêm / chỉnh sửa gói tập.</summary>
public sealed class PackageEditForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int? _packageId;

    private readonly InputBox _txtCode = new();
    private readonly InputBox _txtName = new();
    private readonly InputBox _txtDuration = new();
    private readonly InputBox _txtPrice = new();
    private readonly InputBox _txtDescription = new();
    private readonly AppCheckBox _chkActive = new();

    public int SavedPackageId { get; private set; }

    public PackageEditForm(AppServices services, User currentUser, int? packageId)
        : base(packageId is null ? "Thêm gói tập" : "Chỉnh sửa gói tập",
               packageId is null ? "Thiết kế gói tập mới cho phòng Gym" : "Cập nhật thông tin và trạng thái kinh doanh",
               590, 606, "Lưu gói tập")
    {
        _services = services;
        _currentUser = currentUser;
        _packageId = packageId;

        BuildFields();

        if (packageId.HasValue)
        {
            var package = _services.Packages.GetById(packageId.Value);
            if (package is null)
            {
                SaveButton.Enabled = false;
                Shown += (_, _) => ShowError("Không tìm thấy gói tập cần chỉnh sửa.");
                return;
            }
            _txtCode.Text = package.PackageCode;
            _txtName.Text = package.PackageName;
            _txtDuration.Text = package.DurationDays.ToString();
            _txtPrice.Text = package.Price.ToString("0");
            _txtDescription.Text = package.Description ?? string.Empty;
            _chkActive.Checked = package.IsActive;
        }
        else
        {
            _txtDuration.Text = "30";
            _chkActive.Checked = true;
        }

        Shown += (_, _) => _txtCode.FocusInput();
    }

    private void BuildFields()
    {
        int y = 0;
        AddLabel("Mã gói *", 0, y);
        _txtCode.Location = new Point(0, y + 21);
        _txtCode.Size = new Size(250, 40);
        _txtCode.PlaceholderText = "VD: GYM01";
        _txtCode.CharacterCasing = CharacterCasing.Upper;
        _txtCode.MaxLength = 20;
        _txtCode.TextChanged += (_, _) => _txtCode.SetError(false);
        ContentPanel.Controls.Add(_txtCode);

        AddLabel("Giá bán (đ) *", 270, y);
        _txtPrice.Location = new Point(270, y + 21);
        _txtPrice.Size = new Size(258, 40);
        _txtPrice.PlaceholderText = "VD: 600000";
        _txtPrice.TextChanged += (_, _) => _txtPrice.SetError(false);
        ContentPanel.Controls.Add(_txtPrice);

        y += 68;
        AddLabel("Tên gói *", 0, y);
        _txtName.Location = new Point(0, y + 21);
        _txtName.Size = new Size(528, 40);
        _txtName.PlaceholderText = "VD: Gói Tháng";
        _txtName.MaxLength = 100;
        _txtName.TextChanged += (_, _) => _txtName.SetError(false);
        ContentPanel.Controls.Add(_txtName);

        y += 68;
        AddLabel("Thời hạn (ngày) *", 0, y);
        _txtDuration.Location = new Point(0, y + 21);
        _txtDuration.Size = new Size(150, 40);
        _txtDuration.PlaceholderText = "30";
        _txtDuration.MaxLength = 4;
        _txtDuration.TextChanged += (_, _) => _txtDuration.SetError(false);
        ContentPanel.Controls.Add(_txtDuration);

        var presets = new (string Text, string Days)[] { ("30 ngày", "30"), ("90 ngày", "90"), ("6 tháng", "180"), ("1 năm", "365") };
        var presetX = 164;
        foreach (var preset in presets)
        {
            var btn = new AppButton
            {
                Text = preset.Text,
                Style = AppButtonStyle.Outline,
                Font = AppTheme.Body(8.4f, FontStyle.Bold),
                Size = new Size(86, 34),
                CornerRadius = 9,
                Location = new Point(presetX, y + 24)
            };
            var days = preset.Days;
            btn.Click += (_, _) => _txtDuration.Text = days;
            ContentPanel.Controls.Add(btn);
            presetX += 92;
        }

        y += 72;
        AddLabel("Mô tả", 0, y);
        _txtDescription.Location = new Point(0, y + 21);
        _txtDescription.Size = new Size(528, 86);
        _txtDescription.Multiline = true;
        _txtDescription.MaxLength = 300;
        _txtDescription.PlaceholderText = "Quyền lợi, dịch vụ đi kèm của gói tập...";
        ContentPanel.Controls.Add(_txtDescription);

        y += 120;
        _chkActive.Text = "Đang kinh doanh (cho phép đăng ký gói này cho hội viên)";
        _chkActive.Location = new Point(0, y);
        _chkActive.Size = new Size(528, 24);
        ContentPanel.Controls.Add(_chkActive);
    }

    private void AddLabel(string text, int x, int y)
    {
        var lbl = new Label
        {
            Text = text,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(x, y),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(lbl);
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtCode.SetError(false);
        _txtName.SetError(false);
        _txtDuration.SetError(false);
        _txtPrice.SetError(false);

        if (!int.TryParse(_txtDuration.Text.Trim(), out var duration) || duration < 1 || duration > 3650)
        {
            _txtDuration.SetError(true);
            ShowError("Thời hạn gói phải là số nguyên từ 1 đến 3650 ngày.", _txtDuration);
            return false;
        }
        if (!Ui.TryParseMoney(_txtPrice.Text, out var price))
        {
            _txtPrice.SetError(true);
            ShowError("Giá bán không hợp lệ. Vui lòng nhập số tiền (VD: 600000).", _txtPrice);
            return false;
        }

        var package = new MembershipPackage
        {
            PackageId = _packageId ?? 0,
            PackageCode = _txtCode.Text,
            PackageName = _txtName.Text,
            DurationDays = duration,
            Price = price,
            Description = _txtDescription.Text,
            IsActive = _chkActive.Checked
        };

        try
        {
            Cursor = Cursors.WaitCursor;
            SavedPackageId = _services.Packages.Save(package, _currentUser.UserId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "PackageCode" => (Control)_txtCode,
                "PackageName" => _txtName,
                "DurationDays" => _txtDuration,
                "Price" => _txtPrice,
                _ => _txtCode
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
