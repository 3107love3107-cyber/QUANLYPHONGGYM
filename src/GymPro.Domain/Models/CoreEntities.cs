using System.Globalization;

namespace GymPro.Domain.Models;

/// <summary>Các hàm chuyển mã trạng thái kỹ thuật sang nhãn tiếng Việt và định dạng hiển thị.</summary>
public static class StatusText
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string Member(string? status) => status switch
    {
        "Active" => "Đang hoạt động",
        "Locked" => "Tạm khóa",
        "Inactive" => "Đã nghỉ",
        _ => "Không xác định"
    };

    public static string Membership(string? status) => status switch
    {
        "Active" => "Đang hiệu lực",
        "Upcoming" => "Sắp hiệu lực",
        "Expired" => "Hết hạn",
        "Cancelled" => "Đã hủy",
        null or "" => "Chưa có gói",
        _ => status
    };

    public static string Trainer(string? status) => status switch
    {
        "Active" => "Đang làm việc",
        "OnLeave" => "Tạm nghỉ",
        "Inactive" => "Đã nghỉ",
        _ => "Không xác định"
    };

    public static string PtContract(string? status) => status switch
    {
        "Active" => "Đang hiệu lực",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        "Expired" => "Hết hạn",
        _ => "Không xác định"
    };

    public static string Schedule(string? status) => status switch
    {
        "Scheduled" => "Đã xếp lịch",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => "Không xác định"
    };

    public static string PaymentMethod(string? method) => method switch
    {
        "Cash" => "Tiền mặt",
        "BankTransfer" => "Chuyển khoản",
        "Card" => "Thẻ ngân hàng",
        "EWallet" => "Ví điện tử",
        _ => "Không xác định"
    };

    public static string PaymentType(string? type) => type switch
    {
        "Membership" => "Gói mới",
        "Renewal" => "Gia hạn",
        "Upgrade" => "Nâng cấp",
        "PT" => "Hợp đồng PT",
        _ => "Thanh toán"
    };

    public static string EmailStatus(string? status) => status switch
    {
        "Sent" => "Đã gửi",
        "Simulated" => "Mô phỏng",
        "Failed" => "Thất bại",
        _ => "Không xác định"
    };

    public static string Money(decimal value) => value.ToString("N0", Vi) + " đ";
    public static string MoneyShort(decimal value)
    {
        if (Math.Abs(value) >= 1_000_000_000) return (value / 1_000_000_000m).ToString("0.##", Vi) + " tỷ";
        if (Math.Abs(value) >= 1_000_000) return (value / 1_000_000m).ToString("0.#", Vi) + " tr";
        if (Math.Abs(value) >= 1_000) return (value / 1_000m).ToString("0", Vi) + "K";
        return value.ToString("0", Vi);
    }

    public static string Date(DateTime? date) => date?.ToString("dd/MM/yyyy") ?? "—";
    public static string DateTime(DateTime? value) => value?.ToString("dd/MM/yyyy HH:mm") ?? "—";
}

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public string RoleText => Role == "Admin" ? "Quản trị viên" : "Lễ tân";
    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return (parts[^2][..1] + parts[^1][..1]).ToUpperInvariant();
        }
    }
}

/// <summary>Bản ghi xác thực của tài khoản: thông tin người dùng + hash mật khẩu + trạng thái đăng nhập sai.</summary>
public class UserAuthRecord
{
    public User User { get; set; } = new();
    public string PasswordHash { get; set; } = string.Empty;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

/// <summary>Trạng thái sau một lần đăng nhập sai (số lần đã sai, thời điểm mở khóa nếu có).</summary>
public class LoginAttemptState
{
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntil { get; set; }
}

public class Member
{
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string CardCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = "Nam";
    public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-25);
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTime JoinDate { get; set; } = DateTime.Today;
    public string Status { get; set; } = "Active";
    public string? EmergencyContact { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MembershipPackage
{
    public int PackageId { get; set; }
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public int DurationDays { get; set; } = 30;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string PriceText => StatusText.Money(Price);
    public string DurationText => DurationDays >= 365 && DurationDays % 365 == 0
        ? $"{DurationDays / 365} năm"
        : DurationDays % 30 == 0 ? $"{DurationDays / 30} tháng ({DurationDays} ngày)" : $"{DurationDays} ngày";
}

public class Trainer
{
    public int TrainerId { get; set; }
    public string TrainerCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = "Nam";
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public DateTime HireDate { get; set; } = DateTime.Today;
    public string? Bio { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string StatusDisplay => global::GymPro.Domain.Models.StatusText.Trainer(Status);
    public override string ToString() => $"{TrainerCode} - {FullName} ({Specialization})";
}
