using System.Drawing.Drawing2D;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hồ sơ hội viên: thông tin cá nhân, gói hiện tại, lịch sử gói, điểm danh và hợp đồng PT.</summary>
public sealed class MemberDetailForm : AppWindow
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly int _memberId;

    private readonly RoundedPanel _profileCard = new();
    private readonly Label _lblAvatar = new();
    private readonly Label _lblName = new();
    private readonly PillLabel _pillStatus = new();
    private readonly Label _lblMeta1 = new();
    private readonly Label _lblMeta2 = new();
    private readonly AppButton _btnRenew = new();
    private readonly AppButton _btnEdit = new();
    private readonly AppButton _btnUpgrade = new();
    private readonly AppButton _btnCard = new();

    private readonly RoundedPanel _packageCard = new();
    private readonly Label _lblPkgCaption = new();
    private readonly Label _lblPkgName = new();
    private readonly Label _lblPkgPeriod = new();
    private readonly Label _lblPkgAmount = new();
    private readonly PillLabel _pillMembership = new();
    private readonly Label _lblDaysCaption = new();
    private readonly Label _lblDaysValue = new();
    private readonly ProgressBarEx _progress = new();
    private readonly Label _lblProgressCaption = new();

    private readonly RoundedPanel _tabHost = new();
    private readonly List<TabButton> _tabButtons = new();
    private readonly List<Control> _tabSurfaces = new();
    private readonly GridSurface _membershipGrid = new();
    private readonly GridSurface _attendanceGrid = new();
    private readonly GridSurface _ptGrid = new();
    private readonly GridSurface _paymentGrid = new();
    private readonly AppButton _btnReceipt = new();
    private readonly AppButton _btnRefund = new();

    private DataGridViewTextBoxColumn _colMsStatus = null!;
    private DataGridViewTextBoxColumn _colAttStatus = null!;
    private DataGridViewTextBoxColumn _colPtStatus = null!;
    private DataGridViewTextBoxColumn _colPayStatus = null!;

    public MemberDetailForm(AppServices services, User currentUser, int memberId)
        : base("Hồ sơ hội viên", "Thông tin chi tiết, gói tập, điểm danh, huấn luyện cá nhân và thanh toán", 1000, 724)
    {
        _services = services;
        _currentUser = currentUser;
        _memberId = memberId;

        BuildLayout();
        LoadData();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        BuildProfileCard();
        BuildPackageCard();
        BuildTabs();

        root.Controls.Add(_profileCard, 0, 0);
        root.Controls.Add(_packageCard, 0, 2);
        root.Controls.Add(_tabHost, 0, 4);
        ContentPanel.Controls.Add(root);
    }

    private void BuildProfileCard()
    {
        _profileCard.Dock = DockStyle.Fill;
        _profileCard.CornerRadius = 16;
        _profileCard.FillColor = AppTheme.Card;
        _profileCard.BorderColor = AppTheme.Border;
        _profileCard.Padding = new Padding(0);

        _lblAvatar.Font = AppTheme.Display(19f);
        _lblAvatar.ForeColor = AppTheme.OnPrimary;
        _lblAvatar.BackColor = AppTheme.Primary;
        _lblAvatar.Size = new Size(64, 64);
        _lblAvatar.Location = new Point(22, 24);
        _lblAvatar.TextAlign = ContentAlignment.MiddleCenter;
        _lblAvatar.Resize += (_, _) => Ui.ApplyCircle(_lblAvatar);
        Ui.ApplyCircle(_lblAvatar);

        _lblName.AutoSize = true;
        _lblName.Font = AppTheme.Display(16.5f);
        _lblName.ForeColor = AppTheme.TextPrimary;
        _lblName.BackColor = AppTheme.Card;
        _lblName.Location = new Point(104, 18);
        _lblName.UseCompatibleTextRendering = false;

        _pillStatus.AutoSize = true;
        _pillStatus.Location = new Point(300, 23);
        _pillStatus.BackColor = AppTheme.Card;

        _lblMeta1.AutoSize = false;
        _lblMeta1.AutoEllipsis = true;
        _lblMeta1.Font = AppTheme.Body(9f);
        _lblMeta1.ForeColor = AppTheme.TextSecondary;
        _lblMeta1.BackColor = AppTheme.Card;
        _lblMeta1.Location = new Point(104, 54);
        _lblMeta1.Size = new Size(360, 20);
        _lblMeta1.UseCompatibleTextRendering = false;

        _lblMeta2.AutoSize = false;
        _lblMeta2.AutoEllipsis = true;
        _lblMeta2.Font = AppTheme.Body(8.8f);
        _lblMeta2.ForeColor = AppTheme.TextMuted;
        _lblMeta2.BackColor = AppTheme.Card;
        _lblMeta2.Location = new Point(104, 78);
        _lblMeta2.Size = new Size(360, 20);
        _lblMeta2.UseCompatibleTextRendering = false;

        _btnRenew.Text = "Gia hạn gói";
        _btnRenew.IconGlyph = "\uE710";
        _btnRenew.Style = AppButtonStyle.Primary;
        _btnRenew.Size = new Size(124, 40);
        _btnRenew.Click += (_, _) => RenewMembership();

        _btnEdit.Text = "Chỉnh sửa";
        _btnEdit.IconGlyph = "\uE70F";
        _btnEdit.Style = AppButtonStyle.Secondary;
        _btnEdit.Size = new Size(102, 40);
        _btnEdit.Click += (_, _) => EditMember();

        _btnUpgrade.Text = "Nâng cấp";
        _btnUpgrade.IconGlyph = "\uE7B8";
        _btnUpgrade.Style = AppButtonStyle.Secondary;
        _btnUpgrade.Size = new Size(102, 40);
        _btnUpgrade.Click += (_, _) => UpgradeMembership();

        _btnCard.Text = "In thẻ";
        _btnCard.IconGlyph = "\uE749";
        _btnCard.Style = AppButtonStyle.Secondary;
        _btnCard.Size = new Size(92, 40);
        _btnCard.Click += (_, _) => PrintCard();

        _profileCard.Controls.Add(_lblAvatar);
        _profileCard.Controls.Add(_lblName);
        _profileCard.Controls.Add(_pillStatus);
        _profileCard.Controls.Add(_lblMeta1);
        _profileCard.Controls.Add(_lblMeta2);
        _profileCard.Controls.Add(_btnRenew);
        _profileCard.Controls.Add(_btnEdit);
        _profileCard.Controls.Add(_btnUpgrade);
        _profileCard.Controls.Add(_btnCard);

        _profileCard.Resize += (_, _) =>
        {
            _btnEdit.Location = new Point(Math.Max(0, _profileCard.Width - 22 - _btnEdit.Width), 34);
            _btnRenew.Location = new Point(Math.Max(0, _btnEdit.Left - 8 - _btnRenew.Width), 34);
            _btnUpgrade.Location = new Point(Math.Max(0, _btnRenew.Left - 8 - _btnUpgrade.Width), 34);
            _btnCard.Location = new Point(Math.Max(0, _btnUpgrade.Left - 8 - _btnCard.Width), 34);
            var metaWidth = Math.Max(120, _btnCard.Left - 104 - 12);
            _lblMeta1.Width = metaWidth;
            _lblMeta2.Width = metaWidth;
        };
    }

    private void BuildPackageCard()
    {
        _packageCard.Dock = DockStyle.Fill;
        _packageCard.CornerRadius = 16;
        _packageCard.FillColor = AppTheme.CardAlt;
        _packageCard.BorderColor = AppTheme.Border;
        _packageCard.Padding = new Padding(0);

        _lblPkgCaption.Text = "GÓI TẬP HIỆN TẠI";
        _lblPkgCaption.Font = AppTheme.Body(7.8f, FontStyle.Bold);
        _lblPkgCaption.ForeColor = AppTheme.TextMuted;
        _lblPkgCaption.BackColor = AppTheme.CardAlt;
        _lblPkgCaption.AutoSize = true;
        _lblPkgCaption.Location = new Point(20, 14);
        _lblPkgCaption.UseCompatibleTextRendering = false;

        _lblPkgName.Font = AppTheme.Display(15f);
        _lblPkgName.ForeColor = AppTheme.TextPrimary;
        _lblPkgName.BackColor = AppTheme.CardAlt;
        _lblPkgName.AutoSize = false;
        _lblPkgName.AutoEllipsis = true;
        _lblPkgName.Location = new Point(20, 34);
        _lblPkgName.Size = new Size(440, 30);
        _lblPkgName.UseCompatibleTextRendering = false;

        _lblPkgPeriod.Font = AppTheme.Body(9.2f);
        _lblPkgPeriod.ForeColor = AppTheme.TextSecondary;
        _lblPkgPeriod.BackColor = AppTheme.CardAlt;
        _lblPkgPeriod.AutoSize = true;
        _lblPkgPeriod.Location = new Point(20, 68);
        _lblPkgPeriod.UseCompatibleTextRendering = false;

        _lblPkgAmount.Font = AppTheme.Body(8.8f);
        _lblPkgAmount.ForeColor = AppTheme.TextMuted;
        _lblPkgAmount.BackColor = AppTheme.CardAlt;
        _lblPkgAmount.AutoSize = true;
        _lblPkgAmount.Location = new Point(20, 92);
        _lblPkgAmount.UseCompatibleTextRendering = false;

        _pillMembership.AutoSize = true;
        _pillMembership.BackColor = AppTheme.CardAlt;
        _pillMembership.Location = new Point(0, 0);

        _lblDaysCaption.Text = "THỜI HẠN CÒN LẠI";
        _lblDaysCaption.Font = AppTheme.Body(7.6f, FontStyle.Bold);
        _lblDaysCaption.ForeColor = AppTheme.TextMuted;
        _lblDaysCaption.BackColor = AppTheme.CardAlt;
        _lblDaysCaption.AutoSize = true;
        _lblDaysCaption.Location = new Point(0, 30);
        _lblDaysCaption.UseCompatibleTextRendering = false;

        _lblDaysValue.Font = AppTheme.Display(19f);
        _lblDaysValue.ForeColor = AppTheme.Primary;
        _lblDaysValue.BackColor = AppTheme.CardAlt;
        _lblDaysValue.AutoSize = true;
        _lblDaysValue.Location = new Point(0, 46);
        _lblDaysValue.UseCompatibleTextRendering = false;

        _progress.Location = new Point(0, 84);
        _progress.Size = new Size(286, 8);
        _progress.BackColor = AppTheme.CardAlt;

        _lblProgressCaption.Font = AppTheme.Body(8.2f);
        _lblProgressCaption.ForeColor = AppTheme.TextMuted;
        _lblProgressCaption.BackColor = AppTheme.CardAlt;
        _lblProgressCaption.AutoSize = true;
        _lblProgressCaption.Location = new Point(0, 98);
        _lblProgressCaption.UseCompatibleTextRendering = false;

        var right = new Panel { Size = new Size(286, 118), BackColor = AppTheme.CardAlt };
        right.Controls.Add(_pillMembership);
        right.Controls.Add(_lblDaysCaption);
        right.Controls.Add(_lblDaysValue);
        right.Controls.Add(_progress);
        right.Controls.Add(_lblProgressCaption);

        _packageCard.Controls.Add(_lblPkgCaption);
        _packageCard.Controls.Add(_lblPkgName);
        _packageCard.Controls.Add(_lblPkgPeriod);
        _packageCard.Controls.Add(_lblPkgAmount);
        _packageCard.Controls.Add(right);

        _packageCard.Resize += (_, _) =>
        {
            right.Location = new Point(Math.Max(480, _packageCard.Width - right.Width - 22), 2);
            _lblPkgName.Width = Math.Max(200, right.Left - 36);
        };
    }

    private void BuildTabs()
    {
        _tabHost.Dock = DockStyle.Fill;
        _tabHost.CornerRadius = 14;
        _tabHost.FillColor = AppTheme.Card;
        _tabHost.BorderColor = AppTheme.Border;
        _tabHost.Padding = new Padding(0);

        var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = AppTheme.Card };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.GridLine, 1f);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var content = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Card, Padding = new Padding(0, 8, 0, 0) };

        Ui.StyleGrid(_membershipGrid.Grid);
        _colMsStatus = Ui.Col("EffectiveStatusText", "Trạng thái", 122);
        _membershipGrid.Grid.Columns.AddRange(
            Ui.Col("PackageName", "Gói tập", 180, fill: true),
            Ui.Col("PeriodText", "Thời gian", 198),
            Ui.Col("TotalDays", "Số ngày", 72, align: DataGridViewContentAlignment.MiddleRight),
            Ui.Col("AmountText", "Thanh toán", 112, align: DataGridViewContentAlignment.MiddleRight),
            _colMsStatus
        );
        _membershipGrid.Grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != _colMsStatus.Index) return;
            if (_membershipGrid.Grid.Rows[e.RowIndex].DataBoundItem is MembershipDetail item)
                Ui.PaintBadge(e, item.EffectiveStatusText, Ui.ForMembershipStatus(item.EffectiveStatus));
        };
        _membershipGrid.Dock = DockStyle.Fill;

        Ui.StyleGrid(_attendanceGrid.Grid);
        _colAttStatus = Ui.Col("OpenStatusText", "Trạng thái", 132);
        _attendanceGrid.Grid.Columns.AddRange(
            Ui.Col("DateText", "Ngày", 96),
            Ui.Col("TimeRangeText", "Giờ vào - ra", 118),
            Ui.Col("DurationText", "Thời lượng", 88),
            Ui.Col("PackageName", "Gói tập", 180, fill: true),
            _colAttStatus
        );
        _attendanceGrid.Grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != _colAttStatus.Index) return;
            if (_attendanceGrid.Grid.Rows[e.RowIndex].DataBoundItem is AttendanceDetail item)
                Ui.PaintBadge(e, item.OpenStatusText, Ui.ForAttendance(item.IsOpen));
        };
        _attendanceGrid.Dock = DockStyle.Fill;

        Ui.StyleGrid(_ptGrid.Grid);
        _colPtStatus = Ui.Col("EffectiveStatusText", "Trạng thái", 118);
        _ptGrid.Grid.Columns.AddRange(
            Ui.Col("ContractCode", "Mã HĐ", 88),
            Ui.Col("TrainerName", "Huấn luyện viên", 160, fill: true),
            Ui.Col("ProgressText", "Tiến độ", 96),
            Ui.Col("PeriodText", "Thời hạn", 196),
            Ui.Col("PriceText", "Giá trị", 108, align: DataGridViewContentAlignment.MiddleRight),
            _colPtStatus
        );
        _ptGrid.Grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != _colPtStatus.Index) return;
            if (_ptGrid.Grid.Rows[e.RowIndex].DataBoundItem is PtContractDetail item)
                Ui.PaintBadge(e, item.EffectiveStatusText, Ui.ForPtStatus(item.EffectiveStatus));
        };
        _ptGrid.Dock = DockStyle.Fill;

        Ui.StyleGrid(_paymentGrid.Grid);
        _colPayStatus = Ui.Col("PaymentStatusText", "Trạng thái", 108);
        _paymentGrid.Grid.Columns.AddRange(
            Ui.Col("PaymentCode", "Mã GD", 100),
            Ui.Col("PaidAtText", "Thời gian", 130),
            Ui.Col("PaymentTypeText", "Loại", 90),
            Ui.Col("Description", "Nội dung", 180, fill: true),
            Ui.Col("PaymentMethodText", "Phương thức", 104),
            Ui.Col("AmountText", "Số tiền", 100, align: DataGridViewContentAlignment.MiddleRight),
            _colPayStatus
        );
        _paymentGrid.Grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != _colPayStatus.Index) return;
            if (_paymentGrid.Grid.Rows[e.RowIndex].DataBoundItem is PaymentDetail item)
                Ui.PaintBadge(e, item.PaymentStatusText, item.IsRefunded ? BadgeKind.Warning : BadgeKind.Success);
        };
        _paymentGrid.Grid.SelectionChanged += (_, _) => UpdatePaymentButtons();
        _paymentGrid.Dock = DockStyle.Fill;

        // Thanh công cụ tab Thanh toán: in biên nhận + hoàn tiền (Admin)
        var payBar = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = AppTheme.Card };
        _btnReceipt.Text = "In biên nhận";
        _btnReceipt.IconGlyph = "\uE749";
        _btnReceipt.Style = AppButtonStyle.Secondary;
        _btnReceipt.Size = new Size(140, 38);
        _btnReceipt.Click += (_, _) => ShowReceipt();

        _btnRefund.Text = "Hoàn tiền";
        _btnRefund.IconGlyph = "\uE7A7";
        _btnRefund.Style = AppButtonStyle.Danger;
        _btnRefund.Size = new Size(118, 38);
        _btnRefund.Click += (_, _) => RefundSelected();
        if (!_currentUser.Can(Permissions.RefundPayment))
        {
            _btnRefund.Enabled = false;
            var tip = new ToolTip();
            tip.SetToolTip(_btnRefund, "Chỉ quản trị viên được hoàn tiền giao dịch.");
        }

        payBar.Controls.Add(_btnRefund);
        payBar.Controls.Add(_btnReceipt);
        void LayoutPayBar()
        {
            var w = payBar.ClientSize.Width;
            _btnRefund.Location = new Point(Math.Max(0, w - _btnRefund.Width - 4), 4);
            _btnReceipt.Location = new Point(Math.Max(0, _btnRefund.Left - _btnReceipt.Width - 8), 4);
        }
        payBar.Resize += (_, _) => LayoutPayBar();
        payBar.HandleCreated += (_, _) => LayoutPayBar();

        var payHost = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Card };
        payHost.Controls.Add(_paymentGrid);
        payHost.Controls.Add(payBar);

        var titles = new[] { "Gói tập", "Điểm danh", "Hợp đồng PT", "Thanh toán" };
        var surfaces = new Control[] { _membershipGrid, _attendanceGrid, _ptGrid, payHost };

        for (var i = 0; i < titles.Length; i++)
        {
            var button = new TabButton
            {
                Text = titles[i],
                Location = new Point(10 + i * 152, 0),
                Size = new Size(150, 46)
            };
            var index = i;
            button.Click += (_, _) => SelectTab(index);
            header.Controls.Add(button);
            _tabButtons.Add(button);
            _tabSurfaces.Add(surfaces[i]);
            content.Controls.Add(surfaces[i]);
        }

        _tabHost.Controls.Add(content);
        _tabHost.Controls.Add(header);
        SelectTab(0);
    }

    private void SelectTab(int index)
    {
        for (var i = 0; i < _tabButtons.Count; i++)
        {
            _tabButtons[i].Active = i == index;
            _tabSurfaces[i].Visible = i == index;
        }
        _tabSurfaces[index].BringToFront();
    }

    private void LoadData()
    {
        var overview = _services.Members.GetOverview(_memberId)
            ?? throw new InvalidOperationException("Không tìm thấy hội viên.");
        _overview = overview;

        _lblAvatar.Text = Ui.Initials(overview.FullName);
        _lblName.Text = overview.FullName;
        _pillStatus.SetBadge(overview.MemberStatusText, Ui.BadgeColors(Ui.ForMemberStatus(overview.MemberStatus)).bg,
            Ui.BadgeColors(Ui.ForMemberStatus(overview.MemberStatus)).fg);
        _pillStatus.Location = new Point(112 + TextRenderer.MeasureText(overview.FullName, _lblName.Font).Width, 23);
        _lblMeta1.Text = $"{overview.MemberCode}  •  Thẻ: {overview.CardCode}  •  {overview.Gender}  •  {overview.Age} tuổi";
        var meta2 = string.IsNullOrWhiteSpace(overview.Email) ? overview.Phone : $"{overview.Phone}  •  {overview.Email}";
        if (!string.IsNullOrWhiteSpace(overview.Address)) meta2 += $"  •  {overview.Address}";
        _lblMeta2.Text = meta2;

        var latest = _services.Memberships.GetLatest(_memberId);
        if (latest is null)
        {
            _lblPkgName.Text = "Chưa đăng ký gói tập";
            _lblPkgPeriod.Text = "Hãy đăng ký gói đầu tiên cho hội viên này.";
            _lblPkgAmount.Text = string.Empty;
            _pillMembership.SetBadge("Chưa có gói", Ui.BadgeColors(BadgeKind.Neutral).bg, Ui.BadgeColors(BadgeKind.Neutral).fg);
            _lblDaysCaption.Text = "TÌNH TRẠNG GÓI";
            _lblDaysValue.Text = "—";
            _lblDaysValue.ForeColor = AppTheme.TextMuted;
            _progress.Value = 0;
            _lblProgressCaption.Text = "Chưa có dữ liệu thời hạn";
        }
        else
        {
            _lblPkgName.Text = latest.PackageName;
            _lblPkgPeriod.Text = $"{latest.PeriodText}  •  {latest.TotalDays} ngày";
            _lblPkgAmount.Text = $"Thanh toán: {latest.AmountText}" + (string.IsNullOrWhiteSpace(latest.Notes) ? string.Empty : $"  •  {latest.Notes}");
            var kind = Ui.ForMembershipStatus(latest.EffectiveStatus);
            _pillMembership.SetBadge(latest.EffectiveStatusText, Ui.BadgeColors(kind).bg, Ui.BadgeColors(kind).fg);
            _lblDaysCaption.Text = "THỜI HẠN CÒN LẠI";

            switch (latest.EffectiveStatus)
            {
                case "Active":
                    _lblDaysValue.Text = latest.DaysRemaining <= 0 ? "Hết hạn hôm nay" : $"{latest.DaysRemaining} ngày";
                    _lblDaysValue.ForeColor = latest.DaysRemaining <= 7 ? AppTheme.Warning : AppTheme.Primary;
                    var used = Math.Clamp(latest.TotalDays - Math.Max(0, latest.DaysRemaining), 0, latest.TotalDays);
                    _progress.Value = latest.TotalDays <= 0 ? 0 : used * 100.0 / latest.TotalDays;
                    _progress.BarColor = latest.DaysRemaining <= 7 ? AppTheme.Warning : AppTheme.Primary;
                    _lblProgressCaption.Text = $"Đã sử dụng {used}/{latest.TotalDays} ngày • hết hạn {latest.EndDate:dd/MM/yyyy}";
                    break;
                case "Upcoming":
                    var daysToStart = Math.Max(0, (latest.StartDate - DateTime.Today).Days);
                    _lblDaysCaption.Text = "SẮP KÍCH HOẠT";
                    _lblDaysValue.Text = $"{daysToStart} ngày";
                    _lblDaysValue.ForeColor = AppTheme.Info;
                    _progress.Value = 0;
                    _progress.BarColor = AppTheme.Info;
                    _lblProgressCaption.Text = $"Gói bắt đầu từ {latest.StartDate:dd/MM/yyyy}";
                    break;
                case "Expired":
                    _lblDaysCaption.Text = "TÌNH TRẠNG GÓI";
                    _lblDaysValue.Text = "Đã hết hạn";
                    _lblDaysValue.ForeColor = AppTheme.Danger;
                    _progress.Value = 100;
                    _progress.BarColor = AppTheme.Danger;
                    _lblProgressCaption.Text = $"Hết hạn ngày {latest.EndDate:dd/MM/yyyy} — cần gia hạn để tiếp tục tập";
                    break;
                default:
                    _lblDaysCaption.Text = "TÌNH TRẠNG GÓI";
                    _lblDaysValue.Text = "Đã hủy";
                    _lblDaysValue.ForeColor = AppTheme.TextMuted;
                    _progress.Value = 0;
                    _progress.BarColor = AppTheme.TextMuted;
                    _lblProgressCaption.Text = "Gói tập đã bị hủy";
                    break;
            }
        }

        var memberships = _services.Memberships.GetByMember(_memberId);
        _membershipGrid.Bind(memberships, "Hội viên chưa có giao dịch gói tập nào.");

        var checkIns = _services.CheckIns.GetByMember(_memberId, 60);
        _attendanceGrid.Bind(checkIns, "Hội viên chưa có lượt điểm danh nào.");

        var contracts = _services.Pt.GetContracts("", "").Where(c => c.MemberId == _memberId).ToList();
        _ptGrid.Bind(contracts, "Hội viên chưa có hợp đồng huấn luyện cá nhân nào.");

        var payments = _services.Payments.GetByMember(_memberId);
        _paymentGrid.Bind(payments, "Hội viên chưa có giao dịch thanh toán nào.");
        UpdatePaymentButtons();
    }

    private PaymentDetail? SelectedPayment() => _paymentGrid.Grid.CurrentRow?.DataBoundItem as PaymentDetail;

    private void UpdatePaymentButtons()
    {
        var item = SelectedPayment();
        _btnReceipt.Enabled = item is not null;
        _btnRefund.Enabled = item is { IsRefunded: false } && _currentUser.Can(Permissions.RefundPayment);
    }

    private void ShowReceipt()
    {
        var item = SelectedPayment();
        if (item is null) return;
        try
        {
            using var form = new ReceiptForm(_services, _currentUser, item.PaymentId);
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể mở biên nhận: " + ex.Message, success: false);
        }
    }

    private void RefundSelected()
    {
        if (!_currentUser.Can(Permissions.RefundPayment))
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền hoàn tiền giao dịch.", success: false);
            return;
        }
        var item = SelectedPayment();
        if (item is null) return;
        if (item.IsRefunded)
        {
            Toast.Show(this, "Giao dịch này đã được hoàn tiền trước đó.", success: false);
            return;
        }

        try
        {
            using var form = new RefundPaymentForm(_services, _currentUser, item);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            LoadData();
            Toast.Show(this, $"Đã hoàn tiền giao dịch {item.PaymentCode} ({item.AmountText}).");
        }
        catch (Exception ex)
        {
            Toast.Show(this, "Không thể hoàn tiền: " + ex.Message, success: false);
        }
    }

    private MemberOverview? _overview;

    private void RenewMembership()
    {
        try
        {
            using var form = new RegisterMembershipForm(_services, _currentUser, _memberId);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                LoadData();
                Toast.Show(this, $"Đã đăng ký gói {form.NewMembership?.PackageName} cho {_overview?.FullName}.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpgradeMembership()
    {
        try
        {
            using var form = new UpgradePackageForm(_services, _currentUser, _memberId);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                LoadData();
                Toast.Show(this, $"Đã nâng cấp gói {form.OldPackageName} lên {form.NewMembership?.PackageName} cho {_overview?.FullName}.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PrintCard()
    {
        try
        {
            using var form = new MemberCardForm(_services, _currentUser, _memberId);
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void EditMember()
    {
        try
        {
            using var form = new MemberEditForm(_services, _currentUser, _memberId);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                LoadData();
                Toast.Show(this, "Đã cập nhật thông tin hội viên.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
