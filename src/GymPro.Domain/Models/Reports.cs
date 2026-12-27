namespace GymPro.Domain.Models;

public class ReportSummary
{
    public decimal MembershipRevenue { get; set; }
    public decimal PtRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public int NewMembers { get; set; }
    public int CheckIns { get; set; }
    public int PtSessions { get; set; }
    public decimal AvgDurationMinutes { get; set; }

    public string AvgDurationText => AvgDurationMinutes <= 0 ? "—" : $"{AvgDurationMinutes:0} phút";
}

public class RevenueByPackage
{
    public int PackageId { get; set; }
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public int SoldCount { get; set; }
    public decimal Revenue { get; set; }

    public string SoldText => SoldCount.ToString("N0");
    public string RevenueText => StatusText.Money(Revenue);
}

public class TopTrainer
{
    public int TrainerId { get; set; }
    public string TrainerCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public int Sessions { get; set; }
    public int Minutes { get; set; }

    public string SessionsText => $"{Sessions} buổi";
    public string HoursText => $"{Minutes / 60.0:0.#} giờ";
}

public class HourlyAttendance
{
    public int Hour { get; set; }
    public int CheckInCount { get; set; }
    public string HourLabel => $"{Hour:00}h";
}

public class StatusCount
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public string StatusLabel => global::GymPro.Domain.Models.StatusText.Member(Status);
}

/// <summary>Gói dữ liệu tổng hợp cho trang Báo cáo.</summary>
public class ReportData
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public ReportSummary Summary { get; set; } = new();
    public List<MonthlyRevenue> Monthly { get; set; } = new();
    public List<RevenueByPackage> RevenueByPackage { get; set; } = new();
    public List<TopTrainer> TopTrainers { get; set; } = new();
    public List<HourlyAttendance> AttendanceByHour { get; set; } = new();
    public List<RenewalRatePoint> RenewalRates { get; set; } = new();
    public List<StatusCount> MemberStatus { get; set; } = new();
    public List<PackagePerformance> Packages { get; set; } = new();
    /// <summary>Chi tiết từng giao dịch thanh toán trong kỳ (nguồn cho sheet ThanhToan).</summary>
    public List<PaymentDetail> Payments { get; set; } = new();
}
