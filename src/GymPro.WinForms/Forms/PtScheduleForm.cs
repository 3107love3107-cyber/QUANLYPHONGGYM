using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại xếp lịch tập với PT cho hợp đồng còn buổi trống.</summary>
public sealed class PtScheduleForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly AppComboBox _cboContract = new();
    private readonly Label _lblInfoMember = new();
    private readonly Label _lblInfoTrainer = new();
    private readonly Label _lblInfoProgress = new();
    private readonly Label _lblInfoExpiry = new();
    private readonly DateInput _dtpDate = new();
    private readonly AppComboBox _cboHour = new();
    private readonly AppComboBox _cboMinute = new();
    private readonly AppComboBox _cboDuration = new();
    private readonly InputBox _txtRoom = new();
    private readonly InputBox _txtNotes = new();
    private readonly RoundedPanel _previewCard = new();
    private readonly Label _lblPreviewTitle = new();
    private readonly Label _lblPreviewTime = new();
    private readonly Label _lblPreviewHint = new();

    private List<PtContractDetail> _contracts = new();
    private PtContractDetail? _selected;
    private bool _updating;

    public int NewScheduleId { get; private set; }
    public PtScheduleDetail? NewSchedule { get; private set; }

    public PtScheduleForm(AppServices services, User currentUser)
        : base("Xếp lịch tập PT", "Chọn hợp đồng còn buổi trống, ngày giờ và phòng tập", 680, 632, "Xếp lịch")
    {
        _services = services;
        _currentUser = currentUser;

        BuildFields();
        LoadContracts();
    }

    private void BuildFields()
    {
        ContentPanel.Controls.Add(MakeLabel("Hợp đồng PT *", 0, 0));
        _cboContract.Location = new Point(0, 21);
        _cboContract.Size = new Size(628, 36);
        _cboContract.SelectedIndexChanged += (_, _) => OnContractChanged();
        ContentPanel.Controls.Add(_cboContract);

        var infoCard = new RoundedPanel
        {
            Location = new Point(0, 66),
            Size = new Size(628, 100),
            CornerRadius = 12,
            FillColor = AppTheme.CardAlt,
            BorderColor = AppTheme.Border,
            Padding = new Padding(0)
        };
        _lblInfoMember.Font = AppTheme.Display(11.5f);
        _lblInfoMember.ForeColor = AppTheme.TextPrimary;
        _lblInfoMember.BackColor = AppTheme.CardAlt;
        _lblInfoMember.AutoSize = false;
        _lblInfoMember.AutoEllipsis = true;
        _lblInfoMember.Location = new Point(16, 10);
        _lblInfoMember.Size = new Size(596, 24);
        _lblInfoMember.UseCompatibleTextRendering = false;

        _lblInfoTrainer.Font = AppTheme.Body(9f);
        _lblInfoTrainer.ForeColor = AppTheme.TextSecondary;
        _lblInfoTrainer.BackColor = AppTheme.CardAlt;
        _lblInfoTrainer.AutoSize = false;
        _lblInfoTrainer.AutoEllipsis = true;
        _lblInfoTrainer.Location = new Point(16, 35);
        _lblInfoTrainer.Size = new Size(596, 20);
        _lblInfoTrainer.UseCompatibleTextRendering = false;

        _lblInfoProgress.Font = AppTheme.Body(9f, FontStyle.Bold);
        _lblInfoProgress.ForeColor = AppTheme.Primary;
        _lblInfoProgress.BackColor = AppTheme.CardAlt;
        _lblInfoProgress.AutoSize = false;
        _lblInfoProgress.AutoEllipsis = true;
        _lblInfoProgress.Location = new Point(16, 56);
        _lblInfoProgress.Size = new Size(596, 20);
        _lblInfoProgress.UseCompatibleTextRendering = false;

        _lblInfoExpiry.Font = AppTheme.Body(8.6f);
        _lblInfoExpiry.ForeColor = AppTheme.TextMuted;
        _lblInfoExpiry.BackColor = AppTheme.CardAlt;
        _lblInfoExpiry.AutoSize = false;
        _lblInfoExpiry.AutoEllipsis = true;
        _lblInfoExpiry.Location = new Point(16, 76);
        _lblInfoExpiry.Size = new Size(596, 18);
        _lblInfoExpiry.UseCompatibleTextRendering = false;

        infoCard.Controls.Add(_lblInfoMember);
        infoCard.Controls.Add(_lblInfoTrainer);
        infoCard.Controls.Add(_lblInfoProgress);
        infoCard.Controls.Add(_lblInfoExpiry);
        ContentPanel.Controls.Add(infoCard);

        ContentPanel.Controls.Add(MakeLabel("Ngày tập *", 0, 178));
        _dtpDate.Location = new Point(0, 199);
        _dtpDate.Size = new Size(226, 40);
        _dtpDate.MinDate = DateTime.Today;
        _dtpDate.MaxDate = DateTime.Today.AddYears(1);
        _dtpDate.Value = DateTime.Today.AddDays(1);
        _dtpDate.ValueChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_dtpDate);

        ContentPanel.Controls.Add(MakeLabel("Giờ bắt đầu *", 238, 178));
        for (var h = 6; h <= 21; h++)
            _cboHour.Items.Add(new ComboItem<int>(h, $"{h:00}:00"));
        _cboHour.Location = new Point(238, 201);
        _cboHour.Size = new Size(90, 36);
        _cboHour.SelectedIndex = 2; // 08:00
        _cboHour.SelectedIndexChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_cboHour);

        foreach (var m in new[] { 0, 15, 30, 45 })
            _cboMinute.Items.Add(new ComboItem<int>(m, $"{m:00}"));
        _cboMinute.Location = new Point(336, 201);
        _cboMinute.Size = new Size(76, 36);
        _cboMinute.SelectedIndex = 0;
        _cboMinute.SelectedIndexChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_cboMinute);

        ContentPanel.Controls.Add(MakeLabel("Thời lượng *", 426, 178));
        foreach (var d in new[] { 30, 45, 60, 75, 90, 120 })
            _cboDuration.Items.Add(new ComboItem<int>(d, $"{d} phút"));
        _cboDuration.Location = new Point(426, 201);
        _cboDuration.Size = new Size(202, 36);
        _cboDuration.SelectedIndex = 2; // 60 phút
        _cboDuration.SelectedIndexChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_cboDuration);

        ContentPanel.Controls.Add(MakeLabel("Phòng tập", 0, 250));
        _txtRoom.Location = new Point(0, 271);
        _txtRoom.Size = new Size(240, 40);
        _txtRoom.MaxLength = 50;
        _txtRoom.PlaceholderText = "VD: Phòng PT 1, Phòng Yoga";
        _txtRoom.TextChanged += (_, _) => { _txtRoom.SetError(false); UpdatePreview(); };
        ContentPanel.Controls.Add(_txtRoom);

        ContentPanel.Controls.Add(MakeLabel("Ghi chú", 256, 250));
        _txtNotes.Location = new Point(256, 271);
        _txtNotes.Size = new Size(372, 40);
        _txtNotes.MaxLength = 300;
        _txtNotes.PlaceholderText = "Nội dung dự kiến của buổi tập...";
        ContentPanel.Controls.Add(_txtNotes);

        _previewCard.Location = new Point(0, 324);
        _previewCard.Size = new Size(628, 92);
        _previewCard.CornerRadius = 12;
        _previewCard.FillColor = Color.FromArgb(22, 31, 45);
        _previewCard.BorderColor = Color.FromArgb(52, 70, 95);
        _previewCard.Padding = new Padding(0);

        _lblPreviewTitle.Text = "XEM TRƯỚC LỊCH TẬP";
        _lblPreviewTitle.Font = AppTheme.Body(7.8f, FontStyle.Bold);
        _lblPreviewTitle.ForeColor = AppTheme.TextMuted;
        _lblPreviewTitle.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewTitle.AutoSize = true;
        _lblPreviewTitle.Location = new Point(16, 10);
        _lblPreviewTitle.UseCompatibleTextRendering = false;

        _lblPreviewTime.Font = AppTheme.Display(12.5f);
        _lblPreviewTime.ForeColor = AppTheme.TextPrimary;
        _lblPreviewTime.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewTime.AutoSize = false;
        _lblPreviewTime.AutoEllipsis = true;
        _lblPreviewTime.Location = new Point(16, 29);
        _lblPreviewTime.Size = new Size(596, 26);
        _lblPreviewTime.UseCompatibleTextRendering = false;

        _lblPreviewHint.Font = AppTheme.Body(8.7f, FontStyle.Bold);
        _lblPreviewHint.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewHint.AutoSize = false;
        _lblPreviewHint.AutoEllipsis = true;
        _lblPreviewHint.Location = new Point(16, 58);
        _lblPreviewHint.Size = new Size(596, 24);
        _lblPreviewHint.UseCompatibleTextRendering = false;

        _previewCard.Controls.Add(_lblPreviewTitle);
        _previewCard.Controls.Add(_lblPreviewTime);
        _previewCard.Controls.Add(_lblPreviewHint);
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

    private void LoadContracts()
    {
        _updating = true;
        try
        {
            _contracts = _services.Pt.GetActiveContracts();
            foreach (var c in _contracts)
                _cboContract.Items.Add(new ComboItem<int>(c.ContractId,
                    $"{c.ContractCode} - {c.MemberName} với {c.TrainerName} (còn trống {c.AvailableSessions} buổi)"));
        }
        finally
        {
            _updating = false;
        }

        if (_cboContract.Items.Count == 0)
        {
            ShowEmptyState("Không có hợp đồng PT nào còn buổi trống để xếp lịch.\nHãy tạo hợp đồng mới hoặc hoàn thành bớt lịch đã xếp.");
            SaveButton.Enabled = false;
            Shown += (_, _) => ShowError("Không có hợp đồng PT nào còn buổi trống để xếp lịch.");
            return;
        }

        _cboContract.SelectedIndex = 0;
    }

    private void ShowEmptyState(string message)
    {
        _selected = null;
        _lblInfoMember.Text = "Chưa có hợp đồng khả dụng";
        _lblInfoTrainer.Text = string.Empty;
        _lblInfoProgress.Text = string.Empty;
        _lblInfoExpiry.Text = string.Empty;
        _lblPreviewTime.Text = "—";
        _lblPreviewHint.ForeColor = AppTheme.Warning;
        _lblPreviewHint.Text = message;
    }

    private void OnContractChanged()
    {
        if (_updating) return;
        if (_cboContract.SelectedItem is not ComboItem<int> item)
        {
            _selected = null;
            SaveButton.Enabled = false;
            return;
        }

        _selected = _contracts.FirstOrDefault(c => c.ContractId == item.Value);
        if (_selected is null)
        {
            SaveButton.Enabled = false;
            return;
        }

        _lblInfoMember.Text = $"{_selected.MemberName}  •  {_selected.MemberCode}  •  {_selected.MemberPhone}";
        _lblInfoTrainer.Text = $"HLV: {_selected.TrainerName} ({_selected.Specialization})";
        _lblInfoProgress.Text = $"Đã tập {_selected.UsedSessions}/{_selected.TotalSessions} buổi  •  đã xếp lịch {_selected.ScheduledSessions} buổi  •  còn trống {_selected.AvailableSessions} buổi";
        _lblInfoExpiry.Text = $"Hiệu lực {_selected.StartDate:dd/MM/yyyy} - {_selected.EndDate:dd/MM/yyyy}  •  {_selected.ExpiryText}";

        _updating = true;
        try
        {
            var min = DateTime.Today > _selected.StartDate ? DateTime.Today : _selected.StartDate;
            var max = _selected.EndDate;
            _dtpDate.MinDate = min;
            _dtpDate.MaxDate = max;
            var preferred = DateTime.Today.AddDays(1);
            if (preferred < min) preferred = min;
            if (preferred > max) preferred = max;
            _dtpDate.Value = preferred;
        }
        finally
        {
            _updating = false;
        }

        UpdatePreview();
    }

    private bool TryReadInputs(out DateTime date, out TimeSpan start, out int duration)
    {
        date = _dtpDate.Value.Date;
        var hour = (_cboHour.SelectedItem as ComboItem<int>)?.Value ?? 8;
        var minute = (_cboMinute.SelectedItem as ComboItem<int>)?.Value ?? 0;
        duration = (_cboDuration.SelectedItem as ComboItem<int>)?.Value ?? 60;
        start = new TimeSpan(hour, minute, 0);
        return _selected is not null;
    }

    private void UpdatePreview()
    {
        if (_updating) return;
        if (_selected is null || !TryReadInputs(out var date, out var start, out var duration))
        {
            SaveButton.Enabled = false;
            return;
        }

        var endTotalMinutes = start.Hours * 60 + start.Minutes + duration;
        var startDateTime = date + start;
        var room = string.IsNullOrWhiteSpace(_txtRoom.Text) ? "Chưa chọn phòng" : _txtRoom.Text.Trim();

        if (endTotalMinutes >= 24 * 60)
        {
            _lblPreviewTime.Text = "—";
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = "Khung giờ vượt quá ngày đã chọn. Vui lòng chọn giờ bắt đầu sớm hơn hoặc giảm thời lượng.";
            SaveButton.Enabled = false;
            return;
        }

        var end = start.Add(TimeSpan.FromMinutes(duration));
        var timeRange = $"{start.ToString(@"hh\:mm")} - {end.ToString(@"hh\:mm")}";
        _lblPreviewTime.Text = $"{date:dd/MM/yyyy}  •  {timeRange} ({duration} phút)  •  {room}";

        if (date < _selected.StartDate || date > _selected.EndDate)
        {
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = $"Ngày tập phải nằm trong thời hạn hợp đồng ({_selected.StartDate:dd/MM/yyyy} - {_selected.EndDate:dd/MM/yyyy}).";
            SaveButton.Enabled = false;
            return;
        }
        if (startDateTime <= DateTime.Now)
        {
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = "Thời gian xếp lịch phải ở tương lai. Vui lòng chọn ngày hoặc giờ khác.";
            SaveButton.Enabled = false;
            return;
        }
        if (_selected.AvailableSessions <= 0)
        {
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = "Hợp đồng không còn buổi trống để xếp lịch.";
            SaveButton.Enabled = false;
            return;
        }

        var after = _selected.AvailableSessions - 1;
        _lblPreviewHint.ForeColor = AppTheme.Accent;
        _lblPreviewHint.Text = after > 0
            ? $"Hợp lệ — sau khi xếp lịch, hợp đồng còn trống {after} buổi."
            : "Hợp lệ — đây là buổi trống cuối cùng của hợp đồng.";
        SaveButton.Enabled = true;
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtRoom.SetError(false);

        if (_selected is null)
        {
            ShowError("Vui lòng chọn hợp đồng PT còn hiệu lực.", _cboContract);
            return false;
        }
        if (!TryReadInputs(out var date, out var start, out var duration))
        {
            ShowError("Dữ liệu lịch tập không hợp lệ.");
            return false;
        }
        if (date < DateTime.Today)
        {
            ShowError("Ngày tập không được ở quá khứ.", _dtpDate);
            return false;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            NewScheduleId = _services.Schedules.CreateSchedule(_selected.ContractId, date, start, duration, _txtRoom.Text, _txtNotes.Text, _currentUser.UserId);
            NewSchedule = _services.Schedules.GetById(NewScheduleId);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "ContractId" => (Control)_cboContract,
                "ScheduleDate" => _dtpDate,
                "DurationMinutes" => _cboDuration,
                "Room" => _txtRoom,
                "Notes" => _txtNotes,
                _ => _dtpDate
            };
            if (focus is InputBox input) input.SetError(true);
            ShowError(ex.Message, focus);
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Không thể xếp lịch: " + ex.Message);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
