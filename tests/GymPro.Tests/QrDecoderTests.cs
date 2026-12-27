using System.Drawing;
using GymPro.WinForms.Helpers;
using QRCoder;
using Xunit;

namespace GymPro.Tests;

public class QrDecoderTests
{
    private static Bitmap RenderQr(string content, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var qr = new QRCode(data);
        return qr.GetGraphic(pixelsPerModule);
    }

    [Theory]
    [InlineData("CARD000002")]
    [InlineData("CARD000028")]
    [InlineData("MEM0006")]
    public void TryDecode_ReadsQrPayload(string payload)
    {
        using var bmp = RenderQr(payload);
        Assert.Equal(payload, QrDecoder.TryDecode(bmp));
    }

    [Fact]
    public void TryDecode_WorksOnUpscaledNoisyFrame()
    {
        // Mô phỏng khung hình camera: QR nằm giữa nền tối, phóng to 2 lần
        using var qr = RenderQr("CARD000015", 8);
        using var frame = new Bitmap(qr.Width * 2 + 80, qr.Height * 2 + 80);
        using (var g = Graphics.FromImage(frame))
        {
            g.Clear(Color.FromArgb(18, 22, 30));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(qr, 40, 40, qr.Width * 2, qr.Height * 2);
        }
        Assert.Equal("CARD000015", QrDecoder.TryDecode(frame));
    }

    [Fact]
    public void TryDecode_ReturnsNull_WhenNoCodeOrInvalidInput()
    {
        Assert.Null(QrDecoder.TryDecode(null));
        using var blank = new Bitmap(200, 120);
        using (var g = Graphics.FromImage(blank)) g.Clear(Color.FromArgb(20, 24, 32));
        Assert.Null(QrDecoder.TryDecode(blank));
        using var tiny = new Bitmap(4, 4);
        Assert.Null(QrDecoder.TryDecode(tiny));
    }
}
