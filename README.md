# GymPro — Hệ thống quản lý phòng tập Gym & hội viên

Ứng dụng desktop **C# WinForms (.NET 10)** kết nối **SQL Server**, giao diện nền tối phong cách thể thao – năng lượng. Hệ thống đáp ứng đầy đủ yêu cầu:

- **(a) Cơ sở dữ liệu:** hội viên, gói tập, huấn luyện viên, **lịch tập PT**, **thanh toán**, điểm danh, cảnh báo email.
- **(b) Chức năng cơ bản:** đăng ký hội viên mới; gia hạn / **nâng cấp gói tập**; điểm danh bằng **quét mã QR trên thẻ** hoặc nhập mã hội viên / mã thẻ / SĐT; quản lý huấn luyện viên và **lịch tập với PT** (xếp lịch, chống trùng giờ, hoàn thành, hủy).
- **(c) Chức năng nâng cao:** cảnh báo hội viên sắp hết hạn gói qua **danh sách + email** (SMTP thật hoặc chế độ mô phỏng); thống kê **doanh thu theo gói tập** và **tỷ lệ hội viên tái đăng ký theo tháng bằng biểu đồ**; **in thẻ hội viên kèm mã QR** (lưu PNG / in); **xuất báo cáo doanh thu ra Excel (.xlsx)** và CSV.

### Bộ nhận diện thương hiệu

![Logo GymPro](docs/logo.png)

Logo **GymPro** dùng huy hiệu phòng tập thể hình: **nắm tay nâng tạ trong vòng tròn**, dòng chữ *BẤT CỨ LÚC NÀO · PHÒNG TẬP · THỂ HÌNH · BẤT CỨ NƠI ĐÂU* và hai ngôi sao hai bên (ảnh gốc `Assets/gympro-badge.png`, đã tách nền đen thành trong suốt để nét trắng hiển thị sắc nét trên nền tối). Wordmark `GYM` trắng + `PRO` cam, tagline `FITNESS CLUB` giữ nguyên vị trí. Huy hiệu được vẽ qua `Theme/BrandLogo.cs` (nội suy 2 bước HighQualityBicubic nên nét mảnh không bị răng cưa) ở màn hình đăng nhập (60px), sidebar (44px), thẻ hội viên (64px); icon ứng dụng `Assets/gympro.ico` (16–256px) đặt huy hiệu trên nền squircle xanh than viền cam để nổi rõ trên cả taskbar sáng và tối; ảnh giới thiệu `docs/logo.png`.

![Tổng quan GymPro](screenshots/02_dashboard.png)

---

## 1. Chức năng theo từng phần

### 1.1 Quản lý hội viên & gói tập
| Chức năng | Mô tả |
|---|---|
| Đăng ký hội viên mới | Form validate họ tên, giới tính, tuổi 12–100, SĐT, email, trùng SĐT; tự sinh **mã hội viên** (`MEMxxxx`) và **mã thẻ QR** (`CARDxxxxxx`). |
| Gói tập | Danh mục gói kèm thống kê hiệu quả (đang tập, đã bán, doanh thu); thêm/sửa, bật/tắt kinh doanh. |
| Đăng ký gói | Chọn gói, xem trước thời hạn/số tiền, tự phát hiện trùng lấn, chọn **phương thức thanh toán** (Tiền mặt / Chuyển khoản / Thẻ ngân hàng / Ví điện tử). |
| Gia hạn gói | Tùy chọn **gia hạn nối tiếp** sau ngày kết thúc gói hiện tại, áp giá ưu đãi; sinh giao dịch thanh toán loại `Renewal`. |
| Nâng cấp gói | Chuyển gói đang hiệu lực lên gói cao hơn (giá hoặc thời hạn): gói cũ chuyển `Cancelled` (giữ lịch sử), gói mới hiệu lực từ hôm nay, thu **phí chênh lệch**, ghi thanh toán loại `Upgrade`. Chặn nếu còn gói khác xếp lịch tiếp theo. |
| Hồ sơ hội viên | 4 tab: Gói tập, Điểm danh, Hợp đồng PT, **Thanh toán**; nút In thẻ, Nâng cấp, Gia hạn, Chỉnh sửa. |
| Khóa / kích hoạt | Tạm khóa hội viên vi phạm; hội viên bị khóa không thể điểm danh/đăng ký gói. |

### 1.2 Điểm danh (quét thẻ QR / nhập mã)
- Thẻ hội viên in mã QR chứa `CardCode` (ví dụ `CARD000002`). Đầu đọc mã vạch/QR hoạt động như bàn phím: đặt con trỏ ở ô tìm kiếm trang **Điểm danh**, quét mã → hệ thống tra cứu ngay.
- Hỗ trợ nhập thủ công **mã thẻ**, **mã hội viên**, **số điện thoại** hoặc họ tên.
- **Quét bằng camera** (nút *Quét camera*): hộp thoại xem trước webcam, đọc khung hình ~20 lần/giây, giải mã QR/Code128/EAN-13 bằng **ZXing.Net** (OpenCvSharp mở camera); nhận mã thì tự điền và tra cứu. Máy không có camera sẽ báo rõ và hướng dẫn dùng đầu đọc USB HID. Chi tiết đầu đọc: [docs/HID_READER.md](docs/HID_READER.md).
- Kiểm tra tài khoản (khóa/nghỉ), hiệu lực gói theo ngày hiện tại, chặn check-in trùng khi chưa check-out; check-out ghi nhận thời gian và thời lượng.
- Hiển thị danh sách **đang trong phòng tập** và **lịch sử điểm danh hôm nay**.

