using GymPro.Business.Dtos;
using GymPro.Domain.Abstractions;

namespace GymPro.Business.Services;

public sealed class DashboardService
{
    private readonly IDashboardRepository _dashboard;
    private readonly IReportRepository _reports;

    public DashboardService(IDashboardRepository dashboard, IReportRepository reports)
    {
        _dashboard = dashboard;
        _reports = reports;
    }

    public DashboardData GetDashboard()
    {
        var today = DateTime.Today;
        var rawRevenue = _dashboard.GetMonthlyRevenue(6);

        return new DashboardData
        {
            Stats = _dashboard.GetStats(),
            RevenueByMonth = MonthlySeries.Fill(rawRevenue, today.AddMonths(-5), today),
            Packages = _reports.GetPackagePerformance(),
            ExpiringSoon = _dashboard.GetExpiringSoon(7),
            RecentCheckIns = _dashboard.GetRecentCheckIns(8)
        };
    }
}
