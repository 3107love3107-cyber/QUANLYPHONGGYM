using System.Drawing.Drawing2D;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;
using Microsoft.Data.SqlClient;

namespace GymPro.WinForms.Forms;

/// <summary>Màn hình đăng nhập: panel thương hiệu (vẽ GDI+) + form đăng nhập nền tối.</summary>
public sealed class LoginForm : Form
{
    private readonly Panel _brandPanel;
    private readonly Panel _formPanel;
    private readonly InputBox _txtUsername = new();
    private readonly InputBox _txtPassword = new();
    private readonly AppCheckBox _chkShowPassword = new();
    private readonly Label _lblError = new();
    private readonly AppButton _btnLogin = new();
    private readonly AppButton _btnConfig = new();
    private readonly AppButton _btnClose = new();
    private AppServices _services;

    public User? AuthenticatedUser { get; private set; }
    public AppServices Services => _services;

    public LoginForm(AppServices services)
    {
        _services = services;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = BrandLogo.AppIcon;
        ClientSize = new Size(1000, 620);
        BackColor = AppTheme.Bg;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.Body(10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        DoubleBuffered = true;

        _brandPanel = new Panel { Location = new Point(0, 0), Size = new Size(430, 620), BackColor = Color.FromArgb(20, 14, 10) };
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(_brandPanel, true);
        _brandPanel.Paint += BrandPanel_Paint;
        _brandPanel.MouseDown += (_, e) => StartDrag(e);

        _formPanel = new Panel { Location = new Point(430, 0), Size = new Size(570, 620), BackColor = AppTheme.Bg };
        _formPanel.MouseDown += (_, e) => StartDrag(e);

        Controls.Add(_brandPanel);
        Controls.Add(_formPanel);

        BuildForm();
        Resize += (_, _) => ApplyRoundedRegion();
        Shown += (_, _) =>
        {
            ApplyRoundedRegion();
            _txtUsername.FocusInput();
        };
    }

    private void StartDrag(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        NativeMethods.ReleaseCapture();
        NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero);
    }

