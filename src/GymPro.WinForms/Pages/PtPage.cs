using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Trang hợp đồng PT: theo dõi tiến độ buổi tập, tạo hợp đồng, ghi nhận buổi tập, hủy hợp đồng.</summary>
public sealed class PtPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly StatCard _cardActive = new();
    private readonly StatCard _cardRemaining = new();
    private readonly StatCard _cardValue = new();
    private readonly InputBox _txtSearch = new();
    private readonly AppComboBox _cboStatus = new();
    private readonly Label _lblCount = new();
    private readonly AppButton _btnCancel = new();
    private readonly AppButton _btnRecord = new();
    private readonly AppButton _btnCreate = new();
    private readonly GridSurface _contractGrid = new();
    private readonly Panel _sessionHeader;
    private readonly GridSurface _sessionGrid = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 280 };

    private DataGridViewTextBoxColumn _colContractStatus = null!;
    private bool _loading;
    private int? _lastSelectedId;

    public PtPage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        _sessionHeader = Ui.CardHeader("Buổi tập gần đây", "Chọn một hợp đồng để lọc danh sách buổi tập");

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
        _cardActive.Margin = new Padding(0, 0, 14, 0);
        _cardRemaining.Margin = new Padding(0, 0, 14, 0);
        _cardValue.Margin = new Padding(0);
        kpi.Controls.Add(_cardActive, 0, 0);
        kpi.Controls.Add(_cardRemaining, 1, 0);
        kpi.Controls.Add(_cardValue, 2, 0);

        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 5, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 252));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 164));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtSearch.PlaceholderText = "Tìm theo mã HĐ, hội viên, HLV...";
        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Margin = new Padding(0, 1, 0, 1);

        _cboStatus.Dock = DockStyle.Fill;
        _cboStatus.Margin = new Padding(0, 3, 0, 3);
        _cboStatus.Items.AddRange(new object[]
        {
            new ComboItem<string>(string.Empty, "Tất cả hợp đồng"),
            new ComboItem<string>("Active", "Đang hiệu lực"),
            new ComboItem<string>("Expired", "Hết hạn"),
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

        _btnCancel.Text = "Hủy HĐ";
        _btnCancel.IconGlyph = "\uE711";
        _btnCancel.Style = AppButtonStyle.Secondary;
        _btnCancel.Size = new Size(92, 40);
        _btnCancel.Margin = new Padding(0, 2, 8, 2);

        _btnRecord.Text = "Ghi nhận buổi";
        _btnRecord.IconGlyph = "\uE73E";
        _btnRecord.Style = AppButtonStyle.Success;
        _btnRecord.Size = new Size(146, 40);
        _btnRecord.Margin = new Padding(0, 2, 8, 2);

        _btnCreate.Text = "Tạo hợp đồng";
        _btnCreate.IconGlyph = "\uE710";
        _btnCreate.Style = AppButtonStyle.Primary;
        _btnCreate.Size = new Size(144, 40);
        _btnCreate.Margin = new Padding(0, 2, 0, 2);

        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnRecord);
        buttons.Controls.Add(_btnCreate);

        toolbar.Controls.Add(_txtSearch, 0, 0);
        toolbar.Controls.Add(_cboStatus, 2, 0);
        toolbar.Controls.Add(_lblCount, 3, 0);
        toolbar.Controls.Add(buttons, 4, 0);

        // Main split
        var main = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = AppTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var contractCard = Ui.Card(new Padding(18, 12, 18, 12));
        contractCard.Margin = new Padding(0, 0, 14, 0);
        var contractHeader = Ui.CardHeader("Hợp đồng huấn luyện cá nhân", "Nhấp đúp vào hợp đồng đang hiệu lực để ghi nhận buổi tập");
        Ui.StyleGrid(_contractGrid.Grid);
        _colContractStatus = Ui.Col("EffectiveStatusText", "Trạng thái", 112);
        _contractGrid.Grid.Columns.AddRange(
            Ui.Col("ContractCode", "Mã HĐ", 86),
            Ui.Col("MemberName", "Hội viên", 140, fill: true),
            Ui.Col("TrainerName", "HLV", 126),
            Ui.Col("ProgressText", "Tiến độ", 96),
            _colContractStatus,
            Ui.Col("EndDateText", "Hết hạn HĐ", 100)
        );
        contractCard.Controls.Add(Ui.CardBody(contractHeader, _contractGrid));

        var sessionCard = Ui.Card(new Padding(18, 12, 18, 12));
        sessionCard.Margin = new Padding(0);
        Ui.StyleGrid(_sessionGrid.Grid);
        _sessionGrid.Grid.Columns.AddRange(
            Ui.Col("SessionDateText", "Ngày tập", 148),
            Ui.Col("MemberName", "Hội viên", 140, fill: true)
        );
        sessionCard.Controls.Add(Ui.CardBody(_sessionHeader, _sessionGrid));

        main.Controls.Add(contractCard, 0, 0);
        main.Controls.Add(sessionCard, 1, 0);

        root.Controls.Add(kpi, 0, 0);
        root.Controls.Add(toolbar, 0, 2);
        root.Controls.Add(main, 0, 4);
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

        _btnCreate.Click += (_, _) => CreateContract();
        _btnRecord.Click += (_, _) => RecordSession();
        _btnCancel.Click += (_, _) => CancelContract();

        _contractGrid.Grid.SelectionChanged += (_, _) =>
        {
            if (_contractGrid.Grid.CurrentRow?.DataBoundItem is PtContractDetail c) _lastSelectedId = c.ContractId;
            UpdateButtons();
            LoadSessionsForSelection();
        };
        _contractGrid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && SelectedContract() is { CanRecordSession: true }) RecordSession();
        };
        _contractGrid.Grid.CellPainting += ContractGrid_CellPainting;
        _contractGrid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _contractGrid.Grid.Cursor = Cursors.Hand; };
        _contractGrid.Grid.CellMouseLeave += (_, _) => _contractGrid.Grid.Cursor = Cursors.Default;
    }

    private void ContractGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colContractStatus.Index) return;
        if (_contractGrid.Grid.Rows[e.RowIndex].DataBoundItem is not PtContractDetail item) return;
        Ui.PaintBadge(e, item.EffectiveStatusText, Ui.ForPtStatus(item.EffectiveStatus));
    }

    private PtContractDetail? SelectedContract()
    {
        if (_contractGrid.Grid.SelectedRows.Count > 0)
            return _contractGrid.Grid.SelectedRows[0].DataBoundItem as PtContractDetail;
        return _contractGrid.Grid.CurrentRow?.DataBoundItem as PtContractDetail;
    }

    private void UpdateButtons()
    {
        var item = SelectedContract();
        _btnRecord.Enabled = item is { CanRecordSession: true };
        _btnCancel.Enabled = item is { StoredStatus: "Active" } && _currentUser.Can(Permissions.CancelPtContract);
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            var all = _services.Pt.GetContracts(string.Empty, string.Empty);
            var active = all.Where(c => c.EffectiveStatus == "Active").ToList();
            var activeValue = active.Sum(c => c.Price);

            _cardActive.SetData("Hợp đồng đang hiệu lực", active.Count.ToString("N0"),
                $"{all.Count} hợp đồng • {all.Count(c => c.EffectiveStatus == "Completed")} đã hoàn thành", "\uE735", AppTheme.Primary);
            _cardRemaining.SetData("Buổi tập còn lại", active.Sum(c => c.RemainingSessions).ToString("N0"),
                "Còn lại trên hợp đồng hiệu lực", "\uE823", AppTheme.Info);
            _cardValue.SetData("Giá trị HĐ đang hiệu lực", StatusText.MoneyShort(activeValue),
                "Cộng giá trị hợp đồng hiệu lực", "\uE8C7", AppTheme.Accent);

            var keyword = _txtSearch.Text;
            var status = (_cboStatus.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;
            var list = _services.Pt.GetContracts(keyword, status);

            _loading = true;
            try
            {
                _contractGrid.Bind(list, string.IsNullOrWhiteSpace(keyword) && string.IsNullOrEmpty(status)
                    ? "Chưa có hợp đồng PT nào.\nNhấn \"Tạo hợp đồng\" để bắt đầu."
                    : "Không tìm thấy hợp đồng PT phù hợp với bộ lọc hiện tại.");
            }
            finally
            {
                _loading = false;
            }

            _lblCount.Text = $"{list.Count} hợp đồng";
            RestoreSelection(_lastSelectedId);
            UpdateButtons();
            LoadSessionsForSelection();
        }
        catch (Exception ex)
        {
            _lblCount.Text = "Lỗi tải dữ liệu";
            Toast.Show(this, "Không thể tải danh sách hợp đồng PT: " + ex.Message, success: false);
        }
    }

    private void RestoreSelection(int? contractId)
    {
        if (_contractGrid.Grid.Rows.Count == 0) return;
        var target = 0;
        if (contractId.HasValue)
        {
            for (var i = 0; i < _contractGrid.Grid.Rows.Count; i++)
            {
                if (_contractGrid.Grid.Rows[i].DataBoundItem is PtContractDetail c && c.ContractId == contractId.Value)
                {
                    target = i;
                    break;
                }
            }
        }
        _contractGrid.Grid.ClearSelection();
        _contractGrid.Grid.Rows[target].Selected = true;
        _contractGrid.Grid.CurrentCell = _contractGrid.Grid.Rows[target].Cells[0];
    }

    private void LoadSessionsForSelection()
    {
        try
        {
            var selected = SelectedContract();
            if (selected is null)
            {
                var recent = _services.Pt.GetSessions(null, 30);
                _sessionGrid.Bind(recent, "Chưa có buổi tập PT nào được ghi nhận.");
                Ui.SetHeaderText(_sessionHeader, "Buổi tập gần đây", "Chọn một hợp đồng để lọc danh sách buổi tập");
            }
            else
            {
                var sessions = _services.Pt.GetSessions(selected.ContractId, 60);
                _sessionGrid.Bind(sessions, $"Hợp đồng {selected.ContractCode} chưa có buổi tập nào được ghi nhận.");
                Ui.SetHeaderText(_sessionHeader, $"Buổi tập của {selected.ContractCode}",
                    $"{selected.MemberName} • HLV {selected.TrainerName} • đã tập {selected.UsedSessions}/{selected.TotalSessions} buổi");
            }
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể tải danh sách buổi tập: " + ex.Message, success: false);
        }
    }

    private void CreateContract()
    {
        try
        {
            using var form = new PtContractForm(_services, _currentUser);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            _lastSelectedId = form.NewContractId;
            var created = _services.Pt.GetContract(form.NewContractId);
            RefreshData();
            RestoreSelection(form.NewContractId);
            Toast.Show(this, $"Đã tạo hợp đồng {created?.ContractCode} cho {created?.MemberName} cùng HLV {created?.TrainerName}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể tạo hợp đồng PT: " + ex.Message, success: false);
        }
    }

    private void RecordSession()
    {
        var item = SelectedContract();
        if (item is null) return;
        if (!item.CanRecordSession)
        {
            Toast.Show(this, "Hợp đồng này không còn hiệu lực hoặc đã hết buổi tập.", success: false);
            return;
        }

        try
        {
            using var form = new PtSessionForm(_services, _currentUser, item.ContractId);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            _lastSelectedId = item.ContractId;
            RefreshData();
            RestoreSelection(item.ContractId);
            if (form.RemainingAfter <= 0)
                Toast.Show(this, $"Đã hoàn thành buổi cuối của {form.CompletedContractCode} — hợp đồng chuyển sang trạng thái Hoàn thành.");
            else
                Toast.Show(this, $"Đã ghi nhận buổi tập cho {form.CompletedContractCode}. Còn lại {form.RemainingAfter} buổi.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể ghi nhận buổi tập: " + ex.Message, success: false);
        }
    }

    private void CancelContract()
    {
        if (!_currentUser.Can(Permissions.CancelPtContract))
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền hủy hợp đồng PT.", success: false);
            return;
        }
        var item = SelectedContract();
        if (item is null) return;
        if (item.StoredStatus != "Active")
        {
            Toast.Show(this, "Chỉ có thể hủy hợp đồng đang hiệu lực.", success: false);
            return;
        }

        var message = $"Hủy hợp đồng {item.ContractCode} của {item.MemberName} (HLV {item.TrainerName})?\n" +
                      $"Hợp đồng còn {item.RemainingSessions} buổi chưa sử dụng sẽ không thể ghi nhận thêm. Các buổi đã tập vẫn được giữ nguyên.";
        if (!ConfirmDialog.Show(this, "Hủy hợp đồng PT", message, "Hủy hợp đồng", danger: true, iconGlyph: "\uE7BA")) return;

        try
        {
            _services.Pt.CancelContract(item.ContractId, _currentUser.UserId);
            _lastSelectedId = item.ContractId;
            RefreshData();
            RestoreSelection(item.ContractId);
            Toast.Show(this, $"Đã hủy hợp đồng {item.ContractCode}.");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể hủy hợp đồng: " + ex.Message, success: false);
        }
    }
}
