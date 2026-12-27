using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang cảnh báo hết hạn: danh sách hội viên sắp hết hạn gói, gửi email nhắc và lịch sử gửi.</summary>
public sealed class AlertsPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly StatCard _cardExpiring = new();
    private readonly StatCard _cardWithEmail = new();
    private readonly StatCard _cardReminded = new();
    private readonly StatCard _cardFailed = new();
    private readonly AppComboBox _cboDays = new();
    private readonly InputBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly AppButton _btnConfig = new();
    private readonly AppButton _btnSendSelected = new();
    private readonly AppButton _btnSendAll = new();
    private readonly GridSurface _grid = new();
    private readonly GridSurface _historyGrid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 250 };

    private DataGridViewTextBoxColumn _colExpiry = null!;
    private DataGridViewTextBoxColumn _colHistoryStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;
    private List<MemberOverview> _members = new();

    public AlertsPage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        BuildLayout();
        WireEvents();

        if (!_currentUser.Can(Permissions.ConfigureSystem))
        {
            _btnConfig.Enabled = false;
            var tip = new ToolTip();
            tip.SetToolTip(_btnConfig, "Chỉ quản trị viên được cấu hình email/SMTP.");
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 1,
            RowCount = 7,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

        // KPI
        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 4, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        for (var i = 0; i < 4; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kpi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _cardExpiring.Margin = new Padding(0, 0, 14, 0);
        _cardWithEmail.Margin = new Padding(0, 0, 14, 0);
        _cardReminded.Margin = new Padding(0, 0, 14, 0);
        _cardFailed.Margin = new Padding(0);
        kpi.Controls.Add(_cardExpiring, 0, 0);
        kpi.Controls.Add(_cardWithEmail, 1, 0);
        kpi.Controls.Add(_cardReminded, 2, 0);
        kpi.Controls.Add(_cardFailed, 3, 0);

        // Toolbar
        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 5, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 252));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cboDays.Dock = DockStyle.Fill;
        _cboDays.Margin = new Padding(0, 3, 0, 3);
        _cboDays.Items.AddRange(new object[]
        {
            new ComboItem<int>(3, "Trong 3 ngày tới"),
            new ComboItem<int>(7, "Trong 7 ngày tới"),
            new ComboItem<int>(14, "Trong 14 ngày tới"),
            new ComboItem<int>(30, "Trong 30 ngày tới")
        });
        _cboDays.SelectedIndex = 1;

        _txtSearch.PlaceholderText = "Tìm theo mã, họ tên, email, gói...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _lblCount.Dock = DockStyle.Fill;
        _lblCount.Font = AppTheme.Body(8.8f);
        _lblCount.ForeColor = AppTheme.TextMuted;
        _lblCount.BackColor = AppTheme.Bg;
        _lblCount.TextAlign = ContentAlignment.MiddleRight;
        _lblCount.Margin = new Padding(0, 0, 12, 0);
        _lblCount.UseCompatibleTextRendering = false;

        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = AppTheme.Bg, Margin = new Padding(0) };

        _btnConfig.Text = "Cấu hình email";
        _btnConfig.IconGlyph = "\uE713";
        _btnConfig.Style = AppButtonStyle.Secondary;
        _btnConfig.Size = new Size(148, 40);
        _btnConfig.Margin = new Padding(0, 2, 8, 2);

        _btnSendSelected.Text = "Gửi cho hội viên";
        _btnSendSelected.IconGlyph = "\uE715";
        _btnSendSelected.Style = AppButtonStyle.Success;
        _btnSendSelected.Size = new Size(166, 40);
        _btnSendSelected.Margin = new Padding(0, 2, 8, 2);

        _btnSendAll.Text = "Gửi tất cả";
        _btnSendAll.IconGlyph = "\uE715";
        _btnSendAll.Style = AppButtonStyle.Primary;
        _btnSendAll.Size = new Size(122, 40);
        _btnSendAll.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnConfig);
        buttons.Controls.Add(_btnSendSelected);
        buttons.Controls.Add(_btnSendAll);

        toolbar.Controls.Add(_cboDays, 0, 0);
        toolbar.Controls.Add(_txtSearch, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        // Expiring grid
        var expiringCard = Ui.Card(new Padding(18, 10, 18, 12));
        var expiringHeader = Ui.CardHeader("Hội viên sắp hết hạn gói tập", "Chọn hội viên để gửi email nhắc hoặc gửi tất cả; hội viên thiếu email sẽ được bỏ qua");
        Ui.StyleGrid(_grid.Grid);
        _colExpiry = Ui.Col("ExpiryText", "Thời hạn", 116);
        _grid.Grid.Columns.AddRange(
            Ui.Col("MemberCode", "Mã HV", 96),
            Ui.Col("FullName", "Hội viên", 170, fill: true),
            Ui.Col("PackageName", "Gói tập", 108),
            _colExpiry,
            Ui.Col("EmailDisplay", "Email", 200),
            Ui.Col("Phone", "Điện thoại", 108),
            Ui.Col("LastAlertText", "Nhắc gần nhất", 124)
        );
        _grid.Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        var weights = new[] { 84f, 160f, 102f, 104f, 190f, 104f, 118f };
        for (var i = 0; i < weights.Length && i < _grid.Grid.Columns.Count; i++)
        {
            _grid.Grid.Columns[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            _grid.Grid.Columns[i].FillWeight = weights[i];
        }
        expiringCard.Controls.Add(Ui.CardBody(expiringHeader, _grid));

        // History grid
        var historyCard = Ui.Card(new Padding(18, 10, 18, 12));
        var historyHeader = Ui.CardHeader("Lịch sử gửi email nhắc hạn", "Ghi nhận mỗi lần gửi: đã gửi thật, mô phỏng ra email-outbox hoặc thất bại");
        Ui.StyleGrid(_historyGrid.Grid);
        _colHistoryStatus = Ui.Col("StatusText", "Kết quả", 112);
        _historyGrid.Grid.Columns.AddRange(
            Ui.Col("SentAtText", "Thời gian", 142),
            Ui.Col("MemberName", "Hội viên", 150),
            Ui.Col("EmailTo", "Email nhận", 190),
            Ui.Col("Subject", "Tiêu đề", 220, fill: true),
            _colHistoryStatus
        );
        historyCard.Controls.Add(Ui.CardBody(historyHeader, _historyGrid));

        root.Controls.Add(kpi, 0, 0);
        root.Controls.Add(toolbar, 0, 2);
        root.Controls.Add(expiringCard, 0, 4);
        root.Controls.Add(historyCard, 0, 6);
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
        _cboDays.SelectedIndexChanged += (_, _) => { if (!_loading) RefreshData(); };

        _btnConfig.Click += (_, _) => OpenEmailSettings();
        _btnSendSelected.Click += (_, _) => SendSelected();
        _btnSendAll.Click += (_, _) => SendAll();

        _grid.Grid.SelectionChanged += (_, _) =>
        {
            if (SelectedMember() is { } m) _lastSelectedId = m.MemberId;
            UpdateButtons();
        };
        _grid.Grid.CellPainting += ExpiringGrid_CellPainting;
        _historyGrid.Grid.CellPainting += HistoryGrid_CellPainting;
        _grid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _grid.Grid.Cursor = Cursors.Hand; };
        _grid.Grid.CellMouseLeave += (_, _) => _grid.Grid.Cursor = Cursors.Default;
    }

    private void ExpiringGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colExpiry.Index) return;
        if (_grid.Grid.Rows[e.RowIndex].DataBoundItem is not MemberOverview item) return;
        var kind = item.DaysRemaining is <= 2 ? BadgeKind.Danger : BadgeKind.Warning;
        Ui.PaintBadge(e, item.ExpiryText, kind);
    }

    private void HistoryGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colHistoryStatus.Index) return;
        if (_historyGrid.Grid.Rows[e.RowIndex].DataBoundItem is not EmailLog item) return;
        Ui.PaintBadge(e, item.StatusText, Ui.ForEmailStatus(item.Status));
    }

    private MemberOverview? SelectedMember()
    {
        if (_grid.Grid.SelectedRows.Count > 0)
            return _grid.Grid.SelectedRows[0].DataBoundItem as MemberOverview;
        return _grid.Grid.CurrentRow?.DataBoundItem as MemberOverview;
    }

    private int SelectedDays() => (_cboDays.SelectedItem as ComboItem<int>)?.Value ?? 7;

    private void UpdateButtons()
    {
        var item = SelectedMember();
        _btnSendSelected.Enabled = item is { HasEmail: true };
        _btnSendAll.Enabled = _members.Any(m => m.HasEmail);
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var days = SelectedDays();
            var all = _services.Alerts.GetExpiringSoon(days);
            var latestLogs = _services.Alerts.GetLatestLogsByMembership();

            foreach (var m in all)
            {
                EmailLog? log = null;
                if (m.MembershipId.HasValue) latestLogs.TryGetValue(m.MembershipId.Value, out log);
                m.LastAlertText = log is null
                    ? "Chưa nhắc"
                    : log.Status == "Failed" ? $"Lỗi gửi {log.SentAt:dd/MM}" : $"Đã nhắc {log.SentAt:dd/MM}";
            }

            var withEmail = all.Count(m => m.HasEmail);
            var reminded = all.Count(m => m.MembershipId.HasValue && latestLogs.TryGetValue(m.MembershipId.Value, out var l) && l.Status != "Failed");
            var failed = all.Count(m => m.MembershipId.HasValue && latestLogs.TryGetValue(m.MembershipId.Value, out var l) && l.Status == "Failed");

            _cardExpiring.SetData($"Sắp hết hạn ({days} ngày)", all.Count.ToString("N0"),
                $"Gói kết thúc trong {days} ngày tới", "\uE7BA", AppTheme.Warning,
                all.Count > 0 ? AppTheme.Warning : AppTheme.TextMuted);
            _cardWithEmail.SetData("Có thể gửi email", withEmail.ToString("N0"),
                all.Count - withEmail > 0 ? $"{all.Count - withEmail} hội viên thiếu email" : "Tất cả đều có email", "\uE715", AppTheme.Info);
            _cardReminded.SetData("Đã nhắc gần đây", reminded.ToString("N0"),
                "Đã gửi hoặc mô phỏng", "\uE73E", AppTheme.Accent);
            _cardFailed.SetData("Gửi thất bại", failed.ToString("N0"),
                failed > 0 ? "Cần kiểm tra cấu hình và gửi lại" : "Không có lỗi gửi email", "\uE783", AppTheme.Danger,
                failed > 0 ? AppTheme.Danger : AppTheme.TextMuted);

            var keyword = _txtSearch.Text.Trim();
            _members = keyword.Length == 0
                ? all
                : all.Where(m => Contains(m.MemberCode, keyword) || Contains(m.FullName, keyword) || Contains(m.Email ?? string.Empty, keyword)
                                 || Contains(m.Phone, keyword) || Contains(m.PackageName ?? string.Empty, keyword)).ToList();

            _loading = true;
            try
            {
                _grid.Bind(_members, all.Count == 0
                    ? $"Tuyệt vời! Không có hội viên nào sắp hết hạn gói trong {days} ngày tới."
                    : "Không tìm thấy hội viên phù hợp với từ khóa tìm kiếm.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{_members.Count} hội viên";
            RestoreSelection(_lastSelectedId);
            UpdateButtons();

            var logs = _services.Alerts.GetRecentLogs(40);
            _historyGrid.Bind(logs, "Chưa có email nhắc hạn nào được gửi.\nChọn hội viên và nhấn \"Gửi cho hội viên\" hoặc \"Gửi tất cả\".");
        }
        catch (Exception ex)
        {
            _lblCount.Text = "Lỗi tải dữ liệu";
            Toast.Show(this, "Không thể tải danh sách cảnh báo: " + ex.Message, success: false);
        }
    }

    private static bool Contains(string? source, string keyword) =>
        !string.IsNullOrEmpty(source) && source.Contains(keyword, StringComparison.CurrentCultureIgnoreCase);

    private void RestoreSelection(int? memberId)
    {
        if (_grid.Grid.Rows.Count == 0) return;
        var target = 0;
        if (memberId.HasValue)
        {
            for (var i = 0; i < _grid.Grid.Rows.Count; i++)
            {
                if (_grid.Grid.Rows[i].DataBoundItem is MemberOverview m && m.MemberId == memberId.Value)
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

    private void OpenEmailSettings()
    {
        if (!_currentUser.Can(Permissions.ConfigureSystem))
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền cấu hình hệ thống.", success: false);
            return;
        }
        try
        {
            using var form = new EmailSettingsForm(_services, _currentUser);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            Toast.Show(this, _services.Smtp.SimulationMode
                ? "Đã lưu cấu hình email (đang ở chế độ mô phỏng)."
                : $"Đã lưu cấu hình SMTP tới {_services.Smtp.Host}.");
            RefreshData();
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể mở cấu hình email: " + ex.Message, success: false);
        }
    }

    private void SendSelected()
    {
        var item = SelectedMember();
        if (item is null) return;
        if (!item.HasEmail)
        {
            Toast.Show(this, "Hội viên này chưa có địa chỉ email. Hãy cập nhật email trong hồ sơ hội viên.", success: false);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var result = _services.Alerts.SendReminder(item, _currentUser.UserId);
            RefreshData();
            if (result.Success)
                Toast.Show(this, result.Status == "Simulated"
                    ? $"Đã tạo email nhắc cho {item.FullName} ở chế độ mô phỏng ({result.Message})."
                    : $"Đã gửi email nhắc tới {item.Email}.");
            else
                Toast.Show(this, $"Gửi email cho {item.FullName} thất bại: {result.Message}", success: false);
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể gửi email: " + ex.Message, success: false);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void SendAll()
    {
        var targets = _members.Where(m => m.HasEmail).ToList();
        if (targets.Count == 0)
        {
            Toast.Show(this, "Không có hội viên nào trong danh sách có địa chỉ email để gửi.", success: false);
            return;
        }

        var modeText = _services.Smtp.SimulationMode || string.IsNullOrWhiteSpace(_services.Smtp.Host)
            ? "Chế độ mô phỏng: email sẽ được lưu thành tệp HTML trong thư mục email-outbox (không gửi ra ngoài)."
            : $"Gửi thật qua máy chủ SMTP {_services.Smtp.Host}:{_services.Smtp.Port} từ địa chỉ {_services.Smtp.FromEmail}.";
        var message = $"Gửi email nhắc gia hạn tới {targets.Count} hội viên sắp hết hạn gói trong {SelectedDays()} ngày tới?\n{modeText}";
        if (!ConfirmDialog.Show(this, "Gửi email nhắc gia hạn", message, "Gửi email", danger: false, iconGlyph: "\uE715")) return;

        try
        {
            Cursor = Cursors.WaitCursor;
            var summary = _services.Alerts.SendReminders(targets, _currentUser.UserId);
            RefreshData();
            if (summary.Failed == 0)
            {
                Toast.Show(this, summary.Simulated > 0 && summary.Sent == 0
                    ? $"Đã tạo {summary.Simulated} email mô phỏng trong email-outbox."
                    : $"Đã gửi {summary.SuccessCount} email nhắc gia hạn.");
            }
            else
            {
                Toast.Show(this, $"Đã gửi {summary.SuccessCount}/{summary.Total} email • {summary.Failed} lỗi • {summary.Skipped} bỏ qua. " +
                                 (summary.Errors.Count > 0 ? "Lỗi đầu tiên: " + summary.Errors[0] : string.Empty), success: false);
            }
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể gửi email hàng loạt: " + ex.Message, success: false);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
