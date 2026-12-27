using GymPro.Domain.Models;

namespace GymPro.Business.Services;

/// <summary>Lấp đầy các tháng không phát sinh doanh thu để biểu đồ luôn liên tục.</summary>
internal static class MonthlySeries
{
    public static List<MonthlyRevenue> Fill(List<MonthlyRevenue> raw, DateTime from, DateTime to)
    {
        var map = raw
            .GroupBy(x => (x.RevenueYear, x.RevenueMonthNo))
            .ToDictionary(g => g.Key, g => g.First());

        var result = new List<MonthlyRevenue>();
        var cursor = new DateTime(from.Year, from.Month, 1);
        var end = new DateTime(to.Year, to.Month, 1);

        while (cursor <= end)
        {
            if (map.TryGetValue((cursor.Year, cursor.Month), out var item))
                result.Add(item);
            else
                result.Add(new MonthlyRevenue
                {
                    RevenueMonth = cursor,
                    RevenueYear = cursor.Year,
                    RevenueMonthNo = cursor.Month
                });
            cursor = cursor.AddMonths(1);
        }

        return result;
    }

    public static List<RenewalRatePoint> FillRenewal(List<RenewalRatePoint> raw, DateTime from, DateTime to)
    {
        var map = raw
            .GroupBy(x => (x.RenewalYear, x.RenewalMonthNo))
            .ToDictionary(g => g.Key, g => g.First());

        var result = new List<RenewalRatePoint>();
        var cursor = new DateTime(from.Year, from.Month, 1);
        var end = new DateTime(to.Year, to.Month, 1);

        while (cursor <= end)
        {
            if (map.TryGetValue((cursor.Year, cursor.Month), out var item))
                result.Add(item);
            else
                result.Add(new RenewalRatePoint
                {
                    RenewalMonth = cursor,
                    RenewalYear = cursor.Year,
                    RenewalMonthNo = cursor.Month
                });
            cursor = cursor.AddMonths(1);
        }

        return result;
    }
}
