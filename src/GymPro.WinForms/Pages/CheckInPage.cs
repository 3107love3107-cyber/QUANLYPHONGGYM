using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Quầy điểm danh: tra cứu hội viên, check-in/check-out, danh sách đang trong phòng và lịch sử hôm nay.</summary>
public sealed class CheckInPage : UserControl, IPage
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly InputBox _txtSearch = new();
    private readonly InputBox _txtNote = new();
    private readonly AppButton _btnLookup = new();
    private readonly AppButton _btnCheckIn = new();
    private readonly AppButton _btnCamera = new();
    private readonly Label _lblSearchHint = new();

    private readonly RoundedPanel _resultCard = new();
    private readonly Label _lblPlaceholder = new();
    private readonly PillLabel _pillMember = new();
    private readonly PillLabel _pillGym = new();
    private readonly Label _lblResultName = new();
    private readonly Label _lblResultMeta = new();
    private readonly Label _lblResultPackage = new();
    private readonly Label _lblResultExpiry = new();
    private readonly Label _lblResultHint = new();

    private readonly Panel _openHeader;
    private readonly Panel _todayHeader;
    private readonly AppButton _btnCheckout = new();
    private readonly GridSurface _openGrid = new();
    private readonly GridSurface _todayGrid = new();
    private DataGridViewTextBoxColumn _colTodayStatus = null!;

    private MemberOverview? _currentMember;
    private List<AttendanceDetail> _openList = new();

    public CheckInPage(AppServices services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        BackColor = AppTheme.Bg;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(0);

        _openHeader = Ui.CardHeader("Đang trong phòng tập", "Chọn hội viên và nhấn Check-out (hoặc nhấp đúp)", BuildCheckoutButton());
        _todayHeader = Ui.CardHeader("Lịch sử điểm danh hôm nay", "Tất cả lượt vào / ra trong ngày");

        BuildLayout();
        WireEvents();
        ResetResultCard("Nhập mã hội viên, số điện thoại hoặc họ tên rồi nhấn Tra cứu để bắt đầu.");
    }

    private AppButton BuildCheckoutButton()
    {
        _btnCheckout.Text = "Check-out";
        _btnCheckout.IconGlyph = "\uE7E8";
        _btnCheckout.Style = AppButtonStyle.Secondary;
        _btnCheckout.Size = new Size(112, 34);
        _btnCheckout.Font = AppTheme.Body(8.8f, FontStyle.Bold);
        _btnCheckout.Enabled = false;
        return _btnCheckout;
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 254));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildQuickCard(), 0, 0);
        root.Controls.Add(BuildListsRow(), 0, 2);
        Controls.Add(root);
    }

    private Control BuildQuickCard()
    {
        var card = Ui.Card(new Padding(18, 14, 18, 14));
        var header = Ui.CardHeader("Điểm danh nhanh", "Quét thẻ hội viên (QR/barcode) hoặc nhập mã thẻ / mã HV / SĐT rồi nhấn Enter");

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Card,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Cột trái: ô nhập + nút
        var left = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Card, Margin = new Padding(0, 0, 16, 0) };
        _txtSearch.PlaceholderText = "Quét thẻ hoặc nhập mã thẻ (CARD...), mã HV (MEM...), SĐT...";
        _txtSearch.Location = new Point(0, 0);
        _txtSearch.Height = 40;
        _txtSearch.MaxLength = 100;

        _txtNote.PlaceholderText = "Ghi chú (không bắt buộc)";
        _txtNote.Location = new Point(0, 46);
        _txtNote.Height = 40;
        _txtNote.MaxLength = 200;

        _btnLookup.Text = "Tra cứu";
        _btnLookup.IconGlyph = "\uE721";
        _btnLookup.Style = AppButtonStyle.Secondary;
        _btnLookup.Size = new Size(124, 40);
        _btnLookup.Location = new Point(0, 94);

        _btnCheckIn.Text = "Điểm danh";
        _btnCheckIn.IconGlyph = "\uE73E";
        _btnCheckIn.Style = AppButtonStyle.Primary;
        _btnCheckIn.Size = new Size(168, 40);
        _btnCheckIn.Location = new Point(134, 94);
        _btnCheckIn.Enabled = false;

        _btnCamera.Text = "Quét camera";
        _btnCamera.IconGlyph = "\uE722";
        _btnCamera.Style = AppButtonStyle.Secondary;
        _btnCamera.Size = new Size(140, 40);
        _btnCamera.Location = new Point(308, 94);
        _btnCamera.Click += (_, _) => ScanWithCamera();

        _lblSearchHint.Text = "Sẵn sàng quét thẻ: đặt con trỏ tại ô tìm kiếm, quét mã QR/barcode trên thẻ (đầu đọc nhập mã và Enter tự động) hoặc nhập mã hội viên.";
        _lblSearchHint.Font = AppTheme.Body(8.4f);
        _lblSearchHint.ForeColor = AppTheme.TextMuted;
        _lblSearchHint.BackColor = AppTheme.Card;
        _lblSearchHint.AutoSize = false;
        _lblSearchHint.AutoEllipsis = true;
        _lblSearchHint.Location = new Point(0, 142);
        _lblSearchHint.Height = 20;
        _lblSearchHint.UseCompatibleTextRendering = false;

        left.Controls.Add(_txtSearch);
        left.Controls.Add(_txtNote);
        left.Controls.Add(_btnLookup);
        left.Controls.Add(_btnCheckIn);
        left.Controls.Add(_btnCamera);
        left.Controls.Add(_lblSearchHint);
        left.Resize += (_, _) =>
        {
            _txtSearch.Width = Math.Max(120, left.Width);
            _txtNote.Width = Math.Max(120, left.Width);
            _lblSearchHint.Width = Math.Max(120, left.Width);
        };

        // Cột phải: thẻ kết quả
        _resultCard.Dock = DockStyle.Fill;
        _resultCard.CornerRadius = 12;
        _resultCard.FillColor = AppTheme.CardAlt;
        _resultCard.BorderColor = AppTheme.Border;
        _resultCard.Padding = new Padding(0);
        _resultCard.Margin = new Padding(0);

        _lblPlaceholder.Dock = DockStyle.Fill;
        _lblPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
        _lblPlaceholder.Font = AppTheme.Body(9.5f);
        _lblPlaceholder.ForeColor = AppTheme.TextMuted;
        _lblPlaceholder.BackColor = AppTheme.CardAlt;
        _lblPlaceholder.Padding = new Padding(24);
        _lblPlaceholder.UseCompatibleTextRendering = false;

        _pillMember.BackColor = AppTheme.CardAlt;
        _pillMember.Location = new Point(16, 12);
        _pillGym.BackColor = AppTheme.CardAlt;
        _pillGym.Location = new Point(140, 12);

        _lblResultName.Font = AppTheme.Display(13f);
        _lblResultName.ForeColor = AppTheme.TextPrimary;
        _lblResultName.BackColor = AppTheme.CardAlt;
        _lblResultName.Location = new Point(16, 42);
        _lblResultName.Height = 26;
        _lblResultName.AutoEllipsis = true;
        _lblResultName.UseCompatibleTextRendering = false;

        _lblResultMeta.Font = AppTheme.Body(8.8f);
        _lblResultMeta.ForeColor = AppTheme.TextMuted;
        _lblResultMeta.BackColor = AppTheme.CardAlt;
        _lblResultMeta.Location = new Point(16, 68);
        _lblResultMeta.Height = 20;
        _lblResultMeta.AutoEllipsis = true;
        _lblResultMeta.UseCompatibleTextRendering = false;

        _lblResultPackage.Font = AppTheme.Body(9.2f, FontStyle.Bold);
        _lblResultPackage.ForeColor = AppTheme.TextSecondary;
        _lblResultPackage.BackColor = AppTheme.CardAlt;
        _lblResultPackage.Location = new Point(16, 92);
        _lblResultPackage.Height = 22;
        _lblResultPackage.AutoEllipsis = true;
        _lblResultPackage.UseCompatibleTextRendering = false;

        _lblResultExpiry.Font = AppTheme.Body(8.8f);
        _lblResultExpiry.ForeColor = AppTheme.TextMuted;
        _lblResultExpiry.BackColor = AppTheme.CardAlt;
        _lblResultExpiry.Location = new Point(16, 113);
        _lblResultExpiry.Height = 20;
        _lblResultExpiry.AutoEllipsis = true;
        _lblResultExpiry.UseCompatibleTextRendering = false;

        _lblResultHint.Font = AppTheme.Body(8.8f, FontStyle.Bold);
        _lblResultHint.BackColor = AppTheme.CardAlt;
        _lblResultHint.Location = new Point(16, 138);
        _lblResultHint.Height = 22;
        _lblResultHint.AutoEllipsis = true;
        _lblResultHint.UseCompatibleTextRendering = false;

        _resultCard.Controls.Add(_lblPlaceholder);
        _resultCard.Controls.Add(_pillMember);
        _resultCard.Controls.Add(_pillGym);
        _resultCard.Controls.Add(_lblResultName);
        _resultCard.Controls.Add(_lblResultMeta);
        _resultCard.Controls.Add(_lblResultPackage);
        _resultCard.Controls.Add(_lblResultExpiry);
        _resultCard.Controls.Add(_lblResultHint);

        void LayoutResult()
        {
            var w = Math.Max(80, _resultCard.Width - 32);
            _lblResultName.Width = w;
            _lblResultMeta.Width = w;
            _lblResultPackage.Width = w;
            _lblResultExpiry.Width = w;
            _lblResultHint.Width = w;
        }
        _resultCard.Resize += (_, _) => LayoutResult();
        LayoutResult();

        body.Controls.Add(left, 0, 0);
        body.Controls.Add(_resultCard, 1, 0);

        card.Controls.Add(Ui.CardBody(header, body));
        return card;
    }

    private Control BuildListsRow()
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
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Đang trong phòng
        var openCard = Ui.Card(new Padding(18, 12, 18, 12));
        openCard.Margin = new Padding(0, 0, 14, 0);
        Ui.StyleGrid(_openGrid.Grid);
        _openGrid.Grid.Columns.AddRange(
            Ui.Col("MemberName", "Hội viên", 150, fill: true),
            Ui.Col("MemberCode", "Mã HV", 92),
            Ui.Col("CheckInTimeText", "Giờ vào", 70)
        );
        _openGrid.Grid.SelectionChanged += (_, _) => _btnCheckout.Enabled = _openGrid.SelectedItem<AttendanceDetail>() is not null;
        _openGrid.Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _openGrid.Grid.Rows[e.RowIndex].DataBoundItem is AttendanceDetail item)
                CheckOutItem(item);
        };
        _openGrid.Grid.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) _openGrid.Grid.Cursor = Cursors.Hand; };
        _openGrid.Grid.CellMouseLeave += (_, _) => _openGrid.Grid.Cursor = Cursors.Default;
        openCard.Controls.Add(Ui.CardBody(_openHeader, _openGrid));

        // Lịch sử hôm nay
        var todayCard = Ui.Card(new Padding(18, 12, 18, 12));
        todayCard.Margin = new Padding(0);
        Ui.StyleGrid(_todayGrid.Grid);
        _colTodayStatus = Ui.Col("OpenStatusText", "Trạng thái", 132);
        _todayGrid.Grid.Columns.AddRange(
            Ui.Col("MemberName", "Hội viên", 140, fill: true),
            Ui.Col("PackageName", "Gói tập", 118),
            Ui.Col("CheckInTimeText", "Giờ vào", 64),
            Ui.Col("CheckOutTimeText", "Giờ ra", 64),
            Ui.Col("DurationText", "Thời gian", 82),
            _colTodayStatus
        );
        _todayGrid.Grid.CellPainting += TodayGrid_CellPainting;
        todayCard.Controls.Add(Ui.CardBody(_todayHeader, _todayGrid));

        row.Controls.Add(openCard, 0, 0);
        row.Controls.Add(todayCard, 1, 0);
        return row;
    }

    private void TodayGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _colTodayStatus.Index) return;
        if (_todayGrid.Grid.Rows[e.RowIndex].DataBoundItem is not AttendanceDetail item) return;
        Ui.PaintBadge(e, item.OpenStatusText, Ui.ForAttendance(item.IsOpen));
    }

    private void WireEvents()
    {
        _btnLookup.Click += (_, _) => Lookup();
        _btnCheckIn.Click += (_, _) => CheckInCurrent();
        _btnCheckout.Click += (_, _) =>
        {
            if (_openGrid.SelectedItem<AttendanceDetail>() is { } item) CheckOutItem(item);
        };

        _txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Lookup();
            }
        };
        _txtSearch.TextChanged += (_, _) => _txtSearch.SetError(false);

        _txtNote.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && _btnCheckIn.Enabled)
            {
                e.SuppressKeyPress = true;
                CheckInCurrent();
            }
        };
    }

    public void FocusSearch()
    {
        _txtSearch.FocusInput();
        _txtSearch.SelectAll();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && IsHandleCreated && !IsDisposed)
            BeginInvoke(new Action(() => { if (!IsDisposed) FocusSearch(); }));
    }

    private void ResetResultCard(string message)
    {
        _currentMember = null;
        _lblPlaceholder.Text = message;
        _lblPlaceholder.Visible = true;
        _lblPlaceholder.BringToFront();
        _pillMember.Visible = false;
        _pillGym.Visible = false;
        _lblResultName.Visible = false;
        _lblResultMeta.Visible = false;
        _lblResultPackage.Visible = false;
        _lblResultExpiry.Visible = false;
        _lblResultHint.Visible = false;
        _btnCheckIn.Enabled = false;
    }

    private void ScanWithCamera()
    {
        try
        {
            using var form = new QrScanForm();
            if (form.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(form.ScannedCode)) return;

            _txtSearch.Text = form.ScannedCode;
            Lookup();
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể mở camera: " + ex.Message, success: false);
        }
    }

    private void Lookup()
    {
        try
        {
            var result = _services.CheckIns.LookupMember(_txtSearch.Text);
            if (!result.Found)
            {
                _txtSearch.SetError(true);
                ResetResultCard(result.Message ?? "Không tìm thấy hội viên.");
                return;
            }
            ShowMember(result.Member!);
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể tra cứu hội viên: " + ex.Message, success: false);
        }
    }

    private void ShowMember(MemberOverview member)
    {
        _currentMember = member;
        var inGym = _openList.Any(o => o.MemberId == member.MemberId);

        _lblPlaceholder.Visible = false;
        _pillMember.Visible = true;
        _pillGym.Visible = inGym;
        _lblResultName.Visible = true;
        _lblResultMeta.Visible = true;
        _lblResultPackage.Visible = true;
        _lblResultExpiry.Visible = true;
        _lblResultHint.Visible = true;

        _pillMember.SetBadge(member.MemberStatusText, Ui.BadgeColors(Ui.ForMemberStatus(member.MemberStatus)).bg,
            Ui.BadgeColors(Ui.ForMemberStatus(member.MemberStatus)).fg);
        var pillWidth = TextRenderer.MeasureText(member.MemberStatusText, AppTheme.Body(8.5f, FontStyle.Bold), new Size(500, 50), TextFormatFlags.NoPadding).Width + 22;
        _pillGym.Location = new Point(16 + pillWidth + 8, 12);
        if (inGym)
        {
            _pillGym.SetBadge("Đang trong phòng", Ui.BadgeColors(BadgeKind.Info).bg, Ui.BadgeColors(BadgeKind.Info).fg);
        }

        _lblResultName.Text = member.FullName;
        _lblResultMeta.Text = $"{member.MemberCode}  •  Thẻ: {member.CardCode}  •  {member.Gender}  •  {member.Age} tuổi  •  {member.Phone}";
        _lblResultPackage.Text = member.PackageName is null ? "Chưa đăng ký gói tập" : $"Gói tập: {member.PackageName}";

        switch (member.MembershipStatus)
        {
            case "Active":
                _lblResultExpiry.Text = $"Còn {member.DaysRemaining} ngày • hết hạn {member.MembershipEndDate:dd/MM/yyyy}";
                _lblResultExpiry.ForeColor = member.IsExpiringSoon ? AppTheme.Warning : AppTheme.TextMuted;
                break;
            case "Upcoming":
                _lblResultExpiry.Text = $"Gói chưa bắt đầu • kích hoạt từ {member.MembershipStartDate:dd/MM/yyyy}";
                _lblResultExpiry.ForeColor = AppTheme.Info;
                break;
            case "Expired":
                _lblResultExpiry.Text = $"Gói đã hết hạn ngày {member.MembershipEndDate:dd/MM/yyyy}";
                _lblResultExpiry.ForeColor = AppTheme.Danger;
                break;
            default:
                _lblResultExpiry.Text = "Hội viên chưa có gói tập hiệu lực.";
                _lblResultExpiry.ForeColor = AppTheme.TextMuted;
                break;
        }

        var canCheckIn = member.MemberStatus == "Active" && member.MembershipStatus == "Active" && !inGym;
        if (member.MemberStatus != "Active")
        {
            _lblResultHint.Text = "Tài khoản đang bị khóa hoặc đã nghỉ — không thể điểm danh.";
            _lblResultHint.ForeColor = Color.FromArgb(252, 165, 165);
        }
        else if (inGym)
        {
            _lblResultHint.Text = "Hội viên đang ở trong phòng tập, chưa check-out.";
            _lblResultHint.ForeColor = AppTheme.Warning;
        }
        else if (member.MembershipStatus != "Active")
        {
            _lblResultHint.Text = member.MembershipStatus == "Upcoming"
                ? "Gói tập chưa đến ngày bắt đầu — chưa thể điểm danh."
                : "Gói tập đã hết hạn hoặc chưa có — cần gia hạn trước khi điểm danh.";
            _lblResultHint.ForeColor = Color.FromArgb(252, 165, 165);
        }
        else
        {
            _lblResultHint.Text = "Sẵn sàng điểm danh — nhấn nút Điểm danh để xác nhận.";
            _lblResultHint.ForeColor = AppTheme.Accent;
        }

        _btnCheckIn.Enabled = canCheckIn;
    }

    private void CheckInCurrent()
    {
        if (_currentMember is null) return;
        try
        {
            Cursor = Cursors.WaitCursor;
            var record = _services.CheckIns.CheckIn(_currentMember.MemberId, _txtNote.Text, _currentUser.UserId);
            var name = _currentMember.FullName;
            _txtSearch.Text = string.Empty;
            _txtNote.Text = string.Empty;
            RefreshLists();

            var updated = _services.Members.GetOverview(record.MemberId);
            if (updated is not null) ShowMember(updated);
            Toast.Show(this, $"Đã điểm danh {name} lúc {record.CheckInTime:HH:mm}.");
            FocusSearch();
        }
        catch (BusinessException ex)
        {
            Toast.Show(this, ex.Message, success: false);
            RefreshLists();
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể điểm danh: " + ex.Message, success: false);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void CheckOutItem(AttendanceDetail item)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            _services.CheckIns.CheckOut(item.CheckInId, _currentUser.UserId);
            RefreshLists();
            if (_currentMember is not null && _currentMember.MemberId == item.MemberId)
            {
                var updated = _services.Members.GetOverview(item.MemberId);
                if (updated is not null) ShowMember(updated);
            }
            Toast.Show(this, $"Đã check-out {item.MemberName}.");
        }
        catch (BusinessException ex)
        {
            Toast.Show(this, ex.Message, success: false);
            RefreshLists();
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể check-out: " + ex.Message, success: false);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void RefreshLists()
    {
        _openList = _services.CheckIns.GetOpen();
        var today = _services.CheckIns.GetToday();

        _openGrid.Bind(_openList, "Chưa có hội viên nào trong phòng tập.\nHãy tra cứu và điểm danh hội viên ở phía trên.");
        _todayGrid.Bind(today, "Hôm nay chưa có lượt điểm danh nào.");

        Ui.SetHeaderText(_openHeader, $"Đang trong phòng tập ({_openList.Count})",
            _openList.Count > 0 ? "Chọn hội viên và nhấn Check-out (hoặc nhấp đúp)" : "Chưa có ai trong phòng tập");
        Ui.SetHeaderText(_todayHeader, $"Lịch sử điểm danh hôm nay ({today.Count})",
            today.Count > 0 ? "Tất cả lượt vào / ra trong ngày" : "Chưa có lượt điểm danh nào hôm nay");

        if (_openGrid.Grid.Rows.Count > 0)
        {
            _openGrid.Grid.Rows[0].Selected = true;
            _openGrid.Grid.CurrentCell = _openGrid.Grid.Rows[0].Cells[0];
        }
        _btnCheckout.Enabled = _openGrid.SelectedItem<AttendanceDetail>() is not null;
    }

    public void RefreshData()
    {
        if (IsDisposed) return;
        try
        {
            RefreshLists();
            if (_currentMember is not null)
            {
                var updated = _services.Members.GetOverview(_currentMember.MemberId);
                if (updated is not null) ShowMember(updated);
                else ResetResultCard("Hội viên không còn tồn tại.");
            }
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể tải dữ liệu điểm danh: " + ex.Message, success: false);
        }
    }
}
