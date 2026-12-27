using System.Net;
using System.Net.Mail;
using System.Text;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;

namespace GymPro.Business.Email;

/// <summary>
/// Gửi email qua SMTP; nếu bật chế độ mô phỏng (hoặc chưa cấu hình Host) thì ghi email ra
/// thư mục email-outbox cạnh file chạy để demo mà không cần tài khoản SMTP thật.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private SmtpSettings _settings;

    public SmtpEmailSender(SmtpSettings settings) => _settings = settings;

    public SmtpSettings Settings => _settings;

    public void UpdateSettings(SmtpSettings settings) => _settings = settings;

    public EmailSendResult Send(string toEmail, string toName, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
            return EmailSendResult.Fail("Hội viên chưa có địa chỉ email.");

        if (!_settings.IsRealSmtp)
            return WriteOutbox(toEmail, toName, subject, htmlBody);

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(string.IsNullOrWhiteSpace(_settings.FromEmail) ? "no-reply@gympro.vn" : _settings.FromEmail,
                    string.IsNullOrWhiteSpace(_settings.FromName) ? "GymPro" : _settings.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            message.To.Add(new MailAddress(toEmail.Trim(), string.IsNullOrWhiteSpace(toName) ? toEmail.Trim() : toName));

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password),
                Timeout = 15000
            };
            client.Send(message);
            return EmailSendResult.Ok("Sent", "Đã gửi email tới " + toEmail);
        }
        catch (Exception ex)
        {
            return EmailSendResult.Fail(ex.Message);
        }
    }

    private EmailSendResult WriteOutbox(string toEmail, string toName, string subject, string htmlBody)
    {
        try
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "email-outbox");
            Directory.CreateDirectory(dir);
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var safe = new string(toEmail.TakeWhile(c => c != '@').Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            var path = Path.Combine(dir, $"{stamp}_{safe}_{Guid.NewGuid().ToString("N")[..4]}.html");
            var header = $"<!-- GymPro email (mô phỏng)\nTo: {toName} <{toEmail}>\nFrom: {_settings.FromName} <{_settings.FromEmail}>\nSubject: {subject}\n-->\n";
            File.WriteAllText(path, header + htmlBody, new UTF8Encoding(false));
            return EmailSendResult.Ok("Simulated", "Đã lưu email mô phỏng: " + Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            return EmailSendResult.Fail("Không thể ghi email mô phỏng: " + ex.Message);
        }
    }
}
