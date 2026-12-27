using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class PtRepository : IPtRepository
{
    private readonly DbConnectionFactory _factory;

    public PtRepository(DbConnectionFactory factory) => _factory = factory;

    public List<PtContractDetail> GetContracts(string? keyword, string? status)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PtContractDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PtContractDetails
WHERE (@Keyword = N'' OR ContractCode LIKE @Pattern
       OR MemberCode LIKE @Pattern
       OR MemberPhone LIKE @Pattern
       OR MemberName COLLATE Vietnamese_CI_AI LIKE @Pattern
       OR TrainerName COLLATE Vietnamese_CI_AI LIKE @Pattern)
  AND (@Status = N'' OR EffectiveStatus = @Status)
ORDER BY CASE EffectiveStatus
             WHEN N'Active' THEN 0
             WHEN N'Expired' THEN 1
             WHEN N'Completed' THEN 2
             ELSE 3
         END,
         EndDate DESC, ContractId DESC;", connection);

            var kw = (keyword ?? string.Empty).Trim();
            command.With("@Keyword", kw)
                   .With("@Pattern", "%" + kw + "%")
                   .With("@Status", (status ?? string.Empty).Trim());

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPtContract(reader));
            return result;
        });
    }

    public List<PtContractDetail> GetActiveContracts()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PtContractDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PtContractDetails
WHERE EffectiveStatus = N'Active' AND AvailableSessions > 0
ORDER BY EndDate, ContractId;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPtContract(reader));
            return result;
        });
    }

    public PtContractDetail? GetContract(int contractId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("SELECT * FROM dbo.vw_PtContractDetails WHERE ContractId = @ContractId;", connection);
            command.With("@ContractId", contractId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? Mappers.MapPtContract(reader) : null;
        });
    }

    public int CreateContract(int memberId, int trainerId, DateTime startDate, DateTime endDate, int totalSessions, decimal price, string? paymentMethod, string? notes, int? createdBy)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtContract_Create", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@MemberId", memberId)
                   .With("@TrainerId", trainerId)
                   .With("@StartDate", startDate.Date)
                   .With("@EndDate", endDate.Date)
                   .With("@TotalSessions", totalSessions)
                   .With("@Price", price)
                   .With("@PaymentMethod", string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod!)
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            var output = command.AddOutput("@ContractId", SqlDbType.Int);
            command.AddOutput("@PaymentId", SqlDbType.Int);

            command.ExecuteNonQuery();
            return Convert.ToInt32(output.Value);
        });
    }

    public void CompleteSession(int contractId, DateTime sessionDate, int durationMinutes, string? notes, int? createdBy)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtSession_Complete", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@ContractId", contractId)
                   .With("@SessionDate", sessionDate)
                   .With("@DurationMinutes", durationMinutes)
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            command.AddOutput("@SessionId", SqlDbType.Int);

            command.ExecuteNonQuery();
        });
    }

    public void CancelContract(int contractId)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtContract_Cancel", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@ContractId", contractId);
            command.ExecuteNonQuery();
        });
    }

    public List<PtSessionDetail> GetSessions(int? contractId, int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PtSessionDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT TOP (@Top)
    s.SessionId, s.ContractId, pc.ContractCode,
    m.FullName AS MemberName, t.FullName AS TrainerName,
    s.SessionDate, s.DurationMinutes, s.Notes, s.CreatedAt
FROM dbo.PtSessions s
JOIN dbo.PtContracts pc ON pc.ContractId = s.ContractId
JOIN dbo.Members m ON m.MemberId = pc.MemberId
JOIN dbo.Trainers t ON t.TrainerId = pc.TrainerId
WHERE (@ContractId IS NULL OR s.ContractId = @ContractId)
ORDER BY s.SessionDate DESC, s.SessionId DESC;", connection);
            command.With("@ContractId", contractId.HasValue ? contractId.Value : DBNull.Value)
                   .With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new PtSessionDetail
                {
                    SessionId = reader.Int("SessionId"),
                    ContractId = reader.Int("ContractId"),
                    ContractCode = reader.Str("ContractCode"),
                    MemberName = reader.Str("MemberName"),
                    TrainerName = reader.Str("TrainerName"),
                    SessionDate = reader.Date("SessionDate"),
                    DurationMinutes = reader.Int("DurationMinutes"),
                    Notes = reader.StrN("Notes"),
                    CreatedAt = reader.Date("CreatedAt")
                });
            }
            return result;
        });
    }
}