### 1.3 Huấn luyện viên & lịch tập PT
| Chức năng | Mô tả |
|---|---|
| Hồ sơ HLV | Mã tự sinh `PTxxxx`, chuyên môn, trạng thái `Active/OnLeave/Inactive`; thống kê hợp đồng, buổi tập, giờ tập trong tháng. |
| Hợp đồng PT | Tạo hợp đồng (hội viên – HLV – thời hạn – số buổi – giá trị – phương thức thanh toán), ghi nhận buổi tập, hủy hợp đồng. |
| Lịch tập PT | Xếp lịch theo hợp đồng còn **buổi trống** (chưa tập và chưa xếp lịch): ngày, giờ bắt đầu, thời lượng, phòng, ghi chú; chống trùng giờ của HLV và hội viên; chặn xếp quá số buổi. |
| Hoàn thành / hủy lịch | Hoàn thành lịch đã đến giờ: tạo `PtSessions` liên kết lịch, trừ buổi hợp đồng, tự chuyển hợp đồng sang `Completed` khi hết buổi. Hủy lịch giải phóng khung giờ và buổi trống. |

### 1.4 Cảnh báo sắp hết hạn & email
- Trang **Cảnh báo hết hạn**: lọc 3 / 7 / 14 / 30 ngày tới, tìm kiếm, thống kê số hội viên sắp hết hạn, có email, đã nhắc, gửi lỗi; lịch sử gửi email.
- Gửi email nhắc **từng hội viên** hoặc **hàng loạt** (bỏ qua hội viên thiếu email), nội dung HTML có tên, gói, ngày hết hạn, số ngày còn lại, hotline.
- **Cấu hình email**: SMTP thật (Host, Port, Username, App Password, From, SSL) hoặc **chế độ mô phỏng** (mặc định) — ghi email ra thư mục `email-outbox` cạnh file chạy để demo không cần tài khoản SMTP. Có nút **Tạo email thử / Gửi thử**.
- Mọi lần gửi được ghi log vào bảng `EmailLogs` (`Sent`, `Simulated`, `Failed`).
- **Gửi tự động theo lịch** (cấu hình trong *Cấu hình email* → mục *Gửi tự động theo lịch*): bật/tắt, nhắc trước 3/7/14/30 ngày, giờ gửi `HH:mm`. `MainForm` kiểm tra mỗi phút và gửi ở **luồng nền** (không treo giao diện khi SMTP chậm); đến giờ và chưa chạy trong ngày thì gửi, bỏ qua hội viên đã được nhắc thành công trong ngày (đối chiếu `EmailLogs`), ghi nhận ngày chạy vào `appsettings.json` (`Alerts.LastRunDate/LastRunSummary`) rồi hiện toast. Mỗi ngày chỉ chạy một lần; tắt mặc định.
- **Chạy không cần mở ứng dụng:** `GymPro.exe --send-alerts` gửi một lần rồi thoát (bỏ qua kiểm tra giờ, vẫn tôn trọng bật/tắt + mỗi ngày một lần), ghi kết quả vào `alert-run.log`; dùng với Windows Task Scheduler qua `scripts\send_alerts.bat` (hướng dẫn `schtasks` trong file).

### 1.5 Báo cáo, biểu đồ, xuất Excel
- Kỳ báo cáo: tháng này, tháng trước, quý này, 6 tháng gần nhất, năm nay, tùy chọn khoảng ngày.
- KPI: tổng doanh thu, hội viên mới, lượt điểm danh, buổi tập PT.
- **Biểu đồ cột xếp chồng** doanh thu theo tháng (gói tập + PT), **biểu đồ vòng** doanh thu theo gói tập, **biểu đồ đường** tỷ lệ hội viên tái đăng ký theo tháng, bảng doanh thu theo gói, top HLV, cơ cấu trạng thái hội viên.
- **Xuất báo cáo**: hộp thoại lưu hỗ trợ **Excel Workbook (.xlsx)** và CSV (UTF-8). File Excel gồm 7 sheet: `TongQuan`, `DoanhThuThang`, `DoanhThuGoi`, **`ThanhToan`** (chi tiết từng giao dịch: mã GD, thời gian, hội viên, loại, nội dung, phương thức, số tiền, người thu, ghi chú + tổng cộng), `TaiDangKy`, `HuanLuyenVien`, `DiemDanhGio`; có định dạng tiền `#,##0" đ"`, phần trăm `0.0%`, công thức `SUM` và tự tính lại khi mở. File mẫu: [`exports/BaoCaoMau_GymPro.xlsx`](exports/BaoCaoMau_GymPro.xlsx).

### 1.6 Thẻ hội viên kèm mã QR
- Xem trước thẻ chuẩn 85.6 × 54 mm (tỉ lệ thẻ ngân hàng) với thương hiệu, tên hội viên, mã HV, mã thẻ, gói tập, hạn sử dụng, trạng thái và **mã QR** (QRCoder, nội dung = `CardCode`).
- **In thẻ** qua hộp thoại xem trước in (`PrintPreviewDialog`, khổ thẻ 85.6 × 54 mm) hoặc **lưu ảnh PNG**.

