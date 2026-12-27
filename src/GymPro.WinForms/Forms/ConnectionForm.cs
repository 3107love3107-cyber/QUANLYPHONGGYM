using GymPro.Domain.Abstractions;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại cấu hình chuỗi kết nối SQL Server (lưu vào appsettings.json).</summary>
public sealed class ConnectionForm : AppDialog
{
    private readonly AppServices _services;
    private readonly InputBox _txtServer = new();
    private readonly InputBox _txtDatabase = new();
    private readonly InputBox _txtUsername = new();
    private readonly InputBox _txtPassword = new();
    private readonly AppCheckBox _chkWindows = new();
    private readonly AppButton _btnTest = new();

    public string? ResultConnectionString { get; private set; }

    public ConnectionForm(AppServices services)
        : base("Cấu hình kết nối", "Thiết lập máy chủ SQL Server cho GymPro", 580, 562, "Lưu && kết nối")
    {
        _services = services;
        var options = services.GetConnectionOptions();

        ControlsLayout(options);
    }

    private void ControlsLayout(ConnectionOptions options)
    {
        int y = 0;
        y = AddField("Máy chủ SQL Server", _txtServer, y);
        _txtServer.PlaceholderText = @".\SQLEXPRESS hoặc (localdb)\MSSQLLocalDB";

        y = AddField("Cơ sở dữ liệu", _txtDatabase, y);
        _txtDatabase.PlaceholderText = "GymProDB";

        _chkWindows.Text = "Xác thực Windows (Integrated Security)";
        _chkWindows.Location = new Point(0, y + 2);
        _chkWindows.Size = new Size(480, 24);
        _chkWindows.CheckedChanged += (_, _) => UpdateAuthState();
        ContentPanel.Controls.Add(_chkWindows);
        y += 40;

        y = AddField("Tài khoản SQL (nếu không dùng xác thực Windows)", _txtUsername, y);
        _txtUsername.PlaceholderText = "sa";
        y = AddField("Mật khẩu SQL", _txtPassword, y);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.PlaceholderText = "••••••••";

        _txtServer.Text = options.Server;
        _txtDatabase.Text = options.Database;
        _chkWindows.Checked = options.IntegratedSecurity;
        _txtUsername.Text = options.Username ?? string.Empty;
        _txtPassword.Text = options.Password ?? string.Empty;

        _btnTest.Text = "Kiểm tra kết nối";
        _btnTest.IconGlyph = "\uE72C";
        _btnTest.Style = AppButtonStyle.Secondary;
        _btnTest.Location = new Point(0, y + 6);
        _btnTest.Width = 176;
        _btnTest.Height = 40;
        _btnTest.Click += (_, _) => TestConnection();
        ContentPanel.Controls.Add(_btnTest);

        var hint = new Label
        {
            Text = "Mặc định: .\\SQLEXPRESS — CSDL GymProDB. Nhấn \"Kiểm tra kết nối\" trước khi lưu. Cấu hình được ghi vào appsettings.json cạnh file chạy.",
            Font = AppTheme.Body(8.8f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(190, y + 8),
            Size = new Size(338, 46),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(hint);

        UpdateAuthState();
    }

    private int AddField(string label, InputBox input, int y)
    {
        var lbl = new Label
        {
            Text = label,
            Font = AppTheme.Body(9f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(0, y),
            UseCompatibleTextRendering = false
        };
        input.Location = new Point(0, y + 21);
        input.Width = 526;
        input.Height = 40;
        ContentPanel.Controls.Add(lbl);
        ContentPanel.Controls.Add(input);
        return y + 66;
    }

    private void UpdateAuthState()
    {
        var sqlAuth = !_chkWindows.Checked;
        _txtUsername.ReadOnly = !sqlAuth;
        _txtPassword.ReadOnly = !sqlAuth;
    }

    private bool TryBuildOptions(out ConnectionOptions options)
    {
        options = new ConnectionOptions
        {
            Server = _txtServer.Text.Trim(),
            Database = _txtDatabase.Text.Trim(),
            IntegratedSecurity = _chkWindows.Checked,
            Username = _txtUsername.Text.Trim(),
            Password = _txtPassword.Text
        };

        if (options.Server.Length == 0)
        {
            ShowError("Vui lòng nhập tên máy chủ SQL Server.", _txtServer);
            return false;
        }
        if (options.Database.Length == 0)
        {
            ShowError("Vui lòng nhập tên cơ sở dữ liệu.", _txtDatabase);
            return false;
        }
        if (!options.IntegratedSecurity && options.Username.Length == 0)
        {
            ShowError("Vui lòng nhập tài khoản SQL hoặc chọn xác thực Windows.", _txtUsername);
            return false;
        }
        return true;
    }

    private void TestConnection()
    {
        if (!TryBuildOptions(out var options)) return;
        try
        {
            _services.TestConnection(options);
            ShowNotice($"Kết nối thành công tới {options.Server} / {options.Database}.");
        }
        catch (Exception ex)
        {
            ShowError("Không thể kết nối: " + ex.Message);
        }
    }

    protected override bool ValidateAndSave()
    {
        if (!TryBuildOptions(out var options)) return false;
        try
        {
            _services.TestConnection(options);
        }
        catch (Exception ex)
        {
            ShowError("Không thể kết nối tới máy chủ. Chi tiết: " + ex.Message);
            return false;
        }

        var connectionString = _services.BuildConnectionString(options);
        try
        {
            AppServices.SaveConnectionString(connectionString);
        }
        catch (Exception ex)
        {
            ShowError("Kết nối hợp lệ nhưng không thể ghi appsettings.json: " + ex.Message);
            return false;
        }

        ResultConnectionString = connectionString;
        return true;
    }
}
