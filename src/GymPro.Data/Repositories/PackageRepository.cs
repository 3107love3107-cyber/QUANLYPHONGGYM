using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class PackageRepository : IPackageRepository
{
    private readonly DbConnectionFactory _factory;

    public PackageRepository(DbConnectionFactory factory) => _factory = factory;

    public List<PackagePerformance> GetAll(string? keyword, bool? isActive)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PackagePerformance>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PackagePerformance
WHERE (@Keyword = N'' OR PackageCode LIKE @Pattern
       OR PackageName COLLATE Vietnamese_CI_AI LIKE @Pattern)
  AND (@IsActive IS NULL OR IsActive = @IsActive)
ORDER BY IsActive DESC, PackageId;", connection);

            var kw = (keyword ?? string.Empty).Trim();
            command.With("@Keyword", kw)
                   .With("@Pattern", "%" + kw + "%")
                   .With("@IsActive", isActive.HasValue ? isActive.Value : DBNull.Value);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPackagePerformance(reader));
            return result;
        });
    }

    public List<MembershipPackage> GetActive()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MembershipPackage>();
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT PackageId, PackageCode, PackageName, DurationDays, Price, Description, IsActive, CreatedAt, UpdatedAt
FROM dbo.MembershipPackages
WHERE IsActive = 1
ORDER BY Price, PackageId;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(MapPackage(reader));
            return result;
        });
    }

    public MembershipPackage? GetById(int packageId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT PackageId, PackageCode, PackageName, DurationDays, Price, Description, IsActive, CreatedAt, UpdatedAt
FROM dbo.MembershipPackages WHERE PackageId = @PackageId;", connection);
            command.With("@PackageId", packageId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? MapPackage(reader) : null;
        });
    }

    public int Insert(MembershipPackage package)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
INSERT INTO dbo.MembershipPackages (PackageCode, PackageName, DurationDays, Price, Description, IsActive)
VALUES (@PackageCode, @PackageName, @DurationDays, @Price, @Description, @IsActive);
SELECT CONVERT(INT, SCOPE_IDENTITY());", connection);

            command.With("@PackageCode", package.PackageCode.Trim().ToUpperInvariant())
                   .With("@PackageName", package.PackageName.Trim())
                   .With("@DurationDays", package.DurationDays)
                   .With("@Price", package.Price)
                   .With("@Description", string.IsNullOrWhiteSpace(package.Description) ? null : package.Description!.Trim())
                   .With("@IsActive", package.IsActive);

            return Convert.ToInt32(command.ExecuteScalar());
        });
    }

    public void Update(MembershipPackage package)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
UPDATE dbo.MembershipPackages
SET PackageCode = @PackageCode,
    PackageName = @PackageName,
    DurationDays = @DurationDays,
    Price = @Price,
    Description = @Description,
    IsActive = @IsActive,
    UpdatedAt = SYSDATETIME()
WHERE PackageId = @PackageId;", connection);

            command.With("@PackageId", package.PackageId)
                   .With("@PackageCode", package.PackageCode.Trim().ToUpperInvariant())
                   .With("@PackageName", package.PackageName.Trim())
                   .With("@DurationDays", package.DurationDays)
                   .With("@Price", package.Price)
                   .With("@Description", string.IsNullOrWhiteSpace(package.Description) ? null : package.Description!.Trim())
                   .With("@IsActive", package.IsActive);

            command.ExecuteNonQuery();
        });
    }

    public bool CodeExists(string code, int? excludePackageId)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.MembershipPackages
WHERE PackageCode = @Code AND (@ExcludeId IS NULL OR PackageId <> @ExcludeId);", connection);
            command.With("@Code", code.Trim().ToUpperInvariant()).With("@ExcludeId", excludePackageId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        });
    }

    public void SetActive(int packageId, bool isActive)
    {
        SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();
            using var command = new SqlCommand("UPDATE dbo.MembershipPackages SET IsActive = @IsActive, UpdatedAt = SYSDATETIME() WHERE PackageId = @PackageId;", connection);
            command.With("@PackageId", packageId).With("@IsActive", isActive);
            command.ExecuteNonQuery();
        });
    }

    private static MembershipPackage MapPackage(SqlDataReader r) => new()
    {
        PackageId = r.Int("PackageId"),
        PackageCode = r.Str("PackageCode"),
        PackageName = r.Str("PackageName"),
        DurationDays = r.Int("DurationDays"),
        Price = r.Dec("Price"),
        Description = r.StrN("Description"),
        IsActive = r.Bit("IsActive"),
        CreatedAt = r.Date("CreatedAt"),
        UpdatedAt = r.Date("UpdatedAt")
    };
}