### 1.7 Đăng nhập, đổi mật khẩu & phân quyền
- Đăng nhập bằng tài khoản trong bảng `Users` (mật khẩu băm SHA-256), hiện/ẩn mật khẩu, điền nhanh tài khoản demo.
- **Đổi mật khẩu** ngay trong ứng dụng (nút *Đổi mật khẩu* ở sidebar): nhập mật khẩu hiện tại, mật khẩu mới (≥ 6 ký tự, gồm chữ và số, không khoảng trắng, khác mật khẩu cũ), xác nhận, hiện/ẩn mật khẩu.
- **Bảo vệ mật khẩu:** lưu bằng **PBKDF2-HMAC-SHA256** (100.000 vòng, salt ngẫu nhiên 16 byte cho từng mật khẩu); hash SHA-256 cũ của dữ liệu seed vẫn đăng nhập được và **tự nâng cấp** lên PBKDF2 sau lần đăng nhập thành công đầu tiên. **Nhập sai quá 5 lần** liên tiếp → tài khoản tạm khóa 15 phút (lưu `FailedLoginCount`, `LockoutUntil`), thông báo còn bao nhiêu lần thử; đăng nhập thành công xóa bộ đếm và ghi `LastLoginAt`.
- **Phân quyền theo vai trò** thực thi ở tầng nghiệp vụ (`AccessControl` + `Permissions`), UI chỉ phản ánh thêm:
  - **Admin (quản trị viên):** toàn quyền.
  - **Staff (lễ tân):** hội viên, đăng ký/gia hạn/nâng cấp gói, điểm danh, hợp đồng PT & lịch tập, gửi email nhắc. **Không** quản lý danh mục gói tập/HLV, **không** hủy gói/hợp đồng PT, **không** xem báo cáo/xuất Excel, **không** cấu hình SMTP.
  - Sidebar ẩn mục *Báo cáo* với lễ tân; các nút quản trị danh mục bị khóa kèm tooltip; mọi thao tác vẫn bị chặn ở service nếu gọi vượt quyền.
- **Cấu hình kết nối SQL Server** ngay trên màn hình đăng nhập (lưu `appsettings.json`), kiểm tra kết nối trước khi lưu.

### 1.8 Hoàn tiền & biên nhận thanh toán
- **Hoàn tiền** (chỉ Admin — quyền `payments.refund`): ở tab *Thanh toán* của hồ sơ hội viên, chọn giao dịch → *Hoàn tiền* → nhập lý do → xác nhận. `sp_Payment_Refund` chuyển giao dịch sang `Refunded` (lưu `RefundedAt`, `RefundAmount`, `RefundReason`, `RefundedBy`), chặn hoàn hai lần; giao dịch đã hoàn **không còn tính vào doanh thu** (view/báo cáo chỉ cộng `Status = 'Completed'`). Gói tập/hợp đồng PT liên quan không tự động hủy (hộp thoại nhắc rõ).
- **Biên nhận**: nút *In biên nhận* → `ReceiptForm` xem trước biên nhận khổ A5 dọc (760×1000 px: logo, số biên nhận, hội viên, chi tiết giao dịch, số tiền, ghi chú, chữ ký), in qua `PrintPreviewDialog` hoặc lưu PNG; giao dịch đã hoàn tiền hiển thị nhãn đỏ *ĐÃ HOÀN TIỀN* kèm khối thông tin hoàn tiền.

---

## 2. Công nghệ & kiến trúc

- **C# 13 / .NET 10 / WinForms**, **SQL Server** (test trên SQL Server 2025 Express), **ADO.NET thuần** (`Microsoft.Data.SqlClient 5.2.2`), không dùng ORM.
- **QRCoder 1.4.3** tạo mã QR; **ZXing.Net 0.16.11** giải mã QR/barcode từ camera; **OpenCvSharp4 4.14** mở webcam và chuyển khung hình sang Bitmap; **System.IO.Compression + OpenXML** tự viết để xuất `.xlsx`; **System.Net.Mail** gửi email; **xUnit 2.9.2** cho bộ unit test (`tests/GymPro.Tests`).
- **Kiến trúc 4 tầng**, phụ thuộc một chiều, UI không bao giờ gọi trực tiếp `SqlConnection`/`SqlCommand`:

```
GymPro.WinForms  ──►  GymPro.Business  ──►  GymPro.Domain (interfaces, models, exceptions)
       │                     │
       └──────────────►  GymPro.Data  ──────►  GymPro.Domain
```

| Tầng | Vai trò | Thư mục |
|---|---|---|
| **Domain** | Thực thể, DTO/view model, interface repository, `BusinessException` | `src/GymPro.Domain` |
| **Data** | `DbConnectionFactory`, repository gọi stored procedure / view / truy vấn tham số hóa | `src/GymPro.Data` |
| **Business** | Validate, nghiệp vụ (trùng lấn, nối tiếp, nâng cấp, lịch PT, cảnh báo email + **gửi tự động theo lịch**, báo cáo, xuất Excel, **hoàn tiền**), **`AccessControl` (phân quyền theo vai trò)**, `AuthService` (đăng nhập + đổi mật khẩu), `SmtpEmailSender` | `src/GymPro.Business` |
| **Presentation** | 9 trang, **18 form/hộp thoại**, control tùy biến, theme, `AppServices` (composition root, đọc/ghi `appsettings.json` gồm `Smtp` + `Alerts`) | `src/GymPro.WinForms` |
| **Tests** | Unit test xUnit cho Validation, PasswordHasher, RolePermissions, AlertSettings, MonthlySeries, Excel, biên nhận, giải mã QR | `tests/GymPro.Tests` |

Chi tiết: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

### Cấu trúc thư mục

```
đồ án/
├─ GymPro.sln                     # Solution: Domain, Data, Business, WinForms, tools/GymPro.Shots
├─ Directory.Build.props          # CETCompat=false + Roslyn đã vá nếu có .toolchain
├─ Database/                      # 00_CreateDatabase → 01_Schema → 02_Views → 03_StoredProcedures → 04_SeedData
├─ scripts/                       # setup_database.bat / .ps1, patch_cet.py
├─ src/
│  ├─ GymPro.Domain/              # Models, Abstractions, Exceptions
│  ├─ GymPro.Data/                # DbConnectionFactory, 12 repositories, Mappers, SqlHelpers
│  ├─ GymPro.Business/            # Services, Email, Export (Excel), Dtos, Security
│  └─ GymPro.WinForms/            # Program, AppServices, MainForm, Forms, Pages, Controls, Theme, Helpers, Assets (logo/icon)
├─ tests/GymPro.Tests/            # Unit test xUnit (không cần CSDL)
├─ tools/GymPro.Shots/            # Harness kiểm thử smoke / uismoke / tour + xuất Excel mẫu
├─ exports/BaoCaoMau_GymPro.xlsx  # Báo cáo Excel mẫu (7 sheet, 6 tháng gần nhất)
├─ screenshots/                   # 30 ảnh chụp giao diện thực tế
└─ docs/                          # ARCHITECTURE, DATABASE, DESIGN_SYSTEM, TESTING, REQUIREMENTS_AUDIT, HID_READER, logo.png
```

