# Kiểm thử GymPro

## 1. Môi trường kiểm thử

| Thành phần | Phiên bản |
|---|---|
| Hệ điều hành | Windows 10 (build 19042), màn hình 1920×1080 |
| .NET SDK | 10.0.401 (desktop runtime 10.0.12) |
| SQL Server | SQL Server 2025 Express, instance `.\SQLEXPRESS`, CSDL `GymProDB` |
| Thư viện | `Microsoft.Data.SqlClient 5.2.2`, `QRCoder 1.4.3` |
| Công cụ kiểm chứng | `tools/GymPro.Shots` (harness), `tests/GymPro.Tests` (xUnit 2.9.2), `openpyxl 3.1.5` (mở file Excel mẫu) |

## 2. Cách chạy

```powershell
dotnet build GymPro.sln

# 1) Nghiệp vụ + stored procedure (101 tình huống)
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe smoke

# 2) Giao diện (42 tình huống)
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe uismoke

# 3) Chụp 30 ảnh + xuất exports/BaoCaoMau_GymPro.xlsx
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe tour screenshots

# 4) Unit test xUnit (không cần SQL Server)
dotnet test tests\GymPro.Tests\GymPro.Tests.csproj

# Hoặc chạy gọn cả 4 bước bằng một lệnh:/nscripts//build_and_test.bat/n```

`smoke` và `uismoke` tự tạo dữ liệu thử với SĐT `0999999999` / `0999999998`, sau đó dọn sạch trong `finally` (kể cả khi có lỗi): xóa `PtSessions`, `PtSchedules`, `Payments`, `PtContracts`, `CheckIns`, `EmailLogs`, `Memberships`, `Members`, `EmailLogs` phát sinh thêm và check-in test; đồng thời khôi phục mật khẩu tài khoản `letan` về `123456` (phòng trường hợp test đổi mật khẩu bị dừng giữa chừng). Sau khi chạy, CSDL trở về đúng dữ liệu seed:

```
Members=28 | Memberships=54 | Payments=64 | CheckIns=205 | PtContracts=11 | PtSessions=68 | PtSchedules=9 | EmailLogs=2
```

## 3. Kết quả `smoke` — 101/101 đạt

