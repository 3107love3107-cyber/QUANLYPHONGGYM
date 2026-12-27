using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class TrainerRepository : ITrainerRepository
{
    private readonly DbConnectionFactory _factory;

    public TrainerRepository(DbConnectionFactory factory) => _factory = factory;

    public List<TrainerWorkload> Search(string? keyword, string? status)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<TrainerWorkload>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_TrainerWorkload
WHERE (@Keyword = N'' OR TrainerCode LIKE @Pattern
       OR FullName COLLATE Vietnamese_CI_AI LIKE @Pattern
       OR Phone LIKE @Pattern
       OR Specialization COLLATE Vietnamese_CI_AI LIKE @Pattern)
  AND (@Status = N'' OR Status = @Status)
ORDER BY CASE Status WHEN N'Active' THEN 0 WHEN N'OnLeave' THEN 1 ELSE 2 END, TrainerId;", connection);

            var kw = (keyword ?? string.Empty).Trim();
            command.With("@Keyword", kw)
                   .With("@Pattern", "%" + kw + "%")
                   .With("@Status", (status ?? string.Empty).Trim());

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapTrainerWorkload(reader));
            return result;
        });
    }

    public List<Trainer> GetActive()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<Trainer>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TrainerId, TrainerCode, FullName, Gender, Phone, Email, Specialization, HireDate, Bio, Status, CreatedAt, UpdatedAt
FROM dbo.Trainers
WHERE Status = N'Active'
ORDER BY FullName;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(MapTrainer(reader));
            return result;
        });
    }

    public Trainer? GetById(int trainerId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT TrainerId, TrainerCode, FullName, Gender, Phone, Email, Specialization, HireDate, Bio, Status, CreatedAt, UpdatedAt
FROM dbo.Trainers WHERE TrainerId = @TrainerId;", connection);
            command.With("@TrainerId", trainerId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? MapTrainer(reader) : null;
        });
    }

    public int Insert(Trainer trainer)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
INSERT INTO dbo.Trainers (FullName, Gender, Phone, Email, Specialization, HireDate, Bio, Status)
VALUES (@FullName, @Gender, @Phone, @Email, @Specialization, @HireDate, @Bio, @Status);
SELECT CONVERT(INT, SCOPE_IDENTITY());", connection);

            command.With("@FullName", trainer.FullName.Trim())
                   .With("@Gender", trainer.Gender)
                   .With("@Phone", trainer.Phone)
                   .With("@Email", string.IsNullOrWhiteSpace(trainer.Email) ? null : trainer.Email!.Trim())
                   .With("@Specialization", trainer.Specialization.Trim())
                   .With("@HireDate", trainer.HireDate.Date)
                   .With("@Bio", string.IsNullOrWhiteSpace(trainer.Bio) ? null : trainer.Bio!.Trim())
                   .With("@Status", trainer.Status);

            return Convert.ToInt32(command.ExecuteScalar());
        });
    }

    public void Update(Trainer trainer)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
UPDATE dbo.Trainers
SET FullName = @FullName,
    Gender = @Gender,
    Phone = @Phone,
    Email = @Email,
    Specialization = @Specialization,
    HireDate = @HireDate,
    Bio = @Bio,
    Status = @Status,
    UpdatedAt = SYSDATETIME()
WHERE TrainerId = @TrainerId;", connection);

            command.With("@TrainerId", trainer.TrainerId)
                   .With("@FullName", trainer.FullName.Trim())
                   .With("@Gender", trainer.Gender)
                   .With("@Phone", trainer.Phone)
                   .With("@Email", string.IsNullOrWhiteSpace(trainer.Email) ? null : trainer.Email!.Trim())
                   .With("@Specialization", trainer.Specialization.Trim())
                   .With("@HireDate", trainer.HireDate.Date)
                   .With("@Bio", string.IsNullOrWhiteSpace(trainer.Bio) ? null : trainer.Bio!.Trim())
                   .With("@Status", trainer.Status);

            command.ExecuteNonQuery();
        });
    }

    public void UpdateStatus(int trainerId, string status)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("UPDATE dbo.Trainers SET Status = @Status, UpdatedAt = SYSDATETIME() WHERE TrainerId = @TrainerId;", connection);
            command.With("@TrainerId", trainerId).With("@Status", status);
            command.ExecuteNonQuery();
        });
    }

    public bool PhoneExists(string phone, int? excludeTrainerId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Trainers
WHERE Phone = @Phone AND (@ExcludeId IS NULL OR TrainerId <> @ExcludeId);", connection);
            command.With("@Phone", phone).With("@ExcludeId", excludeTrainerId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        });
    }

    private static Trainer MapTrainer(SqlDataReader r) => new()
    {
        TrainerId = r.Int("TrainerId"),
        TrainerCode = r.Str("TrainerCode"),
        FullName = r.Str("FullName"),
        Gender = r.Str("Gender"),
        Phone = r.Str("Phone"),
        Email = r.StrN("Email"),
        Specialization = r.Str("Specialization"),
        HireDate = r.Date("HireDate"),
        Bio = r.StrN("Bio"),
        Status = r.Str("Status"),
        CreatedAt = r.Date("CreatedAt"),
        UpdatedAt = r.Date("UpdatedAt")
    };
}