---

## 3. Cơ sở dữ liệu SQL Server (GymProDB)

- **11 bảng:** `Users`, `Members` (kèm `CardCode`), `MembershipPackages`, `Memberships`, `Trainers`, `PtContracts`, **`PtSchedules`** (lịch tập), `PtSessions` (buổi tập thực tế, liên kết lịch qua `ScheduleId`), `CheckIns`, **`Payments`** (thanh toán), **`EmailLogs`**.
- **6 sequence** sinh mã: `MEMxxxx`, `CARDxxxxxx`, `PTxxxx`, `PTCxxxx`, `SCHxxxx`, `PAYxxxxxx`.
- **Ràng buộc:** PK/FK, UNIQUE (mã hội viên, mã thẻ, SĐT, username, mã gói…), CHECK (giới tính, trạng thái, giá ≥ 0, `EndDate ≥ StartDate`, `EndTime > StartTime`, `UsedSessions ≤ TotalSessions`, `CheckOutTime ≥ CheckInTime`, phương thức/loại thanh toán hợp lệ…), **filtered unique index** (mỗi hội viên tối đa 1 lượt check-in chưa check-out; mỗi lịch tập tối đa 1 `PtSession`).
- **2 trigger:** `trg_Memberships_PreventOverlap` (chống 2 gói trùng thời gian), `trg_PtSchedules_PreventOverlap` (chống trùng lịch HLV / hội viên / **phòng tập**).
- **11 view:** `vw_MembershipDetails`, `vw_MemberOverview`, `vw_AttendanceDetails`, `vw_PtContractDetails`, **`vw_PtScheduleDetails`**, `vw_TrainerWorkload`, **`vw_PaymentDetails`**, `vw_MonthlyRevenue`, `vw_PackagePerformance`, **`vw_RenewalRateByMonth`**, `vw_DailyAttendance`.
- **21 stored procedure:** xác thực (lấy bản ghi xác thực theo username/Id, ghi nhận đăng nhập sai/thành công, đổi mật khẩu), lấy tài khoản theo Id; đăng ký/hủy/**nâng cấp** gói; check-in/out; tạo/hủy hợp đồng PT; ghi nhận buổi PT; xếp lịch (chặn trùng HLV, hội viên, phòng) / hoàn thành lịch / hủy lịch PT; **hoàn tiền giao dịch** (`sp_Payment_Refund`); báo cáo tổng hợp, doanh thu theo gói, top HLV.
- **Doanh thu lấy từ bảng `Payments`** (giao dịch `Status = 'Completed'`: `Membership`, `Renewal`, `Upgrade`, `PT`) theo `PaidAt`; giao dịch đã hoàn tiền (`Status = 'Refunded'`, có `RefundedAt/RefundAmount/RefundReason/RefundedBy`) bị loại khỏi mọi báo cáo; **tỷ lệ tái đăng ký** tính theo `vw_RenewalRateByMonth`: hội viên có gói kết thúc trong tháng được tính là tái đăng ký nếu có gói mới (không hủy) bắt đầu sau gói cũ và trong khoảng **±30 ngày** quanh ngày gói cũ kết thúc (bao gồm gia hạn sớm).
- **Truy vấn tổng hợp & hàm ngày giờ:** `GROUP BY`, `SUM(CASE WHEN…)`, `COUNT(DISTINCT …)`, `DATEFROMPARTS`, `DATEADD`, `DATEDIFF`, `CAST(GETDATE() AS date)`, `DATEPART(HOUR, …)`, `ROW_NUMBER() OVER (PARTITION BY …)`.

Chi tiết: [docs/DATABASE.md](docs/DATABASE.md).

---

## 4. Cài đặt & chạy

### Yêu cầu
- Windows 10 (bản cập nhật mới) / Windows 11.
- .NET 10 SDK (build) hoặc .NET 10 Desktop Runtime (chạy bản build sẵn).
- SQL Server Express 2019+ (mặc định `.\SQLEXPRESS`), `sqlcmd`.

### Bước 1 — Tạo cơ sở dữ liệu
```bat
:: Double-click hoặc chạy trong cmd
scripts\setup_database.bat

:: Chỉ định instance khác
scripts\setup_database.bat ".\SQLEXPRESS"
```
Script gọi lần lượt 5 file trong `Database/` (có tính idempotent, chạy lại không lỗi/nhân đôi dữ liệu). Có thể chạy thủ công bằng SSMS / Azure Data Studio.

### Bước 2 — Cấu hình
Mặc định trong `src/GymPro.WinForms/appsettings.json` (kết nối `.\SQLEXPRESS`, CSDL `GymProDB`, xác thực Windows; SMTP ở chế độ mô phỏng). Có thể đổi trong ứng dụng: màn hình đăng nhập → **Cấu hình kết nối SQL Server**, hoặc biến môi trường `GYMPRO_CONNECTION`.

### Bước 3 — Chạy
```powershell
dotnet run --project src\GymPro.WinForms\GymPro.WinForms.csproj
# hoặc mở GymPro.sln bằng Visual Studio, F5
# hoặc chạy bản build sẵn:
src\GymPro.WinForms\bin\Debug\net10.0-windows\GymPro.exe
```

### Tài khoản demo
| Tài khoản | Mật khẩu | Vai trò |
|---|---|---|
| `admin` | `123456` | Quản trị viên (toàn quyền) |
| `letan` | `123456` | Lễ tân (nghiệp vụ quầy, không quản trị danh mục / hủy giao dịch / báo cáo / cấu hình) |

Dữ liệu mẫu: **28 hội viên, 5 gói tập, 6 HLV, 54 giao dịch gói, 64 giao dịch thanh toán, 205 lượt điểm danh (3 người đang trong phòng), 11 hợp đồng PT, 68 buổi tập, 9 lịch tập PT (8 chờ tập + 1 đã hủy, trong đó 1 lịch quá giờ để demo hoàn thành), 2 log email mô phỏng**; doanh thu trải đều 6 tháng gần nhất; tỷ lệ tái đăng ký 6 tháng: **66,7% → 75% → 40% → 22,2% → 25% → 33,3%**.

> **Windows 10 chưa cập nhật bản vá CET:** nếu build báo `Your Windows doesn't fully support CET`, dự án đã kèm Roslyn đã vá trong `.toolchain/roslyn` và `Directory.Build.props` tự dùng. Máy đã cập nhật có thể xóa `.toolchain/`.

---

## 5. Kịch bản demo gợi ý

1. **Đăng nhập** `admin / 123456`.
2. **Tổng quan:** KPI, biểu đồ doanh thu 6 tháng, cơ cấu gói, hội viên sắp hết hạn, điểm danh gần đây.
3. **Hội viên → Hội viên mới:** thử bỏ trống họ tên/SĐT sai để thấy validate; lưu → tự sinh mã HV + mã thẻ QR.
4. **Gia hạn:** chọn hội viên → *Gia hạn* → chọn gói, phương thức thanh toán → xem trước → xác nhận.
5. **Nâng cấp:** chọn hội viên có gói đang hiệu lực (ví dụ `MEM0006`) → *Nâng cấp* → chọn Gói Quý → xem phí chênh lệch 1.000.000đ → xác nhận; mở hồ sơ xem tab **Thanh toán**.
6. **In thẻ:** mở hồ sơ hội viên → *In thẻ* → xem thẻ + QR → *In thẻ* (xem trước in) hoặc *Lưu ảnh PNG*.
7. **Điểm danh:** nhập/quét `CARD000002` → *Tra cứu* → *Điểm danh* → check-out.
8. **Lịch tập PT:** mở trang *Lịch tập PT* → chọn lịch quá giờ `SCH0007` → *Hoàn thành buổi* (trừ 1 buổi hợp đồng, tạo `PtSession`); *Xếp lịch mới* cho hợp đồng còn buổi trống.
9. **Cảnh báo hết hạn:** chọn 7 ngày → xem danh sách → *Gửi cho hội viên* hoặc *Gửi tất cả* (mặc định mô phỏng ra `email-outbox`); *Cấu hình email* để nhập SMTP thật.
10. **Báo cáo:** chọn *6 tháng gần nhất* → xem biểu đồ doanh thu theo gói + biểu đồ đường tỷ lệ tái đăng ký → *Xuất báo cáo* → chọn Excel (`.xlsx`, 7 sheet gồm `ThanhToan`) hoặc CSV.
11. **Đổi mật khẩu:** sidebar → *Đổi mật khẩu* → nhập mật khẩu hiện tại `123456`, mật khẩu mới (ví dụ `gympro2026`) → xác nhận; đăng xuất và đăng nhập lại bằng mật khẩu mới.
12. **Phân quyền:** đăng xuất, đăng nhập `letan / 123456` → sidebar không còn *Báo cáo*; trang *Gói tập* / *Huấn luyện viên* khóa nút thêm/sửa/đổi trạng thái; *Hợp đồng PT* khóa nút *Hủy HĐ*; *Cảnh báo hết hạn* khóa *Cấu hình email*; tab *Thanh toán* khóa nút *Hoàn tiền*; các nghiệp vụ quầy (hội viên, đăng ký/gia hạn/nâng cấp gói, điểm danh, xếp lịch, gửi email nhắc) vẫn dùng bình thường.
13. **Gửi email tự động:** (admin) *Cảnh báo hết hạn* → *Cấu hình email* → bật *Tự động gửi email nhắc hết hạn hằng ngày*, chọn 7 ngày, giờ `HH:mm` đã qua → *Lưu cấu hình*; trong vòng 1 phút sẽ có toast *Gửi email nhắc hết hạn tự động* và log mới trong lịch sử gửi; lần sau trong ngày sẽ không gửi lại.
14. **Quét QR bằng camera:** trang *Điểm danh* → *Quét camera* → đưa thẻ/mã QR vào khung hình; không có camera sẽ hiện hướng dẫn dùng đầu đọc USB HID.
15. **Hoàn tiền & biên nhận:** mở hồ sơ hội viên (ví dụ `MEM0006`) → tab *Thanh toán* → chọn giao dịch → *In biên nhận* (xem trước/in/lưu PNG) hoặc *Hoàn tiền* (admin) → nhập lý do → xác nhận; cột *Trạng thái* chuyển *Đã hoàn tiền*, doanh thu báo cáo giảm tương ứng, biên nhận in lại có khối *ĐÃ HOÀN TIỀN*.

---

## 6. Kiểm thử

```powershell
# Nghiệp vụ + stored procedure (92 tình huống) — tự dọn dữ liệu test
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe smoke

# Giao diện: đăng nhập, quét mã thẻ, điểm danh, lọc/tìm kiếm, cảnh báo email, nâng cấp,
# xếp lịch, hồ sơ thanh toán, thẻ QR, đổi mật khẩu, phân quyền, gửi tự động, biên nhận, hoàn tiền (42 tình huống)
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe uismoke

# Chụp lại 30 ảnh giao diện + xuất exports/BaoCaoMau_GymPro.xlsx
tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe tour screenshots
```

Kết quả gần nhất: build **0 warning / 0 error**; **Smoke 101/101 đạt**; **UI Smoke 42/42 đạt**; **xUnit 72/72 đạt** (`dotnet test tests\GymPro.Tests\GymPro.Tests.csproj`); file Excel mẫu được kiểm tra mở thành công bằng `openpyxl` (7 sheet gồm `ThanhToan`, công thức, định dạng số). Chạy gọn toàn bộ: `scripts\build_and_test.bat`. Chi tiết: [docs/TESTING.md](docs/TESTING.md).

---

## 7. Ảnh chụp giao diện (30 ảnh)

| | |
|---|---|
| ![Đăng nhập](screenshots/01_login.png) **01. Đăng nhập** | ![Tổng quan](screenshots/02_dashboard.png) **02. Tổng quan** |
| ![Hội viên](screenshots/03_members.png) **03. Hội viên** | ![Gói tập](screenshots/04_packages.png) **04. Gói tập** |
| ![Điểm danh](screenshots/05_checkin.png) **05. Điểm danh (quét thẻ QR)** | ![HLV](screenshots/06_trainers.png) **06. Huấn luyện viên** |
| ![Hợp đồng PT](screenshots/07_pt_contracts.png) **07. Hợp đồng PT** | ![Lịch tập PT](screenshots/08_schedule.png) **08. Lịch tập PT** |
| ![Cảnh báo hết hạn](screenshots/09_alerts.png) **09. Cảnh báo hết hạn + email** | ![Báo cáo](screenshots/10_reports.png) **10. Báo cáo + tỷ lệ tái đăng ký** |
| ![Hồ sơ hội viên](screenshots/11_member_detail.png) **11. Hồ sơ hội viên** | ![Thanh toán](screenshots/12_member_payments.png) **12. Tab thanh toán** |
| ![Đăng ký gói](screenshots/13_register_membership.png) **13. Đăng ký / gia hạn gói** | ![Nâng cấp gói](screenshots/14_upgrade.png) **14. Nâng cấp gói** |
| ![Thẻ QR](screenshots/15_member_card.png) **15. Thẻ hội viên + mã QR** | ![Thêm hội viên](screenshots/16_member_edit.png) **16. Thêm / sửa hội viên** |
| ![Gói tập form](screenshots/17_package_edit.png) **17. Thêm / sửa gói tập** | ![HLV form](screenshots/18_trainer_edit.png) **18. Thêm / sửa HLV** |
| ![Hợp đồng PT form](screenshots/19_pt_contract.png) **19. Tạo hợp đồng PT** | ![Ghi nhận buổi tập](screenshots/20_pt_session.png) **20. Ghi nhận buổi tập** |
| ![Xếp lịch PT](screenshots/21_schedule_form.png) **21. Xếp lịch tập PT** | ![Cấu hình email](screenshots/22_email_settings.png) **22. Cấu hình email** |
| ![Cấu hình kết nối](screenshots/23_connection.png) **23. Cấu hình kết nối** | ![Xác nhận](screenshots/24_confirm.png) **24. Hộp thoại xác nhận** |
| ![Đổi mật khẩu](screenshots/25_change_password.png) **25. Đổi mật khẩu** | ![Biên nhận](screenshots/26_receipt.png) **26. Biên nhận thanh toán** |
| ![Hoàn tiền](screenshots/27_refund_form.png) **27. Hộp thoại hoàn tiền** | ![Lễ tân - Tổng quan](screenshots/28_staff_dashboard.png) **28. Lễ tân: sidebar ẩn Báo cáo** |
| ![Lễ tân - Gói tập](screenshots/29_staff_packages.png) **29. Lễ tân: khóa nút quản trị gói tập** | ![Màn hình nhỏ](screenshots/30_small_screen.png) **30. Bố cục ở 1366×768** |

Thiết kế giao diện theo hệ thống từ `ui-ux-pro-max` (App Shell + Vibrant & Block-based, cam `#F97316`, xanh `#22C55E`, font Bahnschrift / Segoe UI): [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md).

---

## 8. Ràng buộc & xử lý chính

| Nhóm | Ràng buộc / quy tắc |
|---|---|
| **Hội viên** | Họ tên 2–100 ký tự; tuổi 12–100; SĐT `^0\d{9,10}$` và duy nhất; email đúng định dạng; ngày tham gia không tương lai; hội viên khóa/nghỉ không thể đăng ký gói, xếp lịch hoặc điểm danh. |
| **Gói tập** | Mã `^[A-Z0-9_-]{2,20}$` duy nhất; thời hạn 1–3650 ngày; giá 0–1 tỷ; gói ngừng bán không thể đăng ký mới nhưng gói đã bán vẫn hiệu lực. |
| **Đăng ký / gia hạn** | `EndDate = StartDate + DurationDays − 1`; chặn mọi giao khoảng thời gian với gói `Active` khác (service + stored proc + trigger); nối tiếp bắt đầu sau `MAX(EndDate) + 1`; số tiền ≥ 0; phương thức thanh toán hợp lệ. |
| **Nâng cấp** | Chỉ gói đang hiệu lực; gói mới phải cao hơn về giá hoặc thời hạn; không có gói khác còn hiệu lực/xếp lịch tiếp theo; phí mặc định = giá mới − giá cũ (≥ 0); gói cũ chuyển `Cancelled`; ghi payment `Upgrade`; tất cả trong transaction. |
| **Điểm danh** | Phải có gói `Active` phủ ngày hiện tại; chặn trùng bằng kiểm tra + filtered unique index; `CheckOutTime ≥ CheckInTime`. |
| **Hợp đồng PT** | Hội viên & HLV đang hoạt động; 1–200 buổi; giá ≥ 0; `UsedSessions ≤ TotalSessions`; ghi nhận buổi phải trong thời hạn, không tương lai, còn buổi trống; tự `Completed` khi đủ buổi. |
| **Lịch tập PT** | Chỉ xếp cho hợp đồng `Active` còn **buổi trống** (`Total − Used − Scheduled > 0`); thời gian ở tương lai, trong thời hạn hợp đồng, không vượt quá ngày; chống trùng giờ HLV, hội viên **và phòng tập** (service + proc + trigger); hoàn thành lịch phải đúng giờ (cho phép trước 15 phút), tạo `PtSession` duy nhất và trừ buổi; hủy lịch giải phóng buổi trống. |
| **Thanh toán** | Mọi giao dịch gói/PT đều sinh bản ghi `Payments` trong cùng transaction; loại `Membership/Renewal/Upgrade/PT`; phương thức `Cash/BankTransfer/Card/EWallet`; số tiền ≥ 0; trạng thái `Completed/Refunded`; doanh thu báo cáo chỉ cộng giao dịch `Completed`; chi tiết từng giao dịch xuất ở sheet `ThanhToan`. |
| **Hoàn tiền** | Chỉ Admin (quyền `payments.refund`); hoàn toàn bộ một lần cho giao dịch `Completed` (`sp_Payment_Refund`: khóa dòng `UPDLOCK/HOLDLOCK`, mã 51080 không tồn tại, 51081 đã hoàn tiền); lưu `RefundedAt/RefundAmount/RefundReason/RefundedBy`; CHECK đảm bảo `RefundAmount ≤ Amount`; không tự hủy gói/hợp đồng liên quan. |
| **Gửi email tự động** | Cấu hình Admin (`Alerts` trong `appsettings.json`): bật/tắt, `DaysBefore` 1–30, `SendTime HH:mm`; chỉ chạy khi đã đến giờ, chưa chạy trong ngày (`LastRunDate`) và bỏ qua hội viên đã có log `Sent/Simulated` trong ngày; lỗi một email không chặn các email khác; kết quả ghi `LastRunSummary`. |
| **Quét mã bằng camera** | Giải mã QR/Code128/EAN-13 từ khung hình webcam (ZXing, thử ảnh đảo màu, tự xoay); nhận mã thì điền vào ô tra cứu và dùng đúng luồng `LookupMember`; không có camera thì báo hướng dẫn dùng đầu đọc USB HID hoặc nhập tay. |
| **Cảnh báo email** | Chỉ gửi cho hội viên có email; ghi log `Sent/Simulated/Failed`; chế độ mô phỏng ghi file ra `email-outbox`; không làm gián đoạn gửi hàng loạt khi một email lỗi. |
| **Báo cáo** | Doanh thu theo tháng/gói lấy từ `Payments`; tỷ lệ tái đăng ký = số hội viên có gói mới (không hủy) bắt đầu sau gói cũ và trong khoảng ±30 ngày quanh ngày gói cũ kết thúc / số hội viên có gói kết thúc trong tháng; khoảng ngày hợp lệ, tối đa 5 năm. |
| **Phân quyền** | Vai trò lấy từ `Users.Role`; `AccessControl.Demand(actorId, permission)` kiểm tra lại ở tầng nghiệp vụ cho mọi thao tác ghi và xem báo cáo; thiếu phiên/tài khoản bị khóa/bị từ chối đều ném `BusinessException`; UI ẩn mục và khóa nút tương ứng. |
| **Tài khoản** | Đổi mật khẩu phải đúng mật khẩu hiện tại (xác thực bằng `PasswordHasher.Verify` trước khi gọi `sp_User_ChangePassword`); mật khẩu mới ≥ 6 ký tự, gồm chữ và số, không khoảng trắng, khác mật khẩu cũ, xác nhận khớp. Mật khẩu lưu dạng **PBKDF2-HMAC-SHA256** (`PBKDF2$100000$salt$hash`), salt ngẫu nhiên; hash SHA-256 cũ vẫn xác thực được và tự nâng cấp khi đăng nhập. Nhập sai 5 lần liên tiếp → tạm khóa 15 phút (`sp_User_RecordLoginFailure`), thành công thì xóa bộ đếm (`sp_User_RecordLoginSuccess`). |
| **Toàn vẹn dữ liệu** | Transaction + `XACT_ABORT`, `UPDLOCK/HOLDLOCK` khi hoàn thành lịch/ghi nhận buổi, khóa ngoại, trigger và ràng buộc CHECK là lớp bảo vệ cuối. |

---

## 9. Ghi chú kỹ thuật

- **Tách tầng:** WinForms chỉ gọi service qua `AppServices`; repository nhận interface từ Domain. `AppServices` đọc/ghi `appsettings.json` (ConnectionStrings + Smtp), cung cấp `UpdateSmtpSettings(settings, actorId)` (chỉ Admin) và `Access` (`AccessControl`) để phân quyền.
- **Chống SQL Injection:** 100% truy vấn tham số hóa; thao tác phức tạp trong stored procedure.
- **Control tùy biến:** `AppButton`, `InputBox`, `AppComboBox` + popup, `DateInput` + lịch tháng tối, `AppCheckBox`, `PillLabel`, `StatCard`, `BarChartControl`, `DonutChartControl`, **`LineChartControl`**, `GridSurface`, `TabButton`, `Toast`, `ConfirmDialog`.
- **Logo & icon:** `Theme/BrandLogo.cs` nhúng huy hiệu `Assets/gympro-badge.png` (nét trắng, nền trong suốt) và vẽ ở mọi kích thước bằng nội suy 2 bước `HighQualityBicubic`; `Assets/gympro.ico` (16–256px, huy hiệu trên squircle xanh than viền cam, đóng gói làm `ApplicationIcon` và nhúng resource) được gán cho mọi form; ảnh giới thiệu `docs/logo.png`, mark PNG `Assets/gympro-mark.png`. Sinh lại: `GymPro.Shots.exe logo .`.
- **Thẻ QR:** QRCoder tạo QR từ `CardCode`; đầu đọc QR/barcode giả lập bàn phím nên quét vào ô tìm kiếm là tra cứu được ngay.
- **Email:** `SmtpEmailSender` dùng `System.Net.Mail.SmtpClient`; nếu `SimulationMode = true` hoặc Host rỗng → ghi file HTML vào `email-outbox` (cạnh file chạy). Với Gmail nên dùng App Password.
- **Excel:** `ExcelReportExporter` tạo gói OpenXML tối giản (7 sheet, inline string, style số/tiền/%, công thức SUM, `fullCalcOnLoad`), không cần cài Excel trên máy.
- **Gửi email tự động:** `AlertService.RunAutoSend(settings, now)` (không cần actor, kiểm tra theo cấu hình) + `AppServices.TryRunAutoAlerts` ghi nhận ngày chạy; `MainForm.CheckAutoAlerts` gọi mỗi phút từ timer đồng hồ.
- **Camera quét QR:** `QrDecoder.TryDecode(Bitmap)` (ZXing `RGBLuminanceSource` BGRA32) tách riêng để test bằng ảnh QR sinh từ QRCoder; `QrScanForm` dùng `OpenCvSharp.VideoCapture` + `BitmapConverter.ToBitmap`.
- **Biên nhận & hoàn tiền:** `Helpers/PaymentReceipt.cs` vẽ biên nhận A5 (760×1000) + `ConfigurePrint`; `ReceiptForm` xem trước/in/lưu PNG; `RefundPaymentForm` + `PaymentService.Refund`.
- **Kiểm thử:** `tools/GymPro.Shots` (smoke/uismoke/tour, cần SQL Server), `tests/GymPro.Tests` (xUnit, không cần CSDL), `scripts\build_and_test.bat` chạy tất cả. Ảnh chụp dùng `Form.DrawToBitmap` để không phụ thuộc cửa sổ đang che phía trước.
- **Bảo mật tài khoản:** `PasswordHasher` (PBKDF2 100.000 vòng, so sánh hằng thời gian `FixedTimeEquals`, tương thích hash cũ) + `AuthService` (đếm sai, khóa tạm 15 phút, tự nâng cấp hash); `AppDialog` tự focus ô nhập đầu tiên khi mở hộp thoại.
- **Phím tắt:** `Ctrl+1…9` chuyển trang, `F5` tải lại, `Esc` đóng hộp thoại, `Enter` lưu form / tra cứu điểm danh.
- **Gửi email nền:** `MainForm.CheckAutoAlerts` chạy `Task.Run` + `BeginInvoke` cập nhật UI; `AppServices` khóa đọc/ghi `appsettings.json` bằng `lock`; `Program.Main(args)` nhận `--send-alerts` cho Task Scheduler (`scripts\send_alerts.bat`).

---

## 10. Hạn chế & hướng phát triển

- Phân quyền đã thực thi theo vai trò `Admin/Staff` ở tầng nghiệp vụ; chưa có phân quyền chi tiết theo từng người dùng hay nhật ký thao tác (audit log).
- Bảo mật tài khoản đã có PBKDF2 + salt, khóa tạm 15 phút sau 5 lần sai; chưa có xác thực 2 lớp (2FA), chưa có nhật ký đăng nhập chi tiết và chưa có chức năng quản trị người dùng trong ứng dụng.
- Hoàn tiền hiện là hoàn **toàn bộ** một lần, chưa hỗ trợ hoàn một phần, chưa có biên nhận PDF, chưa có thanh toán online/hóa đơn điện tử; hoàn tiền không tự hủy gói/hợp đồng liên quan.
- Gửi email tự động chạy khi ứng dụng mở (timer nền trong `MainForm`) hoặc theo lịch của Windows Task Scheduler qua `GymPro.exe --send-alerts` (`scripts\send_alerts.bat`); chưa kiểm thử gửi SMTP thật tới hộp thư bên ngoài.
- Quét QR bằng camera đã kiểm thử luồng giải mã trên ảnh QR thật (xUnit) và trạng thái không có camera; chưa kiểm thử với webcam vật lý trong môi trường build.
- In thẻ/biên nhận dùng hộp thoại in mặc định của Windows; chưa kiểm thử máy in vật lý, chưa hỗ trợ in hàng loạt.
- Báo cáo chưa có bộ lọc theo HLV/gói cụ thể; xuất Excel chưa có biểu đồ nhúng (chart native) — biểu đồ hiển thị trong ứng dụng.
- Bố cục đã kiểm tra ở 1920×1080 và 1366×768 (ảnh `30_small_screen.png`), scale 100%; **chưa kiểm thử DPI 125–150%** — các form dùng toạ độ cố định có thể bị chật chữ khi Windows phóng to.
- Một số bảng dữ liệu còn dùng thanh cuộn native của Windows (sáng màu trên nền tối); có thể thay bằng thanh cuộn tùy biến ở phiên bản sau.

---

## 11. Tài liệu đi kèm

- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — kiến trúc, luồng xử lý, danh sách sự kiện UI.
- [docs/DATABASE.md](docs/DATABASE.md) — bảng, ràng buộc, view, stored procedure, công thức tái đăng ký.
- [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) — design system & quy tắc UX đã áp dụng.
- [docs/TESTING.md](docs/TESTING.md) — kịch bản và kết quả kiểm thử (92 + 42 tình huống + 66 unit test xUnit).
- [docs/HID_READER.md](docs/HID_READER.md) — hướng dẫn đầu đọc mã vạch/QR USB HID và quét bằng camera.
- [docs/REQUIREMENTS_AUDIT.md](docs/REQUIREMENTS_AUDIT.md) — đối chiếu yêu cầu đồ án với mã nguồn, khoảng trống và tiến độ khắc phục.
- [exports/BaoCaoMau_GymPro.xlsx](exports/BaoCaoMau_GymPro.xlsx) — báo cáo Excel mẫu (7 sheet).
