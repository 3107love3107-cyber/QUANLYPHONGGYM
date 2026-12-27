using System.Net.Mail;
using System.Text;
using GymPro.Business.Email;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại cấu hình SMTP gửi email nhắc hết hạn (hỗ trợ chế độ mô phỏng ra thư mục email-outbox).</summary>
public sealed class EmailSettingsForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;
    private readonly AppCheckBox _chkSimulation = new();
    private readonly InputBox _txtHost = new();
    private readonly InputBox _txtPort = new();
    private readonly InputBox _txtUsername = new();
    private readonly InputBox _txtPassword = new();
    private readonly InputBox _txtFromEmail = new();
    private readonly InputBox _txtFromName = new();
    private readonly AppCheckBox _chkSsl = new();
    private readonly InputBox _txtTestTo = new();
    private readonly AppButton _btnTest = new();
    private readonly Label _lblSimulationHint = new();
    private readonly AppCheckBox _chkAutoSend = new();
    private readonly AppComboBox _cboDaysBefore = new();
    private readonly AppComboBox _cboHour = new();
    private readonly AppComboBox _cboMinute = new();
    private readonly Label _lblAutoLastRun = new();

    public EmailSettingsForm(AppServices services, User currentUser)
        : base("Cấu hình email nhắc hết hạn", "SMTP dùng để gửi email nhắc gia hạn; chế độ mô phỏng lưu email ra email-outbox", 680, 706, "Lưu cấu hình")
    {
        _services = services;
        _currentUser = currentUser;
        BuildFields();
        LoadSettings(services.Smtp);
    }

    private void BuildFields()
    {
        _chkSimulation.Text = "Chế độ mô phỏng — không gửi thật, lưu email ra thư mục email-outbox";
        _chkSimulation.Location = new Point(0, 0);
        _chkSimulation.Size = new Size(628, 24);
        _chkSimulation.CheckedChanged += (_, _) => UpdateInputState();
        ContentPanel.Controls.Add(_chkSimulation);

        _lblSimulationHint.Text = "Bỏ chọn chế độ mô phỏng để gửi email thật qua máy chủ SMTP (ví dụ Gmail: smtp.gmail.com, cổng 587, bật SSL, dùng App Password).";
        _lblSimulationHint.Font = AppTheme.Body(8.5f);
        _lblSimulationHint.ForeColor = AppTheme.TextMuted;
        _lblSimulationHint.BackColor = AppTheme.Bg;
        _lblSimulationHint.AutoSize = false;
        _lblSimulationHint.Location = new Point(0, 28);
        _lblSimulationHint.Size = new Size(628, 22);
        _lblSimulationHint.AutoEllipsis = true;
        _lblSimulationHint.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblSimulationHint);

        AddLabel("Máy chủ SMTP (Host)", 0, 60);
        _txtHost.Location = new Point(0, 81);
        _txtHost.Size = new Size(360, 40);
        _txtHost.PlaceholderText = "VD: smtp.gmail.com";
        _txtHost.MaxLength = 120;
        ContentPanel.Controls.Add(_txtHost);

        AddLabel("Cổng (Port)", 380, 60);
        _txtPort.Location = new Point(380, 81);
        _txtPort.Size = new Size(248, 40);
        _txtPort.PlaceholderText = "587";
        _txtPort.MaxLength = 5;
        ContentPanel.Controls.Add(_txtPort);

        AddLabel("Tài khoản SMTP", 0, 130);
        _txtUsername.Location = new Point(0, 151);
        _txtUsername.Size = new Size(360, 40);
        _txtUsername.PlaceholderText = "ten@email.com";
        _txtUsername.MaxLength = 120;
        ContentPanel.Controls.Add(_txtUsername);

        AddLabel("Mật khẩu / App Password", 380, 130);
        _txtPassword.Location = new Point(380, 151);
        _txtPassword.Size = new Size(248, 40);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.PlaceholderText = "••••••••";
        _txtPassword.MaxLength = 200;
        ContentPanel.Controls.Add(_txtPassword);

        AddLabel("Email gửi đi (From)", 0, 200);
        _txtFromEmail.Location = new Point(0, 221);
        _txtFromEmail.Size = new Size(360, 40);
        _txtFromEmail.PlaceholderText = "no-reply@gympro.vn";
        _txtFromEmail.MaxLength = 120;
        ContentPanel.Controls.Add(_txtFromEmail);

        AddLabel("Tên hiển thị", 380, 200);
        _txtFromName.Location = new Point(380, 221);
        _txtFromName.Size = new Size(248, 40);
        _txtFromName.PlaceholderText = "GymPro Fitness Club";
        _txtFromName.MaxLength = 100;
        ContentPanel.Controls.Add(_txtFromName);

        _chkSsl.Text = "Sử dụng SSL/TLS khi kết nối SMTP";
        _chkSsl.Location = new Point(0, 272);
        _chkSsl.Size = new Size(360, 24);
        ContentPanel.Controls.Add(_chkSsl);

        AddLabel("Gửi email thử tới", 0, 312);
        _txtTestTo.Location = new Point(0, 333);
        _txtTestTo.Size = new Size(380, 40);
        _txtTestTo.PlaceholderText = "email-nhan-thu@example.com";
        _txtTestTo.MaxLength = 120;
        ContentPanel.Controls.Add(_txtTestTo);

        _btnTest.Text = "Gửi thử";
        _btnTest.IconGlyph = "\uE715";
        _btnTest.Style = AppButtonStyle.Secondary;
        _btnTest.Size = new Size(140, 40);
        _btnTest.Location = new Point(392, 333);
        _btnTest.Click += (_, _) => SendTest();
        ContentPanel.Controls.Add(_btnTest);

        var note = new Label
        {
            Text = "Lưu ý: cấu hình được ghi vào appsettings.json cạnh file chạy. Với Gmail, hãy tạo App Password (mật khẩu ứng dụng) thay vì mật khẩu đăng nhập thông thường.",
            Font = AppTheme.Body(8.4f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(0, 386),
            Size = new Size(628, 36),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(note);

        // ----- Gửi tự động theo lịch -----
        var autoCaption = new Label
        {
            Text = "GỬI TỰ ĐỘNG THEO LỊCH",
            Font = AppTheme.Body(8.4f, FontStyle.Bold),
            ForeColor = AppTheme.Primary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(0, 432),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(autoCaption);

        _chkAutoSend.Text = "Tự động gửi email nhắc hết hạn hằng ngày (khi ứng dụng đang mở)";
        _chkAutoSend.Location = new Point(0, 453);
        _chkAutoSend.Size = new Size(628, 24);
        _chkAutoSend.CheckedChanged += (_, _) => UpdateAutoInputState();
        ContentPanel.Controls.Add(_chkAutoSend);

        AddLabel("Nhắc trước (ngày)", 0, 486);
        foreach (var d in new[] { 3, 7, 14, 30 })
            _cboDaysBefore.Items.Add(new ComboItem<int>(d, $"{d} ngày"));
        _cboDaysBefore.Location = new Point(0, 507);
        _cboDaysBefore.Size = new Size(150, 36);
        ContentPanel.Controls.Add(_cboDaysBefore);

        AddLabel("Giờ gửi", 166, 486);
        for (var h = 0; h < 24; h++)
            _cboHour.Items.Add(new ComboItem<int>(h, $"{h:00}"));
        _cboHour.Location = new Point(166, 507);
        _cboHour.Size = new Size(84, 36);
        ContentPanel.Controls.Add(_cboHour);

        foreach (var m in new[] { 0, 15, 30, 45 })
            _cboMinute.Items.Add(new ComboItem<int>(m, $"{m:00}"));
        _cboMinute.Location = new Point(258, 507);
        _cboMinute.Size = new Size(84, 36);
        ContentPanel.Controls.Add(_cboMinute);

        _lblAutoLastRun.Font = AppTheme.Body(8.3f);
        _lblAutoLastRun.ForeColor = AppTheme.TextMuted;
        _lblAutoLastRun.BackColor = AppTheme.Bg;
        _lblAutoLastRun.AutoSize = false;
        _lblAutoLastRun.Location = new Point(362, 494);
        _lblAutoLastRun.Size = new Size(266, 56);
        _lblAutoLastRun.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblAutoLastRun);
    }

    private void AddLabel(string text, int x, int y)
    {
        var lbl = new Label
        {
            Text = text,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(x, y),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(lbl);
    }

    private void LoadSettings(SmtpSettings s)
    {
        _chkSimulation.Checked = s.SimulationMode;
        _txtHost.Text = s.Host;
        _txtPort.Text = s.Port.ToString();
        _txtUsername.Text = s.Username;
        _txtPassword.Text = s.Password;
        _txtFromEmail.Text = s.FromEmail;
        _txtFromName.Text = s.FromName;
        _chkSsl.Checked = s.EnableSsl;
        _txtTestTo.Text = s.FromEmail;

        var alert = _services.AlertOptions;
        _chkAutoSend.Checked = alert.AutoSendEnabled;
        SelectNearestCombo(_cboDaysBefore, alert.DaysBefore);
        var time = alert.SendTimeSpan;
        SelectCombo(_cboHour, time.Hours);
        SelectCombo(_cboMinute, time.Minutes);
        _lblAutoLastRun.Text = $"Lần chạy gần nhất: {alert.LastRunText}";

        UpdateInputState();
        UpdateAutoInputState();
    }

    /// <summary>Chọn mục gần nhất với giá trị cấu hình (ví dụ cấu hình 10 ngày sẽ hiển thị 7 ngày).</summary>
    private static void SelectNearestCombo(AppComboBox combo, int value)
    {
        var bestIndex = 0;
        var bestDiff = int.MaxValue;
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is not ComboItem<int> item) continue;
            var diff = Math.Abs(item.Value - value);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestIndex = i;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = bestIndex;
    }

    private static void SelectCombo<T>(AppComboBox combo, T value)
    {
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboItem<T> item && EqualityComparer<T>.Default.Equals(item.Value, value))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private void UpdateAutoInputState()
    {
        var on = _chkAutoSend.Checked;
        _cboDaysBefore.Enabled = on;
        _cboHour.Enabled = on;
        _cboMinute.Enabled = on;
    }

    private AlertSettings BuildAlertSettings()
    {
        var existing = _services.AlertOptions;
        var hour = (_cboHour.SelectedItem as ComboItem<int>)?.Value ?? 8;
        var minute = (_cboMinute.SelectedItem as ComboItem<int>)?.Value ?? 0;
        return new AlertSettings
        {
            AutoSendEnabled = _chkAutoSend.Checked,
            DaysBefore = (_cboDaysBefore.SelectedItem as ComboItem<int>)?.Value ?? 7,
            SendTime = $"{hour:00}:{minute:00}",
            LastRunDate = existing.LastRunDate,
            LastRunSummary = existing.LastRunSummary
        };
    }

    private void UpdateInputState()
    {
        var real = !_chkSimulation.Checked;
        _txtHost.ReadOnly = !real;
        _txtPort.ReadOnly = !real;
        _txtUsername.ReadOnly = !real;
        _txtPassword.ReadOnly = !real;
        _chkSsl.Enabled = real;
        _btnTest.Text = _chkSimulation.Checked ? "Tạo email thử" : "Gửi thử";
    }

    private bool TryBuildSettings(out SmtpSettings settings)
    {
        settings = new SmtpSettings
        {
            SimulationMode = _chkSimulation.Checked,
            Host = _txtHost.Text.Trim(),
            Username = _txtUsername.Text.Trim(),
            Password = _txtPassword.Text,
            FromEmail = _txtFromEmail.Text.Trim(),
            FromName = _txtFromName.Text.Trim(),
            EnableSsl = _chkSsl.Checked,
            Port = 587
        };

        if (!int.TryParse(_txtPort.Text.Trim(), out var port) || port is < 1 or > 65535)
        {
            if (!settings.SimulationMode)
            {
                ShowError("Cổng SMTP phải là số từ 1 đến 65535.", _txtPort);
                return false;
            }
            port = 587;
        }
        settings.Port = port;

        if (!IsValidEmail(settings.FromEmail))
        {
            ShowError("Email gửi đi không đúng định dạng.", _txtFromEmail);
            return false;
        }
        if (settings.FromName.Length == 0) settings.FromName = "GymPro";
        if (!settings.SimulationMode && settings.Host.Length == 0)
        {
            ShowError("Vui lòng nhập máy chủ SMTP hoặc bật chế độ mô phỏng.", _txtHost);
            return false;
        }
        return true;
    }

    private static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            var address = new MailAddress(value.Trim());
            return address.Address == value.Trim();
        }
        catch
        {
            return false;
        }
    }

    private void SendTest()
    {
        if (!TryBuildSettings(out var settings)) return;
        var to = _txtTestTo.Text.Trim();
        if (!IsValidEmail(to))
        {
            ShowError("Email nhận thử không đúng định dạng.", _txtTestTo);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var sender = new SmtpEmailSender(settings);
            var html = $@"<!DOCTYPE html><html lang=""vi""><body style=""font-family:'Segoe UI',Arial,sans-serif;background:#0e121a;color:#f8fafc;padding:24px;"">
<div style=""max-width:520px;margin:auto;background:#181f2c;border:1px solid #283446;border-radius:14px;padding:24px;"">
<h2 style=""margin:0 0 8px;color:#f97316;"">GymPro — Email thử cấu hình SMTP</h2>
<p style=""color:#cbd5e1;line-height:1.6;"">Nếu bạn nhận được email này, cấu hình SMTP của GymPro đã hoạt động. Email được gửi lúc {DateTime.Now:HH:mm:ss dd/MM/yyyy}.</p>
<p style=""color:#94a3b8;font-size:13px;"">Đây là email kiểm tra từ hộp thoại Cấu hình email nhắc hết hạn.</p>
</div></body></html>";
            var result = sender.Send(to, "Người nhận thử", "Email thử cấu hình SMTP – GymPro", html);
            if (result.Success)
                ShowNotice(result.Status == "Simulated"
                    ? "Đã tạo email thử ở chế độ mô phỏng: " + result.Message
                    : "Gửi thử thành công: " + result.Message);
            else
                ShowError("Gửi thử thất bại: " + result.Message);
        }
        catch (Exception ex)
        {
            ShowError("Gửi thử thất bại: " + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtHost.SetError(false);
        _txtPort.SetError(false);
        _txtFromEmail.SetError(false);
        if (!TryBuildSettings(out var settings)) return false;

        try
        {
            _services.UpdateSmtpSettings(settings, _currentUser.UserId);
            _services.UpdateAlertSettings(BuildAlertSettings(), _currentUser.UserId);
            return true;
        }
        catch (Exception ex)
        {
            ShowError("Không thể lưu cấu hình email: " + ex.Message);
            return false;
        }
    }
}