| Nhóm | Các tình huống đã kiểm thử |
|---|---|
| **Xác thực & hội viên (4)** | Đăng nhập admin / 123456; từ chối mật khẩu sai; validate SĐT không hợp lệ; tạo hội viên mới tự sinh mã HV + mã thẻ QR. |
| **Gói tập – đăng ký & gia hạn (7)** | Đăng ký GYM01 (30 ngày) + thanh toán; sinh giao dịch thanh toán gói mới; xem trước phát hiện trùng thời gian; chặn đăng ký trùng; xem trước gia hạn nối tiếp; gia hạn nối tiếp giá ưu đãi + chuyển khoản; phân loại thanh toán `Renewal`. |
| **Nâng cấp gói (7)** | Chặn nâng cấp khi còn gói xếp lịch tiếp theo; xem trước nâng cấp GYM01 → GYM03 (phí 1.000.000đ, kỳ mới 90 ngày); nâng cấp: gói cũ hủy + gói mới hiệu lực từ hôm nay; sinh thanh toán `Upgrade`; chặn nâng cấp gói đã hủy; gói thấp hơn không phải nâng cấp; **nâng cấp không bị chặn bởi gói cũ đã hết hạn (MEM0006)**. |
| **Điểm danh (6)** | Tra cứu bằng mã thẻ QR (`CardCode`); tra cứu bằng mã hội viên; check-in hợp lệ; chặn check-in trùng khi chưa check-out; check-out hợp lệ; chặn check-in hội viên bị khóa. |
| **Hợp đồng PT & buổi tập (4)** | Tạo hợp đồng + thanh toán ví điện tử; ghi nhận buổi 1/2; tự chuyển Hoàn thành sau buổi cuối; chặn ghi nhận khi đã hoàn thành. |
| **Lịch tập PT (17)** | Hợp đồng có 3 buổi trống; xếp lịch tương lai; giảm buổi trống sau khi xếp; chặn trùng lịch HLV/hội viên; cho phép lịch liền kề không giao giờ; **stored procedure chặn trùng phòng (mã 51055)**; **trigger CSDL chặn trùng phòng (mã 51055)**; **dịch vụ chặn xếp lịch trùng phòng cùng khung giờ (lỗi gắn ô Phòng)**; **cùng giờ nhưng khác phòng thì cho phép**; chặn hoàn thành lịch chưa đến giờ; hoàn thành lịch quá giờ (trừ buổi + tạo `PtSession`); `PtSession` liên kết đúng lịch; chặn hoàn thành lịch hai lần; chặn xếp lịch khi hết buổi trống; hủy lịch giải phóng buổi trống; xếp lại lịch sau khi hủy; **hủy hợp đồng PT tự hủy các lịch đang chờ** (giải phóng khung giờ HLV). |
| **Khóa / hủy gói (3)** | Chặn check-in khi không còn gói hiệu lực; chặn hủy gói đã hủy; tạm khóa hội viên. |
| **Dashboard / báo cáo / tái đăng ký / Excel (7)** | Dashboard đủ 6 tháng + KPI; báo cáo 6 tháng có dữ liệu; báo cáo có tỷ lệ tái đăng ký (có tháng >0% và <100%); chặn khoảng ngày đảo; **chi tiết giao dịch thanh toán khớp tổng doanh thu báo cáo**; **xuất Excel `.xlsx` hợp lệ (7 sheet, XML well-formed, đúng tên sheet)**; **sheet `ThanhToan` có mã giao dịch, hội viên và tổng cộng `SUM`**. |
| **Cảnh báo & email (6)** | Danh sách sắp hết hạn 7 ngày; nội dung email có tên + gói + ngày hết hạn; gửi email mô phỏng + ghi log; log mới xuất hiện cho gói sắp hết hạn; gửi hàng loạt bỏ qua hội viên thiếu email; chặn gửi khi thiếu địa chỉ. |
| **Đối soát thanh toán (1)** | 5 giao dịch của hội viên test (Membership 600k, Renewal 550k, Upgrade 1.000k, PT 1.000k, PT 1.500k) — đúng số lượng và tổng tiền. |
| **Phân quyền theo vai trò (10)** | Đăng nhập lễ tân (`Staff`); Staff bị chặn quản lý gói tập kèm thông báo "không có quyền" (gói vẫn nguyên trạng); Staff không được sửa/đổi trạng thái HLV; không được hủy gói tập; không được hủy hợp đồng PT; không được xem báo cáo; không được cấu hình SMTP; thiếu phiên đăng nhập bị chặn; **Staff vẫn đăng ký được gói tập**; **Staff vẫn điểm danh / check-out được**. |
| **Đổi mật khẩu (7)** | Sai mật khẩu hiện tại (lỗi gắn `CurrentPassword`); mật khẩu mới quá ngắn; thiếu chữ hoặc số; xác nhận không khớp (`ConfirmPassword`); đổi thành công + đăng nhập bằng mật khẩu mới; mật khẩu cũ không còn dùng được; khôi phục mật khẩu demo. |
| **Gửi email tự động theo lịch (10)** | Tắt cấu hình thì bỏ qua; chưa đến giờ thì chưa chạy; đến giờ gửi cho hội viên sắp hết hạn (tổng `Success + AlreadyReminded + NoEmail = Expiring`); mỗi ngày chỉ chạy một lần (`LastRunDate`); chạy lại trong ngày không gửi trùng (đối chiếu `EmailLogs`); lưu cấu hình (Admin) bật/14 ngày/07:30; Staff không được đổi cấu hình; `AppServices.TryRunAutoAlerts` ghi nhận ngày chạy + tóm tắt; **chế độ dòng lệnh (force) bỏ qua kiểm tra giờ nhưng vẫn chống trùng trong ngày**; khôi phục cấu hình tắt. |
| **Bảo mật đăng nhập (8)** | Sai lần 1–4 báo đúng số lần thử còn lại (lỗi gắn ô `Password`); sai lần 5 → tạm khóa 15 phút; đúng mật khẩu vẫn bị chặn khi đang khóa; đặt lại bộ đếm (mô phỏng hết khóa) → đăng nhập lại được; hash lưu trong CSDL tự nâng cấp lên `PBKDF2$…` sau đăng nhập thành công. |
| **Hoàn tiền (4)** | Staff không được hoàn tiền; Admin hoàn tiền thành công: trạng thái `Refunded`, `RefundAmount = Amount`, lưu lý do + người hoàn + thời gian; doanh thu báo cáo giảm đúng bằng số tiền hoàn; chặn hoàn tiền giao dịch đã hoàn tiền. |

