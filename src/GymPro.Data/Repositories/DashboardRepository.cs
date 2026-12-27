using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly DbConnectionFactory _factory;

    public DashboardRepository(DbConnectionFactory factory) => _factory = factory;

    public DashboardStats GetStats()
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
DECLARE @Today DATE = CAST(GETDATE() AS date);
DECLARE @MonthStart DATETIME2(0) = CAST(DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1) AS DATETIME2(0));
DECLARE @NextMonth  DATETIME2(0) = DATEADD(MONTH, 1, @MonthStart);
DECLARE @PrevMonth  DATETIME2(0) = DATEADD(MONTH, -1, @MonthStart);

SELECT
    (SELECT COUNT(*) FROM dbo.Members) AS TotalMembers,
    (SELECT COUNT(*) FROM dbo.Members WHERE Status = N'Active') AS ActiveMembers,
    (SELECT COUNT(*) FROM dbo.Members WHERE JoinDate >= @MonthStart AND JoinDate < @NextMonth) AS NewMembersThisMonth,
    ISNULL((SELECT SUM(Amount) FROM dbo.Payments WHERE PaymentType <> N'PT' AND PaidAt >= @MonthStart AND PaidAt < @NextMonth), 0) AS MembershipRevenueThisMonth,
    ISNULL((SELECT SUM(Amount) FROM dbo.Payments WHERE PaymentType = N'PT' AND PaidAt >= @MonthStart AND PaidAt < @NextMonth), 0) AS PtRevenueThisMonth,
    ISNULL((SELECT SUM(Amount) FROM dbo.Payments WHERE PaidAt >= @PrevMonth AND PaidAt < @MonthStart), 0) AS RevenueLastMonth,
    (SELECT COUNT(*) FROM dbo.CheckIns WHERE CAST(CheckInTime AS date) = @Today) AS CheckInsToday,
    (SELECT COUNT(*) FROM dbo.CheckIns WHERE CheckOutTime IS NULL) AS OpenCheckIns,
    (SELECT COUNT(*) FROM dbo.Memberships WHERE Status = N'Active' AND DATEDIFF(DAY, @Today, EndDate) BETWEEN 0 AND 7) AS ExpiringSoonCount,
    (SELECT COUNT(*) FROM dbo.PtContracts WHERE Status = N'Active' AND EndDate >= @Today) AS ActivePtContracts,
    (SELECT COUNT(*) FROM dbo.Memberships WHERE Status = N'Active' AND @Today BETWEEN StartDate AND EndDate) AS ActiveSubscribers;", connection);

            using var reader = command.ExecuteReader();
            if (!reader.Read()) return new DashboardStats();

            var membershipRevenue = reader.Dec("MembershipRevenueThisMonth");
            var ptRevenue = reader.Dec("PtRevenueThisMonth");
            return new DashboardStats
            {
                TotalMembers = reader.Int("TotalMembers"),
                ActiveMembers = reader.Int("ActiveMembers"),
                NewMembersThisMonth = reader.Int("NewMembersThisMonth"),
                MembershipRevenueThisMonth = membershipRevenue,
                PtRevenueThisMonth = ptRevenue,
                RevenueThisMonth = membershipRevenue + ptRevenue,
                RevenueLastMonth = reader.Dec("RevenueLastMonth"),
                CheckInsToday = reader.Int("CheckInsToday"),
                OpenCheckIns = reader.Int("OpenCheckIns"),
                ExpiringSoonCount = reader.Int("ExpiringSoonCount"),
                ActivePtContracts = reader.Int("ActivePtContracts"),
                ActiveSubscribers = reader.Int("ActiveSubscribers")
            };
        });
    }

    public List<MonthlyRevenue> GetMonthlyRevenue(int months)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MonthlyRevenue>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_MonthlyRevenue
WHERE RevenueMonth >= DATEADD(MONTH, -(@Months - 1), DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
ORDER BY RevenueMonth;", connection);
            command.With("@Months", months);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapMonthlyRevenue(reader));
            return result;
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

    public List<AttendanceDetail> GetRecentCheckIns(int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<AttendanceDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT TOP (@Top) *
FROM dbo.vw_AttendanceDetails
ORDER BY CheckInTime DESC;", connection);
            command.With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapAttendance(reader));
            return result;
        });
    }
}
