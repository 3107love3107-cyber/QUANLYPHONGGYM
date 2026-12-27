using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly DbConnectionFactory _factory;

    public PaymentRepository(DbConnectionFactory factory) => _factory = factory;

    public List<PaymentDetail> GetByMember(int memberId)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PaymentDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT * FROM dbo.vw_PaymentDetails
WHERE MemberId = @MemberId
ORDER BY PaidAt DESC, PaymentId DESC;", connection);
            command.With("@MemberId", memberId);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPayment(reader));
            return result;
        });
    }

    public List<PaymentDetail> GetRecent(int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PaymentDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TOP (@Top) * FROM dbo.vw_PaymentDetails
ORDER BY PaidAt DESC, PaymentId DESC;", connection);
            command.With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPayment(reader));
            return result;
        });
    }

    public PaymentDetail? GetById(int paymentId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("SELECT * FROM dbo.vw_PaymentDetails WHERE PaymentId = @PaymentId;", connection);
            command.With("@PaymentId", paymentId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? Mappers.MapPayment(reader) : null;
        });
    }

    public void Refund(int paymentId, string? reason, int? refundedBy)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("dbo.sp_Payment_Refund", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@PaymentId", paymentId)
                   .With("@Reason", string.IsNullOrWhiteSpace(reason) ? null : reason!.Trim())
                   .With("@RefundedBy", refundedBy.HasValue ? refundedBy.Value : DBNull.Value);
            command.ExecuteNonQuery();
        });
    }
}