## 4. Kết quả `uismoke` — 42/42 đạt

| Nhóm | Các tình huống đã kiểm thử |
|---|---|
| **Đăng nhập (1)** | `LoginForm` đăng nhập thành công qua form thật. |
| **Điểm danh qua UI (4)** | Quét mã thẻ `CARD000002` tra cứu đúng MEM0002; nút Điểm danh bật khi gói hợp lệ; click Điểm danh tạo lượt check-in; click Check-out đóng lượt. |
| **Hội viên (3)** | Tải danh sách ≥ 28; lọc "Đang hoạt động" = 26; tìm kiếm debounce `MEM0001` trả đúng 1 dòng. |
| **Lịch tập & cảnh báo (4)** | Trang Lịch tập PT tải ≥ 9 lịch; trang Cảnh báo hết hạn tải ≥ 5 hội viên; nút gửi email bật; click gửi tạo log mới (`Simulated`). |
| **Báo cáo (2)** | Đổi kỳ 6 tháng cập nhật dữ liệu; dữ liệu biểu đồ tỷ lệ tái đăng ký có 6 điểm. |
| **Popup tùy biến (4)** | Mở `CalendarPopup`; chọn ngày cập nhật `DateInput.Value`; mở `ComboPopup`; chọn "Nữ" cập nhật `SelectedIndex`. |
| **Form hội viên (2)** | Chặn lưu khi thiếu họ tên; lưu hội viên mới kèm mã thẻ QR. |
| **Đăng ký gói (2)** | Nút xác nhận bật khi preview hợp lệ; click tạo membership + payment. |
| **Nâng cấp gói (3)** | Form lọc đúng gói cao hơn (≥3, không gồm GYM01); nút xác nhận bật; click tạo gói Gói Quý + payment `Upgrade`. |
| **Xếp lịch PT (3)** | Form tải hợp đồng còn buổi trống (gồm hợp đồng test); nút xếp lịch bật với mặc định hợp lệ; click tạo lịch `Scheduled`. |
| **Hồ sơ & thẻ QR (2)** | Hồ sơ hội viên có 4 tab + tab Thanh toán có dữ liệu; `MemberCardForm` tạo bitmap 1012×638 có QR, nút In thẻ bật. |
| **Đổi mật khẩu qua form (2)** | Sai mật khẩu hiện tại → form chặn lưu (vẫn mở); nhập đúng → đóng form, đăng nhập được bằng mật khẩu mới. |
| **Phân quyền trên UI (4)** | Sidebar lễ tân chỉ còn 8 mục (không có *Báo cáo*); `NavigateTo("reports")` bị chặn, không tạo trang; trang Gói tập khóa nút thêm/sửa/ngừng bán; trang Cảnh báo khóa nút cấu hình email nhưng vẫn bật nút gửi email. |
| **Gửi tự động, biên nhận, camera, hoàn tiền (6)** | Form cấu hình email lưu gửi tự động (bật, 14 ngày, 07:30); `ReceiptForm` tạo ảnh biên nhận 760×1000 + nút In bật; `QrScanForm` mở được hộp thoại (không có camera vẫn báo hướng dẫn); `RefundPaymentForm` chuyển giao dịch sang Đã hoàn tiền + lưu lý do; tab Thanh toán hiển thị giao dịch đã hoàn tiền + nút In biên nhận; lễ tân bị khóa nút Hoàn tiền. |

## 5. Kiểm chứng Excel & ảnh chụp

