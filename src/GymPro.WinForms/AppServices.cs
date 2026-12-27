using System.Text.Json;
using System.Text.Json.Nodes;
using GymPro.Business.Email;
using GymPro.Business.Services;
using GymPro.Data;
using GymPro.Data.Repositories;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.WinForms;

/// <summary>
/// Composition root: khởi tạo repository (Data) và service (Business) cho tầng giao diện.
/// UI không bao giờ gọi trực tiếp DbConnection/SqlCommand.
/// </summary>
public sealed class AppServices
{
    public const string DefaultConnectionString =
        @"Server=.\SQLEXPRESS;Database=GymProDB;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly SmtpEmailSender _emailSender;

    public DbConnectionFactory Factory { get; }
    public IDatabaseTester DatabaseTester => Factory;

    public SmtpSettings Smtp { get; private set; }
    public AlertSettings AlertOptions { get; private set; }

    public AuthService Auth { get; }
    public AccessControl Access { get; }
    public MemberService Members { get; }
    public PackageService Packages { get; }
    public MembershipService Memberships { get; }
    public CheckInService CheckIns { get; }
    public TrainerService Trainers { get; }
    public PtService Pt { get; }
    public ScheduleService Schedules { get; }
    public PaymentService Payments { get; }
    public AlertService Alerts { get; }
    public DashboardService Dashboard { get; }
    public ReportService Reports { get; }

    public AppServices(string connectionString, SmtpSettings? smtpSettings = null)
    {
        Factory = new DbConnectionFactory(connectionString);
        Smtp = smtpSettings ?? LoadSmtpSettings();
        AlertOptions = LoadAlertSettings();
        _emailSender = new SmtpEmailSender(Smtp);

        var users = new UserRepository(Factory);
        var members = new MemberRepository(Factory);
        var packages = new PackageRepository(Factory);
        var memberships = new MembershipRepository(Factory);
        var checkIns = new CheckInRepository(Factory);
        var trainers = new TrainerRepository(Factory);
        var pt = new PtRepository(Factory);
        var schedules = new ScheduleRepository(Factory);
        var payments = new PaymentRepository(Factory);
        var alerts = new AlertRepository(Factory);
        var dashboard = new DashboardRepository(Factory);
        var reports = new ReportRepository(Factory);

        Auth = new AuthService(users);
        Access = new AccessControl(users);
        Members = new MemberService(members, memberships, Access);
        Packages = new PackageService(packages, Access);
        Memberships = new MembershipService(memberships, members, packages, Access);
        CheckIns = new CheckInService(checkIns, members, Access);
        Trainers = new TrainerService(trainers, Access);
        Pt = new PtService(pt, members, trainers, Access);
        Schedules = new ScheduleService(schedules, pt, Access);
        Payments = new PaymentService(payments, Access);
        Alerts = new AlertService(memberships, alerts, _emailSender, Access);
        Dashboard = new DashboardService(dashboard, reports);
        Reports = new ReportService(reports, Access);
    }

    public ConnectionOptions GetConnectionOptions()
    {
        var builder = new SqlConnectionStringBuilder(Factory.ConnectionString);
        return new ConnectionOptions
        {
            Server = builder.DataSource,
            Database = builder.InitialCatalog,
            IntegratedSecurity = builder.IntegratedSecurity,
            Username = builder.UserID,
            Password = builder.Password
        };
    }

    public string BuildConnectionString(ConnectionOptions options) => Factory.BuildConnectionString(options);

    public void TestConnection(ConnectionOptions options) => Factory.TestConnection(options);

    public void UpdateSmtpSettings(SmtpSettings settings, int? actorId)
    {
        Access.Demand(actorId, Permissions.ConfigureSystem);
        Smtp = settings;
        _emailSender.UpdateSettings(settings);
        SaveSmtpSettings(settings);
    }

    public void UpdateAlertSettings(AlertSettings settings, int? actorId)
    {
        Access.Demand(actorId, Permissions.ConfigureSystem);
        settings.DaysBefore = Math.Clamp(settings.DaysBefore, 1, 30);
        settings.SendTime = NormalizeSendTime(settings.SendTime);
        if (settings.LastRunDate.HasValue) settings.LastRunDate = settings.LastRunDate.Value.Date;
        AlertOptions = settings;
        SaveAlertSettings(settings);
    }

    /// <summary>
    /// Gọi định kỳ từ timer của MainForm (hoặc từ dòng lệnh <c>--send-alerts</c>): nếu đã bật, đến giờ và chưa chạy trong ngày
    /// thì gửi email nhắc hết hạn rồi ghi nhận ngày chạy vào appsettings.json.
    /// <paramref name="force"/> = true bỏ qua kiểm tra giờ trong ngày (dùng khi Task Scheduler gọi theo lịch riêng).
    /// </summary>
    public AutoSendResult TryRunAutoAlerts(DateTime now, bool force = false)
    {
        var result = Alerts.RunAutoSend(AlertOptions, now, force);
        if (!result.Ran) return result;

        AlertOptions.LastRunDate = now.Date;
        AlertOptions.LastRunSummary = result.SummaryText;
        SaveAlertSettings(AlertOptions);
        return result;
    }

