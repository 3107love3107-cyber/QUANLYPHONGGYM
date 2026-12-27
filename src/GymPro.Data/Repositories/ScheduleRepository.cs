using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class ScheduleRepository : IScheduleRepository
{
    private readonly DbConnectionFactory _factory;

    public ScheduleRepository(DbConnectionFactory factory) => _factory = factory;

    public List<PtScheduleDetail> Search(string? keyword, string? status)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PtScheduleDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PtScheduleDetails
WHERE (@Keyword = N'' OR ScheduleCode LIKE @Pattern
       OR ContractCode LIKE @Pattern
       OR MemberCode LIKE @Pattern
       OR MemberPhone LIKE @Pattern
       OR MemberName COLLATE Vietnamese_CI_AI LIKE @Pattern
       OR TrainerName COLLATE Vietnamese_CI_AI LIKE @Pattern
       OR ISNULL(Room, N'') COLLATE Vietnamese_CI_AI LIKE @Pattern)
  AND (@Status = N'' OR Status = @Status)
ORDER BY CASE Status WHEN N'Scheduled' THEN 0 WHEN N'Completed' THEN 1 ELSE 2 END,
         CASE WHEN Status = N'Scheduled' THEN ScheduleDate END ASC,
         CASE WHEN Status = N'Scheduled' THEN StartTime END ASC,
         ScheduleDate DESC,
         StartTime DESC;", connection);

            var kw = (keyword ?? string.Empty).Trim();
            command.With("@Keyword", kw)
                   .With("@Pattern", "%" + kw + "%")
                   .With("@Status", (status ?? string.Empty).Trim());

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapSchedule(reader));
            return result;
        });
    }

    public PtScheduleDetail? GetById(int scheduleId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("SELECT * FROM dbo.vw_PtScheduleDetails WHERE ScheduleId = @ScheduleId;", connection);
            command.With("@ScheduleId", scheduleId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? Mappers.MapSchedule(reader) : null;
        });
    }

    public int CreateSchedule(int contractId, DateTime scheduleDate, TimeSpan startTime, int durationMinutes, string? room, string? notes, int? createdBy)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtSchedule_Create", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@ContractId", contractId)
                   .With("@ScheduleDate", scheduleDate.Date)
                   .With("@StartTime", startTime)
                   .With("@DurationMinutes", durationMinutes)
                   .With("@Room", string.IsNullOrWhiteSpace(room) ? null : room!.Trim())
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            var output = command.AddOutput("@ScheduleId", SqlDbType.Int);

            command.ExecuteNonQuery();
            return Convert.ToInt32(output.Value);
        });
    }

    public bool HasRoomConflict(DateTime scheduleDate, TimeSpan startTime, int durationMinutes, string room)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT CASE WHEN EXISTS (
    SELECT 1 FROM dbo.PtSchedules
    WHERE ScheduleDate = @ScheduleDate
      AND Status = N'Scheduled'
      AND Room IS NOT NULL
      AND LTRIM(RTRIM(Room)) = @Room
      AND StartTime < @EndTime
      AND @StartTime < EndTime
) THEN 1 ELSE 0 END;", connection);
            command.With("@ScheduleDate", scheduleDate.Date)
                   .With("@StartTime", startTime)
                   .With("@EndTime", startTime.Add(TimeSpan.FromMinutes(durationMinutes)))
                   .With("@Room", room);

            return Convert.ToInt32(command.ExecuteScalar()) == 1;
        });
    }

    public void CompleteSchedule(int scheduleId, string? notes, int? createdBy)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtSchedule_Complete", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@ScheduleId", scheduleId)
                   .With("@Notes", string.IsNullOrWhiteSpace(notes) ? null : notes!.Trim())
                   .With("@CreatedBy", createdBy.HasValue ? createdBy.Value : DBNull.Value);
            command.AddOutput("@SessionId", SqlDbType.Int);

            command.ExecuteNonQuery();
        });
    }

    public void CancelSchedule(int scheduleId)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_PtSchedule_Cancel", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@ScheduleId", scheduleId);
            command.ExecuteNonQuery();
        });
    }
}
