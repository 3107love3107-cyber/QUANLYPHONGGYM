using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class MembershipRepository : IMembershipRepository
{
    private readonly DbConnectionFactory _factory;

    public MembershipRepository(DbConnectionFactory factory) => _factory = factory;

    public MembershipDetail? Register(int memberId, int packageId, DateTime startDate, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Membership_Register", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@MemberId", memberId)
                   .With("@PackageId", packageId)
                   .With("@StartDate", startDate.Date)
                   .With("@AmountPaid", amountPaid.HasValue ? amountPaid.Value : DBNull.Value)
                   .With("@PaymentMethod", string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod!)
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            var output = command.AddOutput("@NewMembershipId", SqlDbType.Int);
            command.AddOutput("@PaymentId", SqlDbType.Int);

            command.ExecuteNonQuery();
            var newId = Convert.ToInt32(output.Value);
            return GetByIdInternal(connection, newId);
        });
    }

    public MembershipDetail? Upgrade(int membershipId, int newPackageId, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Membership_Upgrade", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@MembershipId", membershipId)
                   .With("@NewPackageId", newPackageId)
                   .With("@AmountPaid", amountPaid.HasValue ? amountPaid.Value : DBNull.Value)
                   .With("@PaymentMethod", string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod!)
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            var output = command.AddOutput("@NewMembershipId", SqlDbType.Int);
            command.AddOutput("@PaymentId", SqlDbType.Int);

            command.ExecuteNonQuery();
            var newId = Convert.ToInt32(output.Value);
            return GetByIdInternal(connection, newId);
        });
    }

    public void Cancel(int membershipId)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("dbo.sp_Membership_Cancel", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@MembershipId", membershipId);
            command.ExecuteNonQuery();
        });
    }

    public MembershipDetail? GetById(int membershipId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            return GetByIdInternal(connection, membershipId);
        });
    }

    public List<MembershipDetail> GetByMember(int memberId)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MembershipDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT * FROM dbo.vw_MembershipDetails
WHERE MemberId = @MemberId
ORDER BY StartDate DESC, MembershipId DESC;", connection);
            command.With("@MemberId", memberId);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapMembershipDetail(reader));
            return result;
        });
    }

    public MembershipDetail? GetLatestForMember(int memberId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TOP (1) *
FROM dbo.vw_MembershipDetails
WHERE MemberId = @MemberId
ORDER BY CASE EffectiveStatus
             WHEN N'Active' THEN 0
             WHEN N'Upcoming' THEN 1
             WHEN N'Expired' THEN 2
             ELSE 3
         END,
         EndDate DESC,
         MembershipId DESC;", connection);
            command.With("@MemberId", memberId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? Mappers.MapMembershipDetail(reader) : null;
        });
    }

    public List<MemberOverview> GetExpiringSoon(int days)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MemberOverview>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_MemberOverview
WHERE MembershipStatus = N'Active'
  AND DaysRemaining BETWEEN 0 AND @Days
ORDER BY DaysRemaining, FullName;", connection);
            command.With("@Days", days);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapMemberOverview(reader));
            return result;
        });
    }

    private static MembershipDetail? GetByIdInternal(SqlConnection connection, int membershipId)
    {
        using var command = new SqlCommand("SELECT * FROM dbo.vw_MembershipDetails WHERE MembershipId = @MembershipId;", connection);
        command.With("@MembershipId", membershipId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Mappers.MapMembershipDetail(reader) : null;
    }
}