    // ------------------------------------------------------------------ appsettings.json
    private static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    public static string LoadConnectionString()
    {
        var env = Environment.GetEnvironmentVariable("GYMPRO_CONNECTION");
        if (!string.IsNullOrWhiteSpace(env)) return env;

        try
        {
            var root = LoadRoot();
            var value = root["ConnectionStrings"]?["GymPro"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(value)) return value!;
        }
        catch
        {
            // appsettings.json lỗi định dạng -> dùng mặc định
        }

        return DefaultConnectionString;
    }

    public static SmtpSettings LoadSmtpSettings()
    {
        var settings = new SmtpSettings();
        try
        {
            var root = LoadRoot();
            if (root["Smtp"] is JsonObject smtp)
            {
                settings.Host = smtp["Host"]?.GetValue<string>() ?? settings.Host;
                settings.Port = smtp["Port"]?.GetValue<int>() ?? settings.Port;
                settings.Username = smtp["Username"]?.GetValue<string>() ?? settings.Username;
                settings.Password = smtp["Password"]?.GetValue<string>() ?? settings.Password;
                settings.FromEmail = smtp["FromEmail"]?.GetValue<string>() ?? settings.FromEmail;
                settings.FromName = smtp["FromName"]?.GetValue<string>() ?? settings.FromName;
                settings.EnableSsl = smtp["EnableSsl"]?.GetValue<bool>() ?? settings.EnableSsl;
                settings.SimulationMode = smtp["SimulationMode"]?.GetValue<bool>() ?? settings.SimulationMode;
            }
        }
        catch
        {
            // giữ cấu hình mặc định (mô phỏng)
        }
        return settings;
    }

    public static void SaveConnectionString(string connectionString)
    {
        var root = LoadRoot();
        if (root["ConnectionStrings"] is not JsonObject cs) root["ConnectionStrings"] = cs = new JsonObject();
        cs["GymPro"] = connectionString;
        SaveRoot(root);
    }

    public static void SaveSmtpSettings(SmtpSettings settings)
    {
        var root = LoadRoot();
        root["Smtp"] = new JsonObject
        {
            ["Host"] = settings.Host,
            ["Port"] = settings.Port,
            ["Username"] = settings.Username,
            ["Password"] = settings.Password,
            ["FromEmail"] = settings.FromEmail,
            ["FromName"] = settings.FromName,
            ["EnableSsl"] = settings.EnableSsl,
            ["SimulationMode"] = settings.SimulationMode
        };
        SaveRoot(root);
    }

    public static AlertSettings LoadAlertSettings()
    {
        var settings = new AlertSettings();
        try
        {
            var root = LoadRoot();
            if (root["Alerts"] is JsonObject a)
            {
                settings.AutoSendEnabled = a["AutoSendEnabled"]?.GetValue<bool>() ?? settings.AutoSendEnabled;
                settings.DaysBefore = a["DaysBefore"]?.GetValue<int>() ?? settings.DaysBefore;
                settings.SendTime = a["SendTime"]?.GetValue<string>() ?? settings.SendTime;
                settings.LastRunSummary = a["LastRunSummary"]?.GetValue<string>();
                if (DateTime.TryParse(a["LastRunDate"]?.GetValue<string>(), out var last))
                    settings.LastRunDate = last.Date;
            }
        }
        catch
        {
            // giữ cấu hình mặc định (tắt tự động gửi)
        }
        settings.DaysBefore = Math.Clamp(settings.DaysBefore, 1, 30);
        settings.SendTime = NormalizeSendTime(settings.SendTime);
        return settings;
    }

    public static void SaveAlertSettings(AlertSettings settings)
    {
        var root = LoadRoot();
        root["Alerts"] = new JsonObject
        {
            ["AutoSendEnabled"] = settings.AutoSendEnabled,
            ["DaysBefore"] = settings.DaysBefore,
            ["SendTime"] = settings.SendTime,
            ["LastRunDate"] = settings.LastRunDate?.ToString("yyyy-MM-dd") ?? string.Empty,
            ["LastRunSummary"] = settings.LastRunSummary ?? string.Empty
        };
        SaveRoot(root);
    }

    private static string NormalizeSendTime(string? value)
    {
        if (TimeSpan.TryParse(value, out var t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1))
            return $"{t.Hours:00}:{t.Minutes:00}";
        return "08:00";
    }

    private static readonly object ConfigSync = new();

    private static JsonObject LoadRoot()
    {
        lock (ConfigSync)
        {
            try
            {
                if (File.Exists(ConfigPath) && JsonNode.Parse(File.ReadAllText(ConfigPath)) is JsonObject root)
                    return root;
            }
            catch
            {
                // bỏ qua file lỗi
            }
            return new JsonObject();
        }
    }

    private static void SaveRoot(JsonObject root)
    {
        lock (ConfigSync)
        {
            File.WriteAllText(ConfigPath, root.ToJsonString(JsonOptions));
        }
    }
}
