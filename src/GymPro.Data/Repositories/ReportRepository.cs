using System.Data;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly DbConnectionFactory _factory;

    public ReportRepository(DbConnectionFactory factory) => _factory = factory;

    public ReportSummary GetSummary(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Report_GetSummary", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            if (!reader.Read()) return new ReportSummary();

            return new ReportSummary
            {
                MembershipRevenue = reader.Dec("MembershipRevenue"),
                PtRevenue = reader.Dec("PtRevenue"),
                TotalRevenue = reader.Dec("TotalRevenue"),
                NewMembers = reader.Int("NewMembers"),
                CheckIns = reader.Int("CheckIns"),
                PtSessions = reader.Int("PtSessions"),
                AvgDurationMinutes = reader.Dec("AvgDurationMinutes")
            };
        });
    }

    public List<MonthlyRevenue> GetMonthlyRevenue(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<MonthlyRevenue>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_MonthlyRevenue
WHERE RevenueMonth >= DATEFROMPARTS(YEAR(@FromDate), MONTH(@FromDate), 1)
  AND RevenueMonth <= DATEFROMPARTS(YEAR(@ToDate), MONTH(@ToDate), 1)
ORDER BY RevenueMonth;", connection);
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapMonthlyRevenue(reader));
            return result;
        });
    }

    public List<RevenueByPackage> GetRevenueByPackage(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<RevenueByPackage>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Report_GetRevenueByPackage", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new RevenueByPackage
                {
                    PackageId = reader.Int("PackageId"),
                    PackageCode = reader.Str("PackageCode"),
                    PackageName = reader.Str("PackageName"),
                    SoldCount = reader.Int("SoldCount"),
                    Revenue = reader.Dec("Revenue")
                });
            }
            return result;
        });
    }

    public List<TopTrainer> GetTopTrainers(DateTime fromDate, DateTime toDate, int top)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<TopTrainer>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand("dbo.sp_Report_GetTopTrainers", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date).With("@Top", top);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new TopTrainer
                {
                    TrainerId = reader.Int("TrainerId"),
                    TrainerCode = reader.Str("TrainerCode"),
                    FullName = reader.Str("FullName"),
                    Specialization = reader.Str("Specialization"),
                    Sessions = reader.Int("Sessions"),
                    Minutes = reader.Int("Minutes")
                });
            }
            return result;
        });
    }

    public List<HourlyAttendance> GetAttendanceByHour(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<HourlyAttendance>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT DATEPART(HOUR, CheckInTime) AS HourNo, COUNT(*) AS CheckInCount
FROM dbo.CheckIns
WHERE CheckInTime >= CAST(@FromDate AS DATETIME2(0))
  AND CheckInTime <  CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0))
GROUP BY DATEPART(HOUR, CheckInTime)
ORDER BY HourNo;", connection);
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new HourlyAttendance
                {
                    Hour = reader.Int("HourNo"),
                    CheckInCount = reader.Int("CheckInCount")
                });
            }
            return result;
        });
    }

    public List<RenewalRatePoint> GetRenewalRates(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<RenewalRatePoint>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_RenewalRateByMonth
WHERE RenewalMonth >= DATEFROMPARTS(YEAR(@FromDate), MONTH(@FromDate), 1)
  AND RenewalMonth <= DATEFROMPARTS(YEAR(@ToDate), MONTH(@ToDate), 1)
ORDER BY RenewalMonth;", connection);
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapRenewalRate(reader));
            return result;
        });
    }

    public List<StatusCount> GetMemberStatusBreakdown()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<StatusCount>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT Status, COUNT(*) AS MemberCount
FROM dbo.Members
GROUP BY Status
ORDER BY MemberCount DESC;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new StatusCount { Status = reader.Str("Status"), Count = reader.Int("MemberCount") });
            }
            return result;
        });
    }

    public List<PackagePerformance> GetPackagePerformance()
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PackagePerformance>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PackagePerformance
ORDER BY TotalRevenue DESC, PackageId;", connection);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPackagePerformance(reader));
            return result;
        });
    }

    public List<PaymentDetail> GetPayments(DateTime fromDate, DateTime toDate)
    {
        return SqlGuard.Guard(() =>
        {
            var result = new List<PaymentDetail>();
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = new SqlCommand(@"
SELECT *
FROM dbo.vw_PaymentDetails
WHERE PaidAt >= CAST(@FromDate AS DATETIME2(0))
  AND PaidAt <  CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0))
ORDER BY PaidAt, PaymentId;", connection);
            command.With("@FromDate", fromDate.Date).With("@ToDate", toDate.Date);

            using var reader = command.ExecuteReader();
            while (reader.Read()) result.Add(Mappers.MapPayment(reader));
            return result;
        });
    }
}
