using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang quản lý hội viên: tìm kiếm, lọc trạng thái, thêm/sửa, gia hạn, khóa/mở khóa.</summary>
public sealed class MembersPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly InputBox _txtSearch = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly AppButton _btnNew = new();
    private readonly AppButton _btnUpgrade = new();
    private readonly AppButton _btnRenew = new();
    private readonly AppButton _btnEdit = new();
    private readonly AppButton _btnToggle = new();
    private readonly Label _lblCount = new();
    private readonly GridSurface _grid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 280 };

    private DataGridViewTextBoxColumn _colMembershipStatus = null!;
    private DataGridViewTextBoxColumn _colMemberStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;

    public MembersPage(AppServices services, User currentUser)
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
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Toolbar
        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtSearch.PlaceholderText = "Tìm theo mã, họ tên, SĐT...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _cboStatus.Dock = DockStyle.Fill;
        _cboStatus.Margin = new Padding(0, 3, 0, 3);
        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>(string.Empty, "Tất cả trạng thái"),
            new ComboItem<string>("Active", "Đang hoạt động"),
            new ComboItem<string>("Locked", "Tạm khóa"),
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

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = AppTheme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        _btnUpgrade.Text = "Nâng cấp";
        _btnUpgrade.IconGlyph = "\uE7B8";
        _btnUpgrade.Style = AppButtonStyle.Secondary;
        _btnUpgrade.Size = new Size(104, 40);
        _btnUpgrade.Margin = new Padding(0, 2, 8, 2);

        _btnRenew.Text = "Gia hạn";
        _btnRenew.IconGlyph = "\uE710";
        _btnRenew.Style = AppButtonStyle.Secondary;
        _btnRenew.Size = new Size(96, 40);
        _btnRenew.Margin = new Padding(0, 2, 8, 2);

        _btnEdit.Text = "Sửa";
        _btnEdit.IconGlyph = "\uE70F";
        _btnEdit.Style = AppButtonStyle.Secondary;
        _btnEdit.Size = new Size(76, 40);
        _btnEdit.Margin = new Padding(0, 2, 8, 2);

        _btnToggle.Text = "Tạm khóa";
        _btnToggle.IconGlyph = "\uE72E";
        _btnToggle.Style = AppButtonStyle.Secondary;
        _btnToggle.Size = new Size(114, 40);
        _btnToggle.Margin = new Padding(0, 2, 8, 2);

        _btnNew.Text = "Hội viên mới";
        _btnNew.IconGlyph = "\uE710";
        _btnNew.Style = AppButtonStyle.Primary;
        _btnNew.Size = new Size(138, 40);
        _btnNew.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnUpgrade);
        buttons.Controls.Add(_btnRenew);
        buttons.Controls.Add(_btnEdit);
        buttons.Controls.Add(_btnToggle);
        buttons.Controls.Add(_btnNew);

        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboStatus, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        // Grid card
        var card = Ui.Card(new Padding(18, 10, 18, 12));
        var header = Ui.CardHeader("Danh sách hội viên", "Nhấp đúp vào một dòng để mở hồ sơ chi tiết");

        Ui.StyleGrid(_grid.Grid);
        _colMembershipStatus = Ui.Col("MembershipStatusText", "Hiệu lực gói", 124);
        _colMemberStatus = Ui.Col("MemberStatusText", "Trạng thái", 126);
        _grid.Grid.Columns.AddRange(
            Ui.Col("MemberCode", "Mã HV", 94),
            Ui.Col("FullName", "Họ và tên", 200, fill: true),
            Ui.Col("Phone", "Điện thoại", 114),
            Ui.Col("PackageDisplay", "Gói tập", 120),
            _colMembershipStatus,
            Ui.Col("ExpiryText", "Thời hạn", 164),
            _colMemberStatus
        );
        card.Controls.Add(Ui.CardBody(header, _grid));

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(card, 0, 2);
        Controls.Add(root);
    }

    private void WireEvents()
    {
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            RefreshData();
        };
        _txtSearch.TextChanged += (_, _) =>
        {
            if (_loading) return;
            _searchTimer.Stop();
            _searchTimer.Start();
        };
        _cboStatus.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading) RefreshData();
        };

        _btnNew.Click += (_, _) => AddMember();
        _btnEdit.Click += (_, _) => EditMember();
        _btnRenew.Click += (_, _) => RenewMembership();
        _btnUpgrade.Click += (_, _) => UpgradeMembership();
        _btnToggle.Click += (_, _) => ToggleLock();

        _grid.Grid.SelectionChanged += (_, _) =>
        {
            if (_grid.Grid.CurrentRow?.DataBoundItem is MemberOverview item) _lastSelectedId = item.MemberId;
            UpdateActionButtons();
        };
        _grid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) OpenDetail();
        };
        _grid.Grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                OpenDetail();
            }
        };
        _grid.Grid.CellPainting += Grid_CellPainting;
        _grid.Grid.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex >= 0) _grid.Grid.Cursor = Cursors.Hand;
        };
        _grid.Grid.CellMouseLeave += (_, _) => _grid.Grid.Cursor = Cursors.Default;
    }

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Grid.Rows[e.RowIndex].DataBoundItem is not MemberOverview item) return;

        if (e.ColumnIndex == _colMembershipStatus.Index)
        {
            var kind = Ui.ForMembershipStatus(item.MembershipStatus);
            Ui.PaintBadge(e, item.MembershipStatusText, kind);
        }
        else if (e.ColumnIndex == _colMemberStatus.Index)
        {
            Ui.PaintBadge(e, item.MemberStatusText, Ui.ForMemberStatus(item.MemberStatus));
        }
    }

    private MemberOverview? SelectedMember() => _grid.Grid.CurrentRow?.DataBoundItem as MemberOverview;

    private void UpdateActionButtons()
    {
        var item = SelectedMember();
        var has = item is not null;
        _btnEdit.Enabled = has;
        _btnRenew.Enabled = has;
        _btnUpgrade.Enabled = has;
        _btnToggle.Enabled = has;

        if (item is not null)
        {
            if (item.MemberStatus == "Active")
            {
                _btnToggle.Text = "Tạm khóa";
                _btnToggle.IconGlyph = "\uE72E";
                _btnToggle.Width = 114;
            }
            else
            {
                _btnToggle.Text = "Kích hoạt";
                _btnToggle.IconGlyph = "\uE73E";
                _btnToggle.Width = 110;
            }
        }
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var keyword = _txtSearch.Text;
            var status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;
            var list = _services.Members.Search(keyword, status);

            _loading = true;
            try
            {
                _grid.Bind(list, string.IsNullOrWhiteSpace(keyword) && string.IsNullOrEmpty(status)
                    ? "Chưa có hội viên nào.\nNhấn \"Hội viên mới\" để thêm hội viên đầu tiên."
                    : "Không tìm thấy hội viên phù hợp.\nHãy thử từ khóa khác hoặc bỏ bộ lọc trạng thái.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{list.Count} hội viên";
            RestoreSelection(_lastSelectedId);
            UpdateActionButtons();
        }
        catch (Exception ex)
        {
            ShowLoadError(ex);
        }
    }

    private void RestoreSelection(int? memberId)
    {
        if (_grid.Grid.Rows.Count == 0) return;

        var targetIndex = 0;
        if (memberId.HasValue)
        {
            for (var i = 0; i < _grid.Grid.Rows.Count; i++)
            {
                if (_grid.Grid.Rows[i].DataBoundItem is MemberOverview m && m.MemberId == memberId.Value)
                {
                    targetIndex = i;
                    break;
                }
            }
        }
        _grid.Grid.ClearSelection();
        _grid.Grid.Rows[targetIndex].Selected = true;
        _grid.Grid.CurrentCell = _grid.Grid.Rows[targetIndex].Cells[0];
    }

    public void SelectMember(int memberId)
    {
        _lastSelectedId = memberId;
        var found = false;
        for (var i = 0; i < _grid.Grid.Rows.Count; i++)
        {
            if (_grid.Grid.Rows[i].DataBoundItem is MemberOverview m && m.MemberId == memberId)
            {
                found = true;
                break;
            }
        }

        if (!found)
        {
            _loading = true;
            _txtSearch.Text = string.Empty;
            _cboStatus.SelectedIndex = 0;
            _loading = false;
            RefreshData();
        }

        RestoreSelection(memberId);
        UpdateActionButtons();
    }

    public void RefreshAndSelect(int memberId)
    {
        _lastSelectedId = memberId;
        RefreshData();
        SelectMember(memberId);
    }

    private void AddMember()
    {
        try
        {
            using var form = new MemberEditForm(_services, _currentUser, null);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            RefreshAndSelect(form.SavedMemberId);
            var created = _services.Members.GetOverview(form.SavedMemberId);
            Toast.Show(this, $"Đã thêm hội viên {created?.FullName} ({created?.MemberCode}).");
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void EditMember()
    {
        var item = SelectedMember();
        if (item is null) return;
        try
        {
            using var form = new MemberEditForm(_services, _currentUser, item.MemberId);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            RefreshAndSelect(item.MemberId);
            Toast.Show(this, $"Đã cập nhật hội viên {item.FullName}.");
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void RenewMembership()
    {
        var item = SelectedMember();
        if (item is null) return;
        try
        {
            using var form = new RegisterMembershipForm(_services, _currentUser, item.MemberId);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            RefreshAndSelect(item.MemberId);
            Toast.Show(this, $"Đã đăng ký gói {form.NewMembership?.PackageName} cho {item.FullName}.");
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void UpgradeMembership()
    {
        var item = SelectedMember();
        if (item is null) return;
        try
        {
            using var form = new UpgradePackageForm(_services, _currentUser, item.MemberId);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            RefreshAndSelect(item.MemberId);
            Toast.Show(this, $"Đã nâng cấp gói {form.OldPackageName} lên {form.NewMembership?.PackageName} cho {item.FullName}.");
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void ToggleLock()
    {
        var item = SelectedMember();
        if (item is null) return;

        var locking = item.MemberStatus == "Active";
        var title = locking ? "Tạm khóa hội viên" : "Kích hoạt hội viên";
        var message = locking
            ? $"Tạm khóa hội viên {item.FullName} ({item.MemberCode})?\nHội viên sẽ không thể điểm danh hoặc đăng ký gói mới cho đến khi được kích hoạt lại."
            : $"Kích hoạt lại hội viên {item.FullName} ({item.MemberCode})?\nHội viên sẽ có thể điểm danh và đăng ký gói tập trở lại.";
        if (!ConfirmDialog.Show(this, title, message, locking ? "Tạm khóa" : "Kích hoạt", locking, "\uE72E")) return;

        try
        {
            _services.Members.SetStatus(item.MemberId, locking ? "Locked" : "Active", _currentUser.UserId);
            RefreshAndSelect(item.MemberId);
            Toast.Show(this, locking ? $"Đã tạm khóa {item.FullName}." : $"Đã kích hoạt lại {item.FullName}.");
        }
        catch (BusinessException ex)
        {
            Toast.Show(this, ex.Message, success: false);
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void OpenDetail()
    {
        var item = SelectedMember();
        if (item is null) return;
        try
        {
            using var form = new MemberDetailForm(_services, _currentUser, item.MemberId);
            form.ShowDialog(this);
            RefreshAndSelect(item.MemberId);
        }
        catch (Exception ex)
        {
            ShowActionError(ex);
        }
    }

    private void ShowActionError(Exception ex)
    {
        Toast.Show(this, "Không thể hoàn tất thao tác: " + ex.Message, success: false);
    }

    private void ShowLoadError(Exception ex)
    {
        _lblCount.Text = "Lỗi tải dữ liệu";
        Toast.Show(this, "Không thể tải danh sách hội viên: " + ex.Message, success: false);
    }
}
