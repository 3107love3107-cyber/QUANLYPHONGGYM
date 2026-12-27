using GymPro.WinForms.Forms;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Chế độ dòng lệnh cho Windows Task Scheduler: GymPro.exe --send-alerts
        if (args.Any(a => string.Equals(a, "--send-alerts", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = RunAutoAlertsCli();
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetDefaultFont(AppTheme.Body(10f));

        var services = new AppServices(AppServices.LoadConnectionString());

        while (true)
        {
            using var login = new LoginForm(services);
            if (login.ShowDialog() != DialogResult.OK || login.AuthenticatedUser is null)
                break;

            services = login.Services;
            using var main = new MainForm(services, login.AuthenticatedUser);
            Application.Run(main);

            if (!main.LogoutRequested)
                break;
        }
    }

    /// <summary>
    /// Chế độ dòng lệnh cho Windows Task Scheduler: gửi email nhắc hết hạn tự động một lần rồi thoát.
    /// Bỏ qua kiểm tra giờ trong ngày (lịch do Task Scheduler quyết định) nhưng vẫn tôn trọng bật/tắt
    /// và quy tắc mỗi ngày chỉ chạy một lần. Kết quả ghi nối tiếp vào alert-run.log cạnh file chạy.
    /// </summary>
    private static int RunAutoAlertsCli()
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "alert-run.log");
        try
        {
            var services = new AppServices(AppServices.LoadConnectionString());
            var result = services.TryRunAutoAlerts(DateTime.Now, force: true);
            File.AppendAllText(logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {(result.Ran ? "Đã chạy" : "Bỏ qua")}: {result.SummaryText}{Environment.NewLine}");
            return 0;
        }
        catch (Exception ex)
        {
            try
            {
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] LỖI: {ex.Message}{Environment.NewLine}");
            }
            catch
            {
                // không ghi được log thì bỏ qua, vẫn trả mã lỗi
            }
            return 1;
        }
    }
}
