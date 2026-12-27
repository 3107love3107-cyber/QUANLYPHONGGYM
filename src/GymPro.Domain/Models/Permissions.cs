namespace GymPro.Domain.Models;

/// <summary>Mã quyền theo chức năng, dùng để phân quyền theo vai trò (Admin / Staff).</summary>
public static class Permissions
{
    /// <summary>Thêm/sửa/khóa hội viên.</summary>
    public const string ManageMembers = "members.manage";
    /// <summary>Thêm/sửa/ngừng bán gói tập (danh mục).</summary>
    public const string ManagePackages = "packages.manage";
    /// <summary>Đăng ký, gia hạn, nâng cấp gói tập cho hội viên.</summary>
    public const string ManageMembership = "membership.manage";
    /// <summary>Hủy gói tập đang hiệu lực.</summary>
    public const string CancelMembership = "membership.cancel";
    /// <summary>Check-in / check-out hội viên.</summary>
    public const string UseCheckIn = "checkin.use";
    /// <summary>Thêm/sửa/đổi trạng thái huấn luyện viên.</summary>
    public const string ManageTrainers = "trainers.manage";
    /// <summary>Tạo hợp đồng PT và ghi nhận buổi tập.</summary>
    public const string ManagePtContracts = "pt.manage";
    /// <summary>Hủy hợp đồng PT.</summary>
    public const string CancelPtContract = "pt.cancel";
    /// <summary>Xếp lịch, hoàn thành, hủy lịch tập PT.</summary>
    public const string ManageSchedules = "schedule.manage";
    /// <summary>Gửi email nhắc hết hạn.</summary>
    public const string SendAlerts = "alerts.send";
    /// <summary>Hoàn tiền giao dịch thanh toán.</summary>
    public const string RefundPayment = "payments.refund";
    /// <summary>Xem báo cáo và xuất Excel/CSV.</summary>
    public const string ViewReports = "reports.view";
    /// <summary>Cấu hình SMTP và các thiết lập hệ thống.</summary>
    public const string ConfigureSystem = "system.configure";
}

/// <summary>
/// Ma trận phân quyền theo vai trò.
/// - Admin: toàn quyền.
/// - Staff (lễ tân): nghiệp vụ quầy hằng ngày (hội viên, gói tập của hội viên, điểm danh,
///   hợp đồng PT &amp; lịch tập, gửi email nhắc); không quản lý danh mục gói/HLV, không hủy giao dịch,
///   không xem báo cáo, không cấu hình hệ thống.
/// </summary>
public static class RolePermissions
{
    public const string AdminRole = "Admin";
    public const string StaffRole = "Staff";

    private static readonly HashSet<string> StaffPermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        Permissions.ManageMembers,
        Permissions.ManageMembership,
        Permissions.UseCheckIn,
        Permissions.ManagePtContracts,
        Permissions.ManageSchedules,
        Permissions.SendAlerts
    };

    public static bool Allows(string? role, string permission)
    {
        if (string.Equals(role, AdminRole, StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(role, StaffRole, StringComparison.OrdinalIgnoreCase)) return StaffPermissions.Contains(permission);
        return false;
    }

    public static bool Can(this User user, string permission) =>
        user is not null && user.IsActive && Allows(user.Role, permission);
}
