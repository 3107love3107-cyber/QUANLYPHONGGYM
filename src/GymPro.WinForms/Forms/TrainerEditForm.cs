using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại thêm / chỉnh sửa huấn luyện viên.</summary>
public sealed class TrainerEditForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int? _trainerId;

    private readonly Label _lblCode = new();
    private readonly InputBox _txtFullName = new();
    private readonly AppComboBox _cboGender = new();
    private readonly InputBox _txtPhone = new();
    private readonly InputBox _txtEmail = new();
    private readonly InputBox _txtSpecialization = new();
    private readonly DateInput _dtpHire = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly InputBox _txtBio = new();

    public int SavedTrainerId { get; private set; }

    public TrainerEditForm(AppServices services, User currentUser, int? trainerId)
        : base(trainerId is null ? "Thêm huấn luyện viên" : "Chỉnh sửa huấn luyện viên",
               trainerId is null ? "Mã huấn luyện viên được hệ thống sinh tự động" : "Cập nhật hồ sơ chuyên môn và trạng thái làm việc",
               680, 628, "Lưu huấn luyện viên")
    {
        _services = services;
        _currentUser = currentUser;
        _trainerId = trainerId;

        BuildFields();

        if (trainerId.HasValue)
        {
            var trainer = _services.Trainers.GetById(trainerId.Value);
            if (trainer is null)
            {
                SaveButton.Enabled = false;
                Shown += (_, _) => ShowError("Không tìm thấy huấn luyện viên cần chỉnh sửa.");
                return;
            }
            Fill(trainer);
        }
        else
        {
            _lblCode.Text = "Mã huấn luyện viên: Hệ thống tự sinh sau khi lưu (PTxxxx)";
            _cboGender.SelectedIndex = 0;
            _cboStatus.SelectedIndex = 0;
            _dtpHire.Value = DateTime.Today;
        }

        Shown += (_, _) =>
        {
            if (SaveButton.Enabled) _txtFullName.FocusInput();
        };
    }

    private void BuildFields()
    {
        _lblCode.Dock = DockStyle.Top;
        _lblCode.Height = 28;
        _lblCode.Font = AppTheme.Body(9f, FontStyle.Bold);
        _lblCode.ForeColor = AppTheme.TextMuted;
        _lblCode.BackColor = AppTheme.Bg;
        _lblCode.TextAlign = ContentAlignment.MiddleLeft;
        _lblCode.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblCode);

        _txtFullName.PlaceholderText = "VD: Trần Minh Quân";
        _txtFullName.MaxLength = 100;

        _cboGender.Items.AddRange(new object[]
        {
            new ComboItem<string>("Nam", "Nam"),
            new ComboItem<string>("Nữ", "Nữ"),
            new ComboItem<string>("Khác", "Khác")
        });

        _txtPhone.PlaceholderText = "09xxxxxxxx";
        _txtPhone.MaxLength = 15;
        _txtEmail.PlaceholderText = "ten@gympro.vn";
        _txtEmail.MaxLength = 100;
        _txtSpecialization.PlaceholderText = "VD: Thể hình & Tăng cơ, Yoga, Boxing...";
        _txtSpecialization.MaxLength = 100;

        _dtpHire.MaxDate = DateTime.Today;
        _dtpHire.MinDate = DateTime.Today.AddYears(-30);

        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>("Active", "Đang làm việc"),
            new ComboItem<string>("OnLeave", "Tạm nghỉ"),
            new ComboItem<string>("Inactive", "Đã nghỉ")
        });

        _txtBio.PlaceholderText = "Kinh nghiệm, chứng chỉ, phong cách huấn luyện...";
        _txtBio.MaxLength = 400;
        _txtBio.Multiline = true;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var i = 0; i < 5; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        table.Controls.Add(Field("Họ và tên *", _txtFullName), 0, 0);
        table.SetColumnSpan(table.GetControlFromPosition(0, 0)!, 2);
        table.Controls.Add(Field("Giới tính *", _cboGender), 0, 1);
        table.Controls.Add(Field("Số điện thoại *", _txtPhone), 1, 1);
        table.Controls.Add(Field("Email", _txtEmail), 0, 2);
        table.Controls.Add(Field("Chuyên môn *", _txtSpecialization), 1, 2);
        table.Controls.Add(Field("Ngày vào làm *", _dtpHire), 0, 3);
        table.Controls.Add(Field("Trạng thái *", _cboStatus), 1, 3);
        table.Controls.Add(Field("Giới thiệu", _txtBio, 84), 0, 4);
        table.SetColumnSpan(table.GetControlFromPosition(0, 4)!, 2);

        ContentPanel.Controls.Add(table);
        table.BringToFront();
    }

    private static Panel Field(string label, Control input, int inputHeight = 40)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Height = inputHeight + 27, BackColor = AppTheme.Bg, Margin = new Padding(0, 0, 10, 4) };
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
        input.Location = new Point(0, 21);
        input.Width = 300;
        input.Height = inputHeight;
        input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        panel.Controls.Add(lbl);
        panel.Controls.Add(input);
        panel.Resize += (_, _) => input.Width = Math.Max(80, panel.Width);
        return panel;
    }

    private void Fill(Trainer trainer)
    {
        _lblCode.Text = $"Mã huấn luyện viên: {trainer.TrainerCode}  •  Vào làm từ {trainer.HireDate:dd/MM/yyyy}";
        _txtFullName.Text = trainer.FullName;
        SelectCombo(_cboGender, trainer.Gender);
        _txtPhone.Text = trainer.Phone;
        _txtEmail.Text = trainer.Email ?? string.Empty;
        _txtSpecialization.Text = trainer.Specialization;
        _dtpHire.Value = Clamp(trainer.HireDate, _dtpHire.MinDate, _dtpHire.MaxDate);
        SelectCombo(_cboStatus, trainer.Status);
        _txtBio.Text = trainer.Bio ?? string.Empty;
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
        _txtSpecialization.SetError(false);

        var trainer = new Trainer
        {
            TrainerId = _trainerId ?? 0,
            FullName = _txtFullName.Text,
            Gender = (_cboGender.SelectedItem as ComboItem<string>)?.Value ?? "Nam",
            Phone = _txtPhone.Text,
            Email = _txtEmail.Text,
            Specialization = _txtSpecialization.Text,
            HireDate = _dtpHire.Value.Date,
            Status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? "Active",
            Bio = _txtBio.Text
        };

        try
        {
            Cursor = Cursors.WaitCursor;
            SavedTrainerId = _services.Trainers.Save(trainer, _currentUser.UserId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "FullName" => (Control)_txtFullName,
                "Phone" => _txtPhone,
                "Email" => _txtEmail,
                "Specialization" => _txtSpecialization,
                "HireDate" => _dtpHire,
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
