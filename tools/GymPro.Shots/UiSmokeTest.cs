using System.Reflection;
using System.Windows.Forms;
using GymPro.Domain.Models;
using GymPro.WinForms;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Forms;
using GymPro.WinForms.Pages;

namespace GymPro.Shots;

/// <summary>Kiểm thử khói giao diện: đăng nhập, điểm danh bằng mã thẻ, lọc/tìm kiếm, báo cáo, cảnh báo email, nâng cấp, lịch tập, thẻ QR.</summary>
internal static class UiSmokeTest
{
    private static int _passed;
    private static int _failed;

    public static int Run(AppServices services)
    {
        _passed = 0;
        _failed = 0;

        var testPhone = "0999999998";
        var existing = services.Members.Search(testPhone, null).FirstOrDefault();
        if (existing is not null) CleanupMember(services, existing.MemberId);
        try { DeleteUiCheckIns(services); } catch { /* bỏ qua */ }
        var maxLogId = services.Alerts.GetRecentLogs(1).FirstOrDefault()?.LogId ?? 0;

        try
        {
            // 1. Đăng nhập qua form thật
            using (var login = new LoginForm(services))
            {
                login.StartPosition = FormStartPosition.Manual;
                login.Location = new Point(200, 150);
                login.Show();
                Pump(300);
                Field<InputBox>(login, "_txtUsername").Text = "admin";
                Field<InputBox>(login, "_txtPassword").Text = "123456";
                Field<AppButton>(login, "_btnLogin").PerformClick();
                Pump(400);
                Check("LoginForm đăng nhập thành công", login.AuthenticatedUser is { Role: "Admin" });
                if (login.Visible) login.Hide();
            }

            var admin = services.Auth.Login("admin", "123456");
            var staff = services.Auth.Login("letan", "123456");
            var main = new MainForm(services, admin);
            main.StartPosition = FormStartPosition.Manual;
            main.Location = new Point(160, 80);
            main.Show();
            Pump(700);

            // 2. Điểm danh qua UI bằng mã thẻ QR (CardCode)
            main.NavigateTo("checkin");
            Pump(500);
            var pages = Field<Dictionary<string, UserControl>>(main, "_pages");
            var checkInPage = (CheckInPage)pages["checkin"];
            Field<InputBox>(checkInPage, "_txtSearch").Text = "CARD000002";
            Field<InputBox>(checkInPage, "_txtNote").Text = "Smoke UI";
            Invoke(checkInPage, "Lookup");
            Pump(300);
            Check("Quét mã thẻ QR tra cứu đúng hội viên", Field<MemberOverview?>(checkInPage, "_currentMember")?.MemberCode == "MEM0002");
            Check("Nút Điểm danh được bật khi gói hợp lệ", Field<AppButton>(checkInPage, "_btnCheckIn").Enabled);
            Field<AppButton>(checkInPage, "_btnCheckIn").PerformClick();
            Pump(700);
            var opened = services.CheckIns.GetOpen().FirstOrDefault(x => x.MemberId == 2);
            Check("Click Điểm danh tạo lượt check-in", opened is not null);
            if (opened is not null)
            {
                var openGrid = Field<GridSurface>(checkInPage, "_openGrid");
                foreach (DataGridViewRow row in openGrid.Grid.Rows)
                {
                    if (row.DataBoundItem is AttendanceDetail a && a.MemberId == 2)
                    {
                        openGrid.Grid.ClearSelection();
                        row.Selected = true;
                        openGrid.Grid.CurrentCell = row.Cells[0];
                        break;
                    }
                }
                Pump(200);
                Field<AppButton>(checkInPage, "_btnCheckout").PerformClick();
                Pump(700);
                Check("Click Check-out đóng lượt điểm danh", services.CheckIns.GetOpen().All(x => x.MemberId != 2));
            }

            // 3. Lọc + tìm kiếm có debounce ở trang Hội viên
            main.NavigateTo("members");
            Pump(500);
            var membersPage = (MembersPage)pages["members"];
            var membersGrid = Field<GridSurface>(membersPage, "_grid");
            var totalRows = membersGrid.Grid.Rows.Count;
            Check("Trang Hội viên tải danh sách", totalRows >= 28);
            var statusCombo = Field<AppComboBox>(membersPage, "_cboStatus");
            statusCombo.SelectedIndex = 1; // Đang hoạt động
            Pump(500);
            Check("Lọc trạng thái Đang hoạt động", membersGrid.Grid.Rows.Count == 26, $"rows={membersGrid.Grid.Rows.Count}");
            Field<InputBox>(membersPage, "_txtSearch").Text = "MEM0001";
            Pump(700);
            Check("Tìm kiếm có debounce trả đúng 1 kết quả", membersGrid.Grid.Rows.Count == 1
                && membersGrid.Grid.Rows[0].DataBoundItem is MemberOverview { MemberCode: "MEM0001" }, $"rows={membersGrid.Grid.Rows.Count}");
            Field<InputBox>(membersPage, "_txtSearch").Text = string.Empty;
            statusCombo.SelectedIndex = 0;
            Pump(600);

            // 4. Lịch tập PT + Cảnh báo hết hạn (gửi email mô phỏng)
            main.NavigateTo("schedule");
            Pump(600);
            var schedulePage = (SchedulePage)pages["schedule"];
            var scheduleGrid = Field<GridSurface>(schedulePage, "_grid");
            Check("Trang Lịch tập PT tải danh sách lịch", scheduleGrid.Grid.Rows.Count >= 9, $"rows={scheduleGrid.Grid.Rows.Count}");

            main.NavigateTo("alerts");
            Pump(700);
            var alertsPage = (AlertsPage)pages["alerts"];
            var alertsGrid = Field<GridSurface>(alertsPage, "_grid");
            Check("Trang Cảnh báo hết hạn tải danh sách", alertsGrid.Grid.Rows.Count >= 5, $"rows={alertsGrid.Grid.Rows.Count}");
            var sendSelected = Field<AppButton>(alertsPage, "_btnSendSelected");
            Check("Nút gửi email cho hội viên được bật", sendSelected.Enabled);
            sendSelected.PerformClick();
            Pump(800);
            var latestLog = services.Alerts.GetRecentLogs(1).FirstOrDefault();
            Check("Click gửi email nhắc tạo log mới", latestLog is not null && latestLog.LogId > maxLogId && latestLog.Status is "Simulated" or "Sent",
                latestLog is null ? "null" : $"{latestLog.LogId}/{latestLog.Status}");

            // 5. Báo cáo đổi kỳ + tỷ lệ tái đăng ký
            main.NavigateTo("reports");
            Pump(600);
            var reportsPage = (ReportsPage)pages["reports"];
            Field<AppComboBox>(reportsPage, "_cboPreset").SelectedIndex = 3; // 6 tháng gần nhất
            Pump(1000);
            var reportData = Field<ReportData?>(reportsPage, "_currentData");
            Check("Đổi kỳ báo cáo 6 tháng cập nhật dữ liệu", reportData is not null && reportData.Monthly.Count == 6 && reportData.Summary.TotalRevenue > 0);
            Check("Báo cáo có dữ liệu biểu đồ tỷ lệ tái đăng ký", reportData is not null && reportData.RenewalRates.Count == 6
                && reportData.RenewalRates.Any(r => r.DueMembers > 0));

            main.Close();
            Pump(300);

            // 6. Validate + lưu form thêm hội viên
            var editForm = new MemberEditForm(services, admin, null);
            editForm.StartPosition = FormStartPosition.Manual;
            editForm.Location = new Point(400, 160);
            editForm.Show();
            Pump(400);

            // 6b. Kiểm tra popup lịch (DateInput) và popup dropdown (AppComboBox)
            var dobInput = Field<DateInput>(editForm, "_dtpDob");
            Invoke(dobInput, "OpenPopup");
            Pump(350);
            var calendarPopup = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().Name == "CalendarPopup");
            Check("Mở popup lịch tùy biến", calendarPopup is { Visible: true });
            if (calendarPopup is not null)
            {
                var dayButtons = (Array)calendarPopup.GetType().GetField("_dayButtons", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(calendarPopup)!;
                var before = dobInput.Value;
                var target = dayButtons.Cast<object>().Cast<Button>().FirstOrDefault(b => b.Enabled && b.Text != before.Day.ToString());
                target?.PerformClick();
                Pump(300);
                Check("Chọn ngày trong popup cập nhật giá trị", target is not null && dobInput.Value.Day.ToString() == target.Text && dobInput.Value != before,
                    $"{before:dd/MM} -> {dobInput.Value:dd/MM}");
            }

            var genderCombo = Field<AppComboBox>(editForm, "_cboGender");
            Invoke(genderCombo, "OpenPopup");
            Pump(350);
            var comboPopup = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().Name == "ComboPopup");
            Check("Mở popup dropdown tùy biến", comboPopup is { Visible: true });
            if (comboPopup is not null)
            {
                var listBox = (ListBox)comboPopup.GetType().GetField("_list", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(comboPopup)!;
                var nuIndex = -1;
                for (var i = 0; i < listBox.Items.Count; i++)
                    if (listBox.Items[i]?.ToString() == "Nữ") { nuIndex = i; break; }
                if (nuIndex >= 0)
                {
                    listBox.SelectedIndex = nuIndex;
                    InvokeWith(comboPopup, "Choose", nuIndex);
                    Pump(300);
                }
                Check("Chọn mục trong popup cập nhật SelectedIndex", genderCombo.SelectedIndex == nuIndex && genderCombo.SelectedItem?.ToString() == "Nữ");
            }

            var saveButton = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(editForm) as AppButton;
            saveButton!.PerformClick();
            Pump(250);
            Check("Form chặn lưu khi thiếu họ tên", editForm.SavedMemberId == 0 && editForm.Visible);

            Field<InputBox>(editForm, "_txtFullName").Text = "Hội Viên UI Test";
            Field<InputBox>(editForm, "_txtPhone").Text = testPhone;
            Field<InputBox>(editForm, "_txtEmail").Text = "ui.test@gympro.vn";
            saveButton.PerformClick();
            Pump(600);
            Check("Form lưu hội viên mới (kèm mã thẻ QR)", editForm.SavedMemberId > 0 && !editForm.Visible
                && services.Members.GetById(editForm.SavedMemberId)?.CardCode.StartsWith("CARD") == true);
            var newMemberId = editForm.SavedMemberId;
            editForm.Dispose();

            if (newMemberId > 0)
            {
                // 7. Đăng ký gói qua form thật cho hội viên vừa tạo
                var registerForm = new RegisterMembershipForm(services, admin, newMemberId);
                registerForm.StartPosition = FormStartPosition.Manual;
                registerForm.Location = new Point(420, 140);
                registerForm.Show();
                Pump(500);
                var saveMembership = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(registerForm) as AppButton;
                Check("Nút xác nhận đăng ký được bật khi preview hợp lệ", saveMembership is { Enabled: true });
                saveMembership!.PerformClick();
                Pump(700);
                Check("Form đăng ký gói tạo giao dịch + thanh toán", registerForm.NewMembership is { EffectiveStatus: "Active" }
                    && services.Payments.GetByMember(newMemberId).Any(p => p.PaymentType == "Membership"));
                if (registerForm.Visible) registerForm.Hide();
                registerForm.Dispose();

                // 8. Nâng cấp gói qua form thật
                var upgradeForm = new UpgradePackageForm(services, admin, newMemberId);
                upgradeForm.StartPosition = FormStartPosition.Manual;
                upgradeForm.Location = new Point(430, 120);
                upgradeForm.Show();
                Pump(500);
                var eligible = Field<List<MembershipPackage>>(upgradeForm, "_eligible");
                Check("Form nâng cấp lọc đúng gói cao hơn", eligible.Count >= 3 && eligible.All(p => p.PackageCode != "GYM01"), $"eligible={eligible.Count}");
                var saveUpgrade = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(upgradeForm) as AppButton;
                Check("Nút xác nhận nâng cấp được bật", saveUpgrade is { Enabled: true });
                saveUpgrade!.PerformClick();
                Pump(700);
                Check("Form nâng cấp tạo gói mới + thanh toán chênh lệch", upgradeForm.NewMembership is { EffectiveStatus: "Active" }
                    && upgradeForm.NewMembership.PackageName == "Gói Quý"
                    && services.Payments.GetByMember(newMemberId).Any(p => p.PaymentType == "Upgrade"));
                if (upgradeForm.Visible) upgradeForm.Hide();
                upgradeForm.Dispose();

                // 9. Tạo hợp đồng PT + xếp lịch qua form thật
                var trainer = services.Trainers.GetActive().First();
                services.Pt.CreateContract(newMemberId, trainer.TrainerId, DateTime.Today, DateTime.Today.AddDays(30), 2, 800000m, "Cash", "UI test PT", admin.UserId);
                var scheduleForm = new PtScheduleForm(services, admin);
                scheduleForm.StartPosition = FormStartPosition.Manual;
                scheduleForm.Location = new Point(440, 130);
                scheduleForm.Show();
                Pump(500);
                var contracts = Field<List<PtContractDetail>>(scheduleForm, "_contracts");
                Check("Form xếp lịch tải hợp đồng còn buổi trống", contracts.Count >= 1 && contracts.Any(c => c.MemberId == newMemberId));
                var saveSchedule = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(scheduleForm) as AppButton;
                Check("Nút xếp lịch được bật với dữ liệu mặc định hợp lệ", saveSchedule is { Enabled: true });
                saveSchedule!.PerformClick();
                Pump(700);
                Check("Form xếp lịch tạo lịch tập mới", scheduleForm.NewScheduleId > 0 && scheduleForm.NewSchedule is { Status: "Scheduled" },
                    scheduleForm.NewSchedule?.Status ?? "null");
                if (scheduleForm.Visible) scheduleForm.Hide();
                scheduleForm.Dispose();
            }

            // 10. Hồ sơ hội viên: 4 tab + dữ liệu thanh toán
            var detailForm = new MemberDetailForm(services, admin, 6);
            detailForm.StartPosition = FormStartPosition.Manual;
            detailForm.Location = new Point(380, 120);
            detailForm.Show();
            Pump(500);
            var tabButtons = Field<List<TabButton>>(detailForm, "_tabButtons");
            var paymentGrid = Field<GridSurface>(detailForm, "_paymentGrid");
            Check("Hồ sơ hội viên có tab Thanh toán với dữ liệu", tabButtons.Count == 4 && paymentGrid.Grid.Rows.Count > 0,
                $"tabs={tabButtons.Count}, rows={paymentGrid.Grid.Rows.Count}");
            if (detailForm.Visible) detailForm.Hide();
            detailForm.Dispose();

            // 11. Thẻ hội viên + mã QR
            var cardForm = new MemberCardForm(services, admin, 6);
            cardForm.StartPosition = FormStartPosition.Manual;
            cardForm.Location = new Point(360, 130);
            cardForm.Show();
            Pump(600);
            var cardBitmap = Field<Bitmap?>(cardForm, "_cardBitmap");
            Check("MemberCardForm tạo ảnh thẻ có mã QR", cardBitmap is not null && cardBitmap.Width == 1012 && cardBitmap.Height == 638
                && Field<AppButton>(cardForm, "_btnPrint").Enabled);
            if (cardForm.Visible) cardForm.Hide();
            cardForm.Dispose();

            // 11b. Cấu hình gửi email tự động qua form thật
            var emailForm = new EmailSettingsForm(services, admin);
            emailForm.StartPosition = FormStartPosition.Manual;
            emailForm.Location = new Point(440, 140);
            emailForm.Show();
            Pump(400);
            Field<AppCheckBox>(emailForm, "_chkAutoSend").Checked = true;
            var cboDays = Field<AppComboBox>(emailForm, "_cboDaysBefore");
            for (var i = 0; i < cboDays.Items.Count; i++)
            {
                if (cboDays.Items[i]?.ToString() == "14 ngày") { cboDays.SelectedIndex = i; break; }
            }
            Field<AppComboBox>(emailForm, "_cboHour").SelectedIndex = 7;
            Field<AppComboBox>(emailForm, "_cboMinute").SelectedIndex = 2;
            var saveEmail = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(emailForm) as AppButton;
            saveEmail!.PerformClick();
            Pump(500);
            Check("Form cấu hình email lưu gửi tự động (bật, 14 ngày, 07:30)", !emailForm.Visible
                && services.AlertOptions is { AutoSendEnabled: true, DaysBefore: 14, SendTime: "07:30" },
                $"{services.AlertOptions.AutoSendEnabled}/{services.AlertOptions.DaysBefore}/{services.AlertOptions.SendTime}");
            if (emailForm.Visible) emailForm.Hide();
            emailForm.Dispose();
            services.UpdateAlertSettings(new AlertSettings(), admin.UserId);

            // 11c. Biên nhận thanh toán
            var receiptPayment = services.Payments.GetByMember(6).First();
            var receiptForm = new ReceiptForm(services, admin, receiptPayment.PaymentId);
            receiptForm.StartPosition = FormStartPosition.Manual;
            receiptForm.Location = new Point(420, 120);
            receiptForm.Show();
            Pump(500);
            var receiptBitmap = Field<Bitmap?>(receiptForm, "_bitmap");
            Check("ReceiptForm tạo ảnh biên nhận 760×1000 + nút In bật", receiptBitmap is not null
                && receiptBitmap.Width == 760 && receiptBitmap.Height == 1000
                && Field<AppButton>(receiptForm, "_btnPrint").Enabled);
            if (receiptForm.Visible) receiptForm.Hide();
            receiptForm.Dispose();

            // 11d. Hộp thoại quét QR bằng camera (máy không có camera vẫn phải mở được và báo hướng dẫn)
            var scanForm = new QrScanForm();
            scanForm.StartPosition = FormStartPosition.Manual;
            scanForm.Location = new Point(430, 150);
            scanForm.Show();
            Pump(900);
            var scanStatus = Field<Label>(scanForm, "_lblStatus").Text;
            Check("QrScanForm mở hộp thoại quét camera (thiếu camera báo hướng dẫn dùng đầu đọc USB)", scanForm.Visible
                && !string.IsNullOrWhiteSpace(scanStatus), scanStatus);
            if (scanForm.Visible) scanForm.Close();
            scanForm.Dispose();

            // 11e. Hoàn tiền qua form thật (dùng giao dịch của hội viên test để không đụng dữ liệu mẫu)
            if (newMemberId > 0)
            {
                var payForRefund = services.Payments.GetByMember(newMemberId).First(p => !p.IsRefunded);
                var refundForm = new RefundPaymentForm(services, admin, payForRefund);
                refundForm.StartPosition = FormStartPosition.Manual;
                refundForm.Location = new Point(460, 180);
                refundForm.Show();
                Pump(400);
                Field<InputBox>(refundForm, "_txtReason").Text = "UI test hoàn tiền";
                var saveRefund = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(refundForm) as AppButton;
                saveRefund!.PerformClick();
                Pump(600);
                var refundedAfter = services.Payments.GetById(payForRefund.PaymentId);
                Check("Form hoàn tiền chuyển giao dịch sang Đã hoàn tiền", refundForm.Refunded && !refundForm.Visible
                    && refundedAfter is { IsRefunded: true } && refundedAfter.RefundReason == "UI test hoàn tiền",
                    refundedAfter?.PaymentStatusText ?? "null");
                if (refundForm.Visible) refundForm.Hide();
                refundForm.Dispose();

                var detailAdmin = new MemberDetailForm(services, admin, newMemberId);
                detailAdmin.StartPosition = FormStartPosition.Manual;
                detailAdmin.Location = new Point(380, 120);
                detailAdmin.Show();
                Pump(500);
                InvokeWith(detailAdmin, "SelectTab", 3);
                Pump(300);
                var payGrid = Field<GridSurface>(detailAdmin, "_paymentGrid");
                var hasRefundedRow = payGrid.Grid.Rows.Cast<DataGridViewRow>().Any(r => r.DataBoundItem is PaymentDetail { IsRefunded: true });
                Check("Tab Thanh toán hiển thị giao dịch đã hoàn tiền + nút In biên nhận bật", hasRefundedRow
                    && Field<AppButton>(detailAdmin, "_btnReceipt").Enabled);
                if (detailAdmin.Visible) detailAdmin.Hide();
                detailAdmin.Dispose();

                var detailStaff = new MemberDetailForm(services, staff, newMemberId);
                detailStaff.StartPosition = FormStartPosition.Manual;
                detailStaff.Location = new Point(390, 130);
                detailStaff.Show();
                Pump(500);
                InvokeWith(detailStaff, "SelectTab", 3);
                Pump(300);
                Check("Lễ tân không được hoàn tiền (nút Hoàn tiền bị khóa)", !Field<AppButton>(detailStaff, "_btnRefund").Enabled);
                if (detailStaff.Visible) detailStaff.Hide();
                detailStaff.Dispose();
            }

            // 12. Đổi mật khẩu qua form thật (tài khoản letan)
            var pwdForm = new ChangePasswordForm(services, staff);
            pwdForm.StartPosition = FormStartPosition.Manual;
            pwdForm.Location = new Point(460, 200);
            pwdForm.Show();
            Pump(400);
            var savePwd = typeof(AppDialog).GetProperty("SaveButton", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(pwdForm) as AppButton;
            Field<InputBox>(pwdForm, "_txtCurrent").Text = "sai-mat-khau";
            Field<InputBox>(pwdForm, "_txtNew").Text = "letan2026";
            Field<InputBox>(pwdForm, "_txtConfirm").Text = "letan2026";
            savePwd!.PerformClick();
            Pump(300);
            Check("Form đổi mật khẩu chặn khi sai mật khẩu hiện tại", pwdForm.Visible);
            Field<InputBox>(pwdForm, "_txtCurrent").Text = "123456";
            savePwd.PerformClick();
            Pump(500);
            Check("Form đổi mật khẩu thành công + đăng nhập bằng mật khẩu mới", !pwdForm.Visible
                && services.Auth.Login("letan", "letan2026").UserId == staff.UserId);
            pwdForm.Dispose();
            ResetStaffPassword(services);

            // 13. Giao diện tài khoản lễ tân: ẩn báo cáo + khóa nút quản trị danh mục
            var staffMain = new MainForm(services, staff);
            staffMain.StartPosition = FormStartPosition.Manual;
            staffMain.Location = new Point(180, 90);
            staffMain.Show();
            Pump(700);
            var navList = (System.Collections.IList)typeof(MainForm)
                .GetField("_navEntries", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(staffMain)!;
            var navKeys = new List<string>();
            foreach (var item in navList)
                navKeys.Add((string)item!.GetType().GetProperty("Key")!.GetValue(item)!);
            Check("Tài khoản lễ tân không thấy mục Báo cáo trên sidebar", !navKeys.Contains("reports") && navKeys.Count == 8,
                string.Join(",", navKeys));
            staffMain.NavigateTo("reports");
            Pump(400);
            var staffPages = Field<Dictionary<string, UserControl>>(staffMain, "_pages");
            Check("Lễ tân bị chặn truy cập trang Báo cáo", !staffPages.ContainsKey("reports"));
            staffMain.NavigateTo("packages");
            Pump(600);
            var staffPackages = (PackagesPage)staffPages["packages"];
            Check("Trang Gói tập khóa nút thêm/sửa/ngừng bán với lễ tân",
                !Field<AppButton>(staffPackages, "_btnNew").Enabled
                && !Field<AppButton>(staffPackages, "_btnEdit").Enabled
                && !Field<AppButton>(staffPackages, "_btnToggle").Enabled);
            staffMain.NavigateTo("alerts");
            Pump(600);
            var staffAlerts = (AlertsPage)staffPages["alerts"];
            Check("Trang Cảnh báo khóa nút cấu hình email với lễ tân",
                !Field<AppButton>(staffAlerts, "_btnConfig").Enabled
                && Field<AppButton>(staffAlerts, "_btnSendSelected").Enabled);
            staffMain.Close();
            Pump(300);
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine("FAIL  Ngoại lệ ngoài dự kiến: " + ex);
        }
        finally
        {
            DeleteUiCheckIns(services);
            var testMember = services.Members.Search(testPhone, null).FirstOrDefault();
            if (testMember is not null) CleanupMember(services, testMember.MemberId);
            DeleteLogsAfter(services, maxLogId);
            ResetStaffPassword(services);
        }

        Console.WriteLine($"KẾT QUẢ UI SMOKE TEST: {_passed} đạt, {_failed} lỗi");
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(string name, bool condition, string? detail = null)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        else
        {
            _failed++;
            Console.WriteLine("FAIL  " + name + (detail is null ? string.Empty : "  :: " + detail));
        }
    }

    private static T Field<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                    ?? throw new InvalidOperationException("Không tìm thấy field " + name);
        return (T)field.GetValue(target)!;
    }

    private static void Invoke(object target, string method)
    {
        var info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                   ?? throw new InvalidOperationException("Không tìm thấy method " + method);
        info.Invoke(target, null);
    }

    private static void InvokeWith(object target, string method, params object[] args)
    {
        var info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                   ?? throw new InvalidOperationException("Không tìm thấy method " + method);
        info.Invoke(target, args);
    }

    private static void Pump(int ms)
    {
        var end = Environment.TickCount64 + ms;
        while (Environment.TickCount64 < end)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
        Application.DoEvents();
    }

    private static void DeleteUiCheckIns(AppServices services)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.CheckIns WHERE Note = N'Smoke UI';";
        command.ExecuteNonQuery();
    }

