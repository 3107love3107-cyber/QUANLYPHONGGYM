# Đánh giá mức độ đáp ứng yêu cầu — GymPro

Rà soát lần 1: 26/12/2026 · Cập nhật lần 2: sau Phần 1 & 2 · Cập nhật lần 3: sau Phần 3, 4, 5 · **Cập nhật lần 4: sau vòng rà soát cuối (bảo mật tài khoản, gửi email nền, ổn định UI)**.
Phạm vi: mã nguồn `src/`, `Database/`, kiểm thử `tools/GymPro.Shots/` + `tests/GymPro.Tests/`.

## 0. Tóm tắt các đợt triển khai

| Phần | Hạng mục | Trạng thái | Thay đổi chính |
|---|---|---|---|
| **1** | Sheet `ThanhToan` trong Excel | **Hoàn thành** | `ReportData.Payments`, `IReportRepository.GetPayments`, `ExcelReportExporter.BuildPayments` → `.xlsx` 7 sheet, dòng tổng `SUM(H…)`. |
| **1** | Chặn trùng phòng tập | **Hoàn thành** | `sp_PtSchedule_Create` (mã 51055) + trigger `trg_PtSchedules_PreventOverlap` + `HasRoomConflict` ở `ScheduleService`. |
| **1** | Định nghĩa tỷ lệ tái đăng ký | **Hoàn thành** | `vw_RenewalRateByMonth`: gói mới có `StartDate` sau gói cũ trong `[EndDate − 30, EndDate + 30]`. |
| **2** | Phân quyền theo vai trò | **Hoàn thành** | `Permissions`/`RolePermissions` + `AccessControl.Demand` ở mọi thao tác ghi & báo cáo; UI ẩn/khóa theo vai trò. |
| **2** | Đổi mật khẩu | **Hoàn thành** | `sp_User_ChangePassword`, `AuthService.ChangePassword`, `ChangePasswordForm`. |
| **3** | Gửi email cảnh báo tự động theo lịch | **Hoàn thành** | `AlertSettings` (appsettings `Alerts`), `AlertService.RunAutoSend` (chống trùng theo `EmailLogs`), `AppServices.TryRunAutoAlerts` + `MainForm` timer mỗi phút, mục *Gửi tự động theo lịch* trong `EmailSettingsForm`. |
| **4** | Quét QR bằng camera + tài liệu HID + kiểm thử hiển thị | **Hoàn thành (có điều kiện)** | `QrDecoder` (ZXing.Net) + `QrScanForm` (OpenCvSharp4) + nút *Quét camera* ở `CheckInPage`; `docs/HID_READER.md`; ảnh kiểm tra 1366×768 (`30_small_screen.png`); DPI 125–150% chưa kiểm thử được trong môi trường build. |
| **5** | Hoàn tiền + biên nhận + xUnit | **Hoàn thành** | `Payments.Status/RefundedAt/RefundAmount/RefundReason/RefundedBy`, `sp_Payment_Refund` (51080/51081), doanh thu chỉ tính `Completed`; `PaymentService.Refund` + `RefundPaymentForm`; `PaymentReceipt` + `ReceiptForm` (in/lưu PNG); project `tests/GymPro.Tests` 66 test. |

| **Rà soát cuối** | Bảo mật tài khoản + gửi email nền + ổn định UI | **Hoàn thành** | `PasswordHasher` **PBKDF2-HMAC-SHA256** (100.000 vòng, salt ngẫu nhiên 16 byte, `FixedTimeEquals`), tự nâng cấp hash SHA-256 cũ khi đăng nhập; khóa tạm **15 phút sau 5 lần sai** (`Users.FailedLoginCount/LockoutUntil/LastLoginAt`, 5 procedure tài khoản mới, tổng **21 procedure**); `MainForm` gửi email tự động ở **luồng nền** (`Task.Run` + `BeginInvoke`); **`GymPro.exe --send-alerts`** cho Windows Task Scheduler (`scripts\send_alerts.bat`, log `alert-run.log`); `AppDialog` tự focus ô nhập đầu tiên; `LoginForm` gắn lỗi vào ô mật khẩu + chọn lại; `EmailSettingsForm` chọn số ngày gần nhất; `scripts\build_and_test.bat`. |