    private void ApplyRoundedRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), 20);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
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

    private Label AddLabel(string text, Font font, Color color, Point location, int width = 0)
    {
        var label = new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = AppTheme.Bg,
            AutoSize = width == 0,
            Location = location,
            UseCompatibleTextRendering = false
        };
        if (width > 0)
        {
            label.AutoSize = false;
            label.Size = new Size(width, 20);
        }
        _formPanel.Controls.Add(label);
        return label;
    }

    private void BuildForm()
    {
        const int x = 64;
        const int fieldWidth = 420;

        _btnClose.Style = AppButtonStyle.Ghost;
        _btnClose.IconGlyph = "\uE711";
        _btnClose.IconSize = 9f;
        _btnClose.Width = 36;
        _btnClose.Height = 36;
        _btnClose.CornerRadius = 9;
        _btnClose.Location = new Point(_formPanel.Width - 52, 16);
        _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        _formPanel.Controls.Add(_btnClose);

        AddLabel("Chào mừng trở lại", AppTheme.Display(23f), AppTheme.TextPrimary, new Point(x, 86));
        AddLabel("Đăng nhập để tiếp tục quản lý phòng tập của bạn.", AppTheme.Body(10f), AppTheme.TextMuted, new Point(x, 136));

        AddLabel("Tên đăng nhập", AppTheme.Body(9f, FontStyle.Bold), AppTheme.TextSecondary, new Point(x, 192));
        _txtUsername.PlaceholderText = "Nhập tên đăng nhập (vd: admin)";
        _txtUsername.Location = new Point(x, 214);
        _txtUsername.Size = new Size(fieldWidth, 44);
        _txtUsername.MaxLength = 50;
        _txtUsername.TextChanged += (_, _) => _txtUsername.SetError(false);
        _txtUsername.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _txtPassword.FocusInput();
            }
        };
        _formPanel.Controls.Add(_txtUsername);

        AddLabel("Mật khẩu", AppTheme.Body(9f, FontStyle.Bold), AppTheme.TextSecondary, new Point(x, 276));
        _txtPassword.PlaceholderText = "Nhập mật khẩu";
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.Location = new Point(x, 298);
        _txtPassword.Size = new Size(fieldWidth, 44);
        _txtPassword.MaxLength = 100;
        _txtPassword.TextChanged += (_, _) => _txtPassword.SetError(false);
        _txtPassword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TryLogin();
            }
        };
        _formPanel.Controls.Add(_txtPassword);

        _chkShowPassword.Text = "Hiện mật khẩu";
        _chkShowPassword.Location = new Point(x, 350);
        _chkShowPassword.Size = new Size(140, 24);
        _chkShowPassword.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;
        _formPanel.Controls.Add(_chkShowPassword);

        AddLabel("Quên mật khẩu? Liên hệ quản trị viên để được cấp lại.", AppTheme.Body(8.5f), AppTheme.TextDim, new Point(x + 160, 356), 260);

        _lblError.AutoSize = false;
        _lblError.Location = new Point(x, 386);
        _lblError.Size = new Size(fieldWidth, 38);
        _lblError.Font = AppTheme.Body(9.2f);
        _lblError.ForeColor = Color.FromArgb(252, 165, 165);
        _lblError.BackColor = AppTheme.Bg;
        _lblError.Visible = false;
        _lblError.UseCompatibleTextRendering = false;
        _formPanel.Controls.Add(_lblError);

        _btnLogin.Text = "Đăng nhập";
        _btnLogin.IconGlyph = "\uE72A";
        _btnLogin.IconSize = 10f;
        _btnLogin.Location = new Point(x, 428);
        _btnLogin.Size = new Size(fieldWidth, 48);
        _btnLogin.Font = AppTheme.Body(10.5f, FontStyle.Bold);
        _btnLogin.Click += (_, _) => TryLogin();
        _formPanel.Controls.Add(_btnLogin);

        var demoCard = new RoundedPanel
        {
            Location = new Point(x, 492),
            Size = new Size(fieldWidth, 56),
            CornerRadius = 12,
            FillColor = AppTheme.Card,
            BorderColor = AppTheme.Border,
            Padding = new Padding(0)
        };
        var demoTitle = new Label
        {
            Text = "TÀI KHOẢN DEMO",
            Font = AppTheme.Body(7.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Card,
            AutoSize = true,
            Location = new Point(16, 9),
            UseCompatibleTextRendering = false
        };
        var demoValue = new Label
        {
            Text = "admin / 123456   •   letan / 123456",
            Font = AppTheme.Body(9.5f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Card,
            AutoSize = true,
            Location = new Point(16, 28),
            UseCompatibleTextRendering = false
        };
        var btnFill = new AppButton
        {
            Text = "Điền nhanh",
            Style = AppButtonStyle.Outline,
            Font = AppTheme.Body(8.5f, FontStyle.Bold),
            Width = 96,
            Height = 34,
            CornerRadius = 9,
            Location = new Point(fieldWidth - 108, 11)
        };
        btnFill.Click += (_, _) =>
        {
            _txtUsername.Text = "admin";
            _txtPassword.Text = "123456";
            _lblError.Visible = false;
            _btnLogin.Focus();
        };
        demoCard.Controls.Add(demoTitle);
        demoCard.Controls.Add(demoValue);
        demoCard.Controls.Add(btnFill);
        _formPanel.Controls.Add(demoCard);

        _btnConfig.Text = "Cấu hình kết nối SQL Server";
        _btnConfig.IconGlyph = "\uE713";
        _btnConfig.Style = AppButtonStyle.Ghost;
        _btnConfig.Font = AppTheme.Body(9f, FontStyle.Bold);
        _btnConfig.Width = 230;
        _btnConfig.Height = 36;
        _btnConfig.Location = new Point(x - 10, 562);
        _btnConfig.Click += (_, _) => OpenConnectionConfig();
        _formPanel.Controls.Add(_btnConfig);
    }

    private void TryLogin()
    {
        _lblError.Visible = false;
        _txtUsername.SetError(false);
        _txtPassword.SetError(false);
        _btnLogin.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            var user = _services.Auth.Login(_txtUsername.Text, _txtPassword.Text);
            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (BusinessException ex)
        {
            ShowError(ex.Message, ex.Field);
        }
        catch (SqlException)
        {
            ShowError("Không thể kết nối cơ sở dữ liệu. Hãy kiểm tra SQL Server đang chạy và cấu hình kết nối.", null);
        }
        catch (Exception ex)
        {
            ShowError("Đã xảy ra lỗi không mong muốn: " + ex.Message, null);
        }
        finally
        {
            Cursor = Cursors.Default;
            if (!IsDisposed) _btnLogin.Enabled = true;
        }
    }

    private void ShowError(string message, string? field)
    {
        _lblError.Text = message;
        _lblError.Visible = true;
        if (field == "Username")
        {
            _txtUsername.SetError(true);
            _txtUsername.FocusInput();
        }
        else if (field == "Password")
        {
            _txtPassword.SetError(true);
            _txtPassword.FocusInput();
            _txtPassword.SelectAll();
        }
    }

    private void OpenConnectionConfig()
    {
        using var form = new ConnectionForm(_services);
        if (form.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(form.ResultConnectionString)) return;

        try
        {
            _services = new AppServices(form.ResultConnectionString, _services.Smtp);
            _lblError.ForeColor = Color.FromArgb(74, 222, 128);
            _lblError.Text = "Đã lưu cấu hình kết nối. Hãy đăng nhập để tiếp tục.";
            _lblError.Visible = true;
            _txtPassword.Text = string.Empty;
            _txtUsername.FocusInput();
        }
        catch (Exception ex)
        {
            ShowError("Không thể áp dụng cấu hình: " + ex.Message, null);
        }
    }

    private void BrandPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var bounds = _brandPanel.ClientRectangle;
        using (var bg = new LinearGradientBrush(bounds, Color.FromArgb(40, 23, 12), Color.FromArgb(10, 14, 21), 55f))
            g.FillRectangle(bg, bounds);

        // Họa tiết hình học: vòng tròn & vệt chéo màu cam
        using (var glow = new SolidBrush(Color.FromArgb(30, AppTheme.Primary)))
            g.FillEllipse(glow, 228, 292, 340, 340);
        using (var glow2 = new SolidBrush(Color.FromArgb(16, AppTheme.Primary)))
            g.FillEllipse(glow2, -120, 420, 280, 280);

        for (var i = 0; i < 4; i++)
        {
            using var pen = new Pen(Color.FromArgb(20, AppTheme.Primary), 22f);
            var x = -50 + i * 70;
            g.DrawLine(pen, x, 620, x + 260, 210);
        }
        using (var whitePen = new Pen(Color.FromArgb(9, Color.White), 2f))
        {
            g.DrawLine(whitePen, 0, 410, 430, 410);
        }

        // Logo thương hiệu (mark vector + wordmark)
        BrandLogo.DrawMark(g, new RectangleF(34, 25, 60, 60));
        var brandFont = AppTheme.Display(22f);
        var gymSize = TextRenderer.MeasureText(g, "GYM", brandFont, new Size(300, 60), TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "GYM", brandFont, new Point(106, 27), AppTheme.TextPrimary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "PRO", brandFont, new Point(106 + gymSize.Width - 2, 27), AppTheme.Primary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "F I T N E S S   C L U B", AppTheme.Body(7.8f, FontStyle.Bold), new Point(107, 62), AppTheme.TextMuted, TextFormatFlags.NoPadding);

        // Headline
        TextRenderer.DrawText(g, "KHỎE HƠN.", AppTheme.Display(29f), new Point(34, 160), AppTheme.TextPrimary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "MẠNH HƠN.", AppTheme.Display(29f), new Point(34, 210), AppTheme.Primary, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "MỖI NGÀY.", AppTheme.Display(29f), new Point(34, 260), AppTheme.TextPrimary, TextFormatFlags.NoPadding);

        // Tagline
        TextRenderer.DrawText(g,
            "Nền tảng quản lý hội viên, gói tập, điểm danh và huấn luyện cá nhân cho phòng Gym hiện đại.",
            AppTheme.Body(10f), new Rectangle(36, 328, 330, 62), AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        // Tính năng
        var features = new[]
        {
            "Theo dõi thời hạn gói tập tự động",
            "Điểm danh hội viên trong một chạm",
            "Quản lý hợp đồng & buổi tập PT"
        };
        var y = 428;
        foreach (var feature in features)
        {
            var circle = new Rectangle(36, y, 22, 22);
            AppTheme.FillRounded(g, circle, 11, Color.FromArgb(48, AppTheme.Primary));
            TextRenderer.DrawText(g, "\uE73E", AppTheme.Icon(8f), circle, AppTheme.Primary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, feature, AppTheme.Body(9.8f), new Point(68, y + 2), AppTheme.TextSecondary, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            y += 34;
        }

        TextRenderer.DrawText(g, "© 2026 GymPro  •  WinForms + SQL Server", AppTheme.Body(8.2f),
            new Point(36, 582), AppTheme.TextDim, TextFormatFlags.NoPadding);
    }
}
