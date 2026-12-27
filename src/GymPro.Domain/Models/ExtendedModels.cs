namespace GymPro.Domain.Models;

/// <summary>Một giao dịch thanh toán từ view vw_PaymentDetails.</summary>
public class PaymentDetail
{
    public int PaymentId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public int? ReferenceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
    public string? Notes { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string Status { get; set; } = "Completed";
    public DateTime? RefundedAt { get; set; }
    public decimal? RefundAmount { get; set; }
    public string? RefundReason { get; set; }
    public string RefundedByName { get; set; } = string.Empty;

    public string PaymentTypeText => StatusText.PaymentType(PaymentType);
    public string PaymentMethodText => StatusText.PaymentMethod(PaymentMethod);
    public string AmountText => StatusText.Money(Amount);
    public string PaidAtText => PaidAt.ToString("dd/MM/yyyy HH:mm");
    public string NoteDisplay => string.IsNullOrWhiteSpace(Notes) ? Description : Notes!;
    public bool IsRefunded => string.Equals(Status, "Refunded", StringComparison.OrdinalIgnoreCase);
    public string PaymentStatusText => IsRefunded ? "Đã hoàn tiền" : "Thành công";
    public string RefundedAtText => RefundedAt?.ToString("dd/MM/yyyy HH:mm") ?? string.Empty;
    public string RefundAmountText => StatusText.Money(RefundAmount ?? 0m);
    public string RefundReasonDisplay => string.IsNullOrWhiteSpace(RefundReason) ? "—" : RefundReason!;
}

/// <summary>Một lịch tập PT từ view vw_PtScheduleDetails.</summary>
public class PtScheduleDetail
{
    public int ScheduleId { get; set; }
    public string ScheduleCode { get; set; } = string.Empty;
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
    public DateTime ScheduleDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string StartTimeText { get; set; } = string.Empty;
    public string EndTimeText { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public DateTime StartDateTime { get; set; }
    public bool IsPast { get; set; }
    public string? Room { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public string DateText => ScheduleDate.ToString("dd/MM/yyyy");
    public string TimeRangeText => $"{StartTimeText} - {EndTimeText}";
    public string DurationText => $"{DurationMinutes} phút";
    public string RoomDisplay => string.IsNullOrWhiteSpace(Room) ? "—" : Room!;
    public string StatusText => global::GymPro.Domain.Models.StatusText.Schedule(Status);
    public bool CanComplete => Status == "Scheduled";
    public bool CanCancel => Status == "Scheduled";
    public bool IsUpcoming => Status == "Scheduled" && !IsPast;
    public bool IsOverdue => Status == "Scheduled" && IsPast;
    public string TimingHint => Status switch
    {
        "Scheduled" when IsPast => "Đã qua giờ — cần hoàn thành",
        "Scheduled" => "Sắp diễn ra",
        "Completed" => "Đã hoàn thành",
        _ => "Đã hủy"
    };
}

/// <summary>Lịch sử gửi email nhắc hết hạn.</summary>
public class EmailLog
{
    public int LogId { get; set; }
    public int MemberId { get; set; }
    public int? MembershipId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string EmailTo { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Status { get; set; } = "Simulated";
    public string? ErrorMessage { get; set; }
    public DateTime SentAt { get; set; }

    public string StatusText => global::GymPro.Domain.Models.StatusText.EmailStatus(Status);
    public string SentAtText => SentAt.ToString("dd/MM/yyyy HH:mm");
    public string NoteDisplay => Status == "Failed" && !string.IsNullOrWhiteSpace(ErrorMessage) ? ErrorMessage! : Subject;
}

/// <summary>Tỷ lệ hội viên tái đăng ký theo tháng (view vw_RenewalRateByMonth).</summary>
public class RenewalRatePoint
{
    public DateTime RenewalMonth { get; set; }
    public int RenewalYear { get; set; }
    public int RenewalMonthNo { get; set; }
    public int DueMembers { get; set; }
    public int RenewedMembers { get; set; }
    public int LostMembers { get; set; }
    public decimal RenewalRate { get; set; }

    public string MonthLabel => $"Th{RenewalMonthNo:00}";
    public string MonthKey => $"{RenewalMonthNo:00}/{RenewalYear}";
    public string RateText => RenewalRate.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + "%";
    public string TooltipText => $"{MonthLabel}/{RenewalYear}: {RateText} ({RenewedMembers}/{DueMembers} hội viên tái đăng ký)";
}

/// <summary>Kết quả gửi một email.</summary>
public class EmailSendResult
{
    public bool Success { get; set; }
    public string Status { get; set; } = "Failed"; // Sent | Simulated | Failed
    public string Message { get; set; } = string.Empty;

    public static EmailSendResult Ok(string status, string message) => new() { Success = true, Status = status, Message = message };
    public static EmailSendResult Fail(string message) => new() { Success = false, Status = "Failed", Message = message };
}

/// <summary>Tổng hợp kết quả gửi email hàng loạt.</summary>
public class AlertSendSummary
{
    public int Total { get; set; }
    public int Sent { get; set; }
    public int Simulated { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; set; } = new();
    public int SuccessCount => Sent + Simulated;

    public string SummaryText
    {
        get
        {
            var parts = new List<string>();
            if (Sent > 0) parts.Add($"{Sent} đã gửi");
            if (Simulated > 0) parts.Add($"{Simulated} mô phỏng");
            if (Failed > 0) parts.Add($"{Failed} lỗi");
            if (Skipped > 0) parts.Add($"{Skipped} bỏ qua (thiếu email)");
            return parts.Count == 0 ? "Không có email nào được gửi" : string.Join(" • ", parts);
        }
    }
}

/// <summary>Cấu hình SMTP cho chức năng nhắc hết hạn qua email.</summary>
public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "no-reply@gympro.vn";
    public string FromName { get; set; } = "GymPro";
    public bool EnableSsl { get; set; } = true;
    public bool SimulationMode { get; set; } = true;

    public bool IsRealSmtp => !SimulationMode && !string.IsNullOrWhiteSpace(Host);
}

/// <summary>Cấu hình gửi email nhắc hết hạn tự động theo lịch (lưu trong appsettings.json).</summary>
public class AlertSettings
{
    public bool AutoSendEnabled { get; set; }
    /// <summary>Số ngày trước khi hết hạn sẽ nhắc (1–30).</summary>
    public int DaysBefore { get; set; } = 7;
    /// <summary>Giờ gửi trong ngày, dạng "HH:mm" (mặc định 08:00).</summary>
    public string SendTime { get; set; } = "08:00";
    /// <summary>Ngày chạy tự động gần nhất (để mỗi ngày chỉ chạy một lần).</summary>
    public DateTime? LastRunDate { get; set; }
    public string? LastRunSummary { get; set; }

    public TimeSpan SendTimeSpan => TimeSpan.TryParse(SendTime, out var t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1)
        ? t
        : new TimeSpan(8, 0, 0);

    public string LastRunText => LastRunDate.HasValue
        ? $"{LastRunDate.Value:dd/MM/yyyy}" + (string.IsNullOrWhiteSpace(LastRunSummary) ? string.Empty : $" — {LastRunSummary}")
        : "Chưa chạy lần nào";
}

/// <summary>Kết quả một lần chạy gửi email nhắc hết hạn tự động.</summary>
public class AutoSendResult
{
    public bool Ran { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ExpiringCount { get; set; }
    public int AlreadyReminded { get; set; }
    public int NoEmail { get; set; }
    public AlertSendSummary Summary { get; set; } = new();

    public string SummaryText => !Ran
        ? Message
        : Summary.SuccessCount == 0
            ? $"Không có email mới (đã nhắc {AlreadyReminded}, thiếu email {NoEmail})"
            : $"Đã gửi {Summary.SuccessCount} email nhắc hết hạn" + (Summary.Failed > 0 ? $", {Summary.Failed} lỗi" : string.Empty);
}
