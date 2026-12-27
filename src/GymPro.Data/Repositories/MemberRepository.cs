using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class MemberRepository : IMemberRepository
{
    private readonly DbConnectionFactory _factory;

    public MemberRepository(DbConnectionFactory factory) => _factory = factory;

    public List<MemberOverview> Search(string? keyword, string? status)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MemberOverview>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_MemberOverview
WHERE (@Keyword = N'' OR MemberCode LIKE @Pattern
       OR CardCode LIKE @Pattern
       OR FullName COLLATE Vietnamese_CI_AI LIKE @Pattern
       OR Phone LIKE @Pattern
       OR ISNULL(Email, N'') LIKE @Pattern)
  AND (@Status = N'' OR MemberStatus = @Status)
ORDER BY MemberId DESC;", connection);

            var kw = (keyword ?? string.Empty).Trim();
            command.With("@Keyword", kw)
                   .With("@Pattern", "%" + kw + "%")
                   .With("@Status", (status ?? string.Empty).Trim());

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapMemberOverview(reader));
            return result;
        });
    }

    public MemberOverview? GetOverview(int memberId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("SELECT * FROM dbo.vw_MemberOverview WHERE MemberId = @MemberId;", connection);
            command.With("@MemberId", memberId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? Mappers.MapMemberOverview(reader) : null;
        });
    }

    public Member? GetById(int memberId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT MemberId, MemberCode, CardCode, FullName, Gender, DateOfBirth, Phone, Email, Address, JoinDate,
       Status, EmergencyContact, Notes, CreatedAt, UpdatedAt
FROM dbo.Members WHERE MemberId = @MemberId;", connection);
            command.With("@MemberId", memberId);

            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;

            return new Member
            {
                MemberId = reader.Int("MemberId"),
                MemberCode = reader.Str("MemberCode"),
                CardCode = reader.Str("CardCode"),
                FullName = reader.Str("FullName"),
                Gender = reader.Str("Gender"),
                DateOfBirth = reader.Date("DateOfBirth"),
                Phone = reader.Str("Phone"),
                Email = reader.StrN("Email"),
                Address = reader.StrN("Address"),
                JoinDate = reader.Date("JoinDate"),
                Status = reader.Str("Status"),
                EmergencyContact = reader.StrN("EmergencyContact"),
                Notes = reader.StrN("Notes"),
                CreatedAt = reader.Date("CreatedAt"),
                UpdatedAt = reader.Date("UpdatedAt")
            };
        });
    }

    public int Insert(Member member)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
INSERT INTO dbo.Members (FullName, Gender, DateOfBirth, Phone, Email, Address, JoinDate, Status, EmergencyContact, Notes)
VALUES (@FullName, @Gender, @DateOfBirth, @Phone, @Email, @Address, @JoinDate, @Status, @EmergencyContact, @Notes);
SELECT CONVERT(INT, SCOPE_IDENTITY());", connection);

            command.With("@FullName", member.FullName)
                   .With("@Gender", member.Gender)
                   .With("@DateOfBirth", member.DateOfBirth.Date)
                   .With("@Phone", member.Phone)
                   .With("@Email", string.IsNullOrWhiteSpace(member.Email) ? null : member.Email!.Trim())
                   .With("@Address", string.IsNullOrWhiteSpace(member.Address) ? null : member.Address!.Trim())
                   .With("@JoinDate", member.JoinDate.Date)
                   .With("@Status", member.Status)
                   .With("@EmergencyContact", string.IsNullOrWhiteSpace(member.EmergencyContact) ? null : member.EmergencyContact!.Trim())
                   .With("@Notes", string.IsNullOrWhiteSpace(member.Notes) ? null : member.Notes!.Trim());

            return Convert.ToInt32(command.ExecuteScalar());
        });
    }

    public void Update(Member member)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
UPDATE dbo.Members
SET FullName = @FullName,
    Gender = @Gender,
    DateOfBirth = @DateOfBirth,
    Phone = @Phone,
    Email = @Email,
    Address = @Address,
    JoinDate = @JoinDate,
    Status = @Status,
    EmergencyContact = @EmergencyContact,
    Notes = @Notes,
    UpdatedAt = SYSDATETIME()
WHERE MemberId = @MemberId;", connection);

            command.With("@MemberId", member.MemberId)
                   .With("@FullName", member.FullName)
                   .With("@Gender", member.Gender)
                   .With("@DateOfBirth", member.DateOfBirth.Date)
                   .With("@Phone", member.Phone)
                   .With("@Email", string.IsNullOrWhiteSpace(member.Email) ? null : member.Email!.Trim())
                   .With("@Address", string.IsNullOrWhiteSpace(member.Address) ? null : member.Address!.Trim())
                   .With("@JoinDate", member.JoinDate.Date)
                   .With("@Status", member.Status)
                   .With("@EmergencyContact", string.IsNullOrWhiteSpace(member.EmergencyContact) ? null : member.EmergencyContact!.Trim())
                   .With("@Notes", string.IsNullOrWhiteSpace(member.Notes) ? null : member.Notes!.Trim());

            command.ExecuteNonQuery();
        });
    }

    public void UpdateStatus(int memberId, string status)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("UPDATE dbo.Members SET Status = @Status, UpdatedAt = SYSDATETIME() WHERE MemberId = @MemberId;", connection);
            command.With("@MemberId", memberId).With("@Status", status);
            command.ExecuteNonQuery();
        });
    }

    public bool PhoneExists(string phone, int? excludeMemberId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Members
WHERE Phone = @Phone AND (@ExcludeId IS NULL OR MemberId <> @ExcludeId);", connection);
            command.With("@Phone", phone).With("@ExcludeId", excludeMemberId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        });
    }
}
