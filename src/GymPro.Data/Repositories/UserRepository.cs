using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly DbConnectionFactory _factory;

    public UserRepository(DbConnectionFactory factory) => _factory = factory;

    public User? GetById(int userId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_User_GetById", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@UserId", userId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? MapUser(reader) : null;
        });
    }

    public UserAuthRecord? GetAuthByUsername(string username) => ReadAuth("dbo.sp_User_GetAuthByUsername", "@Username", username);

    public UserAuthRecord? GetAuthById(int userId) => ReadAuth("dbo.sp_User_GetAuthById", "@UserId", userId);

    public LoginAttemptState RecordLoginFailure(int userId, int maxAttempts, int lockoutMinutes)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_User_RecordLoginFailure", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@UserId", userId)
                   .With("@MaxAttempts", maxAttempts)
                   .With("@LockoutMinutes", lockoutMinutes);

            using var reader = command.ExecuteReader();
            return reader.Read()
                ? new LoginAttemptState { FailedLoginCount = reader.Int("FailedLoginCount"), LockoutUntil = reader.DateN("LockoutUntil") }
                : new LoginAttemptState();
        });
    }

    public void RecordLoginSuccess(int userId, string? upgradedPasswordHash)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_User_RecordLoginSuccess", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@UserId", userId)
                   .With("@NewHash", string.IsNullOrWhiteSpace(upgradedPasswordHash) ? null : upgradedPasswordHash);
            command.ExecuteNonQuery();
        });
    }

    public void ChangePassword(int userId, string newPasswordHash)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_User_ChangePassword", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@UserId", userId).With("@NewHash", newPasswordHash);
            command.ExecuteNonQuery();
        });
    }

    private UserAuthRecord? ReadAuth(string procedure, string parameter, object value)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(procedure, connection) { CommandType = CommandType.StoredProcedure };
            command.With(parameter, value);

            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;

            return new UserAuthRecord
            {
                User = MapUser(reader),
                PasswordHash = reader.Str("PasswordHash"),
                FailedLoginCount = reader.Int("FailedLoginCount"),
                LockoutUntil = reader.DateN("LockoutUntil"),
                LastLoginAt = reader.DateN("LastLoginAt")
            };
        });
    }

    private static User MapUser(SqlDataReader reader) => new()
    {
        UserId = reader.Int("UserId"),
        Username = reader.Str("Username"),
        FullName = reader.Str("FullName"),
        Role = reader.Str("Role"),
        IsActive = reader.Bit("IsActive"),
        CreatedAt = reader.Date("CreatedAt")
    };
}
