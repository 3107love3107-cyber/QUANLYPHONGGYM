using System.Drawing.Drawing2D;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;
using OpenCvSharp.Extensions;
using Mat = OpenCvSharp.Mat;
using VideoCapture = OpenCvSharp.VideoCapture;
using VideoCaptureProperties = OpenCvSharp.VideoCaptureProperties;

namespace GymPro.WinForms.Forms;

/// <summary>
/// Quét mã QR trên thẻ hội viên bằng webcam (dự phòng khi quầy không có đầu đọc mã vạch USB HID).
/// Đọc khung hình ~20 lần/giây, giải mã bằng ZXing; nhận mã thì tự đóng và trả về <see cref="ScannedCode"/>.
/// </summary>
public sealed class QrScanForm : AppWindow
{
    private readonly PictureBox _preview = new();
    private readonly Label _lblStatus = new();
    private readonly Label _lblHint = new();
    private readonly AppButton _btnRetry = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 50 };

    private VideoCapture? _capture;
    private Bitmap? _frame;

    /// <summary>Mã đọc được (thường là CardCode như CARD000002) hoặc null nếu người dùng đóng hộp thoại.</summary>
    public string? ScannedCode { get; private set; }

    public QrScanForm()
        : base("Quét mã QR bằng camera", "Đưa mã QR trên thẻ hội viên vào khung hình — hệ thống tự nhận mã", 640, 604)
    {
        BuildLayout();
        _timer.Tick += (_, _) => CaptureFrame();
        Shown += (_, _) => StartCamera();
    }

    private void BuildLayout()
    {
        var previewCard = new RoundedPanel
        {
            Location = new Point(0, 0),
            Size = new Size(588, 360),
            CornerRadius = 16,
            FillColor = AppTheme.CardAlt,
            BorderColor = AppTheme.Border,
            Padding = new Padding(10)
        };
        _preview.Dock = DockStyle.Fill;
        _preview.BackColor = Color.FromArgb(8, 13, 22);
        _preview.SizeMode = PictureBoxSizeMode.Zoom;
        previewCard.Controls.Add(_preview);
        ContentPanel.Controls.Add(previewCard);

        _lblStatus.Font = AppTheme.Body(9.6f, FontStyle.Bold);
        _lblStatus.ForeColor = AppTheme.Accent;
        _lblStatus.BackColor = AppTheme.Bg;
        _lblStatus.AutoSize = false;
        _lblStatus.AutoEllipsis = true;
        _lblStatus.Location = new Point(0, 372);
        _lblStatus.Size = new Size(588, 22);
        _lblStatus.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblStatus);

        _lblHint.Font = AppTheme.Body(8.5f);
        _lblHint.ForeColor = AppTheme.TextMuted;
        _lblHint.BackColor = AppTheme.Bg;
        _lblHint.AutoSize = false;
        _lblHint.Location = new Point(0, 398);
        _lblHint.Size = new Size(588, 44);
        _lblHint.UseCompatibleTextRendering = false;
        ContentPanel.Controls.Add(_lblHint);

        _btnRetry.Text = "Bật lại camera";
        _btnRetry.IconGlyph = "\uE72C";
        _btnRetry.Style = AppButtonStyle.Secondary;
        _btnRetry.Size = new Size(160, 40);
        _btnRetry.Location = new Point(0, 452);
        _btnRetry.Click += (_, _) => StartCamera();
        ContentPanel.Controls.Add(_btnRetry);

        _lblHint.Text = "Mẹo: giữ thẻ cách camera 10–25 cm, đủ sáng, mã QR nằm trọn trong khung. " +
                        "Nếu không có camera, dùng đầu đọc mã vạch USB (hoạt động như bàn phím) hoặc nhập mã thẻ / mã hội viên thủ công.";
    }

    private void StartCamera()
    {
        StopCamera();
        _btnRetry.Enabled = false;
        _lblStatus.ForeColor = AppTheme.Accent;
        _lblStatus.Text = "Đang mở camera...";
        Application.DoEvents();

        try
        {
            _capture = new VideoCapture(0);
            if (!_capture.IsOpened())
            {
                _capture.Dispose();
                _capture = null;
                ShowCameraError("Không tìm thấy camera trên thiết bị này. Hãy dùng đầu đọc mã vạch USB hoặc nhập mã thủ công ở trang Điểm danh.");
                return;
            }
            _capture.Set(VideoCaptureProperties.FrameWidth, 640);
            _capture.Set(VideoCaptureProperties.FrameHeight, 480);
            _lblStatus.ForeColor = AppTheme.Accent;
            _lblStatus.Text = "Đang quét... đưa mã QR vào khung hình";
            _timer.Start();
        }
        catch (Exception ex)
        {
            ShowCameraError("Không thể mở camera: " + ex.Message);
        }
    }

    private void ShowCameraError(string message)
    {
        StopCamera();
        _preview.Image = null;
        _lblStatus.ForeColor = Color.FromArgb(252, 165, 165);
        _lblStatus.Text = "Camera chưa sẵn sàng";
        _lblHint.Text = message + " — đầu đọc USB HID chỉ cần cắm vào cổng USB, đặt con trỏ ở ô tìm kiếm trang Điểm danh rồi quét thẻ.";
        _btnRetry.Enabled = true;
    }

    private void CaptureFrame()
    {
        if (_capture is null || !_capture.IsOpened()) return;
        try
        {
            using var mat = new Mat();
            if (!_capture.Read(mat) || mat.Empty()) return;

            var next = BitmapConverter.ToBitmap(mat);
            var old = _frame;
            _frame = next;
            _preview.Image = _frame;
            old?.Dispose();

            var code = QrDecoder.TryDecode(_frame);
            if (string.IsNullOrWhiteSpace(code)) return;

            ScannedCode = code;
            StopCamera();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ShowCameraError("Lỗi khi đọc khung hình camera: " + ex.Message);
        }
    }

    private void StopCamera()
    {
        _timer.Stop();
        if (_capture is null) return;
        try { _capture.Release(); } catch { /* bỏ qua */ }
        _capture.Dispose();
        _capture = null;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        StopCamera();
        _timer.Dispose();
        _preview.Image = null;
        _frame?.Dispose();
        _frame = null;
        base.OnFormClosed(e);
    }
}
