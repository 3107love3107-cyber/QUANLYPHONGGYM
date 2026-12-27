using GymPro.Domain.Models;
using GymPro.WinForms.Helpers;
using Xunit;

namespace GymPro.Tests;

public class PaymentDetailTests
{
    private static PaymentDetail Completed() => new()
    {
        PaymentId = 10, PaymentCode = "PAY000010", MemberId = 6, MemberCode = "MEM0006", MemberName = "Trần Thị Bình",
        PaymentType = "Upgrade", Description = "Gói Gói Quý", Amount = 1_000_000m, PaymentMethod = "Card",
        PaidAt = new DateTime(2026, 12, 26, 9, 15, 0), Status = "Completed", CreatedByName = "Nguyễn Quốc Bảo"
    };

    [Fact]
    public void CompletedPayment_ComputedTexts()
    {
        var p = Completed();
        Assert.False(p.IsRefunded);
        Assert.Equal("Thành công", p.PaymentStatusText);
        Assert.Equal("26/12/2026 09:15", p.PaidAtText);
        Assert.Equal("Nâng cấp", p.PaymentTypeText);
        Assert.Equal("Thẻ ngân hàng", p.PaymentMethodText);
        Assert.Equal("1.000.000 đ", p.AmountText);
        Assert.Equal("—", p.RefundReasonDisplay);
        Assert.Equal(string.Empty, p.RefundedAtText);
    }

    [Fact]
    public void RefundedPayment_ComputedTexts()
    {
        var p = Completed();
        p.Status = "Refunded";
        p.RefundedAt = new DateTime(2026, 12, 26, 10, 0, 0);
        p.RefundAmount = 1_000_000m;
        p.RefundReason = "Hội viên chuyển công tác";
        p.RefundedByName = "Nguyễn Quốc Bảo";

        Assert.True(p.IsRefunded);
        Assert.Equal("Đã hoàn tiền", p.PaymentStatusText);
        Assert.Equal("26/12/2026 10:00", p.RefundedAtText);
        Assert.Equal("1.000.000 đ", p.RefundAmountText);
        Assert.Equal("Hội viên chuyển công tác", p.RefundReasonDisplay);
    }
}

public class PaymentReceiptTests
{
    private static PaymentDetail Payment() => new()
    {
        PaymentId = 10, PaymentCode = "PAY000010", MemberId = 6, MemberCode = "MEM0006", MemberName = "Trần Thị Bình",
        PaymentType = "Upgrade", Description = "Gói Gói Quý", Amount = 1_000_000m, PaymentMethod = "Card",
        PaidAt = new DateTime(2026, 12, 26, 9, 15, 0), Status = "Completed", Notes = "Nâng cấp gói", CreatedByName = "Nguyễn Quốc Bảo"
    };

    [Fact]
    public void Render_ProducesA5Bitmap_WithWhitePaperBackground()
    {
        using var bmp = PaymentReceipt.Render(Payment());
        Assert.Equal(760, bmp.Width);
        Assert.Equal(1000, bmp.Height);
        var corner = bmp.GetPixel(4, 4);
        Assert.Equal(255, corner.R);
        Assert.Equal(255, corner.G);
        Assert.Equal(255, corner.B);
        Assert.Equal(255, corner.A);

        // Có nét chữ/màu vẽ trên nền giấy trắng
        var colored = 0;
        for (var x = 46; x < 714; x += 3)
        {
            for (var y = 40; y < 500; y += 3)
            {
                var c = bmp.GetPixel(x, y);
                if (c.R < 245 || c.G < 245 || c.B < 245) colored++;
            }
        }
        Assert.True(colored > 100, $"Số điểm ảnh có mực quá ít: {colored}");
    }

    [Fact]
    public void Render_RefundedPayment_AddsRedRefundBlock()
    {
        var p = Payment();
        using var normal = PaymentReceipt.Render(p);

        p.Status = "Refunded";
        p.RefundedAt = new DateTime(2026, 12, 26, 10, 0, 0);
        p.RefundAmount = 1_000_000m;
        p.RefundReason = "Hoàn tiền theo thỏa thuận";
        p.RefundedByName = "Nguyễn Quốc Bảo";
        using var refunded = PaymentReceipt.Render(p);

        static int CountRed(System.Drawing.Bitmap bmp)
        {
            var count = 0;
            for (var x = 46; x < 714; x += 2)
            {
                for (var y = 480; y < 780; y += 2)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.R > 150 && c.G < 60 && c.B < 60) count++;
                }
            }
            return count;
        }

        Assert.True(CountRed(refunded) > 50, "Biên nhận đã hoàn tiền phải có khối màu đỏ");
        Assert.True(CountRed(normal) == 0, "Biên nhận chưa hoàn tiền không được có khối đỏ");
    }
}
