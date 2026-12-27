using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại tạo hợp đồng huấn luyện cá nhân (PT).</summary>
public sealed class PtContractForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly AppComboBox _cboMember = new();
    private readonly AppComboBox _cboTrainer = new();
    private readonly DateInput _dtpStart = new();
    private readonly DateInput _dtpEnd = new();
    private readonly InputBox _txtSessions = new();
    private readonly InputBox _txtPrice = new();
    private readonly AppComboBox _cboPayment = new();
    private readonly InputBox _txtNotes = new();
    private readonly RoundedPanel _previewCard = new();
    private readonly Label _lblPreviewTitle = new();
    private readonly Label _lblPreviewUnit = new();
    private readonly Label _lblPreviewHint = new();

    public int NewContractId { get; private set; }

    public PtContractForm(AppServices services, User currentUser)
        : base("Tạo hợp đồng PT", "Thiết lập hợp đồng huấn luyện cá nhân giữa hội viên và huấn luyện viên", 680, 658, "Tạo hợp đồng")
    {
        _services = services;
        _currentUser = currentUser;

        BuildFields();
        LoadCombos();
        UpdatePreview();
    }

    private void BuildFields()
    {
        int y = 0;
        AddLabel("Hội viên *", 0, y);
        _cboMember.Location = new Point(0, y + 21);
        _cboMember.Size = new Size(648, 36);
        ContentPanel.Controls.Add(_cboMember);

        y += 66;
        AddLabel("Huấn luyện viên *", 0, y);
        _cboTrainer.Location = new Point(0, y + 21);
        _cboTrainer.Size = new Size(648, 36);
        ContentPanel.Controls.Add(_cboTrainer);

        y += 66;
        AddLabel("Ngày bắt đầu *", 0, y);
        _dtpStart.Location = new Point(0, y + 21);
        _dtpStart.Size = new Size(314, 40);
        _dtpStart.MinDate = DateTime.Today.AddDays(-30);
        _dtpStart.MaxDate = DateTime.Today.AddYears(2);
        _dtpStart.Value = DateTime.Today;
        _dtpStart.ValueChanged += (_, _) =>
        {
            if (_dtpEnd.Value.Date < _dtpStart.Value.Date)
                _dtpEnd.Value = _dtpStart.Value.Date.AddDays(89);
            UpdatePreview();
        };
        ContentPanel.Controls.Add(_dtpStart);

        AddLabel("Ngày kết thúc *", 334, y);
        _dtpEnd.Location = new Point(334, y + 21);
        _dtpEnd.Size = new Size(314, 40);
        _dtpEnd.MinDate = DateTime.Today;
        _dtpEnd.MaxDate = DateTime.Today.AddYears(3);
        _dtpEnd.Value = DateTime.Today.AddDays(89);
        _dtpEnd.ValueChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_dtpEnd);

        y += 68;
        AddLabel("Số buổi tập *", 0, y);
        _txtSessions.Location = new Point(0, y + 21);
        _txtSessions.Size = new Size(196, 40);
        _txtSessions.PlaceholderText = "VD: 12";
        _txtSessions.MaxLength = 3;
        _txtSessions.Text = "12";
        _txtSessions.TextChanged += (_, _) => { _txtSessions.SetError(false); UpdatePreview(); };
        ContentPanel.Controls.Add(_txtSessions);

        AddLabel("Giá trị hợp đồng (đ) *", 210, y);
        _txtPrice.Location = new Point(210, y + 21);
        _txtPrice.Size = new Size(196, 40);
        _txtPrice.PlaceholderText = "VD: 3600000";
        _txtPrice.Text = "3000000";
        _txtPrice.TextChanged += (_, _) => { _txtPrice.SetError(false); UpdatePreview(); };
        ContentPanel.Controls.Add(_txtPrice);

        AddLabel("Phương thức thanh toán *", 420, y);
        _cboPayment.Location = new Point(420, y + 23);
        _cboPayment.Size = new Size(228, 36);
        _cboPayment.Items.AddRange(new object[]
        {
            new ComboItem<string>("Cash", "Tiền mặt"),
            new ComboItem<string>("BankTransfer", "Chuyển khoản"),
            new ComboItem<string>("Card", "Thẻ ngân hàng"),
            new ComboItem<string>("EWallet", "Ví điện tử")
        });
        _cboPayment.SelectedIndex = 0;
        ContentPanel.Controls.Add(_cboPayment);

        y += 72;
        _previewCard.Location = new Point(0, y);
        _previewCard.Size = new Size(648, 80);
        _previewCard.CornerRadius = 12;
        _previewCard.FillColor = Color.FromArgb(22, 31, 45);
        _previewCard.BorderColor = Color.FromArgb(52, 70, 95);
        _previewCard.Padding = new Padding(0);

        _lblPreviewTitle.Font = AppTheme.Body(7.8f, FontStyle.Bold);
        _lblPreviewTitle.ForeColor = AppTheme.TextMuted;
        _lblPreviewTitle.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewTitle.AutoSize = true;
        _lblPreviewTitle.Location = new Point(16, 10);
        _lblPreviewTitle.UseCompatibleTextRendering = false;

        _lblPreviewUnit.Font = AppTheme.Display(12.5f);
        _lblPreviewUnit.ForeColor = AppTheme.Primary;
        _lblPreviewUnit.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewUnit.AutoSize = true;
        _lblPreviewUnit.Location = new Point(16, 28);
        _lblPreviewUnit.UseCompatibleTextRendering = false;

        _lblPreviewHint.Font = AppTheme.Body(8.6f);
        _lblPreviewHint.ForeColor = AppTheme.TextMuted;
        _lblPreviewHint.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewHint.AutoSize = false;
        _lblPreviewHint.Location = new Point(16, 54);
        _lblPreviewHint.Size = new Size(616, 20);
        _lblPreviewHint.AutoEllipsis = true;
        _lblPreviewHint.UseCompatibleTextRendering = false;

        _previewCard.Controls.Add(_lblPreviewTitle);
        _previewCard.Controls.Add(_lblPreviewUnit);
        _previewCard.Controls.Add(_lblPreviewHint);
        ContentPanel.Controls.Add(_previewCard);

        y += 94;
        AddLabel("Ghi chú", 0, y);
        _txtNotes.Location = new Point(0, y + 21);
        _txtNotes.Size = new Size(648, 60);
        _txtNotes.Multiline = true;
        _txtNotes.MaxLength = 300;
        _txtNotes.PlaceholderText = "Thỏa thuận về lịch tập, mục tiêu, điều khoản hoàn tiền...";
        ContentPanel.Controls.Add(_txtNotes);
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

    private void LoadCombos()
    {
        var members = _services.Members.Search(string.Empty, "Active");
        foreach (var m in members)
            _cboMember.Items.Add(new ComboItem<int>(m.MemberId, $"{m.MemberCode} - {m.FullName} ({m.Phone})"));
        if (_cboMember.Items.Count > 0) _cboMember.SelectedIndex = 0;

        var trainers = _services.Trainers.GetActive();
        foreach (var t in trainers)
            _cboTrainer.Items.Add(new ComboItem<int>(t.TrainerId, $"{t.TrainerCode} - {t.FullName} ({t.Specialization})"));
        if (_cboTrainer.Items.Count > 0) _cboTrainer.SelectedIndex = 0;

        if (_cboMember.Items.Count == 0 || _cboTrainer.Items.Count == 0)
        {
            SaveButton.Enabled = false;
            Shown += (_, _) => ShowError(_cboMember.Items.Count == 0
                ? "Không có hội viên đang hoạt động để tạo hợp đồng PT."
                : "Không có huấn luyện viên đang làm việc để nhận hợp đồng.");
        }
    }

    private void UpdatePreview()
    {
        var validSessions = int.TryParse(_txtSessions.Text.Trim(), out var sessions) && sessions is >= 1 and <= 200;
        var validPrice = Ui.TryParseMoney(_txtPrice.Text, out var price);
        var days = (_dtpEnd.Value.Date - _dtpStart.Value.Date).Days + 1;

        if (!validSessions || !validPrice)
        {
            _lblPreviewUnit.Text = "—";
            _lblPreviewHint.Text = "Nhập số buổi (1-200) và giá trị hợp đồng hợp lệ để xem trước.";
            _lblPreviewHint.ForeColor = AppTheme.Warning;
            return;
        }

        var unit = price / sessions;
        _lblPreviewUnit.Text = $"{StatusText.Money(unit)} / buổi  •  {sessions} buổi  •  {days} ngày";
        _lblPreviewHint.Text = days <= 0
            ? "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu."
            : $"Thời hạn hợp đồng {days} ngày — buổi tập phải được ghi nhận trong khoảng {_dtpStart.Value:dd/MM/yyyy} - {_dtpEnd.Value:dd/MM/yyyy}.";
        _lblPreviewHint.ForeColor = days <= 0 ? Color.FromArgb(252, 165, 165) : AppTheme.TextMuted;
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtSessions.SetError(false);
        _txtPrice.SetError(false);

        if (_cboMember.SelectedItem is not ComboItem<int> member)
        {
            ShowError("Vui lòng chọn hội viên.", _cboMember);
            return false;
        }
        if (_cboTrainer.SelectedItem is not ComboItem<int> trainer)
        {
            ShowError("Vui lòng chọn huấn luyện viên.", _cboTrainer);
            return false;
        }
        if (!int.TryParse(_txtSessions.Text.Trim(), out var sessions) || sessions is < 1 or > 200)
        {
            _txtSessions.SetError(true);
            ShowError("Số buổi tập phải là số nguyên từ 1 đến 200.", _txtSessions);
            return false;
        }
        if (!Ui.TryParseMoney(_txtPrice.Text, out var price))
        {
            _txtPrice.SetError(true);
            ShowError("Giá trị hợp đồng không hợp lệ. Vui lòng nhập số tiền (VD: 3600000).", _txtPrice);
            return false;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var paymentMethod = (_cboPayment.SelectedItem as ComboItem<string>)?.Value ?? "Cash";
            NewContractId = _services.Pt.CreateContract(
                member.Value, trainer.Value, _dtpStart.Value.Date, _dtpEnd.Value.Date,
                sessions, price, paymentMethod, _txtNotes.Text, _currentUser.UserId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "MemberId" => (Control)_cboMember,
                "TrainerId" => _cboTrainer,
                "EndDate" => _dtpEnd,
                "TotalSessions" => _txtSessions,
                "Price" => _txtPrice,
                _ => _txtSessions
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
