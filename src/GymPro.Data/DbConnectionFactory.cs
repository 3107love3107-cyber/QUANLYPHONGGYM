using GymPro.Domain.Abstractions;
using Microsoft.Data.SqlClient;

namespace GymPro.Data;

/// <summary>
/// Tạo kết nối SQL Server cho toàn bộ repository (ADO.NET thuần, không dùng ORM).
/// </summary>
public sealed class DbConnectionFactory : IDatabaseTester
{
    private readonly string _connectionString;

    public DbConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string không được để trống.", nameof(connectionString));
        _connectionString = connectionString;
    }

    public string ConnectionString => _connectionString;

    public SqlConnection CreateConnection() => new(_connectionString);

    public string BuildConnectionString(ConnectionOptions options)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = options.Server,
            InitialCatalog = options.Database,
            IntegratedSecurity = options.IntegratedSecurity,
            TrustServerCertificate = true,
            Encrypt = false,
            ConnectTimeout = 8,
            ApplicationName = "GymPro"
        };

        if (!options.IntegratedSecurity)
        {
            builder.UserID = options.Username ?? string.Empty;
            builder.Password = options.Password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    public void TestConnection(ConnectionOptions options)
    {
        using var connection = new SqlConnection(BuildConnectionString(options));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        command.ExecuteScalar();
    }
}