- File `exports/BaoCaoMau_GymPro.xlsx` (6 tháng gần nhất) được mở bằng `openpyxl 3.1.5`: đủ **7 sheet** `TongQuan`, `DoanhThuThang`, `DoanhThuGoi`, **`ThanhToan`**, `TaiDangKy`, `HuanLuyenVien`, `DiemDanhGio`; sheet `ThanhToan` có 60 dòng giao dịch (mã GD, thời gian, mã HV, hội viên, loại, nội dung, phương thức, số tiền, người thu, ghi chú) + dòng "Tổng cộng" với công thức `SUM(H6:H60)`; định dạng tiền `#,##0" đ"`; phần trăm `0.0%` (ví dụ 0.667 → 66.7%); dữ liệu khớp báo cáo trong ứng dụng (doanh thu gói 66.000.000đ, PT 33.400.000đ, tỷ lệ tái đăng ký 66.7 / 75.0 / 40.0 / 22.2 / 25.0 / 33.3%).
- **30 ảnh** trong `screenshots/` được chụp trực tiếp từ ứng dụng thật (không mock) qua `GymPro.Shots tour` (dùng `Form.DrawToBitmap` để ảnh không phụ thuộc cửa sổ đang che hay phiên làm việc bị khóa):
  `01_login`, `02_dashboard`, `03_members`, `04_packages`, `05_checkin`, `06_trainers`, `07_pt_contracts`, `08_schedule`, `09_alerts`, `10_reports`, `11_member_detail`, `12_member_payments`, `13_register_membership`, `14_upgrade`, `15_member_card`, `16_member_edit`, `17_package_edit`, `18_trainer_edit`, `19_pt_contract`, `20_pt_session`, `21_schedule_form`, `22_email_settings`, `23_connection`, `24_confirm`, `25_change_password`, **`26_receipt`**, **`27_refund_form`**, **`28_staff_dashboard`**, **`29_staff_packages`**, **`30_small_screen`**.
- Kiểm tra thủ công/trực quan: sidebar 9 mục (Admin) / 8 mục (lễ tân), header, logo huy hiệu (đăng nhập, sidebar, thẻ hội viên, icon ứng dụng), badge trạng thái, biểu đồ cột/vòng/đường, popup lịch & dropdown, form validation, toast, confirm dialog, tab hồ sơ, thẻ QR, form đổi mật khẩu, mục *Gửi tự động theo lịch* trong cấu hình email, biên nhận A5, hộp thoại hoàn tiền, tab Thanh toán có cột Trạng thái + nút In biên nhận/Hoàn tiền, bố cục ở 1366×768 (`30_small_screen.png`).
- Đợt rà soát UI/UX bổ sung đã sửa: ký tự `&` bị hiểu là mnemonic (tiêu đề hộp thoại, feature ở màn hình đăng nhập, nhãn mã hội viên), nút "Lưu huấn luyện viên" bị cắt (tự động giãn theo độ dài chữ), footer hộp thoại sát mép phải (căn lề 26px), form Thêm hội viên bị che ô Ghi chú (tăng chiều cao + thu gọn khoảng cách field), nút "Tạm khóa" ở trang Hội viên bị cắt, cột bảng Cảnh báo bị cuộn ngang (chuyển sang Fill + FillWeight), tự động focus ô quét thẻ khi mở trang Điểm danh, và hủy hợp đồng PT nay tự hủy lịch đang chờ.
- Đợt triển khai Phần 1 & 2 (Excel `ThanhToan`, chặn trùng phòng, định nghĩa tái đăng ký ±30 ngày, phân quyền, đổi mật khẩu): build 0 warning/0 error; `smoke` **79/79**; `uismoke` **36/36**; CSDL sau test trở về đúng seed; số liệu tỷ lệ tái đăng ký trên dữ liệu seed không đổi (66.7 / 75.0 / 40.0 / 22.2 / 25.0 / 33.3%) vì ràng buộc chống trùng gói khiến gói mới không thể bắt đầu trước khi gói cũ kết thúc — định nghĩa mới vẫn bao quát trường hợp gia hạn sớm nếu dữ liệu có.
- Đã chạy lại `scripts\setup_database.bat .\SQLEXPRESS nopause` trên CSDL đã tồn tại: idempotent, báo "Dữ liệu mẫu đã tồn tại, bỏ qua bước seed", thoát mã 0.

