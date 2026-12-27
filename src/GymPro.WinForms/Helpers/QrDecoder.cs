using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing;
using ZXing.Common;

namespace GymPro.WinForms.Helpers;

/// <summary>Giải mã QR / barcode (Code128, EAN-13) từ ảnh Bitmap — dùng cho quét bằng camera và kiểm thử.</summary>
public static class QrDecoder
{
    /// <summary>Thử giải mã mã trong ảnh; trả về chuỗi mã (CARDxxxxxx / MEMxxxx) hoặc null nếu không thấy.</summary>
    public static string? TryDecode(Bitmap? bitmap)
    {
        if (bitmap is null || bitmap.Width < 8 || bitmap.Height < 8) return null;

        try
        {
            var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] pixels;
            try
            {
                var rowBytes = bitmap.Width * 4;
                pixels = new byte[rowBytes * bitmap.Height];
                for (var y = 0; y < bitmap.Height; y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * rowBytes, rowBytes);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            var source = new RGBLuminanceSource(pixels, bitmap.Width, bitmap.Height, RGBLuminanceSource.BitmapFormat.BGRA32);
            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    TryInverted = true,
                    PossibleFormats = new List<BarcodeFormat>
                    {
                        BarcodeFormat.QR_CODE,
                        BarcodeFormat.CODE_128,
                        BarcodeFormat.EAN_13
                    }
                }
            };

            var result = reader.Decode(source);
            var text = result?.Text?.Trim();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }
}
