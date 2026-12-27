using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;
using GymPro.Business.Export;
using GymPro.Domain.Models;
using GymPro.WinForms;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Pages;
using GymPro.WinForms.Theme;

namespace GymPro.Shots;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var mode = args.Length > 0 ? args[0] : "screen";
        var outDir = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "shots");
        Directory.CreateDirectory(outDir);

        if (mode == "screen")
        {
            CaptureDesktop(Path.Combine(outDir, "desktop.png"));
            return;
        }
        if (mode == "logo")
        {
            GenerateBrandAssets(args.Length > 1 ? args[1] : ".");
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetDefaultFont(AppTheme.Body(10f));

        var services = new AppServices(AppServices.LoadConnectionString());
        if (mode == "smoke")
        {
            Environment.ExitCode = SmokeTest.Run(services);
            return;
        }
        if (mode == "uismoke")
        {
            Environment.ExitCode = UiSmokeTest.Run(services);
            return;
        }

        var admin = services.Auth.Login("admin", "123456");

        if (mode == "tour")
        {
            RunTour(services, admin, outDir);
        }
    }

    private static void GenerateBrandAssets(string root)
    {
        root = Path.GetFullPath(root);
        var assets = Path.Combine(root, "src", "GymPro.WinForms", "Assets");
        var docs = Path.Combine(root, "docs");
        Directory.CreateDirectory(assets);
        Directory.CreateDirectory(docs);

        var icoPath = Path.Combine(assets, "gympro.ico");
        BrandLogo.SaveIco(icoPath, new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 });
        BrandLogo.SaveMarkPng(Path.Combine(assets, "gympro-mark.png"), 512);

        // Ảnh giới thiệu bộ nhận diện (nền tối) cho tài liệu
        using var bmp = new Bitmap(1200, 560, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 1200, 560), Color.FromArgb(14, 18, 26), Color.FromArgb(10, 14, 21), 35f))
            g.FillRectangle(bg, new Rectangle(0, 0, 1200, 560));
        using (var glow = new SolidBrush(Color.FromArgb(26, AppTheme.Primary)))
            g.FillEllipse(glow, 760, -160, 620, 620);

        BrandLogo.DrawMark(g, new RectangleF(70, 70, 128, 128));
        using var brandFont = new Font("Bahnschrift", 62f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.FromArgb(248, 250, 252));
        using var orange = new SolidBrush(AppTheme.Primary);
        using var muted = new SolidBrush(Color.FromArgb(148, 163, 184));
        using var dim = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var left = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near };
        g.DrawString("GYM", brandFont, white, 226, 72, left);
        var gymW = g.MeasureString("GYM", brandFont).Width;
        g.DrawString("PRO", brandFont, orange, 226 + gymW - 6, 72, left);
        using var tagFont = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString("F I T N E S S   C L U B", tagFont, muted, 232, 152, left);
        using var subFont = new Font("Segoe UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel);
        g.DrawString("Huy hiệu phòng tập thể hình: nắm tay nâng tạ trong vòng tròn — \"Bất cứ lúc nào, bất cứ nơi đâu\".", subFont, muted, 72, 222, left);

        using (var line = new Pen(Color.FromArgb(40, 55, 75), 1.5f))
            g.DrawLine(line, 70, 272, 1130, 272);

        using var capFont = new Font("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString("KÍCH THƯỚC HIỂN THỊ", capFont, dim, 72, 292, left);
        var sizes = new[] { 16, 24, 32, 48, 64, 96 };
        var x = 72f;
        foreach (var s in sizes)
        {
            BrandLogo.DrawMark(g, new RectangleF(x, 350 + (96 - s), s, s));
            using var sizeFont = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            g.DrawString($"{s}px", sizeFont, dim, x, 456, left);
            x += Math.Max(s, 54) + 34;
        }

        // Icon ứng dụng (nền squircle xanh than) trên nền sáng — kiểm tra tương phản
        var lightCard = new RectangleF(760, 318, 150, 150);
        using (var lightPath = new GraphicsPath())
        {
            lightPath.AddArc(lightCard.X, lightCard.Y, 32, 32, 180, 90);
            lightPath.AddArc(lightCard.Right - 32, lightCard.Y, 32, 32, 270, 90);
            lightPath.AddArc(lightCard.Right - 32, lightCard.Bottom - 32, 32, 32, 0, 90);
            lightPath.AddArc(lightCard.X, lightCard.Bottom - 32, 32, 32, 90, 90);
            lightPath.CloseFigure();
            using var fill = new SolidBrush(Color.FromArgb(241, 245, 249));
            g.FillPath(fill, lightPath);
        }
        using (var iconBmp = BrandLogo.RenderIcon(96))
            g.DrawImage(iconBmp, new RectangleF(787, 345, 96, 96));
        g.DrawString("Icon trên nền sáng", capFont, dim, 775, 478, left);

        // Bảng màu thương hiệu
        var swatches = new (string Name, string Hex, Color Color)[]
        {
            ("Orange", "#F97316", Color.FromArgb(249, 115, 22)),
            ("Amber", "#FB923C", Color.FromArgb(251, 146, 60)),
            ("Navy", "#0F172A", Color.FromArgb(15, 23, 42)),
            ("Green", "#22C55E", Color.FromArgb(34, 197, 94))
        };
        using var swNameFont = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var swHexFont = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel);
        var sx = 760f;
        foreach (var sw in swatches)
        {
            using var b = new SolidBrush(sw.Color);
            using var p = new GraphicsPath();
            p.AddArc(sx, 496, 20, 20, 180, 90); p.AddArc(sx + 20, 496, 20, 20, 270, 90);
            p.AddArc(sx + 20, 516, 20, 20, 0, 90); p.AddArc(sx, 516, 20, 20, 90, 90); p.CloseFigure();
            g.FillPath(b, p);
            using var borderPen = new Pen(Color.FromArgb(60, 75, 100), 1f);
            g.DrawPath(borderPen, p);
            g.DrawString(sw.Name, swNameFont, white, sx - 4, 520, left);
            g.DrawString(sw.Hex, swHexFont, muted, sx - 4, 535, left);
            sx += 94;
        }

        var previewPath = Path.Combine(docs, "logo.png");
        bmp.Save(previewPath, ImageFormat.Png);
        Console.WriteLine("Saved " + icoPath);
        Console.WriteLine("Saved " + Path.Combine(assets, "gympro-mark.png"));
        Console.WriteLine("Saved " + previewPath);
    }

    private static void RunTour(AppServices services, User admin, string outDir)
    {
        foreach (var old in Directory.GetFiles(outDir, "*.png")) File.Delete(old);

        // 1. Login
        using (var login = new LoginForm(services))
        {
            login.StartPosition = FormStartPosition.Manual;
            CenterOnScreen(login);
            Capture(login, Path.Combine(outDir, "01_login.png"), 700);
        }

        // 2. MainForm + pages
        var main = new MainForm(services, admin);
        main.StartPosition = FormStartPosition.Manual;
        CenterOnScreen(main);
        main.Show();
        Pump(900);

        CaptureExisting(main, Path.Combine(outDir, "02_dashboard.png"));

        main.NavigateTo("members");
        Pump(700);
        CaptureExisting(main, Path.Combine(outDir, "03_members.png"));

        main.NavigateTo("packages");
        Pump(700);
        CaptureExisting(main, Path.Combine(outDir, "04_packages.png"));

        main.NavigateTo("checkin");
        Pump(700);
        PrepareCheckInLookup(main, "CARD000002");
        Pump(500);
        CaptureExisting(main, Path.Combine(outDir, "05_checkin.png"));

        main.NavigateTo("trainers");
        Pump(700);
        CaptureExisting(main, Path.Combine(outDir, "06_trainers.png"));

        main.NavigateTo("pt");
        Pump(700);
        SelectPtContract(main, "PTC0001");
        Pump(500);
        CaptureExisting(main, Path.Combine(outDir, "07_pt_contracts.png"));

        main.NavigateTo("schedule");
        Pump(800);
        CaptureExisting(main, Path.Combine(outDir, "08_schedule.png"));

        main.NavigateTo("alerts");
        Pump(800);
        CaptureExisting(main, Path.Combine(outDir, "09_alerts.png"));

        main.NavigateTo("reports");
        Pump(700);
        SetReportPreset(main, "last6");
        Pump(1000);
        CaptureExisting(main, Path.Combine(outDir, "10_reports.png"));

        // Xuất báo cáo Excel mẫu (6 tháng gần nhất)
        var exportDir = Path.GetFullPath(Path.Combine(outDir, "..", "exports"));
        Directory.CreateDirectory(exportDir);
        var sampleReport = services.Reports.BuildReport(DateTime.Today.AddMonths(-5), DateTime.Today, admin.UserId);
        var samplePath = Path.Combine(exportDir, "BaoCaoMau_GymPro.xlsx");
        ExcelReportExporter.Export(samplePath, sampleReport);
        Console.WriteLine("Saved " + samplePath);

        main.Close();
        Pump(300);

        // 3. Dialogs
        ShowAndCapture(new MemberDetailForm(services, admin, 6), Path.Combine(outDir, "11_member_detail.png"));
        ShowAndCapture(new MemberDetailForm(services, admin, 6), Path.Combine(outDir, "12_member_payments.png"),
            form => SelectMemberDetailTab(form, 3));
        ShowAndCapture(new RegisterMembershipForm(services, admin, 6), Path.Combine(outDir, "13_register_membership.png"));
        ShowAndCapture(new UpgradePackageForm(services, admin, 6), Path.Combine(outDir, "14_upgrade.png"));
        ShowAndCapture(new MemberCardForm(services, admin, 6), Path.Combine(outDir, "15_member_card.png"));
        ShowAndCapture(new MemberEditForm(services, admin, null), Path.Combine(outDir, "16_member_edit.png"));
        ShowAndCapture(new PackageEditForm(services, admin, null), Path.Combine(outDir, "17_package_edit.png"));
        ShowAndCapture(new TrainerEditForm(services, admin, null), Path.Combine(outDir, "18_trainer_edit.png"));
        ShowAndCapture(new PtContractForm(services, admin), Path.Combine(outDir, "19_pt_contract.png"));
        ShowAndCapture(new PtSessionForm(services, admin, 3), Path.Combine(outDir, "20_pt_session.png"));
        ShowAndCapture(new PtScheduleForm(services, admin), Path.Combine(outDir, "21_schedule_form.png"));
        ShowAndCapture(new EmailSettingsForm(services, admin), Path.Combine(outDir, "22_email_settings.png"));
        ShowAndCapture(new ConnectionForm(services), Path.Combine(outDir, "23_connection.png"));
        ShowAndCapture(new ConfirmDialog("Tạm khóa hội viên",
            "Tạm khóa hội viên Nguyễn Văn An (MEM0001)?\nHội viên sẽ không thể điểm danh hoặc đăng ký gói mới cho đến khi được kích hoạt lại.",
            "Tạm khóa", true, "\uE72E"), Path.Combine(outDir, "24_confirm.png"));
        ShowAndCapture(new ChangePasswordForm(services, admin), Path.Combine(outDir, "25_change_password.png"));

        // 3b. Biên nhận thanh toán + hoàn tiền (dùng giao dịch mẫu của hội viên MEM0006, không lưu thay đổi)
        var tourPayment = services.Payments.GetByMember(6).First();
        ShowAndCapture(new ReceiptForm(services, admin, tourPayment.PaymentId), Path.Combine(outDir, "26_receipt.png"));
        ShowAndCapture(new RefundPaymentForm(services, admin, tourPayment), Path.Combine(outDir, "27_refund_form.png"));

        // 4. Giao diện tài khoản lễ tân (ẩn báo cáo, khóa nút quản trị danh mục)
        var staff = services.Auth.Login("letan", "123456");
        var staffMain = new MainForm(services, staff);
        staffMain.StartPosition = FormStartPosition.Manual;
        CenterOnScreen(staffMain);
        staffMain.Show();
        Pump(900);
        CaptureExisting(staffMain, Path.Combine(outDir, "28_staff_dashboard.png"));
        staffMain.NavigateTo("packages");
        Pump(700);
        CaptureExisting(staffMain, Path.Combine(outDir, "29_staff_packages.png"));
        staffMain.Close();
        Pump(300);

        // 5. Kiểm tra bố cục ở màn hình nhỏ 1366×768
        var small = new MainForm(services, admin);
        small.StartPosition = FormStartPosition.Manual;
        small.Location = new Point(40, 40);
        small.Size = new Size(1366, 768);
        small.Show();
        Pump(900);
        CaptureExisting(small, Path.Combine(outDir, "30_small_screen.png"));
        small.Close();
        Pump(300);

        Console.WriteLine("Tour completed: " + Path.GetFullPath(outDir));
    }

    private static void SelectMemberDetailTab(Form form, int index)
    {
        var method = typeof(MemberDetailForm).GetMethod("SelectTab", BindingFlags.Instance | BindingFlags.NonPublic);
        method?.Invoke(form, new object[] { index });
    }

    private static void PrepareCheckInLookup(MainForm main, string keyword)
    {
        var pagesField = typeof(MainForm).GetField("_pages", BindingFlags.Instance | BindingFlags.NonPublic);
        if (pagesField?.GetValue(main) is not Dictionary<string, UserControl> pages) return;
        if (!pages.TryGetValue("checkin", out var page) || page is not CheckInPage checkIn) return;

        var searchField = typeof(CheckInPage).GetField("_txtSearch", BindingFlags.Instance | BindingFlags.NonPublic);
        if (searchField?.GetValue(checkIn) is GymPro.WinForms.Controls.InputBox search)
            search.Text = keyword;
        var lookup = typeof(CheckInPage).GetMethod("Lookup", BindingFlags.Instance | BindingFlags.NonPublic);
        lookup?.Invoke(checkIn, null);
    }

    private static void SelectPtContract(MainForm main, string contractCode)
    {
        var pagesField = typeof(MainForm).GetField("_pages", BindingFlags.Instance | BindingFlags.NonPublic);
        if (pagesField?.GetValue(main) is not Dictionary<string, UserControl> pages) return;
        if (!pages.TryGetValue("pt", out var page) || page is not PtPage ptPage) return;

        var gridField = typeof(PtPage).GetField("_contractGrid", BindingFlags.Instance | BindingFlags.NonPublic);
        if (gridField?.GetValue(ptPage) is not GymPro.WinForms.Controls.GridSurface surface) return;

        foreach (DataGridViewRow row in surface.Grid.Rows)
        {
            if (row.DataBoundItem is PtContractDetail c && c.ContractCode == contractCode)
            {
                surface.Grid.ClearSelection();
                row.Selected = true;
                surface.Grid.CurrentCell = row.Cells[0];
                break;
            }
        }
    }

    private static void SetReportPreset(MainForm main, string presetValue)
    {
        var pagesField = typeof(MainForm).GetField("_pages", BindingFlags.Instance | BindingFlags.NonPublic);
        if (pagesField?.GetValue(main) is not Dictionary<string, UserControl> pages) return;
        if (!pages.TryGetValue("reports", out var page) || page is not ReportsPage reports) return;

        var comboField = typeof(ReportsPage).GetField("_cboPreset", BindingFlags.Instance | BindingFlags.NonPublic);
        if (comboField?.GetValue(reports) is not GymPro.WinForms.Controls.AppComboBox combo) return;
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is GymPro.WinForms.Controls.ComboItem<string> item && item.Value == presetValue)
            {
                combo.SelectedIndex = i;
                break;
            }
        }
    }

    private static void ShowAndCapture(Form form, string path, Action<Form>? prepare = null)
    {
        form.StartPosition = FormStartPosition.Manual;
        CenterOnScreen(form);
        form.Show();
        Pump(750);
        if (prepare is not null)
        {
            prepare(form);
            Pump(400);
        }
        CaptureExisting(form, path);
        form.Close();
        Pump(250);
    }

    private static void CenterOnScreen(Form form)
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040);
        form.Location = new Point(area.Left + Math.Max(0, (area.Width - form.Width) / 2),
            area.Top + Math.Max(0, (area.Height - form.Height) / 2));
    }

    private static void Capture(Form form, string path, int delayMs)
    {
        form.Show();
        form.BringToFront();
        form.Activate();
        Pump(delayMs);
        CaptureExisting(form, path);
        form.Close();
        Pump(200);
    }

    private static void CaptureExisting(Form form, string path)
    {
        form.BringToFront();
        form.Activate();
        Pump(280);
        // Vẽ trực tiếp nội dung form (WM_PRINT) để ảnh không phụ thuộc cửa sổ nào đang che phía trước
        // hay phiên làm việc có bị khóa hay không.
        var width = Math.Max(1, form.Width);
        var height = Math.Max(1, form.Height);
        using var bmp = new Bitmap(width, height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, width, height));
        bmp.Save(path, ImageFormat.Png);
        Console.WriteLine("Saved " + path);
    }

    private static void Pump(int milliseconds)
    {
        var end = Environment.TickCount64 + milliseconds;
        while (Environment.TickCount64 < end)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
        Application.DoEvents();
    }

    private static void CaptureDesktop(string path)
    {
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1280, 720);
        using var bmp = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(bmp))
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bmp.Save(path, ImageFormat.Png);
        Console.WriteLine("Saved " + path);
    }
}