Kiểm thử sau vòng rà soát cuối: build **0 warning / 0 error**; `smoke` **101/101**; `uismoke` **42/42**; `dotnet test` **72/72**; `tour` **30 ảnh**; Excel mẫu 7 sheet; CSDL trở về đúng seed sau khi chạy test.

## 1. Bảng đối chiếu yêu cầu (sau cập nhật)

| Mã | Yêu cầu | Trạng thái | Bằng chứng trong mã nguồn |
|---|---|---|---|
| **a** | CSDL: hội viên, gói tập, huấn luyện viên, lịch tập, thanh toán | **Đạt** | 11 bảng: `Members`, `MembershipPackages`, `Memberships`, `Trainers`, `PtContracts`, `PtSchedules`, `PtSessions`, `CheckIns`, `Payments` (kèm trạng thái/hoàn tiền), `EmailLogs`, `Users`; 11 view, **18 procedure**, 2 trigger, filtered unique index, 6 sequence. |
| **b-i** | Đăng ký hội viên mới | **Đạt** | `MemberEditForm` + `MemberService`; tự sinh `MemberCode` + `CardCode`. |
| **b-i** | Gia hạn gói tập | **Đạt** | `RegisterMembershipForm` + `sp_Membership_Register`; chặn trùng thời gian (service + proc + trigger), ghi `Payments` loại `Renewal`. |
| **b-i** | Nâng cấp gói tập | **Đạt** | `UpgradePackageForm` + `sp_Membership_Upgrade`; gói cũ `Cancelled`, gói mới từ hôm nay, phí chênh lệch, payment `Upgrade`. |
| **b-ii** | Điểm danh bằng quét thẻ | **Đạt** | Đầu đọc USB HID (keyboard wedge) + **quét QR bằng camera** (`QrScanForm` + `QrDecoder`, OpenCvSharp4 + ZXing.Net); thẻ QR in từ `MemberCardForm`; tài liệu `docs/HID_READER.md`. |
| **b-ii** | Điểm danh bằng nhập mã hội viên | **Đạt** | `CheckInService.LookupMember` nhận `MemberCode`, `CardCode`, SĐT, họ tên; `sp_Member_CheckIn` kiểm tra gói hiệu lực, chặn trùng; `sp_Member_CheckOut`. |
| **b-iii** | Quản lý huấn luyện viên | **Đạt** | `TrainersPage` + `TrainerEditForm` + `TrainerService`. |
| **b-iii** | Quản lý lịch tập với PT | **Đạt** | `SchedulePage`, `PtScheduleForm`, `ScheduleService`, `sp_PtSchedule_Create/Complete/Cancel`; chặn trùng HLV / hội viên / **phòng**; hoàn thành tạo `PtSession`, trừ buổi. |
| **c-i** | Cảnh báo sắp hết hạn — danh sách | **Đạt** | `AlertsPage` lọc 3/7/14/30 ngày, KPI, tìm kiếm, "nhắc gần nhất". |
| **c-i** | Cảnh báo sắp hết hạn — email | **Đạt** | Gửi thủ công từng người / hàng loạt + **gửi tự động theo lịch** (bật/tắt, số ngày, giờ gửi, chống trùng theo `EmailLogs`, ghi nhận ngày chạy); log `EmailLogs`; chế độ mô phỏng `email-outbox` hoặc SMTP thật. Chưa kiểm thử SMTP thật tới hộp thư ngoài. |
| **c-ii** | Thống kê doanh thu theo gói tập bằng biểu đồ | **Đạt** | `DonutChartControl` theo gói + bảng `DoanhThuGoi`; `BarChartControl` doanh thu tháng (gói + PT) từ `Payments` (`Completed`). |
| **c-ii** | Tỷ lệ tái đăng ký theo tháng bằng biểu đồ | **Đạt** | `LineChartControl` + `vw_RenewalRateByMonth` (định nghĩa ±30 ngày quanh `EndDate`). |
| **c-iii** | In thẻ hội viên kèm mã QR | **Đạt** | `MemberCardForm`: thẻ 85.6 × 54 mm, QR (QRCoder), `PrintPreviewDialog` + lưu PNG. Chưa in thử máy in vật lý. |
| **c-iii** | Xuất báo cáo doanh thu ra Excel | **Đạt** | `ExcelReportExporter` 7 sheet (`TongQuan`, `DoanhThuThang`, `DoanhThuGoi`, `ThanhToan`, `TaiDangKy`, `HuanLuyenVien`, `DiemDanhGio`), định dạng tiền/%, công thức `SUM`; thêm CSV. Chưa có chart native. |