## 5b. Unit test xUnit (`tests/GymPro.Tests`) — 72/72 đạt

| File | Nội dung |
|---|---|
| `ValidationTests` | Chuẩn hoá SĐT (bỏ khoảng trắng/gạch/dấu chấm, chặn SĐT sai), email (rỗng → null, hợp lệ → trim, sai → lỗi), mã gói (chữ hoa, chặn sai định dạng), tuổi (đủ năm, trước sinh nhật). |
| `SecurityAndPermissionTests` | `PasswordHasher.Hash` sinh định dạng `PBKDF2$100000$salt$hash`, salt ngẫu nhiên (2 lần băm khác nhau), `Verify` đúng/sai; tương thích hash SHA-256 cũ (`HashLegacySha256("123456")` = `8d969eef…c6c92`) và cờ `IsLegacyHash`; `Verify` từ chối hash rỗng/sai định dạng; Admin được mọi quyền (reflection qua toàn bộ hằng `Permissions`); Staff được 6 quyền quầy, bị từ chối 7 quyền quản trị (gồm `payments.refund`); tài khoản khóa/vai trò lạ bị chặn; `AlertSettings` mặc định, fallback giờ gửi sai → 08:00, `LastRunText`, `AutoSendResult.SummaryText`. |
| `MonthlySeriesTests` | Lấp đủ tháng thiếu bằng 0, giữ số liệu tháng có dữ liệu, vượt năm, khoảng 1 tháng. |
| `ExcelReportExporterTests` | Xuất `.xlsx` 7 sheet đúng thứ tự, mọi XML well-formed; sheet `ThanhToan` có mã giao dịch, hội viên, phương thức, `Tổng cộng`, công thức `SUM(H…`, số tiền dạng số; báo cáo rỗng có dòng thông báo. |
| `PaymentAndReceiptTests` | Thuộc tính hiển thị của `PaymentDetail` (Completed/Refunded); `PaymentReceipt.Render` tạo ảnh 760×1000 nền giấy trắng có mực; bản đã hoàn tiền có khối đỏ, bản chưa hoàn tiền không có. |
| `QrDecoderTests` | Sinh QR bằng QRCoder (`CARD000002`, `CARD000028`, `MEM0006`) → giải mã đúng; khung hình mô phỏng camera (QR phóng to trên nền tối) → giải mã đúng; ảnh trống/quá nhỏ → `null`. |

## 6. Ghi chú

- Kiểm thử bao phủ logic nghiệp vụ, stored procedure, ràng buộc CSDL, luồng UI chính (click thật trên form/trang), xuất Excel và tạo ảnh thẻ QR; chưa có unit test tách rời (mock repository).
- Gửi email thật qua SMTP và in ra máy in vật lý phụ thuộc môi trường (cần tài khoản SMTP / máy in); đã kiểm thử luồng mô phỏng ra `email-outbox`, tạo ảnh thẻ, biên nhận và hộp thoại xem trước in.
- Webcam vật lý chưa có trong môi trường build: đã kiểm thử giải mã QR trên ảnh (xUnit) và trạng thái không có camera (UI smoke). DPI 125–150% chưa kiểm thử; mới kiểm tra bố cục ở 1920×1080 và 1366×768.
- Đã kiểm thử thêm chế độ dòng lệnh `GymPro.exe --send-alerts` (khi tắt tự động → ghi log *Bỏ qua: Tự động gửi email đang tắt*, exit code 0); logic force được kiểm thử trong `smoke`.
- Bộ kiểm thử tăng thêm sau vòng rà soát cuối: 8 tình huống bảo mật đăng nhập (khóa tạm, PBKDF2), 1 tình huống force-run, 6 test xUnit cho PBKDF2/legacy.
- Trên Windows 10 chưa cập nhật bản vá CET, build cần `.toolchain/roslyn` (đã kèm trong workspace); xem README mục 4.
