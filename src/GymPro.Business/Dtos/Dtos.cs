using GymPro.Domain.Models;

namespace GymPro.Business.Dtos;

/// <summary>Kết quả xem trước khi đăng ký / gia hạn gói tập.</summary>
public class MembershipPreview
{
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalDays { get; set; }
    public decimal Price { get; set; }
    public bool IsExtended { get; set; }
    public DateTime? PreviousEndDate { get; set; }
    public string? ConflictMessage { get; set; }
    public bool IsValid => string.IsNullOrEmpty(ConflictMessage);

    public string PeriodText => $"{StartDate:dd/MM/yyyy} → {EndDate:dd/MM/yyyy}";
}

/// <summary>Kết quả xem trước khi nâng cấp gói tập.</summary>
public class UpgradePreview
{
    public int MembershipId { get; set; }
    public int MemberId { get; set; }
    public string OldPackageName { get; set; } = string.Empty;
    public decimal OldPrice { get; set; }
    public DateTime OldEndDate { get; set; }
    public int NewPackageId { get; set; }
    public string NewPackageName { get; set; } = string.Empty;
    public int NewDurationDays { get; set; }
    public decimal NewPrice { get; set; }
    public decimal DefaultFee { get; set; }
    public DateTime NewStartDate { get; set; }
    public DateTime NewEndDate { get; set; }
    public string? ConflictMessage { get; set; }
    public bool IsValid => string.IsNullOrEmpty(ConflictMessage);

    public string NewPeriodText => $"{NewStartDate:dd/MM/yyyy} - {NewEndDate:dd/MM/yyyy}";
}

/// <summary>Kết quả tra cứu hội viên ở quầy điểm danh.</summary>
public class MemberLookupResult
{
    public MemberOverview? Member { get; set; }
    public string? Message { get; set; }
    public bool Found => Member is not null;
}

/// <summary>Dữ liệu tổng hợp cho trang Tổng quan.</summary>
public class DashboardData
{
    public DashboardStats Stats { get; set; } = new();
    public List<MonthlyRevenue> RevenueByMonth { get; set; } = new();
    public List<PackagePerformance> Packages { get; set; } = new();
    public List<MemberOverview> ExpiringSoon { get; set; } = new();
    public List<AttendanceDetail> RecentCheckIns { get; set; } = new();
}
