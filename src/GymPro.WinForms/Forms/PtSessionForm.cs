using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại ghi nhận hoàn thành một buổi tập PT (trừ số buổi còn lại qua stored procedure).</summary>
public sealed class PtSessionForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int? _presetContractId;

    private readonly AppComboBox _cboContract = new();
    private readonly Label _lblInfoMember = new();
    private readonly Label _lblInfoTrainer = new();
    private readonly Label _lblInfoProgress = new();
    private readonly Label _lblInfoExpiry = new();
    private readonly DateInput _dtpSession = new() { ShowTime = true };
    private readonly InputBox _txtDuration = new();
    private readonly InputBox _txtNotes = new();
    private readonly RoundedPanel _previewCard = new();
    private readonly Label _lblPreviewTitle = new();
    private readonly Label _lblPreviewHint = new();

    private List<PtContractDetail> _activeContracts = new();
    private PtContractDetail? _selected;

    public string? CompletedContractCode { get; private set; }
    public int RemainingAfter { get; private set; }

    public PtSessionForm(AppServices services, User currentUser, int? contractId)
        : base("Ghi nhận buổi tập PT", "Mỗi buổi tập hoàn thành sẽ được trừ vào số buổi còn lại của hợp đồng", 600, 590, "Xác nhận buổi tập")
    {
        _services = services;
        _currentUser = currentUser;
        _presetContractId = contractId;

        BuildFields();
        LoadContracts();
    }

    private void BuildFields()
    {
        var lblContract = MakeLabel("Hợp đồng PT *", 0, 0);
        ContentPanel.Controls.Add(lblContract);
        _cboContract.Location = new Point(0, 21);
        _cboContract.Size = new Size(548, 36);
        _cboContract.SelectedIndexChanged += (_, _) => OnContractChanged();
        ContentPanel.Controls.Add(_cboContract);

        var infoCard = new RoundedPanel
        {
            Location = new Point(0, 66),
            Size = new Size(548, 104),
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
        _lblInfoMember.Size = new Size(516, 24);
        _lblInfoMember.UseCompatibleTextRendering = false;

        _lblInfoTrainer.Font = AppTheme.Body(9f);
        _lblInfoTrainer.ForeColor = AppTheme.TextSecondary;
        _lblInfoTrainer.BackColor = AppTheme.CardAlt;
        _lblInfoTrainer.AutoSize = false;
        _lblInfoTrainer.AutoEllipsis = true;
        _lblInfoTrainer.Location = new Point(16, 36);
        _lblInfoTrainer.Size = new Size(516, 20);
        _lblInfoTrainer.UseCompatibleTextRendering = false;

        _lblInfoProgress.Font = AppTheme.Body(9f, FontStyle.Bold);
        _lblInfoProgress.ForeColor = AppTheme.Primary;
        _lblInfoProgress.BackColor = AppTheme.CardAlt;
        _lblInfoProgress.AutoSize = false;
        _lblInfoProgress.Location = new Point(16, 58);
        _lblInfoProgress.Size = new Size(516, 20);
        _lblInfoProgress.UseCompatibleTextRendering = false;

        _lblInfoExpiry.Font = AppTheme.Body(8.6f);
        _lblInfoExpiry.ForeColor = AppTheme.TextMuted;
        _lblInfoExpiry.BackColor = AppTheme.CardAlt;
        _lblInfoExpiry.AutoSize = false;
        _lblInfoExpiry.Location = new Point(16, 78);
        _lblInfoExpiry.Size = new Size(516, 18);
        _lblInfoExpiry.UseCompatibleTextRendering = false;

        infoCard.Controls.Add(_lblInfoMember);
        infoCard.Controls.Add(_lblInfoTrainer);
        infoCard.Controls.Add(_lblInfoProgress);
        infoCard.Controls.Add(_lblInfoExpiry);
        ContentPanel.Controls.Add(infoCard);

        ContentPanel.Controls.Add(MakeLabel("Thời gian tập *", 0, 182));
        _dtpSession.Location = new Point(0, 203);
        _dtpSession.Size = new Size(280, 40);
        _dtpSession.MinDate = DateTime.Today.AddYears(-1);
        _dtpSession.MaxDate = DateTime.Now.AddMinutes(1);
        _dtpSession.Value = DateTime.Now;
        _dtpSession.ValueChanged += (_, _) => UpdatePreview();
        ContentPanel.Controls.Add(_dtpSession);

        ContentPanel.Controls.Add(MakeLabel("Thời lượng (phút) *", 300, 182));
        _txtDuration.Location = new Point(300, 203);
        _txtDuration.Size = new Size(248, 40);
        _txtDuration.Text = "60";
        _txtDuration.MaxLength = 3;
        _txtDuration.PlaceholderText = "15 - 300";
        _txtDuration.TextChanged += (_, _) => { _txtDuration.SetError(false); UpdatePreview(); };
        ContentPanel.Controls.Add(_txtDuration);

        _previewCard.Location = new Point(0, 254);
        _previewCard.Size = new Size(548, 78);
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

        _lblPreviewHint.Font = AppTheme.Display(11.5f);
        _lblPreviewHint.ForeColor = AppTheme.Accent;
        _lblPreviewHint.BackColor = Color.FromArgb(22, 31, 45);
        _lblPreviewHint.AutoSize = false;
        _lblPreviewHint.Location = new Point(16, 30);
        _lblPreviewHint.Size = new Size(516, 42);
        _lblPreviewHint.UseCompatibleTextRendering = false;

        _previewCard.Controls.Add(_lblPreviewTitle);
        _previewCard.Controls.Add(_lblPreviewHint);
        ContentPanel.Controls.Add(_previewCard);

        ContentPanel.Controls.Add(MakeLabel("Ghi chú buổi tập", 0, 344));
        _txtNotes.Location = new Point(0, 365);
        _txtNotes.Size = new Size(548, 40);
        _txtNotes.MaxLength = 300;
        _txtNotes.PlaceholderText = "Nội dung buổi tập, mức tạ, lưu ý cho buổi sau...";
        ContentPanel.Controls.Add(_txtNotes);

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
        _activeContracts = _services.Pt.GetActiveContracts();
        foreach (var c in _activeContracts)
            _cboContract.Items.Add(new ComboItem<int>(c.ContractId,
                $"{c.ContractCode} - {c.MemberName} với {c.TrainerName} (còn trống {c.AvailableSessions} buổi)"));

        if (_cboContract.Items.Count == 0)
        {
            SaveButton.Enabled = false;
            ShowEmptyState("Không có hợp đồng PT nào đang hiệu lực và còn buổi tập.\nHãy tạo hợp đồng mới ở trang Hợp đồng PT.");
            Shown += (_, _) => ShowError("Không có hợp đồng PT đang hiệu lực để ghi nhận buổi tập.");
            return;
        }

        var targetIndex = 0;
        if (_presetContractId.HasValue)
        {
            for (var i = 0; i < _activeContracts.Count; i++)
            {
                if (_activeContracts[i].ContractId == _presetContractId.Value) { targetIndex = i; break; }
            }
            if (_activeContracts[targetIndex].ContractId != _presetContractId.Value)
            {
                // Hợp đồng được chọn không còn hiệu lực
                _cboContract.Enabled = false;
                SaveButton.Enabled = false;
                ShowEmptyState("Hợp đồng đã chọn không còn hiệu lực hoặc đã hết buổi tập.");
                Shown += (_, _) => ShowError("Hợp đồng đã chọn không còn hiệu lực hoặc đã hết buổi tập. Vui lòng chọn hợp đồng khác.");
                return;
            }
            _cboContract.Enabled = false;
        }

        _cboContract.SelectedIndex = targetIndex;
    }

    private void ShowEmptyState(string message)
    {
        _selected = null;
        _lblInfoMember.Text = "Chưa có hợp đồng khả dụng";
        _lblInfoTrainer.Text = string.Empty;
        _lblInfoProgress.Text = string.Empty;
        _lblInfoExpiry.Text = string.Empty;
        _lblPreviewTitle.Text = "XEM TRƯỚC";
        _lblPreviewHint.ForeColor = AppTheme.Warning;
        _lblPreviewHint.Text = message;
    }

    private void OnContractChanged()
    {
        if (_cboContract.SelectedItem is not ComboItem<int> item)
        {
            _selected = null;
            SaveButton.Enabled = false;
            return;
        }
        _selected = _activeContracts.FirstOrDefault(c => c.ContractId == item.Value);
        if (_selected is null)
        {
            SaveButton.Enabled = false;
            return;
        }

        _lblInfoMember.Text = $"{_selected.MemberName}  •  {_selected.MemberCode}  •  {_selected.MemberPhone}";
        _lblInfoTrainer.Text = $"HLV: {_selected.TrainerName} ({_selected.Specialization})";
        _lblInfoProgress.Text = $"Tiến độ: {_selected.UsedSessions}/{_selected.TotalSessions} buổi  •  còn trống {_selected.AvailableSessions} buổi  •  đã xếp lịch {_selected.ScheduledSessions} buổi";
        _lblInfoExpiry.Text = $"Hiệu lực {_selected.StartDate:dd/MM/yyyy} - {_selected.EndDate:dd/MM/yyyy}  •  {_selected.ExpiryText}";
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_selected is null)
        {
            SaveButton.Enabled = false;
            return;
        }

        var durationValid = int.TryParse(_txtDuration.Text.Trim(), out var duration) && duration is >= 15 and <= 300;
        var sessionDate = _dtpSession.Value;
        var dateValid = sessionDate.Date >= _selected.StartDate && sessionDate.Date <= _selected.EndDate && sessionDate <= DateTime.Now.AddMinutes(1);

        _lblPreviewTitle.Text = "SAU BUỔI TẬP NÀY";
        if (!durationValid)
        {
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = "Thời lượng buổi tập phải từ 15 đến 300 phút.";
            SaveButton.Enabled = false;
            return;
        }
        if (!dateValid)
        {
            _lblPreviewHint.ForeColor = Color.FromArgb(252, 165, 165);
            _lblPreviewHint.Text = $"Thời gian tập phải nằm trong thời hạn hợp đồng ({_selected.StartDate:dd/MM/yyyy} - {_selected.EndDate:dd/MM/yyyy}) và không ở tương lai.";
            SaveButton.Enabled = false;
            return;
        }

        var remainingAfter = _selected.RemainingSessions - 1;
        var availableAfter = _selected.AvailableSessions - 1;
        if (remainingAfter <= 0)
        {
            _lblPreviewHint.ForeColor = AppTheme.Accent;
            _lblPreviewHint.Text = $"Đã sử dụng {_selected.TotalSessions}/{_selected.TotalSessions} buổi — hợp đồng sẽ tự động chuyển sang trạng thái Hoàn thành.";
        }
        else if (availableAfter <= 0)
        {
            _lblPreviewHint.ForeColor = AppTheme.Accent;
            _lblPreviewHint.Text = $"Còn trống {Math.Max(0, availableAfter)} buổi (tổng còn {remainingAfter} buổi, trong đó {_selected.ScheduledSessions} buổi đã xếp lịch) • thời lượng {duration} phút.";
        }
        else
        {
            _lblPreviewHint.ForeColor = AppTheme.Accent;
            _lblPreviewHint.Text = $"Còn trống {availableAfter} buổi (tổng còn {remainingAfter}/{_selected.TotalSessions} buổi)  •  {duration} phút  •  {sessionDate:HH:mm dd/MM/yyyy}.";
        }
        SaveButton.Enabled = true;
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtDuration.SetError(false);

        if (_selected is null)
        {
            ShowError("Vui lòng chọn hợp đồng PT còn hiệu lực.", _cboContract);
            return false;
        }
        if (!int.TryParse(_txtDuration.Text.Trim(), out var duration) || duration is < 15 or > 300)
        {
            _txtDuration.SetError(true);
            ShowError("Thời lượng buổi tập phải là số nguyên từ 15 đến 300 phút.", _txtDuration);
            return false;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var sessionDate = new DateTime(_dtpSession.Value.Year, _dtpSession.Value.Month, _dtpSession.Value.Day,
                _dtpSession.Value.Hour, _dtpSession.Value.Minute, 0);
            _services.Pt.CompleteSession(_selected.ContractId, sessionDate, duration, _txtNotes.Text, _currentUser.UserId);
            CompletedContractCode = _selected.ContractCode;
            RemainingAfter = _selected.RemainingSessions - 1;
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "DurationMinutes" => (Control)_txtDuration,
                "SessionDate" => _dtpSession,
                _ => _txtDuration
            };
            if (focus is InputBox input) input.SetError(true);
            ShowError(ex.Message, focus);
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Không thể ghi nhận buổi tập: " + ex.Message);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
