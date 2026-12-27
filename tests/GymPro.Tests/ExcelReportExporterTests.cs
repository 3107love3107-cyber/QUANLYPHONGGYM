using System.IO.Compression;
using System.Xml.Linq;
using GymPro.Business.Export;
using GymPro.Domain.Models;
using Xunit;

namespace GymPro.Tests;

public class ExcelReportExporterTests
{
    private static ReportData SampleData() => new()
    {
        FromDate = new DateTime(2026, 7, 1),
        ToDate = new DateTime(2026, 12, 31),
        Summary = new ReportSummary { MembershipRevenue = 1_800_000m, PtRevenue = 900_000m, TotalRevenue = 2_700_000m, NewMembers = 3, CheckIns = 42, PtSessions = 6, AvgDurationMinutes = 55.5m },
        Monthly = new List<MonthlyRevenue>
        {
            new() { RevenueMonth = new DateTime(2026, 7, 1), RevenueYear = 2026, RevenueMonthNo = 7, TotalRevenue = 2_700_000m, MembershipRevenue = 1_800_000m, PtRevenue = 900_000m, TransactionCount = 3 }
        },
        RevenueByPackage = new List<RevenueByPackage>
        {
            new() { PackageId = 1, PackageCode = "GYM01", PackageName = "Gói Tháng", SoldCount = 3, Revenue = 1_800_000m }
        },
        RenewalRates = new List<RenewalRatePoint>
        {
            new() { RenewalMonth = new DateTime(2026, 7, 1), RenewalYear = 2026, RenewalMonthNo = 7, DueMembers = 4, RenewedMembers = 3, LostMembers = 1, RenewalRate = 75m }
        },
        TopTrainers = new List<TopTrainer>
        {
            new() { TrainerId = 1, TrainerCode = "TRN001", FullName = "HLV Kiểm Thử", Specialization = "Gym", Sessions = 6, Minutes = 360 }
        },
        AttendanceByHour = new List<HourlyAttendance> { new() { Hour = 18, CheckInCount = 42 } },
        Payments = new List<PaymentDetail>
        {
            new()
            {
                PaymentId = 1, PaymentCode = "PAY000001", MemberId = 5, MemberCode = "MEM0005", MemberName = "Nguyễn Văn An",
                PaymentType = "Membership", Description = "Gói Gói Tháng", Amount = 1_800_000m, PaymentMethod = "Cash",
                PaidAt = new DateTime(2026, 7, 28, 9, 0, 0), Notes = "Thanh toán gói tập", CreatedByName = "Nguyễn Quốc Bảo"
            },
            new()
            {
                PaymentId = 2, PaymentCode = "PAY000002", MemberId = 6, MemberCode = "MEM0006", MemberName = "Trần Thị Bình",
                PaymentType = "PT", Description = "Hợp đồng PTC0001 - HLV Lê Văn Cường", Amount = 900_000m, PaymentMethod = "BankTransfer",
                PaidAt = new DateTime(2026, 7, 29, 14, 30, 0), CreatedByName = "Trần Ngọc Lan"
            }
        }
    };

    [Fact]
    public void Export_WritesSevenSheets_InExpectedOrder()
    {
        var path = Path.Combine(Path.GetTempPath(), $"GymPro_XUnit_{Guid.NewGuid():N}.xlsx");
        try
        {
            ExcelReportExporter.Export(path, SampleData());
            Assert.True(new FileInfo(path).Length > 5000);

            using var zip = ZipFile.OpenRead(path);
            var names = zip.Entries.Select(e => e.FullName).ToList();
            for (var i = 1; i <= 7; i++)
                Assert.Contains($"xl/worksheets/sheet{i}.xml", names);
            Assert.DoesNotContain("xl/worksheets/sheet8.xml", names);

            foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml") || e.FullName.EndsWith(".rels")))
            {
                using var stream = entry.Open();
                XDocument.Load(stream); // ném lỗi nếu XML hỏng
            }

            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using var wbStream = zip.GetEntry("xl/workbook.xml")!.Open();
            var sheetNames = XDocument.Load(wbStream).Descendants(ns + "sheet").Select(s => s.Attribute("name")?.Value).ToList();
            Assert.Equal(new[] { "TongQuan", "DoanhThuThang", "DoanhThuGoi", "ThanhToan", "TaiDangKy", "HuanLuyenVien", "DiemDanhGio" }, sheetNames);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Export_PaymentsSheet_ListsTransactionsAndTotalFormula()
    {
        var path = Path.Combine(Path.GetTempPath(), $"GymPro_XUnit_{Guid.NewGuid():N}.xlsx");
        try
        {
            ExcelReportExporter.Export(path, SampleData());
            using var zip = ZipFile.OpenRead(path);
            using var stream = zip.GetEntry("xl/worksheets/sheet4.xml")!.Open();
            var xml = XDocument.Load(stream).ToString();
            Assert.Contains("PAY000001", xml);
            Assert.Contains("PAY000002", xml);
            Assert.Contains("Nguyễn Văn An", xml);
            Assert.Contains("Chuyển khoản", xml);
            Assert.Contains("Tổng cộng", xml);
            Assert.Contains("SUM(H", xml);
            Assert.Contains(">1800000<", xml); // số tiền ghi dạng số, không kèm ký hiệu tiền tệ
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Export_HandlesEmptyReport_WithoutPayments()
    {
        var path = Path.Combine(Path.GetTempPath(), $"GymPro_XUnit_{Guid.NewGuid():N}.xlsx");
        try
        {
            var data = new ReportData { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) };
            ExcelReportExporter.Export(path, data);
            using var zip = ZipFile.OpenRead(path);
            using var stream = zip.GetEntry("xl/worksheets/sheet4.xml")!.Open();
            var xml = XDocument.Load(stream).ToString();
            Assert.Contains("Không có giao dịch thanh toán nào trong kỳ báo cáo.", xml);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
