using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class ReportService
{
    private readonly IReportRepository _reports;
    private readonly AccessControl _access;

    public ReportService(IReportRepository reports, AccessControl access)
    {
        _reports = reports;
        _access = access;
    }

    public ReportData BuildReport(DateTime fromDate, DateTime toDate, int? actorId)
    {
        _access.Demand(actorId, Permissions.ViewReports);
        fromDate = fromDate.Date;
        toDate = toDate.Date;

        if (fromDate > toDate)
            throw new BusinessException("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
        if ((toDate - fromDate).TotalDays > 365 * 5)
            throw new BusinessException("Khoảng thời gian báo cáo tối đa là 5 năm.");

        return new ReportData
        {
            FromDate = fromDate,
            ToDate = toDate,
            Summary = _reports.GetSummary(fromDate, toDate),
            Monthly = MonthlySeries.Fill(_reports.GetMonthlyRevenue(fromDate, toDate), fromDate, toDate),
            RevenueByPackage = _reports.GetRevenueByPackage(fromDate, toDate),
            TopTrainers = _reports.GetTopTrainers(fromDate, toDate, 5),
            AttendanceByHour = _reports.GetAttendanceByHour(fromDate, toDate),
            RenewalRates = MonthlySeries.FillRenewal(_reports.GetRenewalRates(fromDate, toDate), fromDate, toDate),
            MemberStatus = _reports.GetMemberStatusBreakdown(),
            Packages = _reports.GetPackagePerformance(),
            Payments = _reports.GetPayments(fromDate, toDate)
        };
    }
}
