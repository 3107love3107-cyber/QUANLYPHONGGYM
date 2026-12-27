using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại thêm / chỉnh sửa hội viên với kiểm tra dữ liệu tại chỗ.</summary>
public sealed class MemberEditForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int? _memberId;
    private readonly string? _loadError;

    private readonly Label _lblCode = new();
    private readonly InputBox _txtFullName = new();
    private readonly AppComboBox _cboGender = new();
    private readonly DateInput _dtpDob = new();
    private readonly InputBox _txtPhone = new();
    private readonly InputBox _txtEmail = new();
    private readonly InputBox _txtAddress = new();
    private readonly DateInput _dtpJoin = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly InputBox _txtEmergency = new();
    private readonly InputBox _txtNotes = new();

    public int SavedMemberId { get; private set; }

    public MemberEditForm(AppServices services, User currentUser, int? memberId)
        : base(memberId is null ? "Thêm hội viên mới" : "Chỉnh sửa hội viên",
               memberId is null ? "Mã hội viên được hệ thống sinh tự động" : "Cập nhật thông tin cá nhân và trạng thái hội viên",
               680, 692, "Lưu hội viên")
    {
        _services = services;
        _currentUser = currentUser;
        _memberId = memberId;

        BuildFields();

        if (memberId.HasValue)
        {
            var member = _services.Members.GetById(memberId.Value);
            if (member is null)
            {
                _loadError = "Không tìm thấy hội viên cần chỉnh sửa.";
                SaveButton.Enabled = false;
                return;
            }
            Fill(member);
        }
        else
        {
            _lblCode.Text = "Mã hội viên & mã thẻ QR: Hệ thống tự sinh sau khi lưu (MEMxxxx / CARDxxxxxx)";
            _cboGender.SelectedIndex = 0;
            _cboStatus.SelectedIndex = 0;
            _dtpDob.Value = DateTime.Today.AddYears(-25);
            _dtpJoin.Value = DateTime.Today;
        }

        Shown += (_, _) =>
        {
            if (_loadError is not null)
            {
                ShowError(_loadError);
                return;
            }
            _txtFullName.FocusInput();
        };
    }

    private void BuildFields()
    {
        _lblCode.Dock = DockStyle.Top;
        _lblCode.Height = 24;
        _lblCode.Font = AppTheme.Body(9f, FontStyle.Bold);
        _lblCode.ForeColor = AppTheme.TextMuted;
        _lblCode.BackColor = AppTheme.Bg;
        _lblCode.TextAlign = ContentAlignment.MiddleLeft;
        _lblCode.UseMnemonic = false;
        _lblCode.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblCode);

        _txtFullName.PlaceholderText = "Nguyễn Văn A";
        _txtFullName.MaxLength = 100;

        _cboGender.Items.AddRange(new object[]
        {
            new ComboItem<string>("Nam", "Nam"),
            new ComboItem<string>("Nữ", "Nữ"),
            new ComboItem<string>("Khác", "Khác")
        });

        _dtpDob.MinDate = DateTime.Today.AddYears(-100);
        _dtpDob.MaxDate = DateTime.Today.AddYears(-12);

        _txtPhone.PlaceholderText = "09xxxxxxxx";
        _txtPhone.MaxLength = 15;
        _txtEmail.PlaceholderText = "ten@email.com";
        _txtEmail.MaxLength = 100;
        _txtAddress.PlaceholderText = "Số nhà, đường, quận/huyện, tỉnh/thành";
        _txtAddress.MaxLength = 200;

        _dtpJoin.MaxDate = DateTime.Today;
        _dtpJoin.MinDate = DateTime.Today.AddYears(-20);

        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>("Active", "Đang hoạt động"),
            new ComboItem<string>("Locked", "Tạm khóa"),
            new ComboItem<string>("Inactive", "Đã nghỉ")
        });

        _txtEmergency.PlaceholderText = "Họ tên - Số điện thoại người liên hệ";
        _txtEmergency.MaxLength = 150;
        _txtNotes.PlaceholderText = "Mục tiêu tập luyện, lưu ý sức khỏe...";
        _txtNotes.MaxLength = 500;
        _txtNotes.Multiline = true;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var i = 0; i < 7; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        table.Controls.Add(Field("Họ và tên *", _txtFullName), 0, 0);
        table.SetColumnSpan(table.GetControlFromPosition(0, 0)!, 2);

        table.Controls.Add(Field("Giới tính *", _cboGender), 0, 1);
        table.Controls.Add(Field("Ngày sinh *", _dtpDob), 1, 1);
        table.Controls.Add(Field("Số điện thoại *", _txtPhone), 0, 2);
        table.Controls.Add(Field("Email", _txtEmail), 1, 2);

        table.Controls.Add(Field("Địa chỉ", _txtAddress), 0, 3);
        table.SetColumnSpan(table.GetControlFromPosition(0, 3)!, 2);

        table.Controls.Add(Field("Ngày tham gia *", _dtpJoin), 0, 4);
        table.Controls.Add(Field("Trạng thái *", _cboStatus), 1, 4);
        table.Controls.Add(Field("Liên hệ khẩn cấp", _txtEmergency), 0, 5);
        table.SetColumnSpan(table.GetControlFromPosition(0, 5)!, 2);
        table.Controls.Add(Field("Ghi chú", _txtNotes, 68), 0, 6);
        table.SetColumnSpan(table.GetControlFromPosition(0, 6)!, 2);

        ContentPanel.Controls.Add(table);
        table.BringToFront();
    }

    private static Panel Field(string label, Control input, int inputHeight = 40)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Height = inputHeight + 24, BackColor = AppTheme.Bg, Margin = new Padding(0, 0, 10, 2) };
        var lbl = new Label
        {
            Text = label,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(0, 0),
            UseCompatibleTextRendering = false
        };
        input.Location = new Point(0, 20);
        input.Width = 300;
        input.Height = inputHeight;
        input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        panel.Controls.Add(lbl);
        panel.Controls.Add(input);
        panel.Resize += (_, _) => input.Width = Math.Max(80, panel.Width);
        return panel;
    }

    private void Fill(Member member)
    {
        _lblCode.Text = $"Mã hội viên: {member.MemberCode}  •  Mã thẻ QR: {member.CardCode}  •  Tham gia từ {member.JoinDate:dd/MM/yyyy}";
        _txtFullName.Text = member.FullName;
        SelectCombo(_cboGender, member.Gender);
        _dtpDob.Value = Clamp(member.DateOfBirth, _dtpDob.MinDate, _dtpDob.MaxDate);
        _txtPhone.Text = member.Phone;
        _txtEmail.Text = member.Email ?? string.Empty;
        _txtAddress.Text = member.Address ?? string.Empty;
        _dtpJoin.Value = Clamp(member.JoinDate, _dtpJoin.MinDate, _dtpJoin.MaxDate);
        SelectCombo(_cboStatus, member.Status);
        _txtEmergency.Text = member.EmergencyContact ?? string.Empty;
        _txtNotes.Text = member.Notes ?? string.Empty;
    }

    private static DateTime Clamp(DateTime value, DateTime min, DateTime max) => value < min ? min : value > max ? max : value;

    private static void SelectCombo(AppComboBox combo, string value)
    {
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboItem<string> item && item.Value == value)
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtFullName.SetError(false);
        _txtPhone.SetError(false);
        _txtEmail.SetError(false);

        var member = new Member
        {
            MemberId = _memberId ?? 0,
            FullName = _txtFullName.Text,
            Gender = (_cboGender.SelectedItem as ComboItem<string>)?.Value ?? "Nam",
            DateOfBirth = _dtpDob.Value.Date,
            Phone = _txtPhone.Text,
            Email = _txtEmail.Text,
            Address = _txtAddress.Text,
            JoinDate = _dtpJoin.Value.Date,
            Status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? "Active",
            EmergencyContact = _txtEmergency.Text,
            Notes = _txtNotes.Text
        };

        try
        {
            Cursor = Cursors.WaitCursor;
            SavedMemberId = _services.Members.Save(member, _currentUser.UserId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "FullName" => (Control)_txtFullName,
                "Phone" => _txtPhone,
                "Email" => _txtEmail,
                "DateOfBirth" => _dtpDob,
                "JoinDate" => _dtpJoin,
                "Gender" => _cboGender,
                "Status" => _cboStatus,
                _ => _txtFullName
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
