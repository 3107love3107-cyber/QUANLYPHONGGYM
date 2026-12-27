using System.Drawing.Drawing2D;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Pages;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms;

/// <summary>Cửa sổ chính: sidebar điều hướng + header + vùng nội dung chứa các trang nghiệp vụ.</summary>
public sealed class MainForm : Form
{
    private sealed class NavEntry
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Subtitle { get; init; } = string.Empty;
        public string Glyph { get; init; } = string.Empty;
        public NavButton Button { get; init; } = null!;
        public UserControl? Page { get; set; }
    }

    private readonly AppServices _services;
    private readonly User _user;
    private readonly List<NavEntry> _navEntries = new();
    private readonly Dictionary<string, UserControl> _pages = new();

    private readonly Panel _rightPanel = new();
    private readonly Panel _sidebar = new();
    private readonly Panel _header = new();
    private readonly Panel _content = new();
    private readonly Label _lblTitle = new();
    private readonly Label _lblSubtitle = new();
    private readonly Label _lblClock = new();
    private readonly Label _lblDate = new();
    private readonly AppButton _btnQuickMember = new();
    private readonly AppButton _btnQuickCheckIn = new();
    private readonly AppButton _btnMin = new();
    private readonly AppButton _btnMax = new();
    private readonly AppButton _btnClose = new();
    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };

    private string _currentKey = string.Empty;
    private Rectangle _normalBounds;
    private DateTime _lastAutoAlertMinute = DateTime.MinValue;
    private volatile bool _autoAlertRunning;

    public bool LogoutRequested { get; private set; }

    public MainForm(AppServices services, User user)
    {
        _services = services;
        _user = user;

        Text = "GymPro - Quản lý phòng tập Gym & Hội viên";
        Icon = BrandLogo.AppIcon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Bg;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.Body(10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        DoubleBuffered = true;

        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1440, 900);
        var initialWidth = Math.Min(1440, Math.Max(1280, workArea.Width - 20));
        var initialHeight = Math.Min(900, Math.Max(720, workArea.Height - 20));
        MinimumSize = new Size(Math.Min(1280, workArea.Width), Math.Min(720, workArea.Height));
        Size = new Size(initialWidth, initialHeight);
        StartPosition = FormStartPosition.CenterScreen;

        BuildHeaderAndContent();
        BuildSidebar();

        Resize += (_, _) => OnFormResize();
        Shown += (_, _) =>
        {
            ApplyRegion();
            NavigateTo("dashboard");
            UpdateClock();
            _clockTimer.Start();
        };
        _clockTimer.Tick += (_, _) =>
        {
            UpdateClock();
            CheckAutoAlerts();
        };

        OnFormResize();
    }

    // ------------------------------------------------------------------ Sidebar
    private void BuildSidebar()
    {
        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = 252;
        _sidebar.BackColor = AppTheme.Sidebar;

        var brandPanel = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = AppTheme.Sidebar };
        brandPanel.Paint += BrandPanel_Paint;

        var caption = new Label
        {
            Text = "KHÔNG GIAN LÀM VIỆC",
            Dock = DockStyle.Top,
            Height = 28,
            Font = AppTheme.Body(7.6f, FontStyle.Bold),
            ForeColor = AppTheme.TextDim,
            BackColor = AppTheme.Sidebar,
            Padding = new Padding(22, 9, 0, 0),
            UseCompatibleTextRendering = false
        };

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = AppTheme.Sidebar,
            Padding = new Padding(14, 2, 14, 0),
            Margin = new Padding(0)
        };

        var navDefs = new (string Key, string Title, string Subtitle, string Glyph, string? Permission)[]
        {
            ("dashboard", "Tổng quan", "Bức tranh toàn cảnh hoạt động phòng tập hôm nay", "\uE80F", null),
            ("members", "Hội viên", "Quản lý thông tin, gói tập và trạng thái hội viên", "\uE716", null),
            ("packages", "Gói tập", "Thiết kế và theo dõi hiệu quả kinh doanh các gói tập", "\uE7B8", null),
            ("checkin", "Điểm danh", "Quét thẻ / nhập mã hội viên để check-in, check-out", "\uE823", null),
            ("trainers", "Huấn luyện viên", "Đội ngũ PT, chuyên môn và khối lượng công việc", "\uE77B", null),
            ("pt", "Hợp đồng PT", "Quản lý hợp đồng huấn luyện cá nhân và buổi tập", "\uE735", null),
            ("schedule", "Lịch tập PT", "Xếp lịch, theo dõi và hoàn thành buổi tập với huấn luyện viên", "\uE787", null),
            ("alerts", "Cảnh báo hết hạn", "Danh sách hội viên sắp hết hạn gói và gửi email nhắc gia hạn", "\uE7BA", null),
            ("reports", "Báo cáo", "Doanh thu, tỷ lệ tái đăng ký, hiệu suất huấn luyện và xuất Excel", "\uE8A5", Permissions.ViewReports)
        };

        foreach (var def in navDefs)
        {
            // Ẩn mục điều hướng nếu vai trò hiện tại không có quyền truy cập
            if (def.Permission is not null && !_user.Can(def.Permission)) continue;

            var button = new NavButton
            {
                Text = def.Title,
                IconGlyph = def.Glyph,
                Width = 224,
                Height = 42,
                Margin = new Padding(0, 0, 0, 4)
            };
            var key = def.Key;
            button.Click += (_, _) => NavigateTo(key);
            navFlow.Controls.Add(button);
            _navEntries.Add(new NavEntry
            {
                Key = def.Key,
                Title = def.Title,
                Subtitle = def.Subtitle,
                Glyph = def.Glyph,
                Button = button
            });
        }

        var userPanel = new Panel { Dock = DockStyle.Bottom, Height = 186, BackColor = AppTheme.Sidebar };
        var separator = new Panel { Location = new Point(20, 0), Size = new Size(212, 1), BackColor = Color.FromArgb(30, 40, 56) };
        var avatar = new Label
        {
            Text = _user.Initials,
            Font = AppTheme.Display(11.5f),
            ForeColor = AppTheme.OnPrimary,
            BackColor = AppTheme.Primary,
            Size = new Size(42, 42),
            Location = new Point(18, 18),
            TextAlign = ContentAlignment.MiddleCenter
        };
        avatar.Resize += (_, _) => Ui.ApplyCircle(avatar);
        Ui.ApplyCircle(avatar);
        var lblName = new Label
        {
            Text = _user.FullName,
            Font = AppTheme.Body(9.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Sidebar,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(72, 16),
            Size = new Size(164, 22),
            UseCompatibleTextRendering = false
        };
        var lblRole = new Label
        {
            Text = _user.RoleText,
            Font = AppTheme.Body(8.5f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Sidebar,
            AutoSize = true,
            Location = new Point(72, 38),
            UseCompatibleTextRendering = false
        };
        var btnLogout = new AppButton
        {
            Text = "Đăng xuất",
            IconGlyph = "\uE7E8",
            Style = AppButtonStyle.Ghost,
            Width = 220,
            Height = 40,
            Location = new Point(16, 88),
            Font = AppTheme.Body(9.5f, FontStyle.Bold)
        };
        btnLogout.Click += (_, _) => Logout();

        var btnChangePassword = new AppButton
        {
            Text = "Đổi mật khẩu",
            IconGlyph = "\uE8D7",
            Style = AppButtonStyle.Ghost,
            Width = 220,
            Height = 40,
            Location = new Point(16, 130),
            Font = AppTheme.Body(9.5f, FontStyle.Bold)
        };
        btnChangePassword.Click += (_, _) => ChangePassword();

        userPanel.Controls.Add(separator);
        userPanel.Controls.Add(avatar);
        userPanel.Controls.Add(lblName);
        userPanel.Controls.Add(lblRole);
        userPanel.Controls.Add(btnLogout);
        userPanel.Controls.Add(btnChangePassword);

        _sidebar.Controls.Add(navFlow);
        _sidebar.Controls.Add(caption);
        _sidebar.Controls.Add(brandPanel);
        _sidebar.Controls.Add(userPanel);
        Controls.Add(_sidebar);
    }

    private void BrandPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AppTheme.Sidebar);

        BrandLogo.DrawMark(g, new RectangleF(20, 22, 44, 44));

        var gymSize = TextRenderer.MeasureText(g, "GYM", AppTheme.Display(17f), new Size(200, 40), TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "GYM", AppTheme.Display(17f), new Point(74, 23), AppTheme.TextPrimary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "PRO", AppTheme.Display(17f), new Point(74 + gymSize.Width - 2, 23), AppTheme.Primary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "FITNESS  CLUB", AppTheme.Body(7.4f, FontStyle.Bold), new Point(75, 49), AppTheme.TextDim, TextFormatFlags.NoPadding);
    }

    private void Logout()
    {
        var ok = ConfirmDialog.Show(this, "Đăng xuất",
            "Bạn có chắc muốn đăng xuất khỏi GymPro? Các thay đổi đã lưu vẫn được giữ nguyên.",
            "Đăng xuất", danger: false, iconGlyph: "\uE7E8");
        if (!ok) return;
        LogoutRequested = true;
        Close();
    }

    private void ChangePassword()
    {
        using var form = new ChangePasswordForm(_services, _user);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Toast.Show(this, "Đã đổi mật khẩu thành công. Hãy dùng mật khẩu mới ở lần đăng nhập kế tiếp.");
    }

    // ------------------------------------------------------------------ Header + content
    private void BuildHeaderAndContent()
    {
        _content.Dock = DockStyle.Fill;
        _content.BackColor = AppTheme.Bg;
        _content.Padding = new Padding(28, 4, 28, 22);

        _header.Dock = DockStyle.Top;
        _header.Height = 88;
        _header.BackColor = AppTheme.Bg;
        _header.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.GridLine, 1f);
            e.Graphics.DrawLine(pen, 28, _header.Height - 1, _header.Width - 28, _header.Height - 1);
        };

        _lblTitle.AutoSize = true;
        _lblTitle.Font = AppTheme.Display(20f);
        _lblTitle.ForeColor = AppTheme.TextPrimary;
        _lblTitle.BackColor = AppTheme.Bg;
        _lblTitle.Location = new Point(28, 18);
        _lblTitle.UseCompatibleTextRendering = false;

        _lblSubtitle.AutoSize = false;
        _lblSubtitle.Font = AppTheme.Body(9.2f);
        _lblSubtitle.ForeColor = AppTheme.TextMuted;
        _lblSubtitle.BackColor = AppTheme.Bg;
        _lblSubtitle.Location = new Point(29, 54);
        _lblSubtitle.Height = 22;
        _lblSubtitle.AutoEllipsis = true;
        _lblSubtitle.UseCompatibleTextRendering = false;

        _lblClock.AutoSize = false;
        _lblClock.Font = AppTheme.Display(13f);
        _lblClock.ForeColor = AppTheme.TextPrimary;
        _lblClock.BackColor = AppTheme.Bg;
        _lblClock.Height = 22;
        _lblClock.Width = 84;
        _lblClock.TextAlign = ContentAlignment.MiddleLeft;
        _lblClock.UseCompatibleTextRendering = false;

        _lblDate.AutoSize = false;
        _lblDate.Font = AppTheme.Body(8.8f);
        _lblDate.ForeColor = AppTheme.TextMuted;
        _lblDate.BackColor = AppTheme.Bg;
        _lblDate.Height = 22;
        _lblDate.Width = 150;
        _lblDate.TextAlign = ContentAlignment.MiddleRight;
        _lblDate.UseCompatibleTextRendering = false;

        _btnQuickCheckIn.Text = "Điểm danh";
        _btnQuickCheckIn.IconGlyph = "\uE823";
        _btnQuickCheckIn.Style = AppButtonStyle.Secondary;
        _btnQuickCheckIn.Size = new Size(118, 38);
        _btnQuickCheckIn.Font = AppTheme.Body(9.2f, FontStyle.Bold);
        _btnQuickCheckIn.Click += (_, _) =>
        {
            NavigateTo("checkin");
            if (_pages.TryGetValue("checkin", out var page) && page is CheckInPage checkInPage)
                checkInPage.FocusSearch();
        };

        _btnQuickMember.Text = "Hội viên mới";
        _btnQuickMember.IconGlyph = "\uE710";
        _btnQuickMember.Style = AppButtonStyle.Primary;
        _btnQuickMember.Size = new Size(152, 38);
        _btnQuickMember.Font = AppTheme.Body(9.2f, FontStyle.Bold);
        _btnQuickMember.Click += (_, _) => QuickAddMember();

        _btnMin.Style = AppButtonStyle.Ghost;
        _btnMin.IconGlyph = "\uE921";
        _btnMin.IconSize = 8.5f;
        _btnMin.Size = new Size(34, 32);
        _btnMin.CornerRadius = 8;
        _btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;

        _btnMax.Style = AppButtonStyle.Ghost;
        _btnMax.IconGlyph = "\uE922";
        _btnMax.IconSize = 8.5f;
        _btnMax.Size = new Size(34, 32);
        _btnMax.CornerRadius = 8;
        _btnMax.Click += (_, _) => ToggleMaximize();

        _btnClose.Style = AppButtonStyle.Ghost;
        _btnClose.IconGlyph = "\uE8BB";
        _btnClose.IconSize = 8.5f;
        _btnClose.Size = new Size(34, 32);
        _btnClose.CornerRadius = 8;
        _btnClose.Click += (_, _) => Close();

        _header.Controls.Add(_lblTitle);
        _header.Controls.Add(_lblSubtitle);
        _header.Controls.Add(_lblClock);
        _header.Controls.Add(_lblDate);
        _header.Controls.Add(_btnQuickCheckIn);
        _header.Controls.Add(_btnQuickMember);
        _header.Controls.Add(_btnMin);
        _header.Controls.Add(_btnMax);
        _header.Controls.Add(_btnClose);

        NativeMethods.EnableDrag(_header, this);
        NativeMethods.EnableDrag(_lblTitle, this);
        NativeMethods.EnableDrag(_lblSubtitle, this);
        _lblTitle.DoubleClick += (_, _) => ToggleMaximize();
        _header.DoubleClick += (_, _) => ToggleMaximize();

        var tip = new ToolTip();
        tip.SetToolTip(_btnMin, "Thu nhỏ");
        tip.SetToolTip(_btnMax, "Phóng to / khôi phục");
        tip.SetToolTip(_btnClose, "Đóng ứng dụng");

        _rightPanel.Dock = DockStyle.Fill;
        _rightPanel.BackColor = AppTheme.Bg;
        _rightPanel.Controls.Add(_content);
        _rightPanel.Controls.Add(_header);
        Controls.Add(_rightPanel);
    }

    private void OnFormResize()
    {
        if (_header is null || _header.Width <= 0) return;

        var w = _header.ClientSize.Width;
        var right = w - 14;
        _btnClose.Location = new Point(right - 34, 8);
        _btnMax.Location = new Point(_btnClose.Left - 38, 8);
        _btnMin.Location = new Point(_btnMax.Left - 38, 8);

        _btnQuickMember.Location = new Point(w - 28 - _btnQuickMember.Width, 40);
        _btnQuickCheckIn.Location = new Point(_btnQuickMember.Left - 10 - _btnQuickCheckIn.Width, 40);
        _lblClock.Location = new Point(_btnQuickCheckIn.Left - 20 - _lblClock.Width, 48);
        _lblDate.Location = new Point(_lblClock.Left - 4 - _lblDate.Width, 48);

        _lblSubtitle.Width = Math.Max(120, _lblDate.Left - 20 - _lblSubtitle.Left);

        ApplyRegion();
        _btnMax.IconGlyph = WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922";
        _btnMax.Invalidate();
    }

    private void ApplyRegion()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            Region = null;
            return;
        }
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), 14);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    private void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
            if (_normalBounds.Width > 0) Bounds = _normalBounds;
        }
        else
        {
            _normalBounds = Bounds;
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            WindowState = FormWindowState.Maximized;
        }
        _btnMax.IconGlyph = WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922";
        _btnMax.Invalidate();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            if ((int)m.Result == NativeMethods.HTCLIENT)
            {
                var p = PointToClient(Cursor.Position);
                const int grip = 6;
                var left = p.X <= grip;
                var right = p.X >= Width - grip;
                var top = p.Y <= grip;
                var bottom = p.Y >= Height - grip;

                if (top && left) m.Result = (IntPtr)NativeMethods.HTTOPLEFT;
                else if (top && right) m.Result = (IntPtr)NativeMethods.HTTOPRIGHT;
                else if (bottom && left) m.Result = (IntPtr)NativeMethods.HTBOTTOMLEFT;
                else if (bottom && right) m.Result = (IntPtr)NativeMethods.HTBOTTOMRIGHT;
                else if (left) m.Result = (IntPtr)NativeMethods.HTLEFT;
                else if (right) m.Result = (IntPtr)NativeMethods.HTRIGHT;
                else if (top) m.Result = (IntPtr)NativeMethods.HTTOP;
                else if (bottom) m.Result = (IntPtr)NativeMethods.HTBOTTOM;
            }
            return;
        }
        base.WndProc(ref m);
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        _lblClock.Text = now.ToString("HH:mm:ss");
        var dateText = now.ToString("dddd, dd/MM/yyyy", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
        if (dateText.Length > 0) dateText = char.ToUpper(dateText[0], System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + dateText[1..];
        _lblDate.Text = dateText;
    }

    /// <summary>
    /// Kiểm tra mỗi phút: nếu bật gửi email nhắc hạn tự động và đến giờ thì gửi ở luồng nền
    /// (không treo giao diện khi SMTP chậm), xong thì báo toast và làm mới trang Cảnh báo nếu đang mở.
    /// </summary>
    private void CheckAutoAlerts()
    {
        if (!_services.AlertOptions.AutoSendEnabled || _autoAlertRunning) return;

        var now = DateTime.Now;
        var minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
        if (minute == _lastAutoAlertMinute) return;
        _lastAutoAlertMinute = minute;
        _autoAlertRunning = true;

        Task.Run(() =>
        {
            try
            {
                var result = _services.TryRunAutoAlerts(now);
                if (result is not { Ran: true }) return;
                if (IsDisposed || !IsHandleCreated) return;

                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed) return;
                    Toast.Show(this, "Gửi email nhắc hết hạn tự động: " + result.SummaryText, success: result.Summary.Failed == 0);
                    if (_currentKey == "alerts") RefreshCurrentPage();
                }));
            }
            catch
            {
                // Lỗi gửi tự động không được làm gián đoạn giao diện
            }
            finally
            {
                _autoAlertRunning = false;
            }
        });
    }

    // ------------------------------------------------------------------ Navigation
    public void NavigateTo(string key)
    {
        if (key == "reports" && !_user.Can(Permissions.ViewReports))
        {
            Toast.Show(this, "Tài khoản của bạn không có quyền xem báo cáo.", success: false);
            return;
        }

        var entry = _navEntries.FirstOrDefault(n => n.Key == key);
        if (entry is null) return;

        if (entry.Page is null)
        {
            entry.Page = CreatePage(key);
            entry.Page.Dock = DockStyle.Fill;
            _content.Controls.Add(entry.Page);
            _pages[key] = entry.Page;
        }

        foreach (var nav in _navEntries)
        {
            nav.Button.Active = nav.Key == key;
            if (nav.Page is not null) nav.Page.Visible = nav.Key == key;
        }

        _currentKey = key;
        _lblTitle.Text = entry.Title;
        _lblSubtitle.Text = entry.Subtitle;
        entry.Page.BringToFront();

        try
        {
            Cursor = Cursors.WaitCursor;
            if (entry.Page is IPage page) page.RefreshData();
            if (key == "checkin" && entry.Page is CheckInPage checkInPage)
                BeginInvoke(new Action(() => { if (!IsDisposed) checkInPage.FocusSearch(); }));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không thể tải dữ liệu: " + ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private UserControl CreatePage(string key) => key switch
    {
        "dashboard" => new DashboardPage(_services, _user, id => OpenMemberDetail(id)),
        "members" => new MembersPage(_services, _user),
        "packages" => new PackagesPage(_services, _user),
        "checkin" => new CheckInPage(_services, _user),
        "trainers" => new TrainersPage(_services, _user),
        "pt" => new PtPage(_services, _user),
        "schedule" => new SchedulePage(_services, _user),
        "alerts" => new AlertsPage(_services, _user),
        "reports" => new ReportsPage(_services, _user),
        _ => new DashboardPage(_services, _user, id => OpenMemberDetail(id))
    };

    public void RefreshCurrentPage()
    {
        if (_pages.TryGetValue(_currentKey, out var page) && page is IPage p)
        {
            try { p.RefreshData(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "GymPro", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    private void QuickAddMember()
    {
        using var form = new MemberEditForm(_services, _user, null);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        if (_currentKey == "members" && _pages.TryGetValue("members", out var page) && page is MembersPage membersPage)
        {
            membersPage.RefreshAndSelect(form.SavedMemberId);
        }
        else
        {
            NavigateTo("members");
            if (_pages.TryGetValue("members", out var mp) && mp is MembersPage membersPage2)
                membersPage2.SelectMember(form.SavedMemberId);
        }
    }

    private void OpenMemberDetail(int memberId)
    {
        using var form = new MemberDetailForm(_services, _user, memberId);
        form.ShowDialog(this);
        RefreshCurrentPage();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
        {
            var index = e.KeyCode - Keys.D1;
            if (index >= 0 && index < _navEntries.Count)
            {
                NavigateTo(_navEntries[index].Key);
                e.Handled = true;
                return;
            }
        }
        if (e.KeyCode == Keys.F5)
        {
            RefreshCurrentPage();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _clockTimer.Stop();
        _clockTimer.Dispose();
        base.OnFormClosed(e);
    }
}