    private static void CleanupMember(AppServices services, int memberId)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
DELETE s FROM dbo.PtSessions s JOIN dbo.PtContracts c ON c.ContractId = s.ContractId WHERE c.MemberId = @id;
DELETE sc FROM dbo.PtSchedules sc JOIN dbo.PtContracts c ON c.ContractId = sc.ContractId WHERE c.MemberId = @id;
DELETE FROM dbo.Payments WHERE MemberId = @id;
DELETE FROM dbo.PtContracts WHERE MemberId = @id;
DELETE FROM dbo.CheckIns WHERE MemberId = @id;
DELETE FROM dbo.EmailLogs WHERE MemberId = @id;
DELETE FROM dbo.Memberships WHERE MemberId = @id;
DELETE FROM dbo.Members WHERE MemberId = @id;";
        command.Parameters.AddWithValue("@id", memberId);
        command.ExecuteNonQuery();
    }

    private static void DeleteLogsAfter(AppServices services, int maxLogId)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.EmailLogs WHERE LogId > @MaxLogId;";
        command.Parameters.AddWithValue("@MaxLogId", maxLogId);
        command.ExecuteNonQuery();
    }

    private static void ResetStaffPassword(AppServices services)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Users
SET PasswordHash = LOWER(CONVERT(CHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(64), '123456')), 2)),
    FailedLoginCount = 0,
    LockoutUntil = NULL
WHERE Username IN (N'letan', N'admin');";
        command.ExecuteNonQuery();
    }
}
