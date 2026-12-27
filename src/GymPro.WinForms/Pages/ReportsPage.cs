using GymPro.Business.Export;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang báo cáo: KPI theo kỳ, doanh thu theo tháng/gói, khung giờ điểm danh, top HLV, xuất CSV.</summary>
public sealed class ReportsPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly AppComboBox _cboPreset = new();
    private readonly DateInput _dtpFrom = new();
    private readonly DateInput _dtpTo = new();
    private readonly AppButton _btnApply = new();
    private readonly AppButton _btnExport = new();
    private readonly Label _lblStatus = new();

    private readonly StatCard _cardRevenue = new();
    private readonly StatCard _cardMembers = new();
    private readonly StatCard _cardCheckIns = new();
    private readonly StatCard _cardPt = new();

    private readonly BarChartControl _revenueChart = new();
    private readonly DonutChartControl _packageDonut = new();
    private readonly LineChartControl _renewalChart = new();
    private readonly DonutChartControl _statusDonut = new();
    private readonly GridSurface _packageGrid = new();
    private readonly GridSurface _trainerGrid = new();

    private ReportData? _currentData;
    private bool _initializing;
    private bool _loading;

    public ReportsPage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        BuildLayout();
        WireEvents();

        _initializing = true;
        _cboPreset.SelectedIndex = 0;
        _initializing = false;
        ApplyPresetDates();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        root.Controls.Add(BuildToolbar(), 0, 0);
        root.Controls.Add(BuildKpiRow(), 0, 2);
        root.Controls.Add(BuildChartsRow(), 0, 4);
        root.Controls.Add(BuildBottomRow(), 0, 6);
        Controls.Add(root);
    }

    private Control BuildToolbar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = AppTheme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        var lblPeriod = new Label
        {
            Text = "Kỳ báo cáo",
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Margin = new Padding(0, 13, 8, 0),
            UseCompatibleTextRendering = false
        };

        _cboPreset.Width = 176;
        _cboPreset.Margin = new Padding(0, 5, 10, 0);
        _cboPreset.Items.AddRange(new object[]
        {
            new ComboItem<string>("thisMonth", "Tháng này"),
            new ComboItem<string>("lastMonth", "Tháng trước"),
            new ComboItem<string>("thisQuarter", "Quý này"),
            new ComboItem<string>("last6", "6 tháng gần nhất"),
            new ComboItem<string>("thisYear", "Năm nay"),
            new ComboItem<string>("custom", "Tùy chọn khoảng ngày")
        });

        var lblFrom = MakeToolbarLabel("Từ");
        _dtpFrom.MinDate = DateTime.Today.AddYears(-5);
        _dtpFrom.MaxDate = DateTime.Today;
        _dtpFrom.Size = new Size(130, 34);
        _dtpFrom.Margin = new Padding(0, 5, 8, 0);
        var lblTo = MakeToolbarLabel("Đến");
        _dtpTo.MinDate = DateTime.Today.AddYears(-5);
        _dtpTo.MaxDate = DateTime.Today;
        _dtpTo.Size = new Size(130, 34);
        _dtpTo.Margin = new Padding(0, 5, 8, 0);

        _btnApply.Text = "Áp dụng";
        _btnApply.Style = AppButtonStyle.Secondary;
        _btnApply.Font = AppTheme.Body(8.8f, FontStyle.Bold);
        _btnApply.Size = new Size(92, 36);
        _btnApply.Margin = new Padding(4, 4, 0, 4);

        left.Controls.Add(lblPeriod);
        left.Controls.Add(_cboPreset);
        left.Controls.Add(lblFrom);
        left.Controls.Add(_dtpFrom);
        left.Controls.Add(lblTo);
        left.Controls.Add(_dtpTo);
        left.Controls.Add(_btnApply);

        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.Font = AppTheme.Body(8.6f);
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.BackColor = AppTheme.Bg;
        _lblStatus.TextAlign = ContentAlignment.MiddleRight;
        _lblStatus.AutoEllipsis = true;
        _lblStatus.Margin = new Padding(8, 0, 12, 0);
        _lblStatus.UseCompatibleTextRendering = false;

        _btnExport.Text = "Xuất báo cáo";
        _btnExport.IconGlyph = "\uE896";
        _btnExport.Style = AppButtonStyle.Secondary;
        _btnExport.Size = new Size(142, 38);
        _btnExport.Margin = new Padding(0, 3, 0, 3);

        bar.Controls.Add(left, 0, 0);
        bar.Controls.Add(_lblStatus, 1, 0);
        bar.Controls.Add(_btnExport, 2, 0);
        return bar;
    }

    private static Label MakeToolbarLabel(string text) => new()
    {
        Text = text,
        Font = AppTheme.Body(8.8f, FontStyle.Bold),
        ForeColor = AppTheme.TextSecondary,
        BackColor = AppTheme.Bg,
        AutoSize = true,
        Margin = new Padding(0, 13, 6, 0),
        UseCompatibleTextRendering = false
    };

    private Control BuildKpiRow()
    {
        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 4, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        for (var i = 0; i < 4; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kpi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _cardRevenue.Margin = new Padding(0, 0, 14, 0);
        _cardMembers.Margin = new Padding(0, 0, 14, 0);
        _cardCheckIns.Margin = new Padding(0, 0, 14, 0);
        _cardPt.Margin = new Padding(0);
        kpi.Controls.Add(_cardRevenue, 0, 0);
        kpi.Controls.Add(_cardMembers, 1, 0);
        kpi.Controls.Add(_cardCheckIns, 2, 0);
        kpi.Controls.Add(_cardPt, 3, 0);
        return kpi;
    }

    private Control BuildChartsRow()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Doanh thu theo tháng
        var revCard = Ui.Card(new Padding(16, 12, 16, 8));
        revCard.Margin = new Padding(0, 0, 14, 0);
        _revenueChart.Dock = DockStyle.Fill;
        _revenueChart.BackColor = AppTheme.Card;
        _revenueChart.ValueFormatter = StatusText.MoneyShort;
        revCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Doanh thu theo tháng", "Gói tập & huấn luyện cá nhân"), _revenueChart));

        // Doanh thu theo gói
        var pkgCard = Ui.Card(new Padding(16, 12, 16, 8));
        pkgCard.Margin = new Padding(0, 0, 14, 0);
        _packageDonut.Dock = DockStyle.Fill;
        _packageDonut.BackColor = AppTheme.Card;
        pkgCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Doanh thu gói tập", "Tỷ trọng theo từng gói trong kỳ"), _packageDonut));

        // Tỷ lệ tái đăng ký theo tháng
        var renewalCard = Ui.Card(new Padding(16, 12, 16, 8));
        renewalCard.Margin = new Padding(0);
        _renewalChart.Dock = DockStyle.Fill;
        _renewalChart.BackColor = AppTheme.Card;
        _renewalChart.SeriesColor = AppTheme.Accent;
        renewalCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Tỷ lệ tái đăng ký theo tháng", "Gói mới bắt đầu trong khoảng ±30 ngày quanh ngày gói cũ kết thúc"), _renewalChart));

        row.Controls.Add(revCard, 0, 0);
        row.Controls.Add(pkgCard, 1, 0);
        row.Controls.Add(renewalCard, 2, 0);
        return row;
    }

    private Control BuildBottomRow()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var pkgGridCard = Ui.Card(new Padding(16, 12, 16, 12));
        pkgGridCard.Margin = new Padding(0, 0, 14, 0);
        Ui.StyleGrid(_packageGrid.Grid);
        _packageGrid.Grid.Columns.AddRange(
            Ui.Col("PackageCode", "Mã gói", 82),
            Ui.Col("PackageName", "Tên gói", 100, fill: true),
            Ui.Col("SoldText", "SL", 42, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("RevenueText", "Doanh thu", 112, align: DataGridViewContentAlignment.MiddleRight)
        );
        pkgGridCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Doanh thu theo gói tập", "Số lượt bán và doanh thu ghi nhận trong kỳ"), _packageGrid));

        var trainerCard = Ui.Card(new Padding(16, 12, 16, 12));
        trainerCard.Margin = new Padding(0, 0, 14, 0);
        Ui.StyleGrid(_trainerGrid.Grid);
        _trainerGrid.Grid.Columns.AddRange(
            Ui.Col("FullName", "Huấn luyện viên", 130, fill: true),
            Ui.Col("SessionsText", "Số buổi", 78, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("HoursText", "Số giờ", 70, align: DataGridViewContentAlignment.MiddleRight)
        );
        trainerCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Top huấn luyện viên", "Xếp theo số buổi tập đã hoàn thành"), _trainerGrid));

        var statusCard = Ui.Card(new Padding(16, 12, 16, 8));
        statusCard.Margin = new Padding(0);
        _statusDonut.Dock = DockStyle.Fill;
        _statusDonut.BackColor = AppTheme.Card;
        statusCard.Controls.Add(Ui.CardBody(Ui.CardHeader("Trạng thái hội viên", "Toàn bộ hồ sơ hiện có"), _statusDonut));

        row.Controls.Add(pkgGridCard, 0, 0);
        row.Controls.Add(trainerCard, 1, 0);
        row.Controls.Add(statusCard, 2, 0);
        return row;
    }

    private void WireEvents()
    {
        _cboPreset.SelectedIndexChanged += (_, _) =>
        {
            if (_initializing) return;
            ApplyPresetDates();
            if (CurrentPreset() != "custom") RefreshData();
        };
        _dtpFrom.ValueChanged += (_, _) =>
        {
            if (_dtpFrom.Value.Date > _dtpTo.Value.Date)
            {
                _loading = true;
                _dtpTo.Value = _dtpFrom.Value;
                _loading = false;
            }
        };
        _dtpTo.ValueChanged += (_, _) =>
        {
            if (_dtpTo.Value.Date < _dtpFrom.Value.Date)
            {
                _loading = true;
                _dtpFrom.Value = _dtpTo.Value;
                _loading = false;
            }
        };
        _btnApply.Click += (_, _) => RefreshData();
        _btnExport.Click += (_, _) => ExportReport();
    }

    private string CurrentPreset() => (_cboPreset.SelectedItem as ComboItem<string>)?.Value ?? "thisMonth";

    private void ApplyPresetDates()
    {
        var preset = CurrentPreset();
        var today = DateTime.Today;
        DateTime from;
        DateTime to;

        switch (preset)
        {
            case "lastMonth":
                var firstThisMonth = new DateTime(today.Year, today.Month, 1);
                from = firstThisMonth.AddMonths(-1);
                to = firstThisMonth.AddDays(-1);
                break;
            case "thisQuarter":
                var quarterStartMonth = ((today.Month - 1) / 3) * 3 + 1;
                from = new DateTime(today.Year, quarterStartMonth, 1);
                to = today;
                break;
            case "last6":
                from = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
                to = today;
                break;
            case "thisYear":
                from = new DateTime(today.Year, 1, 1);
                to = today;
                break;
            case "custom":
                _dtpFrom.Enabled = true;
                _dtpTo.Enabled = true;
                _btnApply.Enabled = true;
                return;
            default: // thisMonth
                from = new DateTime(today.Year, today.Month, 1);
                to = today;
                break;
        }

        _loading = true;
        if (from < _dtpFrom.MinDate) from = _dtpFrom.MinDate;
        if (to > _dtpTo.MaxDate) to = _dtpTo.MaxDate;
        _dtpFrom.Value = from;
        _dtpTo.Value = to;
        _dtpFrom.Enabled = false;
        _dtpTo.Enabled = false;
        _btnApply.Enabled = false;
        _loading = false;
    }

    public void RefreshData()
    {
        if (IsDisposed || _loading) return;
        if (CurrentPreset() != "custom") ApplyPresetDates();

        try
        {
            var data = _services.Reports.BuildReport(_dtpFrom.Value.Date, _dtpTo.Value.Date, _currentUser.UserId);
            _currentData = data;
            Render(data);
            _lblStatus.ForeColor = AppTheme.TextMuted;
            _lblStatus.Text = $"Cập nhật lúc {DateTime.Now:HH:mm}  •  {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}";
        }
        catch (BusinessException ex)
        {
            _lblStatus.ForeColor = Color.FromArgb(252, 165, 165);
            _lblStatus.Text = ex.Message;
            Toast.Show(this, ex.Message, success: false);
        }
        catch (Exception ex)
        {
            _lblStatus.ForeColor = Color.FromArgb(252, 165, 165);
            _lblStatus.Text = "Không thể tải báo cáo";
            Toast.Show(this, "Không thể tải báo cáo: " + ex.Message, success: false);
        }
    }

    private void Render(ReportData data)
    {
        var s = data.Summary;
        _cardRevenue.SetData("Tổng doanh thu", StatusText.MoneyShort(s.TotalRevenue),
            $"Gói {StatusText.MoneyShort(s.MembershipRevenue)} • PT {StatusText.MoneyShort(s.PtRevenue)}",
            "\uE8C7", AppTheme.Primary);
        _cardMembers.SetData("Hội viên mới", s.NewMembers.ToString("N0"),
            "Hồ sơ mới trong kỳ", "\uE716", AppTheme.Accent);
        _cardCheckIns.SetData("Lượt điểm danh", s.CheckIns.ToString("N0"),
            $"Thời lượng trung bình: {s.AvgDurationText}", "\uE823", AppTheme.Info);
        _cardPt.SetData("Buổi tập PT", s.PtSessions.ToString("N0"),
            "Buổi tập cá nhân hoàn thành", "\uE735", AppTheme.Purple);

        _revenueChart.SetData(
            data.Monthly.Select(m => m.MonthLabel).ToList(),
            data.Monthly.Select(m => m.MembershipRevenue).ToList(),
            data.Monthly.Select(m => m.PtRevenue).ToList(),
            "Gói tập", "Huấn luyện PT");

        var palette = new[] { AppTheme.Primary, AppTheme.Accent, AppTheme.Info, AppTheme.Purple, AppTheme.Warning };
        var packageTotal = data.RevenueByPackage.Sum(p => p.Revenue);
        _packageDonut.SetData(
            data.RevenueByPackage.Select((p, i) => new DonutSegment { Label = p.PackageName, Value = p.Revenue, Color = palette[i % palette.Length] }),
            "doanh thu gói", StatusText.MoneyShort(packageTotal));

        _renewalChart.SetData(
            data.RenewalRates.Select(r => r.MonthLabel).ToList(),
            data.RenewalRates.Select(r => r.RenewalRate).ToList(),
            "Tỷ lệ tái đăng ký",
            data.RenewalRates.Select(r => r.DueMembers == 0
                ? $"{r.MonthLabel}/{r.RenewalYear}: không có hồ sơ gói đến hạn"
                : r.TooltipText).ToList());

        _packageGrid.Bind(data.RevenueByPackage, "Chưa có giao dịch gói tập nào trong kỳ báo cáo.");
        _trainerGrid.Bind(data.TopTrainers.Where(t => t.Sessions > 0).ToList(), "Chưa có buổi tập PT nào trong kỳ báo cáo.");

        var statusColors = new Dictionary<string, Color>
        {
            ["Active"] = AppTheme.Accent,
            ["Locked"] = AppTheme.Warning,
            ["Inactive"] = Color.FromArgb(100, 116, 139)
        };
        var statusTotal = data.MemberStatus.Sum(x => x.Count);
        _statusDonut.SetData(
            data.MemberStatus.Select(x => new DonutSegment
            {
                Label = x.StatusLabel,
                Value = x.Count,
                Color = statusColors.TryGetValue(x.Status, out var c) ? c : AppTheme.Info
            }),
            "hội viên", statusTotal.ToString("N0"));
    }

    private void ExportReport()
    {
        if (_currentData is null)
        {
            Toast.Show(this, "Chưa có dữ liệu báo cáo để xuất.", success: false);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Xuất báo cáo GymPro",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx|Tệp CSV (UTF-8)|*.csv",
            FilterIndex = 1,
            FileName = $"BaoCao_GymPro_{_currentData.FromDate:yyyyMMdd}_{_currentData.ToDate:yyyyMMdd}.xlsx",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Cursor = Cursors.WaitCursor;
            var isCsv = dialog.FilterIndex == 2 || string.Equals(Path.GetExtension(dialog.FileName), ".csv", StringComparison.OrdinalIgnoreCase);
            if (isCsv)
                CsvExporter.Export(dialog.FileName, _currentData);
            else
                ExcelReportExporter.Export(dialog.FileName, _currentData);

            _lblStatus.ForeColor = AppTheme.Accent;
            _lblStatus.Text = $"Đã xuất: {Path.GetFileName(dialog.FileName)}";
            Toast.Show(this, isCsv ? "Đã xuất báo cáo CSV thành công." : "Đã xuất báo cáo Excel (.xlsx) thành công.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể xuất báo cáo: " + ex.Message, success: false);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
