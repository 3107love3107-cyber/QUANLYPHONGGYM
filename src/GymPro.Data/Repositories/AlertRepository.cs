using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class AlertRepository : IAlertRepository
{
    private readonly DbConnectionFactory _factory;

    public AlertRepository(DbConnectionFactory factory) => _factory = factory;

    public void LogEmail(EmailLog log)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
INSERT INTO dbo.EmailLogs (MemberId, MembershipId, EmailTo, Subject, Status, ErrorMessage)
VALUES (@MemberId, @MembershipId, @EmailTo, @Subject, @Status, @ErrorMessage);", connection);
            command.With("@MemberId", log.MemberId)
                   .With("@MembershipId", log.MembershipId.HasValue ? log.MembershipId.Value : DBNull.Value)
                   .With("@EmailTo", log.EmailTo)
                   .With("@Subject", log.Subject)
                   .With("@Status", log.Status)
                   .With("@ErrorMessage", string.IsNullOrWhiteSpace(log.ErrorMessage) ? null : log.ErrorMessage!.Trim());
            command.ExecuteNonQuery();
        });
    }

    public List<EmailLog> GetRecent(int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<EmailLog>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TOP (@Top)
    l.LogId, l.MemberId, l.MembershipId, m.FullName AS MemberName,
    l.EmailTo, l.Subject, l.Status, l.ErrorMessage, l.SentAt
FROM dbo.EmailLogs l
JOIN dbo.Members m ON m.MemberId = l.MemberId
ORDER BY l.SentAt DESC, l.LogId DESC;", connection);
            command.With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapEmailLog(reader));
            return result;
        });
    }

    public List<EmailLog> GetLatestPerMembership()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<EmailLog>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
;WITH Ranked AS
(
    SELECT l.LogId, l.MemberId, l.MembershipId, m.FullName AS MemberName,
           l.EmailTo, l.Subject, l.Status, l.ErrorMessage, l.SentAt,
           ROW_NUMBER() OVER (PARTITION BY l.MembershipId ORDER BY l.SentAt DESC, l.LogId DESC) AS rn
    FROM dbo.EmailLogs l
    JOIN dbo.Members m ON m.MemberId = l.MemberId
    WHERE l.MembershipId IS NOT NULL
)
SELECT LogId, MemberId, MembershipId, MemberName, EmailTo, Subject, Status, ErrorMessage, SentAt
FROM Ranked
WHERE rn = 1;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapEmailLog(reader));
            return result;
        });
    }
}
