using System.IO.Compression;
using System.Xml.Linq;
using GymPro.Business.Export;
using GymPro.Business.Services;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms;
using Microsoft.Data.SqlClient;

namespace GymPro.Shots;

/// <summary>Kiểm thử khói tầng nghiệp vụ + stored procedure (không phụ thuộc giao diện).</summary>
internal static class SmokeTest
{
    public static int Run(AppServices services)
    {
        var passed = 0;
        var failed = 0;

        void Check(string name, bool condition, string? detail = null)
        {
            if (condition)
            {
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("FAIL  " + name + (detail is null ? string.Empty : "  :: " + detail));
            }
        }

        void Throws(string name, Action action, string? expectedField = null)
        {
            try
            {
                action();
                Check(name, false, "Không ném ra BusinessException");
            }
            catch (BusinessException ex)
            {
                Check(name, expectedField is null || ex.Field == expectedField, ex.Message);
            }
            catch (Exception ex)
            {
                Check(name, false, $"Sai loại lỗi {ex.GetType().Name}: {ex.Message}");
            }
        }

        const string testPhone = "0999999999";
        const string testPhone2 = "0999999998";
        var existing = services.Members.Search(testPhone, null).FirstOrDefault();
        if (existing is not null) Cleanup(services, existing.MemberId);
        var existing2 = services.Members.Search(testPhone2, null).FirstOrDefault();
        if (existing2 is not null) Cleanup(services, existing2.MemberId);

        var maxLogId = services.Alerts.GetRecentLogs(1).FirstOrDefault()?.LogId ?? 0;
        var memberId = 0;
        var secondMemberId = 0;

        try
        {
            var admin = services.Auth.Login("admin", "123456");
            Check("Đăng nhập admin / 123456", admin.Role == "Admin" && admin.FullName.Length > 0);
            Throws("Từ chối mật khẩu sai", () => services.Auth.Login("admin", "sai-mat-khau"));

            Throws("Validate số điện thoại không hợp lệ", () => services.Members.Save(new Member
            {
                FullName = "Hội Viên Kiểm Thử", Gender = "Nam", DateOfBirth = new DateTime(1995, 5, 20),
                Phone = "123", JoinDate = DateTime.Today, Status = "Active"
            }, admin.UserId), "Phone");

            memberId = services.Members.Save(new Member
            {
                FullName = "Hội Viên Kiểm Thử", Gender = "Nam", DateOfBirth = new DateTime(1995, 5, 20),
                Phone = testPhone, Email = "smoke@gympro.vn", Address = "Địa chỉ kiểm thử",
                JoinDate = DateTime.Today, Status = "Active", Notes = "Bản ghi smoke test"
            }, admin.UserId);
            var member = services.Members.GetById(memberId)!;
            Check("Tạo hội viên mới (tự sinh mã HV + mã thẻ QR)", memberId > 0 && member.MemberCode.StartsWith("MEM") && member.CardCode.StartsWith("CARD"),
                $"{member.MemberCode}/{member.CardCode}");

            // ---------- Gói tập: đăng ký / gia hạn / nâng cấp / thanh toán ----------
            var gym01 = services.Packages.GetActive().First(p => p.PackageCode == "GYM01");
            var gym03 = services.Packages.GetActive().First(p => p.PackageCode == "GYM03");
            var m1 = services.Memberships.Register(memberId, gym01.PackageId, DateTime.Today, false, null, "Cash", "Smoke test", admin.UserId);
            Check("Đăng ký gói GYM01 (30 ngày) + thanh toán", m1.EffectiveStatus == "Active" && m1.StartDate == DateTime.Today
                && m1.EndDate == DateTime.Today.AddDays(29) && m1.AmountPaid == gym01.Price,
                $"{m1.EffectiveStatus} {m1.StartDate:dd/MM} -> {m1.EndDate:dd/MM}");

            var payments = services.Payments.GetByMember(memberId);
            Check("Sinh giao dịch thanh toán gói mới", payments.Count == 1 && payments[0].PaymentType == "Membership"
                && payments[0].Amount == gym01.Price && payments[0].PaymentMethod == "Cash");

            var conflict = services.Memberships.BuildPreview(memberId, gym01.PackageId, DateTime.Today, false);
            Check("Xem trước phát hiện trùng thời gian", !conflict.IsValid);
            Throws("Chặn đăng ký trùng thời gian", () =>
                services.Memberships.Register(memberId, gym01.PackageId, DateTime.Today, false, null, "Cash", null, admin.UserId), "StartDate");

            var continuePreview = services.Memberships.BuildPreview(memberId, gym01.PackageId, DateTime.Today, true);
            Check("Gia hạn nối tiếp hợp lệ", continuePreview.IsValid && continuePreview.IsExtended
                && continuePreview.StartDate == m1.EndDate.AddDays(1), continuePreview.ConflictMessage ?? string.Empty);

            var m2 = services.Memberships.Register(memberId, gym01.PackageId, DateTime.Today, true, 550000m, "BankTransfer", "Gia hạn smoke", admin.UserId);
            Check("Gia hạn nối tiếp (giá ưu đãi, chuyển khoản)", m2.StartDate == m1.EndDate.AddDays(1)
                && m2.EndDate == m2.StartDate.AddDays(29) && m2.AmountPaid == 550000m);
            payments = services.Payments.GetByMember(memberId);
            Check("Phân loại thanh toán gia hạn", payments.Any(p => p.PaymentType == "Renewal" && p.Amount == 550000m && p.PaymentMethod == "BankTransfer"));

            var upgradeBlocked = services.Memberships.GetUpgradePreview(m1.MembershipId, gym03.PackageId);
            Check("Chặn nâng cấp khi còn gói xếp lịch tiếp theo", !upgradeBlocked.IsValid, upgradeBlocked.ConflictMessage);
            services.Memberships.Cancel(m2.MembershipId, admin.UserId);

            var upgradePreview = services.Memberships.GetUpgradePreview(m1.MembershipId, gym03.PackageId);
            Check("Xem trước nâng cấp GYM01 → GYM03", upgradePreview.IsValid && upgradePreview.DefaultFee == gym03.Price - gym01.Price
                && upgradePreview.NewStartDate == DateTime.Today && upgradePreview.NewEndDate == DateTime.Today.AddDays(89),
                upgradePreview.ConflictMessage ?? $"{upgradePreview.DefaultFee}");

            var m3 = services.Memberships.Upgrade(m1.MembershipId, gym03.PackageId, null, "Card", "Nâng cấp smoke", admin.UserId);
            var oldAfter = services.Memberships.GetByMember(memberId).First(m => m.MembershipId == m1.MembershipId);
            Check("Nâng cấp gói: gói cũ hủy, gói mới hiệu lực từ hôm nay", oldAfter.StoredStatus == "Cancelled"
                && m3.EffectiveStatus == "Active" && m3.PackageName == gym03.PackageName && m3.EndDate == DateTime.Today.AddDays(89));
            payments = services.Payments.GetByMember(memberId);
            Check("Sinh thanh toán nâng cấp (phí chênh lệch)", payments.Any(p => p.PaymentType == "Upgrade"
                && p.Amount == gym03.Price - gym01.Price && p.PaymentMethod == "Card" && p.ReferenceId == m3.MembershipId));

            Throws("Chặn nâng cấp gói đã hủy", () => services.Memberships.Upgrade(m1.MembershipId, gym03.PackageId, null, "Cash", null, admin.UserId));
            Check("Gói thấp hơn không phải nâng cấp", !services.Memberships.GetUpgradePreview(m3.MembershipId, gym01.PackageId).IsValid);
            var seededLatest = services.Memberships.GetLatest(6);
            Check("Nâng cấp không bị chặn bởi gói cũ đã hết hạn (MEM0006)", seededLatest is not null
                && services.Memberships.GetUpgradePreview(seededLatest.MembershipId, gym03.PackageId).IsValid,
                seededLatest is null ? "null" : services.Memberships.GetUpgradePreview(seededLatest.MembershipId, gym03.PackageId).ConflictMessage);

            // ---------- Điểm danh bằng mã thẻ / mã hội viên ----------
            var byCard = services.CheckIns.LookupMember(member.CardCode);
            Check("Tra cứu hội viên bằng mã thẻ QR (CardCode)", byCard.Found && byCard.Member!.MemberId == memberId);
            var byCode = services.CheckIns.LookupMember(member.MemberCode);
            Check("Tra cứu hội viên bằng mã hội viên", byCode.Found && byCode.Member!.MemberId == memberId);

            var checkIn = services.CheckIns.CheckIn(memberId, "Smoke test", admin.UserId);
            Check("Check-in hợp lệ", checkIn.CheckInId > 0 && checkIn.IsOpen && checkIn.PackageName == gym03.PackageName);
            Throws("Chặn check-in trùng khi chưa check-out", () => services.CheckIns.CheckIn(memberId, null, admin.UserId));
            var checkOut = services.CheckIns.CheckOut(checkIn.CheckInId, admin.UserId);
            Check("Check-out hợp lệ", !checkOut.IsOpen && checkOut.CheckOutTime.HasValue && checkOut.DurationMinutes >= 0);
            Throws("Chặn check-in hội viên đang bị khóa", () => services.CheckIns.CheckIn(25, null, admin.UserId));

            // ---------- Hợp đồng PT + thanh toán + buổi tập ----------
            var trainer = services.Trainers.GetActive().First();
            var contractId = services.Pt.CreateContract(memberId, trainer.TrainerId, DateTime.Today, DateTime.Today.AddDays(89), 2, 1000000m, "EWallet", "Smoke PT", admin.UserId);
            var contract = services.Pt.GetContract(contractId)!;
            Check("Tạo hợp đồng PT + thanh toán ví điện tử", contract.RemainingSessions == 2 && contract.EffectiveStatus == "Active"
                && services.Payments.GetByMember(memberId).Any(p => p.PaymentType == "PT" && p.Amount == 1000000m && p.PaymentMethod == "EWallet"));

            services.Pt.CompleteSession(contractId, DateTime.Now.AddMinutes(-2), 60, "Buổi 1", admin.UserId);
            contract = services.Pt.GetContract(contractId)!;
            Check("Ghi nhận buổi PT 1/2", contract.UsedSessions == 1 && contract.RemainingSessions == 1 && contract.EffectiveStatus == "Active");
            services.Pt.CompleteSession(contractId, DateTime.Now.AddMinutes(-1), 60, "Buổi 2", admin.UserId);
            contract = services.Pt.GetContract(contractId)!;
            Check("Tự chuyển Hoàn thành sau buổi cuối", contract.UsedSessions == 2 && contract.StoredStatus == "Completed" && contract.EffectiveStatus == "Completed");
            Throws("Chặn ghi nhận khi hợp đồng đã hoàn thành", () => services.Pt.CompleteSession(contractId, DateTime.Now, 60, null, admin.UserId));

            // ---------- Lịch tập PT ----------
            var ptStart = DateTime.Today.AddDays(-2);
            var schedContractId = services.Pt.CreateContract(memberId, trainer.TrainerId, ptStart, DateTime.Today.AddDays(30), 3, 1500000m, "Cash", "Smoke lịch PT", admin.UserId);
            var sc0 = services.Pt.GetContract(schedContractId)!;
            Check("Hợp đồng PT cho lịch tập (3 buổi trống)", sc0.AvailableSessions == 3 && sc0.ScheduledSessions == 0);

            var schedA = services.Schedules.CreateSchedule(schedContractId, DateTime.Today.AddDays(1), new TimeSpan(10, 0, 0), 60, "Phòng Test", "Lịch A", admin.UserId);
            var schedA0 = services.Schedules.GetById(schedA)!;
            Check("Xếp lịch tập tương lai", schedA0.Status == "Scheduled" && schedA0.StartTimeText == "10:00" && schedA0.EndTimeText == "11:00"
                && schedA0.TrainerId == trainer.TrainerId);
            Check("Giảm số buổi trống sau khi xếp lịch", services.Pt.GetContract(schedContractId)!.AvailableSessions == 2);

            Throws("Chặn trùng lịch HLV/hội viên", () =>
                services.Schedules.CreateSchedule(schedContractId, DateTime.Today.AddDays(1), new TimeSpan(10, 30, 0), 60, "Phòng Test", "Trùng", admin.UserId));

            var schedB = services.Schedules.CreateSchedule(schedContractId, DateTime.Today.AddDays(1), new TimeSpan(11, 0, 0), 60, "Phòng Test", "Lịch B", admin.UserId);
            Check("Cho phép lịch liền kề không giao giờ", schedB > 0);

            // ---------- Chặn trùng phòng tập (khác HLV, khác hội viên, cùng phòng & khung giờ) ----------
            secondMemberId = services.Members.Save(new Member
            {
                FullName = "Hội Viên Kiểm Thử 2", Gender = "Nữ", DateOfBirth = new DateTime(1997, 8, 12),
                Phone = testPhone2, Email = "smoke2@gympro.vn", JoinDate = DateTime.Today, Status = "Active",
                Notes = "Bản ghi smoke test phòng tập"
            }, admin.UserId);
            var trainer2 = services.Trainers.GetActive().First(t => t.TrainerId != trainer.TrainerId);
            var roomContractId = services.Pt.CreateContract(secondMemberId, trainer2.TrainerId, ptStart, DateTime.Today.AddDays(30), 2, 800000m, "Cash", "Smoke phòng tập", admin.UserId);
            var rawProcCode = TryRawSchedule(services, roomContractId, DateTime.Today.AddDays(1), new TimeSpan(10, 0, 0), 60, "Phòng Test");
            Check("Stored procedure chặn trùng phòng (mã 51055)", rawProcCode == 51055, $"code={rawProcCode}");
            var rawTriggerCode = TryRawInsertSchedule(services, roomContractId, secondMemberId, trainer2.TrainerId,
                DateTime.Today.AddDays(1), new TimeSpan(10, 0, 0), new TimeSpan(11, 0, 0), "Phòng Test");
            Check("Trigger CSDL chặn trùng phòng (mã 51055)", rawTriggerCode == 51055, $"code={rawTriggerCode}");
            Throws("Dịch vụ chặn xếp lịch trùng phòng cùng khung giờ", () =>
                services.Schedules.CreateSchedule(roomContractId, DateTime.Today.AddDays(1), new TimeSpan(10, 0, 0), 60, "Phòng Test", "Trùng phòng", admin.UserId), "Room");
            var roomOtherId = services.Schedules.CreateSchedule(roomContractId, DateTime.Today.AddDays(1), new TimeSpan(10, 0, 0), 60, "Phòng Khác", "Khác phòng", admin.UserId);
            Check("Cùng giờ nhưng khác phòng thì cho phép xếp lịch", roomOtherId > 0);
            Throws("Chặn hoàn thành lịch chưa đến giờ", () => services.Schedules.CompleteSchedule(schedA, null, admin.UserId));

            // Tạo lịch quá giờ trực tiếp trong CSDL để kiểm thử luồng hoàn thành
            var pastScheduleId = InsertPastSchedule(services, schedContractId, memberId, trainer.TrainerId, DateTime.Today.AddDays(-1));
            services.Schedules.CompleteSchedule(pastScheduleId, "Đã tập xong", admin.UserId);
            var pastAfter = services.Schedules.GetById(pastScheduleId)!;
            var scAfter = services.Pt.GetContract(schedContractId)!;
            Check("Hoàn thành lịch quá giờ: trừ buổi + tạo PtSession", pastAfter.Status == "Completed" && scAfter.UsedSessions == 1
                && scAfter.ScheduledSessions == 2 && scAfter.AvailableSessions == 0, $"used={scAfter.UsedSessions}, sched={scAfter.ScheduledSessions}, avail={scAfter.AvailableSessions}");
            Check("PtSession liên kết đúng lịch", SessionLinkedToSchedule(services, pastScheduleId));
            Throws("Chặn hoàn thành lịch hai lần", () => services.Schedules.CompleteSchedule(pastScheduleId, null, admin.UserId));
            Throws("Chặn xếp lịch khi hết buổi trống", () =>
                services.Schedules.CreateSchedule(schedContractId, DateTime.Today.AddDays(2), new TimeSpan(14, 0, 0), 60, "Phòng Test", "Quá số buổi", admin.UserId));

            services.Schedules.CancelSchedule(schedB, admin.UserId);
            Check("Hủy lịch giải phóng buổi trống", services.Schedules.GetById(schedB)!.Status == "Cancelled"
                && services.Pt.GetContract(schedContractId)!.AvailableSessions == 1);
            var schedD = services.Schedules.CreateSchedule(schedContractId, DateTime.Today.AddDays(2), new TimeSpan(15, 0, 0), 60, "Phòng Test", "Lịch D", admin.UserId);
            Check("Xếp lại lịch sau khi hủy", schedD > 0);

            services.Pt.CancelContract(schedContractId, admin.UserId);
            var cancelledSchedules = services.Schedules.Search(string.Empty, string.Empty).Where(s => s.ContractId == schedContractId && s.Status == "Cancelled").ToList();
            Check("Hủy hợp đồng PT tự hủy các lịch đang chờ", cancelledSchedules.Count == 3
                && services.Pt.GetContract(schedContractId)!.StoredStatus == "Cancelled",
                $"cancelled={cancelledSchedules.Count}");

            // ---------- Hủy gói, khóa hội viên ----------
            services.Memberships.Cancel(m3.MembershipId, admin.UserId);
            Throws("Chặn check-in khi không còn gói hiệu lực", () => services.CheckIns.CheckIn(memberId, null, admin.UserId));
            Throws("Chặn hủy gói đã hủy", () => services.Memberships.Cancel(m3.MembershipId, admin.UserId));
            services.Members.SetStatus(memberId, "Locked", admin.UserId);
            Check("Tạm khóa hội viên", services.Members.GetById(memberId)?.Status == "Locked");

            // ---------- Dashboard / Báo cáo / Tỷ lệ tái đăng ký / Excel ----------
            var dashboard = services.Dashboard.GetDashboard();
            Check("Dashboard trả đủ 6 tháng + KPI", dashboard.Stats.TotalMembers > 0 && dashboard.RevenueByMonth.Count == 6
                && dashboard.ExpiringSoon.Count == dashboard.Stats.ExpiringSoonCount);
            var report = services.Reports.BuildReport(DateTime.Today.AddMonths(-5), DateTime.Today, admin.UserId);
            Check("Báo cáo 6 tháng có dữ liệu", report.Summary.TotalRevenue > 0 && report.Monthly.Count == 6
                && report.RevenueByPackage.Count > 0 && report.MemberStatus.Count > 0);
            Check("Báo cáo có tỷ lệ tái đăng ký theo tháng", report.RenewalRates.Count == 6
                && report.RenewalRates.Any(r => r.DueMembers > 0 && r.RenewalRate > 0)
                && report.RenewalRates.Any(r => r.DueMembers > 0 && r.RenewalRate < 100),
                string.Join("; ", report.RenewalRates.Select(r => $"{r.MonthLabel}:{r.RenewedMembers}/{r.DueMembers}={r.RenewalRate}")));
            Throws("Báo cáo chặn khoảng ngày đảo", () => services.Reports.BuildReport(DateTime.Today, DateTime.Today.AddDays(-1), admin.UserId));

            Check("Báo cáo có chi tiết giao dịch thanh toán khớp tổng doanh thu", report.Payments.Count > 0
                && report.Payments.Sum(p => p.Amount) == report.Summary.TotalRevenue,
                $"payments={report.Payments.Count}, sum={report.Payments.Sum(p => p.Amount)}, total={report.Summary.TotalRevenue}");

            var excelPath = Path.Combine(Path.GetTempPath(), $"GymPro_Test_{Guid.NewGuid():N}.xlsx");
            try
            {
                ExcelReportExporter.Export(excelPath, report);
                var info = new FileInfo(excelPath);
                using var zip = ZipFile.OpenRead(excelPath);
                var names = zip.Entries.Select(e => e.FullName).ToList();
                var required = new[] { "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/styles.xml",
                    "xl/worksheets/sheet1.xml", "xl/worksheets/sheet2.xml", "xl/worksheets/sheet3.xml", "xl/worksheets/sheet4.xml",
                    "xl/worksheets/sheet5.xml", "xl/worksheets/sheet6.xml", "xl/worksheets/sheet7.xml" };
                var allPresent = required.All(names.Contains);
                var xmlValid = true;
                foreach (var name in names.Where(n => n.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)))
                {
                    using var stream = zip.GetEntry(name)!.Open();
                    try { XDocument.Load(stream); } catch { xmlValid = false; }
                }
                using var wbStream = zip.GetEntry("xl/workbook.xml")!.Open();
                var wbXml = XDocument.Load(wbStream);
                XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                var sheetNames = wbXml.Descendants(ns + "sheet").Select(s => s.Attribute("name")?.Value).ToList();
                Check("Xuất Excel .xlsx hợp lệ (7 sheet, XML well-formed)", info.Length > 5000 && allPresent && xmlValid
                    && sheetNames.SequenceEqual(new[] { "TongQuan", "DoanhThuThang", "DoanhThuGoi", "ThanhToan", "TaiDangKy", "HuanLuyenVien", "DiemDanhGio" }),
                    $"size={info.Length}, present={allPresent}, xml={xmlValid}, sheets={string.Join(",", sheetNames)}");

                using var payStream = zip.GetEntry("xl/worksheets/sheet4.xml")!.Open();
                var payText = XDocument.Load(payStream).ToString();
                var firstPaymentCode = report.Payments.FirstOrDefault()?.PaymentCode ?? "PAY";
                Check("Sheet ThanhToan có mã giao dịch, hội viên, tổng cộng SUM", payText.Contains(firstPaymentCode)
                    && payText.Contains("Tổng cộng") && payText.Contains("SUM(H") && payText.Contains("PAY"),
                    $"payments={report.Payments.Count}, first={firstPaymentCode}");
            }
            finally
            {
                if (File.Exists(excelPath)) File.Delete(excelPath);
            }

            // ---------- Cảnh báo hết hạn + email (mô phỏng) ----------
            var expiring = services.Alerts.GetExpiringSoon(7);
            Check("Danh sách sắp hết hạn 7 ngày", expiring.Count >= 5 && expiring.All(m => m.MembershipStatus == "Active"));
            var target = expiring.FirstOrDefault(m => m.HasEmail);
            if (target is not null)
            {
                var html = System.Net.WebUtility.HtmlDecode(services.Alerts.BuildReminderHtml(target));
                Check("Nội dung email nhắc có tên + gói + ngày hết hạn", html.Contains(target.FullName) && html.Contains(target.PackageName ?? string.Empty)
                    && html.Contains(target.MembershipEndDate?.ToString("dd/MM/yyyy") ?? string.Empty));
                var send = services.Alerts.SendReminder(target, admin.UserId);
                Check("Gửi email nhắc (mô phỏng) + ghi log", send.Success && (send.Status == "Simulated" || send.Status == "Sent") && send.Message.Length > 0, send.Message);
                var latestLogs = services.Alerts.GetLatestLogsByMembership();
                Check("Log email mới xuất hiện cho gói sắp hết hạn", target.MembershipId.HasValue && latestLogs.ContainsKey(target.MembershipId.Value)
                    && latestLogs[target.MembershipId.Value].Status == send.Status);
                var summary = services.Alerts.SendReminders(new[] { target, new MemberOverview { MemberId = target.MemberId, MembershipId = target.MembershipId, FullName = "Không có email", Email = null } }, admin.UserId);
                Check("Gửi hàng loạt bỏ qua hội viên thiếu email", summary.Total == 2 && summary.Skipped == 1 && summary.Failed == 0 && summary.SuccessCount == 1, summary.SummaryText);
            }
            var noEmail = services.Alerts.SendReminder(new MemberOverview { MemberId = 1, MembershipId = 1, FullName = "Thiếu email", Email = null }, admin.UserId);
            Check("Chặn gửi email khi hội viên thiếu địa chỉ", !noEmail.Success && noEmail.Status == "Failed");

            // ---------- Đối soát thanh toán của hội viên test ----------
            payments = services.Payments.GetByMember(memberId);
            Check("Đối soát 5 giao dịch thanh toán của hội viên test", payments.Count == 5
                && payments.Sum(p => p.Amount) == 600000m + 550000m + 1000000m + 1000000m + 1500000m,
                $"count={payments.Count}, sum={payments.Sum(p => p.Amount)}");

            // ---------- Phân quyền theo vai trò (Admin / Staff) ----------
            var staff = services.Auth.Login("letan", "123456");
            Check("Đăng nhập lễ tân (vai trò Staff)", staff.Role == "Staff");

            var deniedMsg = string.Empty;
            try { services.Packages.SetActive(gym01.PackageId, false, staff.UserId); }
            catch (BusinessException ex) { deniedMsg = ex.Message; }
            Check("Staff bị chặn quản lý gói tập (thông báo không có quyền)", deniedMsg.Contains("không có quyền")
                && services.Packages.GetById(gym01.PackageId)?.IsActive == true, deniedMsg);

            Throws("Staff không được sửa/đổi trạng thái HLV", () => services.Trainers.SetStatus(trainer.TrainerId, "OnLeave", staff.UserId));
            Throws("Staff không được hủy gói tập", () => services.Memberships.Cancel(m3.MembershipId, staff.UserId));
            Throws("Staff không được hủy hợp đồng PT", () => services.Pt.CancelContract(contractId, staff.UserId));
            Throws("Staff không được xem báo cáo", () => services.Reports.BuildReport(DateTime.Today.AddMonths(-1), DateTime.Today, staff.UserId));
            Throws("Staff không được cấu hình SMTP", () => services.UpdateSmtpSettings(services.Smtp, staff.UserId));
            Throws("Thiếu phiên đăng nhập bị chặn", () => services.Members.SetStatus(memberId, "Active", null));

            var staffMembership = services.Memberships.Register(secondMemberId, gym01.PackageId, DateTime.Today, false, null, "Cash", "Staff đăng ký", staff.UserId);
            Check("Staff được đăng ký gói tập cho hội viên", staffMembership.EffectiveStatus == "Active");
            var staffCheckIn = services.CheckIns.CheckIn(secondMemberId, "Staff test", staff.UserId);
            var staffCheckOut = services.CheckIns.CheckOut(staffCheckIn.CheckInId, staff.UserId);
            Check("Staff được điểm danh / check-out", staffCheckIn.IsOpen && !staffCheckOut.IsOpen);

            // ---------- Đổi mật khẩu ----------
            Throws("Đổi mật khẩu: sai mật khẩu hiện tại", () =>
                services.Auth.ChangePassword(staff.UserId, "sai-mat-khau", "letan2026", "letan2026"), "CurrentPassword");
            Throws("Đổi mật khẩu: mật khẩu mới quá ngắn", () =>
                services.Auth.ChangePassword(staff.UserId, "123456", "ab12", "ab12"), "NewPassword");
            Throws("Đổi mật khẩu: mật khẩu mới thiếu chữ hoặc số", () =>
                services.Auth.ChangePassword(staff.UserId, "123456", "abcdef", "abcdef"), "NewPassword");
            Throws("Đổi mật khẩu: xác nhận không khớp", () =>
                services.Auth.ChangePassword(staff.UserId, "123456", "letan2026", "letan2027"), "ConfirmPassword");

            services.Auth.ChangePassword(staff.UserId, "123456", "letan2026", "letan2026");
            Check("Đổi mật khẩu thành công + đăng nhập bằng mật khẩu mới",
                services.Auth.Login("letan", "letan2026").UserId == staff.UserId);
            Throws("Mật khẩu cũ không còn dùng được", () => services.Auth.Login("letan", "123456"));
            ResetStaffPassword(services);
            Check("Khôi phục mật khẩu demo letan / 123456", services.Auth.Login("letan", "123456").UserId == staff.UserId);

            // ---------- Bảo mật tài khoản: khóa tạm thời khi nhập sai nhiều lần, nâng cấp hash PBKDF2 ----------
            ResetStaffPassword(services);
            for (var attempt = 1; attempt <= AuthService.MaxFailedAttempts; attempt++)
            {
                var msg = string.Empty;
                try
                {
                    services.Auth.Login("letan", "sai-mat-khau");
                    Check($"Lần đăng nhập sai {attempt} phải bị từ chối", false);
                }
                catch (BusinessException ex)
                {
                    msg = ex.Message;
                    if (attempt < AuthService.MaxFailedAttempts)
                        Check($"Lần sai {attempt}/{AuthService.MaxFailedAttempts} báo còn {AuthService.MaxFailedAttempts - attempt} lần thử",
                            msg.Contains($"{AuthService.MaxFailedAttempts - attempt} lần thử") && ex.Field == "Password", msg);
                    else
                        Check("Sai quá số lần cho phép thì tạm khóa tài khoản", msg.Contains("tạm khóa"), msg);
                }
            }
            var lockedMsg = string.Empty;
            try { services.Auth.Login("letan", "123456"); }
            catch (BusinessException ex) { lockedMsg = ex.Message; }
            Check("Đúng mật khẩu vẫn bị chặn khi tài khoản đang tạm khóa", lockedMsg.Contains("tạm khóa"), lockedMsg);
            ResetStaffPassword(services);
            Check("Sau khi hết khóa (đặt lại bộ đếm) đăng nhập lại được", services.Auth.Login("letan", "123456").Role == "Staff");
            Check("Hash mật khẩu tự nâng cấp lên PBKDF2 sau đăng nhập thành công", StaffPasswordIsPbkdf2(services));

            // ---------- Gửi email cảnh báo tự động theo lịch ----------
            var autoDisabled = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = false }, DateTime.Today.AddHours(10));
            Check("Tự động gửi: tắt cấu hình thì bỏ qua", !autoDisabled.Ran);
            var autoEarly = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = true, DaysBefore = 7, SendTime = "23:59" }, DateTime.Today.AddHours(1));
            Check("Tự động gửi: chưa đến giờ thì chưa chạy", !autoEarly.Ran);
            var autoRun = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = true, DaysBefore = 7, SendTime = "00:00" }, DateTime.Today.AddHours(9));
            Check("Tự động gửi: đến giờ gửi email cho hội viên sắp hết hạn", autoRun.Ran && autoRun.ExpiringCount >= 5
                && autoRun.Summary.SuccessCount >= 1 && autoRun.Summary.SuccessCount + autoRun.AlreadyReminded + autoRun.NoEmail == autoRun.ExpiringCount,
                $"{autoRun.SummaryText} (expiring={autoRun.ExpiringCount}, already={autoRun.AlreadyReminded}, noEmail={autoRun.NoEmail})");
            var autoSameDay = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = true, DaysBefore = 7, SendTime = "00:00", LastRunDate = DateTime.Today }, DateTime.Today.AddHours(10));
            Check("Tự động gửi: mỗi ngày chỉ chạy một lần", !autoSameDay.Ran);
            var autoRerun = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = true, DaysBefore = 7, SendTime = "00:00" }, DateTime.Today.AddHours(11));
            Check("Tự động gửi: chống trùng theo EmailLogs khi chạy lại trong ngày", autoRerun.Ran && autoRerun.Summary.SuccessCount == 0
                && autoRerun.AlreadyReminded >= 1 && autoRerun.NoEmail == autoRun.NoEmail,
                $"{autoRerun.SummaryText} (already={autoRerun.AlreadyReminded})");

            var autoForced = services.Alerts.RunAutoSend(new AlertSettings { AutoSendEnabled = true, DaysBefore = 7, SendTime = "23:59" },
                DateTime.Today.AddHours(1), force: true);
            Check("Chế độ dòng lệnh (force) bỏ qua kiểm tra giờ nhưng vẫn chống trùng trong ngày", autoForced.Ran
                && autoForced.Summary.SuccessCount == 0 && autoForced.AlreadyReminded >= 1, autoForced.SummaryText);

            var alertBefore = services.AlertOptions;
            services.UpdateAlertSettings(new AlertSettings { AutoSendEnabled = true, DaysBefore = 14, SendTime = "07:30" }, admin.UserId);
            Check("Lưu cấu hình gửi tự động (Admin)", services.AlertOptions is { AutoSendEnabled: true, DaysBefore: 14, SendTime: "07:30" });
            Throws("Staff không được đổi cấu hình gửi tự động", () => services.UpdateAlertSettings(new AlertSettings(), staff.UserId));
            var autoViaApp = services.TryRunAutoAlerts(DateTime.Today.AddHours(12));
            Check("AppServices ghi nhận ngày chạy tự động sau khi gửi", autoViaApp is { Ran: true }
                && services.AlertOptions.LastRunDate == DateTime.Today && !string.IsNullOrWhiteSpace(services.AlertOptions.LastRunSummary),
                services.AlertOptions.LastRunSummary);
            services.UpdateAlertSettings(new AlertSettings { AutoSendEnabled = false, DaysBefore = alertBefore.DaysBefore, SendTime = alertBefore.SendTime }, admin.UserId);
            Check("Khôi phục cấu hình gửi tự động về mặc định (tắt)", !services.AlertOptions.AutoSendEnabled);

            // ---------- Hoàn tiền giao dịch thanh toán ----------
            var payToRefund = services.Payments.GetByMember(secondMemberId).First();
            var revenueBefore = services.Reports.BuildReport(DateTime.Today.AddMonths(-1), DateTime.Today, admin.UserId).Summary.TotalRevenue;
            Throws("Staff không được hoàn tiền giao dịch", () => services.Payments.Refund(payToRefund.PaymentId, "test", staff.UserId));
            services.Payments.Refund(payToRefund.PaymentId, "Hội viên chuyển công tác", admin.UserId);
            var refunded = services.Payments.GetById(payToRefund.PaymentId)!;
            Check("Hoàn tiền giao dịch: chuyển Refunded + lưu lý do, người hoàn, thời gian", refunded.IsRefunded
                && refunded.RefundAmount == payToRefund.Amount && refunded.RefundReason == "Hội viên chuyển công tác"
                && refunded.RefundedByName.Length > 0 && refunded.RefundedAt.HasValue,
                $"{refunded.PaymentStatusText} / {refunded.RefundedAtText} / {refunded.RefundReasonDisplay}");
            var revenueAfter = services.Reports.BuildReport(DateTime.Today.AddMonths(-1), DateTime.Today, admin.UserId).Summary.TotalRevenue;
            Check("Giao dịch đã hoàn tiền không còn tính vào doanh thu báo cáo", revenueBefore - revenueAfter == payToRefund.Amount,
                $"before={revenueBefore}, after={revenueAfter}, refunded={payToRefund.Amount}");
            Throws("Chặn hoàn tiền giao dịch đã hoàn tiền", () => services.Payments.Refund(payToRefund.PaymentId, null, admin.UserId));
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine("FAIL  Ngoại lệ ngoài dự kiến: " + ex);
        }
        finally
        {
            if (memberId > 0) Cleanup(services, memberId);
            if (secondMemberId > 0) Cleanup(services, secondMemberId);
            DeleteLogsAfter(services, maxLogId);
            ResetStaffPassword(services);
        }

        Console.WriteLine($"KẾT QUẢ SMOKE TEST: {passed} đạt, {failed} lỗi");
        return failed == 0 ? 0 : 1;
    }

    private static int TryRawSchedule(AppServices services, int contractId, DateTime date, TimeSpan start, int duration, string room)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandType = System.Data.CommandType.StoredProcedure;
        command.CommandText = "dbo.sp_PtSchedule_Create";
        command.Parameters.AddWithValue("@ContractId", contractId);
        command.Parameters.AddWithValue("@ScheduleDate", date.Date);
        command.Parameters.AddWithValue("@StartTime", start);
        command.Parameters.AddWithValue("@DurationMinutes", duration);
        command.Parameters.AddWithValue("@Room", room);
        command.Parameters.AddWithValue("@CreatedBy", 1);
        command.Parameters.Add("@ScheduleId", System.Data.SqlDbType.Int).Direction = System.Data.ParameterDirection.Output;
        try
        {
            command.ExecuteNonQuery();
            return 0;
        }
        catch (SqlException ex)
        {
            return ex.Number;
        }
    }

    private static int TryRawInsertSchedule(AppServices services, int contractId, int memberId, int trainerId,
        DateTime date, TimeSpan start, TimeSpan end, string room)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO dbo.PtSchedules (ContractId, MemberId, TrainerId, ScheduleDate, StartTime, EndTime, Room, Status, Notes, CreatedBy)