## 2. Chức năng còn thiếu / chưa hoàn thiện (còn lại)

### Ưu tiên trung bình

1. **Hoàn tiền hiện là hoàn toàn bộ một lần** — chưa hỗ trợ hoàn một phần, chưa có biên nhận PDF, chưa có thanh toán online; hoàn tiền không tự hủy gói/hợp đồng liên quan (có cảnh báo ở hộp thoại).
2. **Gửi email thật & lịch chạy nền** — đã có chế độ dòng lệnh `--send-alerts` cho Task Scheduler nhưng chưa tự đăng ký lịch trong bộ cài; chưa kiểm thử SMTP thật tới hộp thư bên ngoài.
3. **Quản trị tài khoản** — chưa có màn hình quản lý người dùng, xác thực 2 lớp (2FA), nhật ký đăng nhập chi tiết trong ứng dụng (mới lưu `LastLoginAt`, bộ đếm sai).

### Ưu tiên thấp

4. **Thanh cuộn native sáng màu trên nền tối** — thay bằng thanh cuộn tùy biến.
5. **Chưa kiểm thử DPI 125–150%** — mới kiểm tra bố cục 1920×1080 và 1366×768; các form dùng toạ độ cố định có thể chật chữ khi Windows phóng to.
6. **Chưa kiểm thử webcam vật lý và máy in vật lý** — đã kiểm thử giải mã QR trên ảnh, trạng thái không có camera, ảnh thẻ/biên nhận và hộp thoại xem trước in.
7. **Chưa có pipeline CI** — đã có `dotnet test` (xUnit 72 test) và `scripts\build_and_test.bat`, chưa cấu hình CI tự động.

## 3. Kết luận

- **Đạt đầy đủ:** toàn bộ yêu cầu (a), (b-i), (b-ii), (b-iii), (c-i), (c-ii), (c-iii) — quét thẻ có cả đầu đọc USB HID và camera; cảnh báo email có danh sách, gửi thủ công và gửi tự động theo lịch (trong ứng dụng + dòng lệnh cho Task Scheduler); Excel có chi tiết giao dịch; thanh toán có hoàn tiền và biên nhận; tài khoản có PBKDF2 + salt và khóa tạm thời khi đăng nhập sai.
- **Đã khắc phục qua 4 đợt:** Excel thiếu chi tiết giao dịch, trùng phòng, định nghĩa tái đăng ký, phân quyền, đổi mật khẩu, email tự động, camera QR + tài liệu HID, hoàn tiền + biên nhận, xUnit, PBKDF2/salt + khóa đăng nhập sai, gửi email nền/CLI, focus hộp thoại, script build & test.
- **Còn lại chủ yếu là mở rộng:** hoàn tiền một phần/PDF/thanh toán online, SMTP thật, quản trị người dùng/2FA, thanh cuộn tùy biến, kiểm thử DPI cao và thiết bị vật lý, pipeline CI.

## 4. Thứ tự đề xuất tiếp theo

1. Hoàn tiền một phần + xuất biên nhận PDF; tự động hủy gói/hợp đồng khi hoàn tiền (tùy chọn).
2. Kiểm thử SMTP thật; tự đăng ký lịch Task Scheduler trong script cài đặt.
3. Quản trị người dùng trong ứng dụng (đổi vai trò, khóa/mở khóa, đặt lại mật khẩu) + nhật ký đăng nhập.
4. Kiểm thử DPI 125–150% và webcam/máy in vật lý; thanh cuộn tùy biến.
5. Cấu hình CI chạy `scripts\build_and_test.bat` (build + xUnit + smoke + uismoke).
