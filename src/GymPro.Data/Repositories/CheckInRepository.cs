using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class CheckInRepository : ICheckInRepository
{
    private readonly DbConnectionFactory _factory;

    public CheckInRepository(DbConnectionFactory factory) => _factory = factory;

    public AttendanceDetail CheckIn(int memberId, string? note, int? createdBy)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Member_CheckIn", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@MemberId", memberId)
                   .With("@Note", string.IsNullOrWhiteSpace(note) ? null : note!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            var output = command.AddOutput("@CheckInId", SqlDbType.Int);

            command.ExecuteNonQuery();
            var id = Convert.ToInt32(output.Value);
            return GetByIdInternal(connection, id)!;
        });
    }

    public AttendanceDetail CheckOut(int checkInId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using (var command = new SqlCommand("dbo.sp_Member_CheckOut", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.With("@CheckInId", checkInId);
                command.ExecuteNonQuery();
            }

            return GetByIdInternal(connection, checkInId)!;
        });
    }

    public AttendanceDetail? GetById(int checkInId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            return GetByIdInternal(connection, checkInId);
        });
    }

    public List<AttendanceDetail> GetToday()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<AttendanceDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT * FROM dbo.vw_AttendanceDetails
WHERE AttendanceDate = CAST(GETDATE() AS date)
ORDER BY CheckInTime DESC;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapAttendance(reader));
            return result;
        });
    }

    public List<AttendanceDetail> GetOpen()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<AttendanceDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT * FROM dbo.vw_AttendanceDetails
WHERE CheckOutTime IS NULL
ORDER BY CheckInTime;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapAttendance(reader));
            return result;
        });
    }

    public List<AttendanceDetail> GetRecent(int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<AttendanceDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TOP (@Top) * FROM dbo.vw_AttendanceDetails
ORDER BY CheckInTime DESC;", connection);
            command.With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapAttendance(reader));
            return result;
        });
    }

    public List<AttendanceDetail> GetByMember(int memberId, int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<AttendanceDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TOP (@Top) * FROM dbo.vw_AttendanceDetails
WHERE MemberId = @MemberId
ORDER BY CheckInTime DESC;", connection);
            command.With("@MemberId", memberId).With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapAttendance(reader));
            return result;
        });
    }

    private static AttendanceDetail? GetByIdInternal(SqlConnection connection, int checkInId)
    {
        using var command = new SqlCommand("SELECT * FROM dbo.vw_AttendanceDetails WHERE CheckInId = @CheckInId;", connection);
        command.With("@CheckInId", checkInId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Mappers.MapAttendance(reader) : null;
    }
}
