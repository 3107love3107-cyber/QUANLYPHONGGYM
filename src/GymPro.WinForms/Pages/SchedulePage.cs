using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang lịch tập PT: xếp lịch, theo dõi lịch sắp tới / quá giờ, hoàn thành hoặc hủy lịch.</summary>
public sealed class SchedulePage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly StatCard _cardPending = new();
    private readonly StatCard _cardToday = new();
    private readonly StatCard _cardDone = new();
    private readonly InputBox _txtSearch = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly Label _lblCount = new();
    private readonly AppButton _btnCancel = new();
    private readonly AppButton _btnComplete = new();
    private readonly AppButton _btnNew = new();
    private readonly GridSurface _grid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 280 };
    private DataGridViewTextBoxColumn _colStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;

    public SchedulePage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        BuildLayout();
        WireEvents();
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
        _cardPending.Margin = new Padding(0, 0, 14, 0);
        _cardToday.Margin = new Padding(0, 0, 14, 0);
        _cardDone.Margin = new Padding(0);
        kpi.Controls.Add(_cardPending, 0, 0);
        kpi.Controls.Add(_cardToday, 1, 0);
        kpi.Controls.Add(_cardDone, 2, 0);

        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 5, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 252));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtSearch.PlaceholderText = "Tìm mã lịch, hội viên, HLV, phòng...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _cboStatus.Dock = DockStyle.Fill;
        _cboStatus.Margin = new Padding(0, 3, 0, 3);
        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>(string.Empty, "Tất cả trạng thái"),
            new ComboItem<string>("Scheduled", "Đã xếp lịch"),
            new ComboItem<string>("Completed", "Hoàn thành"),
            new ComboItem<string>("Cancelled", "Đã hủy")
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

        _btnCancel.Text = "Hủy lịch";
        _btnCancel.IconGlyph = "\uE711";
        _btnCancel.Style = AppButtonStyle.Secondary;
        _btnCancel.Size = new Size(100, 40);
        _btnCancel.Margin = new Padding(0, 2, 8, 2);

        _btnComplete.Text = "Hoàn thành buổi";
        _btnComplete.IconGlyph = "\uE73E";
        _btnComplete.Style = AppButtonStyle.Success;
        _btnComplete.Size = new Size(160, 40);
        _btnComplete.Margin = new Padding(0, 2, 8, 2);

        _btnNew.Text = "Xếp lịch mới";
        _btnNew.IconGlyph = "\uE710";
        _btnNew.Style = AppButtonStyle.Primary;
        _btnNew.Size = new Size(138, 40);
        _btnNew.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnComplete);
        buttons.Controls.Add(_btnNew);

        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboStatus, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        var card = Ui.Card(new Padding(18, 10, 18, 12));
        var header = Ui.CardHeader("Lịch tập với huấn luyện viên cá nhân", "Lịch đã qua giờ nhưng chưa hoàn thành được đánh dấu \"Cần hoàn thành\" — nhấp đúp để hoàn thành nhanh");
        Ui.StyleGrid(_grid.Grid);
        _colStatus = Ui.Col("StatusText", "Trạng thái", 124);
        _grid.Grid.Columns.AddRange(
            Ui.Col("ScheduleCode", "Mã lịch", 88),
            Ui.Col("DateText", "Ngày tập", 106),
            Ui.Col("TimeRangeText", "Giờ tập", 122),
            Ui.Col("MemberName", "Hội viên", 140, fill: true),
            Ui.Col("TrainerName", "Huấn luyện viên", 136),
            Ui.Col("RoomDisplay", "Phòng", 114),
            Ui.Col("ContractCode", "Hợp đồng", 90),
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

        _btnNew.Click += (_, _) => CreateSchedule();
        _btnComplete.Click += (_, _) => CompleteSchedule();
        _btnCancel.Click += (_, _) => CancelSchedule();

        _grid.Grid.SelectionChanged += (_, _) =>
        {
            if (_grid.Grid.CurrentRow?.DataBoundItem is PtScheduleDetail s) _lastSelectedId = s.ScheduleId;
            UpdateButtons();
        };
        _grid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && SelectedSchedule() is { CanComplete: true }) CompleteSchedule();
        };
        _grid.Grid.CellPainting += Grid_CellPainting;
        _grid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _grid.Grid.Cursor = Cursors.Hand; };
        _grid.Grid.CellMouseLeave += (_, _) => _grid.Grid.Cursor = Cursors.Default;
    }

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colStatus.Index) return;
        if (_grid.Grid.Rows[e.RowIndex].DataBoundItem is not PtScheduleDetail item) return;
        var text = item.Status == "Scheduled" && item.IsPast ? "Cần hoàn thành" : item.StatusText;
        Ui.PaintBadge(e, text, Ui.ForScheduleStatus(item.Status, item.IsPast));
    }

    private PtScheduleDetail? SelectedSchedule()
    {
        if (_grid.Grid.SelectedRows.Count > 0)
            return _grid.Grid.SelectedRows[0].DataBoundItem as PtScheduleDetail;
        return _grid.Grid.CurrentRow?.DataBoundItem as PtScheduleDetail;
    }

    private void UpdateButtons()
    {
        var item = SelectedSchedule();
        _btnComplete.Enabled = item is { CanComplete: true };
        _btnCancel.Enabled = item is { CanCancel: true };
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var all = _services.Schedules.Search(string.Empty, string.Empty);
            var pending = all.Where(s => s.Status == "Scheduled").ToList();
            var overdue = pending.Count(s => s.IsPast);
            var today = pending.Count(s => s.ScheduleDate == DateTime.Today);
            var completed = all.Count(s => s.Status == "Completed");

            _cardPending.SetData("Lịch đang chờ tập", pending.Count.ToString("N0"),
                overdue > 0 ? $"{overdue} lịch quá giờ chưa hoàn thành" : "Tất cả đang đúng lịch",
                "\uE787", AppTheme.Primary, overdue > 0 ? AppTheme.Warning : AppTheme.TextMuted);
            _cardToday.SetData("Lịch tập hôm nay", today.ToString("N0"),
                "Tính cả lịch quá giờ", "\uE823", AppTheme.Info);
            _cardDone.SetData("Buổi tập đã hoàn thành", completed.ToString("N0"),
                $"Tổng {all.Count} lịch tập đã tạo", "\uE73E", AppTheme.Accent);

            var keyword = _txtSearch.Text;
            var status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;
            var list = _services.Schedules.Search(keyword, status);

            _loading = true;
            try
            {
                _grid.Bind(list, string.IsNullOrWhiteSpace(keyword) && string.IsNullOrEmpty(status)
                    ? "Chưa có lịch tập PT nào.\nNhấn \"Xếp lịch mới\" để đặt lịch cho hợp đồng còn buổi trống."
                    : "Không tìm thấy lịch tập phù hợp với bộ lọc hiện tại.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{list.Count} lịch tập";
            RestoreSelection(_lastSelectedId);
            UpdateButtons();
        }
        catch (Exception ex)
        {
            _lblCount.Text = "Lỗi tải dữ liệu";
            Toast.Show(this, "Không thể tải lịch tập: " + ex.Message, success: false);
        }
    }

    private void RestoreSelection(int? scheduleId)
    {
        if (_grid.Grid.Rows.Count == 0) return;
        var target = 0;
        if (scheduleId.HasValue)
        {
            for (var i = 0; i < _grid.Grid.Rows.Count; i++)
            {
                if (_grid.Grid.Rows[i].DataBoundItem is PtScheduleDetail s && s.ScheduleId == scheduleId.Value)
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

    private void CreateSchedule()
    {
        try
        {
            using var form = new PtScheduleForm(_services, _currentUser);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            _lastSelectedId = form.NewScheduleId;
            RefreshData();
            RestoreSelection(form.NewScheduleId);
            var s = form.NewSchedule;
            Toast.Show(this, s is null
                ? "Đã xếp lịch tập mới."
                : $"Đã xếp lịch {s.ScheduleCode}: {s.MemberName} với HLV {s.TrainerName} lúc {s.TimeRangeText} ngày {s.DateText}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể xếp lịch: " + ex.Message, success: false);
        }
    }

    private void CompleteSchedule()
    {
        var item = SelectedSchedule();
        if (item is null) return;
        if (!item.CanComplete)
        {
            Toast.Show(this, "Chỉ có thể hoàn thành lịch đang ở trạng thái đã xếp lịch.", success: false);
            return;
        }

        var message = $"Hoàn thành buổi tập {item.ScheduleCode} của {item.MemberName} với HLV {item.TrainerName}?\n" +
                      $"Thời gian: {item.TimeRangeText} ngày {item.DateText} • Phòng: {item.RoomDisplay}.\n" +
                      $"Hệ thống sẽ tạo buổi tập thực tế và trừ 1 buổi trong hợp đồng {item.ContractCode}.";
        if (!ConfirmDialog.Show(this, "Hoàn thành buổi tập PT", message, "Hoàn thành", danger: false, iconGlyph: "\uE73E")) return;

        try
        {
            _services.Schedules.CompleteSchedule(item.ScheduleId, null, _currentUser.UserId);
            var contract = _services.Pt.GetContract(item.ContractId);
            _lastSelectedId = item.ScheduleId;
            RefreshData();
            RestoreSelection(item.ScheduleId);
            Toast.Show(this, contract is { StoredStatus: "Completed" }
                ? $"Đã hoàn thành buổi tập {item.ScheduleCode} — hợp đồng {item.ContractCode} đã hết buổi và chuyển sang Hoàn thành."
                : $"Đã hoàn thành buổi tập {item.ScheduleCode}. Hợp đồng {item.ContractCode} còn {contract?.RemainingSessions ?? 0} buổi.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể hoàn thành buổi tập: " + ex.Message, success: false);
        }
    }

    private void CancelSchedule()
    {
        var item = SelectedSchedule();
        if (item is null) return;
        if (!item.CanCancel)
        {
            Toast.Show(this, "Chỉ có thể hủy lịch đang ở trạng thái đã xếp lịch.", success: false);
            return;
        }

        var message = $"Hủy lịch {item.ScheduleCode} của {item.MemberName} với HLV {item.TrainerName} lúc {item.TimeRangeText} ngày {item.DateText}?\n" +
                      "Khung giờ này sẽ được giải phóng và buổi tập vẫn được giữ lại trong hợp đồng.";
        if (!ConfirmDialog.Show(this, "Hủy lịch tập PT", message, "Hủy lịch", danger: true, iconGlyph: "\uE7BA")) return;

        try
        {
            _services.Schedules.CancelSchedule(item.ScheduleId, _currentUser.UserId);
            _lastSelectedId = item.ScheduleId;
            RefreshData();
            RestoreSelection(item.ScheduleId);
            Toast.Show(this, $"Đã hủy lịch {item.ScheduleCode}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể hủy lịch: " + ex.Message, success: false);
        }
    }
}
