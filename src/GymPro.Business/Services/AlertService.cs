using System.Net;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

/// <summary>Cảnh báo hội viên sắp hết hạn gói: danh sách + gửi email nhắc gia hạn (có ghi log).</summary>
public sealed class AlertService
{
    private readonly IMembershipRepository _memberships;
    private readonly IAlertRepository _alerts;
    private readonly IEmailSender _emailSender;
    private readonly AccessControl _access;

    public AlertService(IMembershipRepository memberships, IAlertRepository alerts, IEmailSender emailSender, AccessControl access)
    {
        _memberships = memberships;
        _alerts = alerts;
        _emailSender = emailSender;
        _access = access;
    }

    public List<MemberOverview> GetExpiringSoon(int days) => _memberships.GetExpiringSoon(days);

    public List<EmailLog> GetRecentLogs(int top = 50) => _alerts.GetRecent(top);

    public Dictionary<int, EmailLog> GetLatestLogsByMembership()
    {
        var result = new Dictionary<int, EmailLog>();
        foreach (var log in _alerts.GetLatestPerMembership())
        {
            if (log.MembershipId.HasValue && !result.ContainsKey(log.MembershipId.Value))
                result[log.MembershipId.Value] = log;
        }
        return result;
    }

    public string BuildSubject(MemberOverview member)
    {
        var days = Math.Max(0, member.DaysRemaining ?? 0);
        return $"Nhắc gia hạn gói {member.PackageName} – còn {days} ngày";
    }

