using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang quản lý huấn luyện viên: hồ sơ, chuyên môn, khối lượng công việc và trạng thái.</summary>
public sealed class TrainersPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly StatCard _cardActive = new();
    private readonly StatCard _cardContracts = new();
    private readonly StatCard _cardSessions = new();
    private readonly InputBox _txtSearch = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly Label _lblCount = new();
    private readonly AppButton _btnToggle = new();
    private readonly AppButton _btnEdit = new();
    private readonly AppButton _btnNew = new();
    private readonly GridSurface _grid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 280 };
    private DataGridViewTextBoxColumn _colStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;

    public TrainersPage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        BuildLayout();
        WireEvents();
        ApplyPermissions();
    }

    private bool CanManageTrainers => _currentUser.Can(Permissions.ManageTrainers);

    private void ApplyPermissions()
    {
        if (CanManageTrainers) return;
        _btnNew.Enabled = false;
        _btnEdit.Enabled = false;
        _btnToggle.Enabled = false;
        var tip = new ToolTip();
        const string message = "Chỉ quản trị viên được thêm, sửa hoặc đổi trạng thái huấn luyện viên.";
        tip.SetToolTip(_btnNew, message);
        tip.SetToolTip(_btnEdit, message);
        tip.SetToolTip(_btnToggle, message);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 1,
            RowCount = 5,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        for (var i = 0; i < 3; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        kpi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _cardActive.Margin = new Padding(0, 0, 14, 0);
        _cardContracts.Margin = new Padding(0, 0, 14, 0);
        _cardSessions.Margin = new Padding(0);
        kpi.Controls.Add(_cardActive, 0, 0);
        kpi.Controls.Add(_cardContracts, 1, 0);
        kpi.Controls.Add(_cardSessions, 2, 0);

        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 5, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 262));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtSearch.PlaceholderText = "Tìm theo mã, họ tên, chuyên môn...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _cboStatus.Dock = DockStyle.Fill;
        _cboStatus.Margin = new Padding(0, 3, 0, 3);
        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>(string.Empty, "Tất cả trạng thái"),
            new ComboItem<string>("Active", "Đang làm việc"),
            new ComboItem<string>("OnLeave", "Tạm nghỉ"),
            new ComboItem<string>("Inactive", "Đã nghỉ")
        });
        _cboStatus.SelectedIndex = 0;

        _lblCount.Dock = DockStyle.Fill;
        _lblCount.Font = AppTheme.Body(8.8f);
        _lblCount.ForeColor = AppTheme.TextMuted;
        _lblCount.BackColor = AppTheme.Bg;
        _lblCount.TextAlign = ContentAlignment.MiddleRight;
        _lblCount.Margin = new Padding(0, 0, 12, 0);
        _lblCount.UseCompatibleTextRendering = false;

        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = AppTheme.Bg, Margin = new Padding(0) };

        _btnToggle.Text = "Tạm nghỉ";
        _btnToggle.IconGlyph = "\uE708";
        _btnToggle.Style = AppButtonStyle.Secondary;
        _btnToggle.Size = new Size(112, 40);
        _btnToggle.Margin = new Padding(0, 2, 8, 2);

        _btnEdit.Text = "Sửa";
        _btnEdit.IconGlyph = "\uE70F";
        _btnEdit.Style = AppButtonStyle.Secondary;
        _btnEdit.Size = new Size(80, 40);
        _btnEdit.Margin = new Padding(0, 2, 8, 2);

        _btnNew.Text = "Thêm HLV";
        _btnNew.IconGlyph = "\uE710";
        _btnNew.Style = AppButtonStyle.Primary;
        _btnNew.Size = new Size(136, 40);
        _btnNew.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnToggle);
        buttons.Controls.Add(_btnEdit);
        buttons.Controls.Add(_btnNew);

        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboStatus, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        var card = Ui.Card(new Padding(18, 10, 18, 12));
        var header = Ui.CardHeader("Đội ngũ huấn luyện viên", "Khối lượng công việc được tổng hợp từ hợp đồng PT và buổi tập thực tế");
        Ui.StyleGrid(_grid.Grid);
        _colStatus = Ui.Col("StatusDisplay", "Trạng thái", 130);
        _grid.Grid.Columns.AddRange(
            Ui.Col("TrainerCode", "Mã HLV", 86),
            Ui.Col("FullName", "Họ và tên", 190, fill: true),
            Ui.Col("Specialization", "Chuyên môn", 170),
            Ui.Col("Phone", "Điện thoại", 116),
            Ui.Col("ActiveContracts", "HĐ hiệu lực", 94, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("SessionsThisMonth", "Buổi/tháng", 86, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("TotalSessionsDone", "Tổng buổi", 82, align: DataGridViewContentAlignment.MiddleRight),
            _colStatus
        );
        card.Controls.Add(Ui.CardBody(header, _grid));

        root.Controls.Add(kpi, 0, 0);
        root.Controls.Add(toolbar, 0, 2);
        root.Controls.Add(card, 0, 4);
        Controls.Add(root);
    }

    private void WireEvents()
    {
        _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); RefreshData(); };
        _txtSearch.TextChanged += (_, _) =>
        {
            if (_loading) return;
            _searchTimer.Stop();
            _searchTimer.Start();
        };
        _cboStatus.SelectedIndexChanged += (_, _) => { if (!_loading) RefreshData(); };

        _btnNew.Click += (_, _) => AddTrainer();
        _btnEdit.Click += (_, _) => EditTrainer();
        _btnToggle.Click += (_, _) => ToggleStatus();

        _grid.Grid.SelectionChanged += (_, _) =>
        {
            if (_grid.Grid.CurrentRow?.DataBoundItem is TrainerWorkload t) _lastSelectedId = t.TrainerId;
            UpdateButtons();
        };
        _grid.Grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditTrainer(); };
        _grid.Grid.CellPainting += Grid_CellPainting;
        _grid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _grid.Grid.Cursor = Cursors.Hand; };
        _grid.Grid.CellMouseLeave += (_, _) => _grid.Grid.Cursor = Cursors.Default;
    }

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colStatus.Index) return;
        if (_grid.Grid.Rows[e.RowIndex].DataBoundItem is not TrainerWorkload item) return;
        Ui.PaintBadge(e, item.StatusDisplay, Ui.ForTrainerStatus(item.Status));
    }

    private TrainerWorkload? SelectedTrainer() => _grid.Grid.CurrentRow?.DataBoundItem as TrainerWorkload;

    private void UpdateButtons()
    {
        var item = SelectedTrainer();
        _btnEdit.Enabled = CanManageTrainers && item is not null;
        _btnToggle.Enabled = CanManageTrainers && item is not null;
        if (item is null) return;
        if (item.Status == "Active")
        {
            _btnToggle.Text = "Tạm nghỉ";
            _btnToggle.Width = 112;
        }
        else
        {
            _btnToggle.Text = "Kích hoạt";
            _btnToggle.Width = 108;
        }
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var all = _services.Trainers.Search(string.Empty, string.Empty);
            var activeCount = all.Count(t => t.Status == "Active");
            var activeContracts = all.Sum(t => t.ActiveContracts);
            var sessionsThisMonth = all.Sum(t => t.SessionsThisMonth);
            var minutesThisMonth = all.Sum(t => t.MinutesThisMonth);

            _cardActive.SetData("Huấn luyện viên đang làm việc", activeCount.ToString("N0"),
                $"{all.Count} HLV trong đội ngũ • {all.Count(t => t.Status == "OnLeave")} tạm nghỉ", "\uE77B", AppTheme.Primary);
            _cardContracts.SetData("Hợp đồng PT đang phụ trách", activeContracts.ToString("N0"),
                "Hợp đồng ở trạng thái hiệu lực", "\uE735", AppTheme.Info);
            _cardSessions.SetData("Buổi tập trong tháng", sessionsThisMonth.ToString("N0"),
                $"Tổng thời lượng {minutesThisMonth / 60.0:0.#} giờ", "\uE823", AppTheme.Accent);

            var keyword = _txtSearch.Text;
            var status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;
            var list = _services.Trainers.Search(keyword, status);

            _loading = true;
            try
            {
                _grid.Bind(list, string.IsNullOrWhiteSpace(keyword) && string.IsNullOrEmpty(status)
                    ? "Chưa có huấn luyện viên nào.\nNhấn \"Thêm HLV\" để bổ sung đội ngũ."
                    : "Không tìm thấy huấn luyện viên phù hợp với bộ lọc hiện tại.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{list.Count} huấn luyện viên";
            RestoreSelection(_lastSelectedId);
            UpdateButtons();
        }
        catch (Exception ex)
        {
            _lblCount.Text = "Lỗi tải dữ liệu";
            Toast.Show(this, "Không thể tải danh sách huấn luyện viên: " + ex.Message, success: false);
        }
    }

    private void RestoreSelection(int? trainerId)
    {
        if (_grid.Grid.Rows.Count == 0) return;
        var target = 0;
        if (trainerId.HasValue)
        {
            for (var i = 0; i < _grid.Grid.Rows.Count; i++)
            {
                if (_grid.Grid.Rows[i].DataBoundItem is TrainerWorkload t && t.TrainerId == trainerId.Value)
                {
                    target = i;
                    break;
                }
            }
        }
        _grid.Grid.ClearSelection();
        _grid.Grid.Rows[target].Selected = true;
        _grid.Grid.CurrentCell = _grid.Grid.Rows[target].Cells[0];
    }

    private void AddTrainer()
    {
        if (!CanManageTrainers)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý huấn luyện viên.", success: false);
            return;
        }
        try
        {
            using var form = new TrainerEditForm(_services, _currentUser, null);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            _lastSelectedId = form.SavedTrainerId;
            RefreshData();
            RestoreSelection(form.SavedTrainerId);
            Toast.Show(this, "Đã thêm huấn luyện viên mới.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể thêm huấn luyện viên: " + ex.Message, success: false);
        }
    }

    private void EditTrainer()
    {
        if (!CanManageTrainers)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý huấn luyện viên.", success: false);
            return;
        }
        var item = SelectedTrainer();
        if (item is null) return;
        try
        {
            using var form = new TrainerEditForm(_services, _currentUser, item.TrainerId);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            _lastSelectedId = item.TrainerId;
            RefreshData();
            RestoreSelection(item.TrainerId);
            Toast.Show(this, $"Đã cập nhật huấn luyện viên {item.FullName}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể cập nhật huấn luyện viên: " + ex.Message, success: false);
        }
    }

    private void ToggleStatus()
    {
        if (!CanManageTrainers)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý huấn luyện viên.", success: false);
            return;
        }
        var item = SelectedTrainer();
        if (item is null) return;

        var makingLeave = item.Status == "Active";
        var message = makingLeave
            ? $"Chuyển huấn luyện viên {item.FullName} ({item.TrainerCode}) sang trạng thái tạm nghỉ?\nHLV sẽ không thể nhận hợp đồng PT mới, các hợp đồng đang phụ trách vẫn được giữ nguyên."
            : $"Kích hoạt lại huấn luyện viên {item.FullName} ({item.TrainerCode})?\nHLV sẽ có thể nhận hợp đồng PT mới.";
        if (!ConfirmDialog.Show(this, makingLeave ? "Tạm nghỉ huấn luyện viên" : "Kích hoạt huấn luyện viên", message,
                makingLeave ? "Tạm nghỉ" : "Kích hoạt", danger: false, iconGlyph: "\uE708")) return;

        try
        {
            _services.Trainers.SetStatus(item.TrainerId, makingLeave ? "OnLeave" : "Active", _currentUser.UserId);
            _lastSelectedId = item.TrainerId;
            RefreshData();
            RestoreSelection(item.TrainerId);
            Toast.Show(this, makingLeave ? $"Đã chuyển {item.FullName} sang tạm nghỉ." : $"Đã kích hoạt lại {item.FullName}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể đổi trạng thái: " + ex.Message, success: false);
        }
    }
}
