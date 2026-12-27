using GymPro.Business.Services;
using GymPro.Domain.Models;
using Xunit;

namespace GymPro.Tests;

public class MonthlySeriesTests
{
    [Fact]
    public void Fill_CreatesContinuousMonths_WithZerosForMissing()
    {
        var raw = new List<MonthlyRevenue>
        {
            new() { RevenueMonth = new DateTime(2026, 8, 1), RevenueYear = 2026, RevenueMonthNo = 8, TotalRevenue = 1_200_000m, TransactionCount = 2 }
        };

        var filled = MonthlySeries.Fill(raw, new DateTime(2026, 7, 15), new DateTime(2026, 12, 31));

        Assert.Equal(6, filled.Count);
        Assert.Equal(7, filled[0].RevenueMonthNo);
        Assert.Equal(0m, filled[0].TotalRevenue);
        Assert.Equal(8, filled[1].RevenueMonthNo);
        Assert.Equal(1_200_000m, filled[1].TotalRevenue);
        Assert.Equal(12, filled[^1].RevenueMonthNo);
        Assert.All(filled, m => Assert.Equal(2026, m.RevenueYear));
    }

    [Fact]
    public void FillRenewal_CrossesYearBoundary()
    {
        var raw = new List<RenewalRatePoint>
        {
            new() { RenewalMonth = new DateTime(2026, 12, 1), RenewalYear = 2026, RenewalMonthNo = 12, DueMembers = 4, RenewedMembers = 2, RenewalRate = 50m }
        };

        var filled = MonthlySeries.FillRenewal(raw, new DateTime(2026, 11, 1), new DateTime(2027, 2, 1));

        Assert.Equal(4, filled.Count);
        Assert.Equal(11, filled[0].RenewalMonthNo);
        Assert.Equal(50m, filled[1].RenewalRate);
        Assert.Equal(2027, filled[2].RenewalYear);
        Assert.Equal(1, filled[2].RenewalMonthNo);
        Assert.Equal(0, filled[3].DueMembers);
    }

    [Fact]
    public void Fill_SingleMonthRange_ReturnsOneEntry()
    {
        var filled = MonthlySeries.Fill(new List<MonthlyRevenue>(), new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
        Assert.Single(filled);
        Assert.Equal(12, filled[0].RevenueMonthNo);
    }
}