    public EmailSendResult SendReminder(MemberOverview member, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.SendAlerts);
        return SendOne(member);
    }

    public AlertSendSummary SendReminders(IEnumerable<MemberOverview> members, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.SendAlerts);
        return SendMany(members);
    }

    /// <summary>
    /// Chạy gửi email nhắc hết hạn tự động theo lịch: chỉ chạy khi đã bật, đã đến giờ gửi (bỏ qua khi <paramref name="force"/> = true,
    /// dùng cho chế độ dòng lệnh <c>--send-alerts</c> theo Task Scheduler), chưa chạy trong ngày và bỏ qua hội viên đã được nhắc
    /// thành công trong cùng ngày (theo EmailLogs). Không kiểm tra quyền vì đây là tiến trình hệ thống chạy theo cấu hình của Admin.
    /// </summary>
    public AutoSendResult RunAutoSend(AlertSettings settings, DateTime now, bool force = false)
    {
        var result = new AutoSendResult();
        if (settings is null || !settings.AutoSendEnabled)
        {
            result.Message = "Tự động gửi email đang tắt.";
            return result;
        }
        if (settings.LastRunDate.HasValue && settings.LastRunDate.Value.Date == now.Date)
        {
            result.Message = "Hôm nay đã chạy tự động.";
            return result;
        }
        if (!force && now.TimeOfDay < settings.SendTimeSpan)
        {
            result.Message = $"Chưa đến giờ gửi tự động ({settings.SendTime}).";
            return result;
        }

        var days = Math.Clamp(settings.DaysBefore, 1, 30);
        var expiring = _memberships.GetExpiringSoon(days);
        var latestLogs = GetLatestLogsByMembership();

        var targets = new List<MemberOverview>();
        foreach (var member in expiring)
        {
            if (string.IsNullOrWhiteSpace(member.Email))
            {
                result.NoEmail++;
                continue;
            }
            if (member.MembershipId is int membershipId
                && latestLogs.TryGetValue(membershipId, out var log)
                && log.SentAt.Date == now.Date
                && log.Status is "Sent" or "Simulated")
            {
                result.AlreadyReminded++;
                continue;
            }
            targets.Add(member);
        }

        result.Ran = true;
        result.ExpiringCount = expiring.Count;
        result.Summary = SendMany(targets);
        result.Message = result.SummaryText;
        return result;
    }

    private EmailSendResult SendOne(MemberOverview member)
    {
        if (string.IsNullOrWhiteSpace(member.Email))
            return EmailSendResult.Fail("Hội viên chưa có địa chỉ email.");
        if (member.MembershipId is null)
            return EmailSendResult.Fail("Hội viên chưa có gói tập để nhắc gia hạn.");

        var subject = BuildSubject(member);
        var html = BuildReminderHtml(member);
        var result = _emailSender.Send(member.Email!, member.FullName, subject, html);

        try
        {
            _alerts.LogEmail(new EmailLog
            {
                MemberId = member.MemberId,
                MembershipId = member.MembershipId,
                EmailTo = member.Email!,
                Subject = subject,
                Status = result.Status,
                ErrorMessage = result.Success ? null : result.Message
            });
        }
        catch (Exception ex)
        {
            // Không làm hỏng luồng gửi email nếu ghi log thất bại
            result.Message += " (Không ghi được log: " + ex.Message + ")";
        }

        return result;
    }

    private AlertSendSummary SendMany(IEnumerable<MemberOverview> members)
    {
        var summary = new AlertSendSummary();
        foreach (var member in members)
        {
            summary.Total++;
            if (string.IsNullOrWhiteSpace(member.Email))
            {
                summary.Skipped++;
                continue;
            }

            var result = SendOne(member);
            switch (result.Status)
            {
                case "Sent": summary.Sent++; break;
                case "Simulated": summary.Simulated++; break;
                default:
                    summary.Failed++;
                    summary.Errors.Add($"{member.FullName}: {result.Message}");
                    break;
            }
        }
        return summary;
    }

    public string BuildReminderHtml(MemberOverview m)
    {
        var name = WebUtility.HtmlEncode(m.FullName);
        var package = WebUtility.HtmlEncode(m.PackageName ?? "gói tập");
        var days = Math.Max(0, m.DaysRemaining ?? 0);
        var endDate = m.MembershipEndDate?.ToString("dd/MM/yyyy") ?? "—";
        var code = WebUtility.HtmlEncode(m.MemberCode);
        var phone = WebUtility.HtmlEncode(m.Phone);

        var urgency = days <= 2
            ? "Gói tập của bạn sắp hết hạn trong thời gian rất ngắn. Hãy gia hạn ngay để không bị gián đoạn tập luyện."
            : "Gói tập của bạn sắp hết hạn. Gia hạn sớm để tiếp tục tập luyện không gián đoạn và nhận ưu đãi gia hạn.";

        return $@"<!DOCTYPE html>
<html lang=""vi"">
<head>
<meta charset=""utf-8"">
<title>Nhắc gia hạn gói tập – GymPro</title>
</head>
<body style=""margin:0;padding:0;background-color:#0e121a;font-family:'Segoe UI',Arial,sans-serif;color:#f8fafc;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#0e121a;padding:28px 12px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;background-color:#181f2c;border-radius:16px;overflow:hidden;border:1px solid #283446;"">
          <tr>
            <td style=""background-color:#f97316;padding:22px 28px;"">
              <div style=""font-size:24px;font-weight:800;color:#0f172a;letter-spacing:0.5px;"">GYM<span style=""color:#ffffff;"">PRO</span></div>
              <div style=""font-size:12px;font-weight:600;color:#0f172a;opacity:0.8;margin-top:2px;"">FITNESS CLUB • NHẮC GIA HẠN GÓI TẬP</div>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px;"">
              <p style=""margin:0 0 10px;font-size:16px;"">Xin chào <strong>{name}</strong>,</p>
              <p style=""margin:0 0 20px;font-size:14px;line-height:1.6;color:#cbd5e1;"">{WebUtility.HtmlEncode(urgency)}</p>

              <table role=""presentation"" width=""100%"" cellpadding=""10"" cellspacing=""0"" style=""background-color:#141b27;border:1px solid #283446;border-radius:12px;font-size:14px;color:#e2e8f0;"">
                <tr><td style=""color:#94a3b8;width:42%;"">Mã hội viên</td><td style=""font-weight:700;"">{code}</td></tr>
                <tr><td style=""color:#94a3b8;"">Gói tập hiện tại</td><td style=""font-weight:700;color:#fdba74;"">{package}</td></tr>
                <tr><td style=""color:#94a3b8;"">Ngày hết hạn</td><td style=""font-weight:700;"">{endDate}</td></tr>
                <tr><td style=""color:#94a3b8;"">Thời hạn còn lại</td><td style=""font-weight:800;font-size:18px;color:#f97316;"">{days} ngày</td></tr>
              </table>

              <p style=""margin:22px 0 8px;font-size:14px;line-height:1.6;color:#cbd5e1;"">Vui lòng ghé quầy lễ tân hoặc liên hệ hotline <strong style=""color:#f8fafc;"">1900 0000</strong> để gia hạn / nâng cấp gói tập. Bạn cũng có thể xuất trình mã QR trên thẻ hội viên tại quầy.</p>
              <div style=""margin-top:22px;padding:14px 18px;background-color:#2a1a10;border-left:4px solid #f97316;border-radius:8px;font-size:13px;color:#fdba74;"">
                Mẹo: Gia hạn nối tiếp trước khi gói hết hạn để giữ nguyên toàn bộ quyền lợi và không bị gián đoạn thời gian tập.
              </div>
            </td>
          </tr>
          <tr>
            <td style=""padding:18px 28px;background-color:#0f151f;border-top:1px solid #283446;font-size:12px;color:#64748b;line-height:1.6;"">
              Email được gửi tự động bởi hệ thống GymPro tới <span style=""color:#94a3b8;"">{WebUtility.HtmlEncode(m.Email ?? string.Empty)}</span> (SĐT {phone}).<br>
              Nếu bạn đã gia hạn, vui lòng bỏ qua thông báo này.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
    }
}
