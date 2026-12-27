using GymPro.Business.Dtos;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang Tổng quan: KPI, biểu đồ doanh thu, cơ cấu gói, cảnh báo hết hạn, điểm danh gần đây.</summary>
public sealed class DashboardPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly Action<int> _openMemberDetail;

    private readonly StatCard _cardMembers = new();
    private readonly StatCard _cardRevenue = new();
    private readonly StatCard _cardCheckIns = new();
    private readonly StatCard _cardExpiring = new();
    private readonly BarChartControl _revenueChart = new();
    private readonly DonutChartControl _packageDonut = new();
    private readonly GridSurface _expiringGrid = new();
    private readonly GridSurface _recentGrid = new();
    private DataGridViewTextBoxColumn _colExpiry = null!;
    private DataGridViewTextBoxColumn _colRecentStatus = null!;

    public DashboardPage(AppServices services, User currentUser, Action<int> openMemberDetail)
    {
        _services = services;
        _openMemberDetail = openMemberDetail;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        BuildLayout();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

        root.Controls.Add(BuildKpiStrip(), 0, 0);
        root.Controls.Add(BuildChartsRow(), 0, 2);
        root.Controls.Add(BuildBottomRow(), 0, 4);
        Controls.Add(root);
    }

    private Control BuildKpiStrip()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        for (var i = 0; i < 4; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cardMembers.Margin = new Padding(0, 0, 14, 0);
        _cardRevenue.Margin = new Padding(0, 0, 14, 0);
        _cardCheckIns.Margin = new Padding(0, 0, 14, 0);
        _cardExpiring.Margin = new Padding(0);

        grid.Controls.Add(_cardMembers, 0, 0);
        grid.Controls.Add(_cardRevenue, 1, 0);
        grid.Controls.Add(_cardCheckIns, 2, 0);
        grid.Controls.Add(_cardExpiring, 3, 0);
        return grid;
    }

    private Control BuildChartsRow()
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Card doanh thu
        var revenueCard = Ui.Card(new Padding(18, 14, 18, 10));
        revenueCard.Margin = new Padding(0, 0, 14, 0);
        var revenueHeader = Ui.CardHeader("Doanh thu 6 tháng gần nhất", "Gói tập & huấn luyện cá nhân");
        _revenueChart.Dock = DockStyle.Fill;
        _revenueChart.BackColor = AppTheme.Card;
        _revenueChart.ValueFormatter = StatusText.MoneyShort;
        revenueCard.Controls.Add(Ui.CardBody(revenueHeader, _revenueChart));
        row.Controls.Add(revenueCard, 0, 0);

        // Card cơ cấu gói
        var packageCard = Ui.Card(new Padding(18, 14, 18, 10));
        packageCard.Margin = new Padding(0);
        var packageHeader = Ui.CardHeader("Cơ cấu hội viên theo gói", "Số hội viên đang có gói hiệu lực");
        _packageDonut.Dock = DockStyle.Fill;
        _packageDonut.BackColor = AppTheme.Card;
        packageCard.Controls.Add(Ui.CardBody(packageHeader, _packageDonut));
        row.Controls.Add(packageCard, 1, 0);

        return row;
    }

    private Control BuildBottomRow()
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Hội viên sắp hết hạn
        var expiringCard = Ui.Card(new Padding(18, 12, 18, 12));
        expiringCard.Margin = new Padding(0, 0, 14, 0);
        var expiringHeader = Ui.CardHeader("Hội viên sắp hết hạn gói", "Trong 7 ngày tới — ưu tiên nhắc gia hạn");
        Ui.StyleGrid(_expiringGrid.Grid);
        _colExpiry = Ui.Col("ExpiryText", "Thời hạn", 108);
        _expiringGrid.Grid.Columns.AddRange(
            Ui.Col("MemberCode", "Mã HV", 96),
            Ui.Col("FullName", "Hội viên", 150, fill: true),
            Ui.Col("PackageName", "Gói tập", 100),
            _colExpiry,
            Ui.Col("Phone", "Điện thoại", 108)
        );
        _expiringGrid.Grid.CellPainting += ExpiringGrid_CellPainting;
        _expiringGrid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_expiringGrid.Grid.Rows[e.RowIndex].DataBoundItem is MemberOverview member)
                _openMemberDetail(member.MemberId);
        };
        _expiringGrid.Grid.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex >= 0) _expiringGrid.Grid.Cursor = Cursors.Hand;
        };
        _expiringGrid.Grid.CellMouseLeave += (_, _) => _expiringGrid.Grid.Cursor = Cursors.Default;
        expiringCard.Controls.Add(Ui.CardBody(expiringHeader, _expiringGrid));
        row.Controls.Add(expiringCard, 0, 0);

        // Điểm danh gần đây
        var recentCard = Ui.Card(new Padding(18, 12, 18, 12));
        recentCard.Margin = new Padding(0);
        var recentHeader = Ui.CardHeader("Điểm danh gần đây", "Cập nhật mới nhất tại quầy");
        Ui.StyleGrid(_recentGrid.Grid);
        _colRecentStatus = Ui.Col("OpenStatusText", "Trạng thái", 134);
        _recentGrid.Grid.Columns.AddRange(
            Ui.Col("MemberName", "Hội viên", 130, fill: true),
            Ui.Col("TimeRangeText", "Giờ vào - ra", 114),
            _colRecentStatus
        );
        _recentGrid.Grid.CellPainting += RecentGrid_CellPainting;
        _recentGrid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_recentGrid.Grid.Rows[e.RowIndex].DataBoundItem is AttendanceDetail item)
                _openMemberDetail(item.MemberId);
        };
        recentCard.Controls.Add(Ui.CardBody(recentHeader, _recentGrid));
        row.Controls.Add(recentCard, 1, 0);

        return row;
    }

    private void ExpiringGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colExpiry.Index) return;
        if (_expiringGrid.Grid.Rows[e.RowIndex].DataBoundItem is not MemberOverview item) return;
        var kind = item.DaysRemaining is <= 2 ? BadgeKind.Danger : BadgeKind.Warning;
        Ui.PaintBadge(e, item.ExpiryText, kind);
    }

    private void RecentGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colRecentStatus.Index) return;
        if (_recentGrid.Grid.Rows[e.RowIndex].DataBoundItem is not AttendanceDetail item) return;
        Ui.PaintBadge(e, item.OpenStatusText, Ui.ForAttendance(item.IsOpen));
    }

    public void RefreshData()
    {
        var data = _services.Dashboard.GetDashboard();
        var stats = data.Stats;

        _cardMembers.SetData(
            "Hội viên đang hoạt động",
            stats.ActiveMembers.ToString("N0"),
            $"{stats.TotalMembers} hội viên • +{stats.NewMembersThisMonth} mới tháng này",
            "\uE716", AppTheme.Accent, AppTheme.TextMuted);

        _cardRevenue.SetData(
            "Doanh thu tháng này",
            StatusText.MoneyShort(stats.RevenueThisMonth),
            stats.RevenueChangeText,
            "\uE8C7", AppTheme.Primary,
            stats.RevenueThisMonth >= stats.RevenueLastMonth ? AppTheme.Accent : AppTheme.Danger);

        _cardCheckIns.SetData(
            "Lượt điểm danh hôm nay",
            stats.CheckInsToday.ToString("N0"),
            $"{stats.OpenCheckIns} hội viên đang trong phòng",
            "\uE823", AppTheme.Info, AppTheme.TextMuted);

        _cardExpiring.SetData(
            "Sắp hết hạn trong 7 ngày",
            stats.ExpiringSoonCount.ToString("N0"),
            stats.ExpiringSoonCount > 0 ? "Cần nhắc gia hạn gói" : "Không có gói nào sắp hết hạn",
            "\uE787", AppTheme.Warning,
            stats.ExpiringSoonCount > 0 ? AppTheme.Warning : AppTheme.TextMuted);

        var labels = data.RevenueByMonth.Select(m => m.MonthLabel).ToList();
        var membership = data.RevenueByMonth.Select(m => m.MembershipRevenue).ToList();
        var pt = data.RevenueByMonth.Select(m => m.PtRevenue).ToList();
        _revenueChart.SetData(labels, membership, pt, "Gói tập", "Huấn luyện PT");

        var palette = new[] { AppTheme.Primary, AppTheme.Accent, AppTheme.Info, AppTheme.Purple, AppTheme.Warning };
        var segments = data.Packages
            .Where(p => p.ActiveSubscribers > 0)
            .Select((p, i) => new DonutSegment { Label = p.PackageName, Value = p.ActiveSubscribers, Color = palette[i % palette.Length] })
            .ToList();
        _packageDonut.SetData(segments, "hội viên");

        _expiringGrid.Bind(data.ExpiringSoon,
            "Tuyệt vời! Không có hội viên nào sắp hết hạn gói trong 7 ngày tới.\nNhấp đúp vào một dòng để xem chi tiết hội viên.");
        _recentGrid.Bind(data.RecentCheckIns,
            "Chưa có lượt điểm danh nào.\nHãy mở trang Điểm danh để check-in hội viên.");
    }
}
