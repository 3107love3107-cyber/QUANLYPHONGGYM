using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang quản lý gói tập: thống kê hiệu quả kinh doanh, thêm/sửa, bật/tắt bán.</summary>
public sealed class PackagesPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly StatCard _cardActive = new();
    private readonly StatCard _cardSold = new();
    private readonly StatCard _cardRevenue = new();
    private readonly InputBox _txtSearch = new();
    private readonly AppComboBox _cboFilter = new();
    private readonly Label _lblCount = new();
    private readonly AppButton _btnToggle = new();
    private readonly AppButton _btnEdit = new();
    private readonly AppButton _btnNew = new();
    private readonly GridSurface _grid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 280 };
    private DataGridViewTextBoxColumn _colStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;

    public PackagesPage(AppServices services, User currentUser)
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

    private bool CanManagePackages => _currentUser.Can(Permissions.ManagePackages);

    private void ApplyPermissions()
    {
        if (CanManagePackages) return;
        _btnNew.Enabled = false;
        _btnEdit.Enabled = false;
        _btnToggle.Enabled = false;
        var tip = new ToolTip();
        const string message = "Chỉ quản trị viên được thêm, sửa hoặc ngừng bán gói tập.";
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

        // KPI
        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        for (var i = 0; i < 3; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        kpi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _cardActive.Margin = new Padding(0, 0, 14, 0);
        _cardSold.Margin = new Padding(0, 0, 14, 0);
        _cardRevenue.Margin = new Padding(0);
        kpi.Controls.Add(_cardActive, 0, 0);
        kpi.Controls.Add(_cardSold, 1, 0);
        kpi.Controls.Add(_cardRevenue, 2, 0);

        // Toolbar
        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 5, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 262));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtSearch.PlaceholderText = "Tìm theo mã hoặc tên gói...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _cboFilter.Dock = DockStyle.Fill;
        _cboFilter.Margin = new Padding(0, 3, 0, 3);
        _cboFilter.Items.AddRange(new object[]
        {
            new ComboItem<string>(string.Empty, "Tất cả gói tập"),
            new ComboItem<string>("1", "Đang kinh doanh"),
            new ComboItem<string>("0", "Ngừng kinh doanh")
        });
        _cboFilter.SelectedIndex = 0;

        _lblCount.Dock = DockStyle.Fill;
        _lblCount.Font = AppTheme.Body(8.8f);
        _lblCount.ForeColor = AppTheme.TextMuted;
        _lblCount.BackColor = AppTheme.Bg;
        _lblCount.TextAlign = ContentAlignment.MiddleRight;
        _lblCount.Margin = new Padding(0, 0, 12, 0);
        _lblCount.UseCompatibleTextRendering = false;

        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = AppTheme.Bg, Margin = new Padding(0) };

        _btnToggle.Text = "Ngừng bán";
        _btnToggle.IconGlyph = "\uE7B8";
        _btnToggle.Style = AppButtonStyle.Secondary;
        _btnToggle.Size = new Size(116, 40);
        _btnToggle.Margin = new Padding(0, 2, 8, 2);

        _btnEdit.Text = "Sửa";
        _btnEdit.IconGlyph = "\uE70F";
        _btnEdit.Style = AppButtonStyle.Secondary;
        _btnEdit.Size = new Size(80, 40);
        _btnEdit.Margin = new Padding(0, 2, 8, 2);

        _btnNew.Text = "Gói tập mới";
        _btnNew.IconGlyph = "\uE710";
        _btnNew.Style = AppButtonStyle.Primary;
        _btnNew.Size = new Size(150, 40);
        _btnNew.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnToggle);
        buttons.Controls.Add(_btnEdit);
        buttons.Controls.Add(_btnNew);

        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboFilter, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        // Grid
        var card = Ui.Card(new Padding(18, 10, 18, 12));
        var header = Ui.CardHeader("Danh mục gói tập", "Hiệu quả kinh doanh và số hội viên đang theo học từng gói");
        Ui.StyleGrid(_grid.Grid);
        _colStatus = Ui.Col("StatusText", "Trạng thái", 132);
        _grid.Grid.Columns.AddRange(
            Ui.Col("PackageCode", "Mã gói", 88),
            Ui.Col("PackageName", "Tên gói", 200, fill: true),
            Ui.Col("DurationText", "Thời hạn", 90),
            Ui.Col("PriceText", "Giá bán", 108, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("ActiveSubscribers", "Đang tập", 84, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("ValidSold", "Đã bán", 78, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("RevenueText", "Doanh thu", 120, align: DataGridViewContentAlignment.MiddleRight),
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
        _cboFilter.SelectedIndexChanged += (_, _) => { if (!_loading) RefreshData(); };

        _btnNew.Click += (_, _) => AddPackage();
        _btnEdit.Click += (_, _) => EditPackage();
        _btnToggle.Click += (_, _) => ToggleActive();

        _grid.Grid.SelectionChanged += (_, _) =>
        {
            if (_grid.Grid.CurrentRow?.DataBoundItem is PackagePerformance p) _lastSelectedId = p.PackageId;
            UpdateButtons();
        };
        _grid.Grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditPackage(); };
        _grid.Grid.CellPainting += Grid_CellPainting;
        _grid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _grid.Grid.Cursor = Cursors.Hand; };
        _grid.Grid.CellMouseLeave += (_, _) => _grid.Grid.Cursor = Cursors.Default;
    }

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colStatus.Index) return;
        if (_grid.Grid.Rows[e.RowIndex].DataBoundItem is not PackagePerformance item) return;
        Ui.PaintBadge(e, item.StatusText, item.IsActive ? BadgeKind.Success : BadgeKind.Neutral);
    }

    private PackagePerformance? SelectedPackage() => _grid.Grid.CurrentRow?.DataBoundItem as PackagePerformance;

    private void UpdateButtons()
    {
        var item = SelectedPackage();
        _btnEdit.Enabled = CanManagePackages && item is not null;
        _btnToggle.Enabled = CanManagePackages && item is not null;
        if (item is null) return;
        _btnToggle.Text = item.IsActive ? "Ngừng bán" : "Bật bán";
        _btnToggle.Width = item.IsActive ? 116 : 100;
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var all = _services.Packages.Search(string.Empty, null);
            var activeCount = all.Count(p => p.IsActive);
            var totalSold = all.Sum(p => p.ValidSold);
            var totalRevenue = all.Sum(p => p.TotalRevenue);
            var avg = totalSold > 0 ? totalRevenue / totalSold : 0;

            _cardActive.SetData("Gói đang kinh doanh", activeCount.ToString("N0"),
                $"{all.Count} gói trong danh mục • {all.Count - activeCount} ngừng bán", "\uE7B8", AppTheme.Primary);
            _cardSold.SetData("Lượt gói đã bán", totalSold.ToString("N0"),
                "Không tính giao dịch đã hủy", "\uE719", AppTheme.Info);
            _cardRevenue.SetData("Doanh thu gói tập", StatusText.MoneyShort(totalRevenue),
                totalSold > 0 ? $"Trung bình {StatusText.MoneyShort(avg)} / lượt bán" : "Chưa có doanh thu", "\uE8C7", AppTheme.Accent);

            var keyword = _txtSearch.Text;
            var filterValue = (_cboFilter.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;
            bool? isActive = filterValue switch { "1" => true, "0" => false, _ => null };
            var list = _services.Packages.Search(keyword, isActive);

            _loading = true;
            try
            {
                _grid.Bind(list, string.IsNullOrWhiteSpace(keyword) && isActive is null
                    ? "Chưa có gói tập nào.\nNhấn \"Gói tập mới\" để tạo gói đầu tiên."
                    : "Không tìm thấy gói tập phù hợp với bộ lọc hiện tại.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{list.Count} gói tập";
            RestoreSelection(_lastSelectedId);
            UpdateButtons();
        }
        catch (Exception ex)
        {
            _lblCount.Text = "Lỗi tải dữ liệu";
            Toast.Show(this, "Không thể tải danh sách gói tập: " + ex.Message, success: false);
        }
    }

    private void RestoreSelection(int? packageId)
    {
        if (_grid.Grid.Rows.Count == 0) return;
        var target = 0;
        if (packageId.HasValue)
        {
            for (var i = 0; i < _grid.Grid.Rows.Count; i++)
            {
                if (_grid.Grid.Rows[i].DataBoundItem is PackagePerformance p && p.PackageId == packageId.Value)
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

    private void AddPackage()
    {
        if (!CanManagePackages)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý gói tập.", success: false);
            return;
        }
        try
        {
            using var form = new PackageEditForm(_services, _currentUser, null);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            _lastSelectedId = form.SavedPackageId;
            RefreshData();
            RestoreSelection(form.SavedPackageId);
            Toast.Show(this, "Đã thêm gói tập mới.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể thêm gói tập: " + ex.Message, success: false);
        }
    }

    private void EditPackage()
    {
        if (!CanManagePackages)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý gói tập.", success: false);
            return;
        }
        var item = SelectedPackage();
        if (item is null) return;
        try
        {
            using var form = new PackageEditForm(_services, _currentUser, item.PackageId);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            _lastSelectedId = item.PackageId;
            RefreshData();
            RestoreSelection(item.PackageId);
            Toast.Show(this, $"Đã cập nhật gói {item.PackageName}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể cập nhật gói tập: " + ex.Message, success: false);
        }
    }

    private void ToggleActive()
    {
        if (!CanManagePackages)
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền quản lý gói tập.", success: false);
            return;
        }
        var item = SelectedPackage();
        if (item is null) return;

        var stopping = item.IsActive;
        var message = stopping
            ? $"Ngừng kinh doanh gói {item.PackageName} ({item.PackageCode})?\nGói sẽ không thể đăng ký mới, các gói đã bán cho hội viên vẫn giữ nguyên hiệu lực."
            : $"Bật bán lại gói {item.PackageName} ({item.PackageCode})?\nGói sẽ xuất hiện trong danh sách đăng ký cho hội viên.";
        if (!ConfirmDialog.Show(this, stopping ? "Ngừng kinh doanh gói" : "Bật bán gói tập", message,
                stopping ? "Ngừng bán" : "Bật bán", stopping, "\uE7B8")) return;

        try
        {
            _services.Packages.SetActive(item.PackageId, !stopping, _currentUser.UserId);
            _lastSelectedId = item.PackageId;
            RefreshData();
            RestoreSelection(item.PackageId);
            Toast.Show(this, stopping ? $"Đã ngừng bán gói {item.PackageName}." : $"Đã bật bán lại gói {item.PackageName}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể đổi trạng thái gói: " + ex.Message, success: false);
        }
    }
}