VALUES (@ContractId, @MemberId, @TrainerId, @Date, @Start, @End, @Room, N'Scheduled', N'Raw trigger test', 1);";
        command.Parameters.AddWithValue("@ContractId", contractId);
        command.Parameters.AddWithValue("@MemberId", memberId);
        command.Parameters.AddWithValue("@TrainerId", trainerId);
        command.Parameters.AddWithValue("@Date", date.Date);
        command.Parameters.AddWithValue("@Start", start);
        command.Parameters.AddWithValue("@End", end);
        command.Parameters.AddWithValue("@Room", room);
        try
        {
            command.ExecuteNonQuery();
            return 0;
        }
        catch (SqlException ex)
        {
            return ex.Number;
        }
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

    private static bool StaffPasswordIsPbkdf2(AppServices services)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT PasswordHash FROM dbo.Users WHERE Username = N'letan';";
        var hash = Convert.ToString(command.ExecuteScalar()) ?? string.Empty;
        return hash.StartsWith("PBKDF2$", StringComparison.Ordinal);
    }

    private static int InsertPastSchedule(AppServices services, int contractId, int memberId, int trainerId, DateTime date)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO dbo.PtSchedules (ContractId, MemberId, TrainerId, ScheduleDate, StartTime, EndTime, Room, Status, Notes, CreatedBy)
VALUES (@ContractId, @MemberId, @TrainerId, @Date, '18:00', '19:00', N'Phòng Test', N'Scheduled', N'Lịch quá giờ (test)', 1);
SELECT CONVERT(INT, SCOPE_IDENTITY());";
        command.Parameters.AddWithValue("@ContractId", contractId);
        command.Parameters.AddWithValue("@MemberId", memberId);
        command.Parameters.AddWithValue("@TrainerId", trainerId);
        command.Parameters.AddWithValue("@Date", date.Date);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static bool SessionLinkedToSchedule(AppServices services, int scheduleId)
    {
        using var connection = services.Factory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.PtSessions WHERE ScheduleId = @ScheduleId;";
        command.Parameters.AddWithValue("@ScheduleId", scheduleId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    private static void Cleanup(AppServices services, int memberId)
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
}
