# Quét thẻ hội viên: đầu đọc USB HID & camera

GymPro hỗ trợ 3 cách đưa mã hội viên vào quầy điểm danh, dùng chung một luồng tra cứu `CheckInService.LookupMember`:

| Cách | Khi nào dùng | Cách hoạt động |
|---|---|---|
| **Đầu đọc mã vạch/QR USB HID** (khuyến nghị) | Quầy lễ tân có đầu đọc cắm cổng USB | Đầu đọc giả lập bàn phím: quét mã → "gõ" chuỗi `CARDxxxxxx` + phím `Enter` vào ô đang focus |
| **Nhập tay** | Không có thiết bị | Gõ mã thẻ (`CARD...`), mã hội viên (`MEM...`), số điện thoại hoặc họ tên (không dấu) rồi `Enter` |
| **Quét bằng camera** | Máy có webcam, không có đầu đọc | Nút *Quét camera* → `QrScanForm` đọc khung hình và giải mã bằng ZXing |

## 1. Đầu đọc USB HID (keyboard wedge)

### Cấu hình đầu đọc
Hầu hết đầu đọc QR/barcode USB (Newland, Honeywell, Zebra, Symcode, Netum…) mặc định ở chế độ **HID Keyboard** với hậu tố `Enter`. Kiểm tra/cấu hình bằng mã cấu hình (configuration barcode) trong tài liệu kèm theo:

| Thiết lập | Giá trị nên dùng | Lý do |
|---|---|---|
| Chế độ xuất | HID Keyboard (không phải COM/Serial) | Không cần cài driver, hoạt động với mọi ô nhập |
| Hậu tố (suffix) | `Enter` / `CR` | Kích hoạt tra cứu ngay, không cần bấm nút |
| Tiền tố (prefix) | Không đặt | Chuỗi nhập phải bắt đầu bằng `CARD` hoặc `MEM` |
| Tốc độ gõ | Chậm/trung bình (≥ 10 ms/ký tự) nếu có | Tránh mất ký tự khi ô nhập chưa xử lý kịp |
| Kiểu mã | QR Code (thẻ GymPro in QR chứa `CardCode`) | Đúng nội dung mã in trên thẻ |

### Quy trình tại quầy
1. Mở trang **Điểm danh** — ô tìm kiếm **tự động được focus** khi vào trang (kể cả khi bấm nút *Điểm danh* ở header).
2. Quét mã trên thẻ hội viên. Đầu đọc nhập chuỗi và gửi `Enter` → hệ thống tra cứu ngay.
3. Thẻ hợp lệ: nút **Điểm danh** sáng; nhấn `Enter` ở ô ghi chú hoặc bấm nút để check-in. Hội viên đang trong phòng có thể check-out từ bảng *Đang trong phòng tập*.
4. Nếu chuỗi quét không khớp hội viên nào, kiểm tra: đầu đọc có gửi kèm ký tự xuống dòng/khoảng trắng (bật "Trim" bằng cách cắt khoảng trắng trong `LookupMember` — hệ thống đã `Trim()`), hoặc thẻ in hỏng mã.

### Mã hợp lệ
- `CARDxxxxxx` — mã thẻ (nội dung QR trên thẻ hội viên, ví dụ `CARD000002`).
- `MEMxxxx` — mã hội viên (ví dụ `MEM0001`).
- Số điện thoại hoặc họ tên không dấu (khi chỉ có một kết quả khớp).

## 2. Quét bằng camera

- Nút **Quét camera** cạnh ô tìm kiếm ở trang Điểm danh → hộp thoại `QrScanForm`:
  - Mở webcam mặc định (640×480), đọc khung hình mỗi 50 ms.
  - Giải mã QR Code / Code128 / EAN-13 bằng **ZXing.Net** (`QrDecoder.TryDecode`, thử cả ảnh đảo màu, tự xoay).
  - Nhận mã → tự điền ô tìm kiếm và tra cứu; đóng hộp thoại.
  - Không có camera hoặc lỗi thiết bị → hiện thông báo và gợi ý dùng đầu đọc USB HID/nhập tay, có nút *Bật lại camera*.
- Yêu cầu: webcam UVC bình thường; OpenCvSharp4 + `OpenCvSharp4.runtime.win` đã được đóng gói cùng ứng dụng (thư mục `runtimes/win-x64/native`).
- Mẹo: giữ thẻ cách camera 10–25 cm, đủ sáng, mã nằm trọn khung.

## 3. Kiểm thử
- `QrDecoderTests` (xUnit): sinh QR bằng QRCoder với `CARD000002`, `CARD000028`, `MEM0006` → giải mã đúng; mô phỏng khung hình camera (QR phóng to trên nền tối) → giải mã đúng; ảnh trống/ảnh quá nhỏ → trả `null`.
- `UiSmokeTest`: mở `QrScanForm` (môi trường không có camera) → hộp thoại mở được và hiển thị hướng dẫn.
- Chưa kiểm thử với webcam vật lý trong môi trường build (không có thiết bị).
