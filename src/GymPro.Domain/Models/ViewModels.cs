namespace GymPro.Domain.Models;

/// <summary>Dữ liệu tổng quan hội viên từ view vw_MemberOverview.</summary>
public class MemberOverview
{
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string CardCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public int Age { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTime JoinDate { get; set; }
    public string MemberStatus { get; set; } = "Active";
    public string? EmergencyContact { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public int? MembershipId { get; set; }
    public int? PackageId { get; set; }
    public string? PackageName { get; set; }
    public DateTime? MembershipStartDate { get; set; }
    public DateTime? MembershipEndDate { get; set; }
    public string? MembershipStatus { get; set; }
    public int? DaysRemaining { get; set; }
    public int? TotalDays { get; set; }
    public decimal? LastAmountPaid { get; set; }
    public int TotalCheckIns { get; set; }
    public int CheckInsToday { get; set; }
    public int ActivePtContracts { get; set; }

    public string MemberStatusText => StatusText.Member(MemberStatus);
    public string MembershipStatusText => StatusText.Membership(MembershipStatus);
    public string PackageDisplay => string.IsNullOrWhiteSpace(PackageName) ? "Chưa có gói" : PackageName!;
    public string EmailDisplay => string.IsNullOrWhiteSpace(Email) ? "—" : Email!;
    public bool HasEmail => !string.IsNullOrWhiteSpace(Email);
    public string LastAlertText { get; set; } = "Chưa nhắc";
    public bool IsExpiringSoon => MembershipStatus == "Active" && DaysRemaining is >= 0 and <= 7;
    public bool IsCurrentlyActive => MembershipStatus == "Active";
    public bool HasOpenCheckIn => CheckInsToday > 0; // chỉ mang tính gợi ý, trạng thái thật lấy từ CheckInService.GetOpen()

    public string ExpiryText
    {
        get
        {
            return MembershipStatus switch
            {
                "Active" => DaysRemaining switch
                {
                    null => "Đang hiệu lực",
                    <= 0 => "Hết hạn hôm nay",
                    _ => $"Còn {DaysRemaining} ngày"
                },
                "Upcoming" => $"Bắt đầu {StatusText.Date(MembershipStartDate)}",
                "Expired" => $"Hết hạn {StatusText.Date(MembershipEndDate)}",
                "Cancelled" => "Đã hủy",
                _ => "Chưa đăng ký"
            };
        }
    }
}

/// <summary>Chi tiết một gói tập của hội viên từ view vw_MembershipDetails.</summary>
public class MembershipDetail
{
    public int MembershipId { get; set; }
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string CardCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string MemberPhone { get; set; } = string.Empty;
    public int PackageId { get; set; }
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public decimal PackageListPrice { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal AmountPaid { get; set; }
    public string StoredStatus { get; set; } = "Active";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string EffectiveStatus { get; set; } = "Active";
    public int DaysRemaining { get; set; }
    public int TotalDays { get; set; }

    public string EffectiveStatusText => StatusText.Membership(EffectiveStatus);
    public string AmountText => StatusText.Money(AmountPaid);
    public string PeriodText => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";
    public string ExpiryText => EffectiveStatus switch
    {
        "Active" => DaysRemaining <= 0 ? "Hết hạn hôm nay" : $"Còn {DaysRemaining} ngày",
        "Upcoming" => $"Bắt đầu {StartDate:dd/MM/yyyy}",
        "Expired" => $"Hết hạn {EndDate:dd/MM/yyyy}",
        _ => "Đã hủy"
    };
}

/// <summary>Hiệu quả kinh doanh gói tập từ view vw_PackagePerformance.</summary>
public class PackagePerformance
{
    public int PackageId { get; set; }
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int TotalSold { get; set; }
    public int ValidSold { get; set; }
    public int ActiveSubscribers { get; set; }
    public decimal TotalRevenue { get; set; }

    public string PriceText => global::GymPro.Domain.Models.StatusText.Money(Price);
    public string RevenueText => global::GymPro.Domain.Models.StatusText.Money(TotalRevenue);
    public string StatusText => IsActive ? "Đang kinh doanh" : "Ngừng kinh doanh";
    public string DurationText => DurationDays >= 365 && DurationDays % 365 == 0
        ? $"{DurationDays / 365} năm"
        : DurationDays % 30 == 0 ? $"{DurationDays / 30} tháng" : $"{DurationDays} ngày";
}

/// <summary>Một lượt điểm danh từ view vw_AttendanceDetails.</summary>
public class AttendanceDetail
{
    public int CheckInId { get; set; }
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string MemberPhone { get; set; } = string.Empty;
    public int MembershipId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public DateTime AttendanceDate { get; set; }
    public string CheckInTimeText { get; set; } = string.Empty;
    public string? CheckOutTimeText { get; set; }
    public int? DurationMinutes { get; set; }
    public string AttendanceStatus { get; set; } = string.Empty;
    public string? Note { get; set; }

    public bool IsOpen => CheckOutTime is null;
    public string DateText => AttendanceDate.ToString("dd/MM/yyyy");
    public string CheckOutDisplay => CheckOutTimeText ?? "—";
    public string DurationText => DurationMinutes switch
    {
        null => "—",
        < 60 => $"{DurationMinutes} phút",
        _ => $"{DurationMinutes / 60}h {DurationMinutes % 60:00}p"
    };
    public string TimeRangeText => $"{CheckInTimeText} - {CheckOutDisplay}";
    public string OpenStatusText => IsOpen ? "Đang trong phòng" : "Đã ra";
}

/// <summary>Khối lượng công việc HLV từ view vw_TrainerWorkload.</summary>
public class TrainerWorkload
{
    public int TrainerId { get; set; }
    public string TrainerCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public string? Bio { get; set; }
    public string Status { get; set; } = "Active";
    public int ActiveContracts { get; set; }
    public int TotalContracts { get; set; }
    public int TotalSessionsDone { get; set; }
    public int SessionsThisMonth { get; set; }
    public int MinutesThisMonth { get; set; }

    public string StatusDisplay => global::GymPro.Domain.Models.StatusText.Trainer(Status);
    public string SessionsThisMonthText => $"{SessionsThisMonth} buổi";
    public string HoursThisMonthText => $"{MinutesThisMonth / 60.0:0.#} giờ";
}

/// <summary>Chi tiết hợp đồng PT từ view vw_PtContractDetails.</summary>
public class PtContractDetail
{
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string MemberPhone { get; set; } = string.Empty;
    public int TrainerId { get; set; }
    public string TrainerCode { get; set; } = string.Empty;
    public string TrainerName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalSessions { get; set; }
    public int UsedSessions { get; set; }
    public int RemainingSessions { get; set; }
    public int ScheduledSessions { get; set; }
    public int AvailableSessions { get; set; }
    public decimal Price { get; set; }
    public string StoredStatus { get; set; } = "Active";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string EffectiveStatus { get; set; } = "Active";
    public int DaysRemaining { get; set; }
    public double ProgressPercent { get; set; }

    public string EffectiveStatusText => StatusText.PtContract(EffectiveStatus);
    public string PriceText => StatusText.Money(Price);
    public string ProgressText => $"{UsedSessions}/{TotalSessions} buổi";
    public string RemainingText => RemainingSessions > 0 ? $"{RemainingSessions} buổi" : "Đã hết buổi";
    public string PeriodText => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";
    public string EndDateText => EndDate.ToString("dd/MM/yyyy");
    public string ExpiryText => EffectiveStatus switch
    {
        "Active" => DaysRemaining < 0 ? "Đã hết hạn" : DaysRemaining == 0 ? "Hết hạn hôm nay" : $"Còn {DaysRemaining} ngày",
        "Completed" => "Đã hoàn thành",
        "Cancelled" => "Đã hủy",
        "Expired" => $"Hết hạn {EndDate:dd/MM/yyyy}",
        _ => "—"
    };
    public bool CanRecordSession => EffectiveStatus == "Active" && AvailableSessions > 0;
    public string ScheduleText => ScheduledSessions > 0 ? $"{ScheduledSessions} buổi đã xếp lịch" : "Chưa xếp lịch";
}

/// <summary>Một buổi tập PT đã ghi nhận (join hợp đồng, hội viên, HLV).</summary>
public class PtSessionDetail
{
    public int SessionId { get; set; }
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string TrainerName { get; set; } = string.Empty;
    public DateTime SessionDate { get; set; }
    public int DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public string SessionDateText => SessionDate.ToString("dd/MM/yyyy HH:mm");
    public string DurationText => $"{DurationMinutes} phút";
}

/// <summary>Các chỉ số KPI hiển thị ở trang Tổng quan.</summary>
public class DashboardStats
{
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int NewMembersThisMonth { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal MembershipRevenueThisMonth { get; set; }
    public decimal PtRevenueThisMonth { get; set; }
    public decimal RevenueLastMonth { get; set; }
    public int CheckInsToday { get; set; }
    public int OpenCheckIns { get; set; }
    public int ExpiringSoonCount { get; set; }
    public int ActivePtContracts { get; set; }
    public int ActiveSubscribers { get; set; }

    public string RevenueChangeText
    {
        get
        {
            if (RevenueLastMonth <= 0) return RevenueThisMonth > 0 ? "Chưa có dữ liệu tháng trước" : "Chưa có doanh thu";
            var pct = (RevenueThisMonth - RevenueLastMonth) / RevenueLastMonth * 100m;
            return pct >= 0 ? $"+{pct:0.#}% so với tháng trước" : $"{pct:0.#}% so với tháng trước";
        }
    }
    public bool RevenueUp => RevenueThisMonth >= RevenueLastMonth;
}

/// <summary>Doanh thu theo tháng từ view vw_MonthlyRevenue.</summary>
public class MonthlyRevenue
{
    public DateTime RevenueMonth { get; set; }
    public int RevenueYear { get; set; }
    public int RevenueMonthNo { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal MembershipRevenue { get; set; }
    public decimal PtRevenue { get; set; }
    public int TransactionCount { get; set; }

    public string MonthLabel => $"Th{RevenueMonthNo:00}";
    public string MonthKey => $"{RevenueMonthNo:00}/{RevenueYear}";
}
