# Kiến trúc phần mềm GymPro

## 1. Mục tiêu thiết kế

- **Tách bạch giao diện và dữ liệu:** form/trang chỉ làm việc với service; không có `SqlConnection`, `SqlCommand` hay chuỗi SQL nào trong tầng WinForms.
- **Quy tắc nghiệp vụ tập trung:** kiểm tra dữ liệu và luật nghiệp vụ ở `GymPro.Business`; ràng buộc cuối cùng vẫn được bảo vệ ở SQL Server (constraint, trigger, stored procedure).
- **Dễ thay thế / kiểm thử:** repository khai báo bằng interface trong `GymPro.Domain`; có thể thay nguồn dữ liệu mà không sửa UI/Business.
- **Lỗi thân thiện:** lỗi SQL `51xxx` được `SqlGuard` chuyển thành `BusinessException` kèm thông điệp tiếng Việt và tên trường lỗi (`Field`) để form hiển thị đúng chỗ.

## 2. Sơ đồ tầng

```
┌──────────────────────────────────────────────────────────────────────┐
│ GymPro.WinForms (Presentation)                                       │
│  Program → LoginForm → MainForm                                      │
│  Pages (9): Dashboard, Members, Packages, CheckIn, Trainers,         │
│             Pt, Schedule, Alerts, Reports                            │
│  Forms (13): MemberEdit, MemberDetail, RegisterMembership,           │
│              UpgradePackage, MemberCard, PackageEdit, TrainerEdit,   │
│              PtContract, PtSession, PtSchedule, EmailSettings,       │
│              Connection, ConfirmDialog                               │
│  Controls: AppButton, InputBox, AppComboBox, DateInput,              │
│            AppCheckBox, StatCard, BarChart, DonutChart,              │
│            LineChart, GridSurface, TabButton, PillLabel, Toast…      │
│  Theme: AppTheme (tokens) + BrandLogo (huy hiệu PNG, icon .ico)      │
│  AppServices = composition root + đọc/ghi appsettings.json           │
└───────────────┬──────────────────────────────────────────────────────┘
                │ gọi service
┌───────────────▼──────────────────────────────────────────────────────┐
│ GymPro.Business (Services + Email + Export)                          │
│  AuthService, AccessControl, MemberService, PackageService,          │
│  MembershipService, CheckInService, TrainerService, PtService,       │
│  ScheduleService, PaymentService, AlertService, DashboardService,    │
│  ReportService                                                       │
│  SmtpEmailSender (IEmailSender), ExcelReportExporter                 │
│  Validation, PasswordHasher, MonthlySeries                           │
└───────────────┬──────────────────────────────────────────────────────┘
                │ phụ thuộc interface (Domain)
┌───────────────▼──────────────────────────────────────────────────────┐
│ GymPro.Domain                                                        │
│  Models: User, Member, MembershipPackage, Trainer, MemberOverview,   │
│          MembershipDetail, PtContractDetail, PtScheduleDetail,       │
│          PaymentDetail, EmailLog, RenewalRatePoint, ReportData…      │
│  Abstractions: 12 repository interfaces + IEmailSender + IDatabaseTester │
│  Exceptions: BusinessException                                       │
└───────────────▲──────────────────────────────────────────────────────┘
                │ implements
┌───────────────┴──────────────────────────────────────────────────────┐
│ GymPro.Data (ADO.NET)                                                │
│  DbConnectionFactory, SqlGuard, Mappers, ReaderExtensions            │
│  Repositories: User, Member, Package, Membership, CheckIn, Trainer,  │
│                Pt, Schedule, Payment, Alert, Dashboard, Report       │
└───────────────┬──────────────────────────────────────────────────────┘
                │ Microsoft.Data.SqlClient
┌───────────────▼──────────────────────────────────────────────────────┐
│ SQL Server — GymProDB                                                │
│  11 bảng + Constraints + 2 Trigger + 6 Sequences                     │
│  11 View (vw_*) + 15 Stored Procedure (sp_*)                         │
└──────────────────────────────────────────────────────────────────────┘
```

Tham chiếu project:

| Project | Target | Tham chiếu |
|---|---|---|
| `GymPro.Domain` | `net10.0` | — |
| `GymPro.Data` | `net10.0` | Domain, `Microsoft.Data.SqlClient 5.2.2` |
| `GymPro.Business` | `net10.0` | Domain |
| `GymPro.WinForms` | `net10.0-windows` (WinExe) | Domain, Data, Business, `QRCoder 1.4.3` |
| `tools/GymPro.Shots` | `net10.0-windows` (Exe) | WinForms (harness kiểm thử, không thuộc app) |

## 3. Thành phần chính

### 3.1 Domain
- `Models/CoreEntities.cs`: `User`, `Member` (kèm `CardCode`), `MembershipPackage`, `Trainer`, `StatusText` (nhãn tiếng Việt cho trạng thái, loại/phương thức thanh toán, lịch tập, email).
- `Models/ViewModels.cs`: `MemberOverview`, `MembershipDetail`, `PackagePerformance`, `AttendanceDetail`, `TrainerWorkload`, `PtContractDetail` (kèm `ScheduledSessions`, `AvailableSessions`), `PtSessionDetail`, `DashboardStats`, `MonthlyRevenue`.
- `Models/ExtendedModels.cs`: `PaymentDetail`, `PtScheduleDetail`, `EmailLog`, `RenewalRatePoint`, `EmailSendResult`, `AlertSendSummary`, `SmtpSettings`.
- `Models/Reports.cs`: `ReportSummary`, `RevenueByPackage`, `TopTrainer`, `HourlyAttendance`, `StatusCount`, `ReportData` (kèm `RenewalRates`).
- `Abstractions/IRepositories.cs`: `IUserRepository`, `IMemberRepository`, `IPackageRepository`, `IMembershipRepository`, `ICheckInRepository`, `ITrainerRepository`, `IPtRepository`, `IScheduleRepository`, `IPaymentRepository`, `IAlertRepository`, `IDashboardRepository`, `IReportRepository`, `IEmailSender`, `IDatabaseTester`.
- `Exceptions/BusinessException.cs`: `Message`, `Field`.

### 3.2 Data
- `DbConnectionFactory`: tạo `SqlConnection`, dựng/kiểm tra chuỗi kết nối.
- `SqlGuard`: bắt `SqlException` mã `51000–51999` → `BusinessException`; `2601/2627` (unique) → thông điệp thân thiện; `3609` → ràng buộc dữ liệu.
- `Mappers`: ánh xạ thủ công `SqlDataReader` → mô hình.
- Repository:
  - `UserRepository` → `sp_AuthenticateUser`.
  - `MemberRepository` → `vw_MemberOverview` (tìm theo mã HV, **mã thẻ**, tên không dấu, SĐT, email), CRUD `Members`.
  - `PackageRepository` → `vw_PackagePerformance`, CRUD `MembershipPackages`.
  - `MembershipRepository` → `sp_Membership_Register`, **`sp_Membership_Upgrade`**, `sp_Membership_Cancel`, `vw_MembershipDetails`.
  - `CheckInRepository` → `sp_Member_CheckIn`, `sp_Member_CheckOut`, `vw_AttendanceDetails`.
  - `TrainerRepository` → `vw_TrainerWorkload`, CRUD `Trainers`.
  - `PtRepository` → `sp_PtContract_Create`, `sp_PtSession_Complete`, `sp_PtContract_Cancel`, `vw_PtContractDetails`, `PtSessions`.
  - `ScheduleRepository` → `sp_PtSchedule_Create` (kèm `HasRoomConflict` kiểm tra trùng phòng), `sp_PtSchedule_Complete`, `sp_PtSchedule_Cancel`, `vw_PtScheduleDetails`.
  - `PaymentRepository` → `vw_PaymentDetails`.
  - `AlertRepository` → `EmailLogs` (insert, recent, latest per membership bằng `ROW_NUMBER()`).
  - `DashboardRepository` → KPI (doanh thu từ `Payments`), `vw_MonthlyRevenue`, `vw_MemberOverview`, `vw_AttendanceDetails`.
  - `ReportRepository` → `sp_Report_GetSummary`, `sp_Report_GetRevenueByPackage`, `sp_Report_GetTopTrainers`, `vw_MonthlyRevenue`, `vw_RenewalRateByMonth`, `vw_PaymentDetails` (chi tiết giao dịch trong kỳ), `GROUP BY DATEPART(HOUR, CheckInTime)`, `GROUP BY Status`.

### 3.3 Business
| Service / lớp | Trách nhiệm chính |
|---|---|
| `AuthService` | **`Login`**: lấy bản ghi xác thực theo username; kiểm tra tạm khóa (`LockoutUntil`); xác thực bằng `PasswordHasher.Verify` (PBKDF2 hoặc SHA-256 cũ); sai → `RecordLoginFailure` (5 lần ⇒ khóa 15 phút, thông báo số lần còn lại), đúng → `RecordLoginSuccess` (xóa bộ đếm, ghi `LastLoginAt`, tự nâng cấp hash cũ lên PBKDF2). **`ChangePassword`**: chính sách mật khẩu mới ≥ 6 ký tự gồm chữ + số, không khoảng trắng, khác mật khẩu cũ, xác nhận khớp; xác thực mật khẩu hiện tại bằng `Verify` rồi gọi `sp_User_ChangePassword`. |
| **`AccessControl`** | `Demand(actorId, permission)`: nạp tài khoản qua `IUserRepository.GetById`, chặn nếu thiếu phiên / tài khoản bị khóa / vai trò không có quyền (theo `RolePermissions` trong Domain). Được inject vào mọi service có thao tác ghi và `ReportService`. |
| `MemberService` | Validate họ tên, giới tính, tuổi 12–100, SĐT, email, ngày tham gia, trùng SĐT; thêm/sửa/khóa (quyền `members.manage`). |
| `PackageService` | Validate mã/tên/thời hạn/giá/trùng mã; bật/tắt bán (quyền `packages.manage` — chỉ Admin). |
| `MembershipService` | `BuildPreview` (trùng lấn, nối tiếp); `Register` (kèm phương thức thanh toán, quyền `membership.manage`); `GetUpgradePreview` + `Upgrade` (chặn gói xếp lịch tiếp theo, gói cũ hết hạn không chặn); `Cancel` (quyền `membership.cancel` — chỉ Admin). |
| `CheckInService` | `LookupMember` khớp chính xác **mã thẻ / mã HV / SĐT**; check-in/out (quyền `checkin.use`); danh sách mở. |
| `TrainerService` | Validate hồ sơ HLV, trùng SĐT, trạng thái (quyền `trainers.manage` — chỉ Admin). |
| `PtService` | Tạo hợp đồng (kèm thanh toán), ghi nhận buổi (chỉ dùng buổi **trống**, không lấn buổi đã xếp lịch) (quyền `pt.manage`); hủy (quyền `pt.cancel` — chỉ Admin). |
| `ScheduleService` | Xếp lịch (hợp đồng hiệu lực, còn buổi trống, ngày/giờ hợp lệ, **chống trùng phòng qua `HasRoomConflict` + proc + trigger**), hoàn thành lịch, hủy lịch (quyền `schedule.manage`). |
| `PaymentService` | Truy vấn lịch sử thanh toán theo hội viên / gần đây / theo Id; **`Refund(paymentId, reason, actorId)`** (quyền `payments.refund` — chỉ Admin; chặn hoàn hai lần, lý do ≤ 300 ký tự) → `sp_Payment_Refund`. |
| `AlertService` | Lấy danh sách sắp hết hạn, dựng nội dung email HTML, gửi từng/nhiều hội viên (quyền `alerts.send`), ghi log, tổng hợp kết quả; **`RunAutoSend(settings, now)`** — gửi tự động theo lịch, chống trùng theo `EmailLogs` trong ngày (không cần actor). |
| `SmtpEmailSender` | Gửi SMTP thật hoặc mô phỏng ra `email-outbox`; cập nhật cấu hình runtime. |
| `DashboardService` | KPI, lấp đầy 6 tháng doanh thu, danh sách sắp hết hạn, điểm danh gần đây. |
| `ReportService` | Quyền `reports.view` (chỉ Admin); kiểm tra khoảng ngày, tổng hợp báo cáo (kèm **`Payments`** chi tiết giao dịch), lấp đầy tháng cho doanh thu và **tỷ lệ tái đăng ký**. |
| `ExcelReportExporter` | Sinh file `.xlsx` **7 sheet** bằng OpenXML tối giản (Zip + XML), style tiền/%, công thức SUM. |
| `PaymentReceipt` (Helpers) | Vẽ biên nhận A5 (760×1000) bằng GDI+ (logo, chi tiết giao dịch, số tiền, khối hoàn tiền nếu có, chữ ký) + `ConfigurePrint` cho `PrintDocument`. |
| `QrDecoder` (Helpers) | Giải mã QR/Code128/EAN-13 từ `Bitmap` bằng ZXing (`RGBLuminanceSource` BGRA32, `TryInverted`, `AutoRotate`) — tách riêng để unit test. |

### 3.4 Presentation
- `Program`: DPI, font mặc định; vòng lặp `LoginForm → MainForm`; Đăng xuất quay lại đăng nhập.
- `AppServices`: composition root; tạo repository + service + `Access` (`AccessControl`); đọc/ghi `appsettings.json` (`ConnectionStrings:GymPro`, `Smtp`, **`Alerts`**); `UpdateSmtpSettings(settings, actorId)`, `UpdateAlertSettings(settings, actorId)` (quyền `system.configure` — chỉ Admin), `TryRunAutoAlerts(now)` ghi nhận ngày chạy tự động.
- `MainForm`: cửa sổ không viền, kéo thả, resize `WM_NCHITTEST`, sidebar **9 mục** (ẩn mục *Báo cáo* nếu vai trò không có quyền), nút **Đổi mật khẩu** + Đăng xuất, header đồng hồ + hành động nhanh; `NavigateTo(key)` (chặn `reports` khi thiếu quyền), `Ctrl+1…9`, `F5`.
- Mỗi trang kế thừa `UserControl`, cài `IPage.RefreshData()`; các nút quản trị danh mục / hủy giao dịch / cấu hình được khóa theo `_currentUser.Can(...)`.

## 4. Luồng xử lý tiêu biểu

### 4.1 Đăng ký / gia hạn / nâng cấp gói
```
RegisterMembershipForm
  → MembershipService.BuildPreview (nối tiếp nếu chọn; kiểm tra trùng)
  → MembershipService.Register → sp_Membership_Register
       • validate hội viên/gói/phương thức thanh toán/trùng lấn/số tiền
       • INSERT Memberships + INSERT Payments (Membership hoặc Renewal)
  → trigger trg_Memberships_PreventOverlap bảo vệ cuối

UpgradePackageForm
  → MembershipService.GetUpgradePreview(oldMembershipId, newPackageId)
       • gói cũ đang hiệu lực; gói mới active, cao hơn về giá hoặc thời hạn
       • không còn gói khác Status=Active & EndDate >= hôm nay
       • phí mặc định = max(0, giá mới − giá cũ)
  → MembershipService.Upgrade → sp_Membership_Upgrade
       • UPDATE gói cũ Status='Cancelled'
       • INSERT gói mới từ hôm nay, AmountPaid = giá niêm yết
       • INSERT Payments loại Upgrade (phí chênh lệch)
```

### 4.2 Điểm danh bằng mã thẻ QR
```
CheckInPage (ô tìm kiếm nhận input từ đầu đọc QR/barcode + Enter)
  → CheckInService.LookupMember(keyword)
       • MemberRepository.Search (MemberCode, CardCode, FullName, Phone, Email)
       • ưu tiên khớp chính xác CardCode / MemberCode / Phone
  → hiển thị thẻ hội viên + gợi ý điều kiện
  → CheckInService.CheckIn → sp_Member_CheckIn (gói hiệu lực, chống trùng)
  → CheckInService.CheckOut → sp_Member_CheckOut
```

### 4.3 Lịch tập PT
```
PtScheduleForm
  → PtService.GetActiveContracts (EffectiveStatus=Active và AvailableSessions>0)
  → ScheduleService.CreateSchedule → AccessControl.Demand(actor, schedule.manage)
       • hợp đồng Active, ngày trong [StartDate, EndDate], thời gian tương lai
       • UsedSessions + ScheduledSessions < TotalSessions
       • không trùng giờ HLV / hội viên (kiểm tra + trigger)
       • không trùng phòng cùng ngày & giao giờ (HasRoomConflict + proc + trigger, mã 51055)
  → ScheduleService.CompleteSchedule → sp_PtSchedule_Complete
       • lịch Status='Scheduled', đã đến giờ (cho phép trước 15 phút)
       • INSERT PtSessions (ScheduleId) + UsedSessions += 1
       • UsedSessions+1 >= TotalSessions ⇒ hợp đồng Completed
       • lịch chuyển Completed
  → ScheduleService.CancelSchedule → sp_PtSchedule_Cancel
```

### 4.4 Cảnh báo hết hạn & email
```
AlertsPage → AlertService.GetExpiringSoon(days) (vw_MemberOverview)
          → AlertService.GetLatestLogsByMembership() (ROW_NUMBER theo MembershipId)
          → SendSelected / SendAll → AlertService.SendReminder(s)
               • BuildReminderHtml (HTML inline, thông tin gói + hạn + hotline)
               • IEmailSender.Send → Sent (SMTP thật) | Simulated (email-outbox) | Failed
               • AlertRepository.LogEmail → EmailLogs
```

### 4.5 Báo cáo, tái đăng ký & Excel
```
ReportsPage → ReportService.BuildReport(from, to, actorId)
  → AccessControl.Demand(actorId, reports.view) — chỉ Admin
  → sp_Report_GetSummary (doanh thu từ Payments)
  → vw_MonthlyRevenue (GROUP BY tháng)
  → sp_Report_GetRevenueByPackage (GROUP BY gói, từ Payments)
  → vw_RenewalRateByMonth (DueMembers, RenewedMembers, RenewalRate)
  → vw_PaymentDetails (chi tiết giao dịch trong kỳ → ReportData.Payments)
  → MonthlySeries.Fill / FillRenewal (lấp tháng 0)
  → biểu đồ: BarChart (doanh thu), DonutChart (gói), LineChart (tỷ lệ tái đăng ký)
  → Xuất báo cáo: ExcelReportExporter (.xlsx, 7 sheet gồm ThanhToan) hoặc CsvExporter (.csv)
```

### 4.6 Thẻ hội viên & QR
```
MemberDetailForm → MemberCardForm
  → MemberService.GetOverview (CardCode, gói, hạn…)
  → RenderCard (GDI+ 1012×638 px): nền gradient, thông tin, trạng thái, QRCoder(CardCode)
  → In thẻ: PrintDocument (85.6 × 54 mm) + PrintPreviewDialog
  → Lưu PNG: SaveFileDialog
```

### 4.7 Gửi email cảnh báo tự động theo lịch
```
MainForm.CheckAutoAlerts (mỗi phút, từ _clockTimer; chạy Task.Run ở luồng nền, BeginInvoke cập nhật UI)
  → AppServices.TryRunAutoAlerts(now)   [hoặc GymPro.exe --send-alerts → force: true]
       → AlertService.RunAutoSend(AlertOptions, now)
            • tắt / đã chạy hôm nay / chưa đến SendTime ⇒ bỏ qua
            • vw_MemberOverview (GetExpiringSoon(DaysBefore))
            • bỏ qua hội viên thiếu email; bỏ qua hội viên đã có EmailLogs Sent/Simulated trong ngày
            → SendMany(targets) → SendOne → IEmailSender.Send → EmailLogs
       → AlertOptions.LastRunDate/LastRunSummary → appsettings.json (Alerts)
  → Toast "Gửi email nhắc hết hạn tự động: …" + refresh trang Cảnh báo nếu đang mở
Cấu hình: AlertsPage → EmailSettingsForm → UpdateAlertSettings(settings, actorId)
```

### 4.8 Hoàn tiền & biên nhận
```
MemberDetailForm (tab Thanh toán) → chọn giao dịch
  → In biên nhận: ReceiptForm(paymentId) → PaymentService.GetById → PaymentReceipt.Render
        → PrintPreviewDialog / lưu PNG
  → Hoàn tiền (Admin): RefundPaymentForm → PaymentService.Refund(id, reason, actorId)
        → AccessControl.Demand(actorId, payments.refund)
        → sp_Payment_Refund: Status='Refunded', RefundedAt, RefundAmount=Amount, RefundReason, RefundedBy
        → LoadData() (cột Trạng thái + báo cáo doanh thu loại giao dịch đã hoàn)
```

### 4.9 Quét QR bằng camera
```
CheckInPage → nút "Quét camera" → QrScanForm.ShowDialog()
  → VideoCapture(0) → timer 50 ms → CaptureFrame
       → BitmapConverter.ToBitmap(mat) → QrDecoder.TryDecode(bitmap)
       → nhận mã: ScannedCode = "CARD…" → DialogResult.OK
  → CheckInPage: _txtSearch.Text = mã → Lookup() (cùng luồng với quét đầu đọc USB HID)
```

### 4.10 Đăng nhập, khóa tạm thời & đổi mật khẩu
```
LoginForm → AuthService.Login(username, password)
  → IUserRepository.GetAuthByUsername → sp_User_GetAuthByUsername (hash, FailedLoginCount, LockoutUntil)
  → đang khóa (LockoutUntil > now) ⇒ báo còn bao nhiêu phút
  → PasswordHasher.Verify(password, hash): sai ⇒ sp_User_RecordLoginFailure (5 lần ⇒ khóa 15 phút)
       đúng ⇒ sp_User_RecordLoginSuccess (@NewHash nếu hash cũ là SHA-256 → PBKDF2)
ChangePasswordForm → AuthService.ChangePassword(userId, current, new, confirm)
  → chính sách mật khẩu → GetAuthById → Verify(current) → sp_User_ChangePassword (@NewHash PBKDF2)
CLI: GymPro.exe --send-alerts → AppServices.TryRunAutoAlerts(now, force: true) → alert-run.log
```

## 5. Xử lý sự kiện giao diện

| Form / Trang | Sự kiện tiêu biểu |
|---|---|
| `LoginForm` | `Click` đăng nhập, `KeyDown` Enter, `CheckedChanged` hiện mật khẩu, điền nhanh demo, mở cấu hình kết nối. |
| `MainForm` | `Click` nav (9 mục, ẩn *Báo cáo* nếu vai trò không có quyền), nút header, nút **Đổi mật khẩu**, Đăng xuất, `Tick` đồng hồ, `Resize`, `DoubleClick` titlebar, `KeyDown` `Ctrl+1…9`/`F5`. |
| `DashboardPage` | `CellPainting` badge, `CellDoubleClick` mở hồ sơ. |
| `MembersPage` | Tìm kiếm debounce 280 ms, lọc trạng thái, `SelectionChanged`, `CellDoubleClick`/Enter mở chi tiết, nút **Nâng cấp**, Gia hạn, Sửa, Tạm khóa, Hội viên mới. |
| `PackagesPage` | Tìm kiếm/lọc, chọn dòng, thêm/sửa, bật/tắt bán; **khóa nút thêm/sửa/ngừng bán nếu thiếu quyền `packages.manage`**. |
| `CheckInPage` | Enter tra cứu/điểm danh (hỗ trợ đầu đọc thẻ), click Tra cứu/Điểm danh/Check-out, chọn dòng, double-click check-out. |
| `TrainersPage` | Tìm kiếm/lọc, thêm/sửa, tạm nghỉ/kích hoạt; **khóa nút quản trị nếu thiếu quyền `trainers.manage`**. |
| `PtPage` | Tìm kiếm/lọc, chọn hợp đồng nạp buổi tập, tạo hợp đồng, ghi nhận buổi, hủy (**nút Hủy HĐ khóa nếu thiếu quyền `pt.cancel`**). |
| **`SchedulePage`** | Tìm kiếm/lọc trạng thái, chọn dòng bật nút Hoàn thành/Hủy, double-click hoàn thành nhanh, xếp lịch mới. |
| **`AlertsPage`** | Lọc số ngày, tìm kiếm debounce, chọn hội viên, gửi email chọn/gửi tất cả, mở cấu hình email (**khóa nếu thiếu quyền `system.configure`**), xem lịch sử. |
| `ReportsPage` | Đổi kỳ (tự tính ngày), kiểm tra khoảng ngày, áp dụng, xuất báo cáo (Excel/CSV). |
| `AppDialog` & form con | Enter lưu (trừ multiline/DateInput), Esc đóng, `Shown` focus; lỗi qua `ShowError`. |
| **`MemberCardForm`** | `Shown` dàn nút, In thẻ (`PrintPreviewDialog`), Lưu PNG, giải phóng bitmap khi đóng. |
| **`EmailSettingsForm`** | `CheckedChanged` bật/tắt chế độ mô phỏng, nút Tạo/Gửi email thử, lưu cấu hình (kiểm tra quyền `system.configure` khi lưu). |
| **`ReceiptForm`** | Xem trước biên nhận (PictureBox Zoom), *In biên nhận* (`PrintPreviewDialog`), *Lưu ảnh PNG*, giải phóng bitmap khi đóng. |
| **`RefundPaymentForm`** | Thẻ thông tin giao dịch, cảnh báo không tự hủy gói/hợp đồng, ô lý do (≤ 300), lưu qua `PaymentService.Refund`. |
| **`QrScanForm`** | Mở `VideoCapture`, timer 50 ms đọc khung hình → `BitmapConverter.ToBitmap` → `QrDecoder.TryDecode`; nhận mã thì đóng với `ScannedCode`; không có camera thì báo hướng dẫn và bật nút *Bật lại camera*. |
| **`ChangePasswordForm`** | 3 ô mật khẩu (hiện/ẩn), validate phía service, lỗi gắn đúng ô (`CurrentPassword`/`NewPassword`/`ConfirmPassword`), Enter lưu. |
| **`PtScheduleForm`** | Chọn hợp đồng cập nhật ngày/hạn/buổi trống, thay đổi ngày/giờ/thời lượng/phòng cập nhật xem trước, lưu (lỗi trùng phòng gắn vào ô Phòng). |
| **`UpgradePackageForm`** | Chọn gói nạp phí mặc định, xem trước thời hạn/phí, lưu. |
| Control tùy biến | `AppButton`, `InputBox`, `DateInput` + `CalendarPopup`, `AppComboBox` + `ComboPopup`, `AppCheckBox`, `LineChartControl` (hover tooltip), `BarChartControl`, `Toast`. |

## 6. Xử lý lỗi & ràng buộc

- **UI:** bắt `BusinessException` → `ShowError`/`Toast`; lỗi kết nối → thông điệp gợi ý kiểm tra SQL Server.
- **Business:** ném `BusinessException(message, field)` cho lỗi người dùng; không ném exception chung.
- **Data:** `SqlGuard` chuyển lỗi nghiệp vụ (51xxx, unique, trigger); lỗi hạ tầng giữ `SqlException`.
- **CSDL:** constraint + trigger + transaction là tuyến phòng thủ cuối.

## 7. Quyết định thiết kế đáng chú ý

- **Không ORM/EF:** đáp ứng yêu cầu ADO.NET, stored procedure, view, truy vấn tổng hợp; ánh xạ tường minh.
- **Không dùng Designer:** toàn bộ UI dựng bằng code + control tùy biến, đồng nhất theme tối.
- **Bảng `Payments` là nguồn doanh thu duy nhất:** tách "giá trị hợp đồng" (`Memberships.AmountPaid`, `PtContracts.Price`) khỏi "tiền thực thu" (`Payments.Amount`), hỗ trợ nâng cấp chỉ thu chênh lệch và báo cáo theo ngày thu tiền.
- **Lịch tập tách khỏi buổi tập:** `PtSchedules` (kế hoạch) và `PtSessions` (thực tế, `ScheduleId` nullable) — xếp lịch giữ chỗ buổi (`AvailableSessions`), hoàn thành lịch mới trừ buổi và tạo buổi thực tế.
- **`DateInput`/`AppComboBox` tự vẽ:** `DateTimePicker`/`ComboBox` native bị nền trắng/viền sáng trên Windows 10, phá vỡ theme tối.
- **Email mô phỏng mặc định:** demo không cần SMTP; cấu hình thật chỉ cần nhập Host/Port/tài khoản.
- **Phân quyền ở tầng nghiệp vụ, không chỉ ở UI:** mỗi thao tác ghi/xem báo cáo nhận `actorId`, `AccessControl.Demand` đối chiếu `Users.Role` trong CSDL theo ma trận `RolePermissions` (Admin toàn quyền; Staff chỉ nghiệp vụ quầy). UI chỉ ẩn/khóa nút để trải nghiệm rõ ràng; gọi vượt quyền vẫn bị chặn.
- **Xác thực mật khẩu trong tầng Business, không trong SQL:** hash PBKDF2 (salt ngẫu nhiên, 100.000 vòng, `FixedTimeEquals`) cần thư viện mã hóa của .NET; CSDL chỉ lưu hash và bộ đếm đăng nhập sai/khóa. Hash SHA-256 cũ vẫn được chấp nhận và tự nâng cấp sau lần đăng nhập thành công (không cần migration dữ liệu).
- **Khóa đăng nhập sai ở CSDL (`sp_User_RecordLoginFailure`):** tăng bộ đếm và đặt `LockoutUntil` trong một câu UPDATE nguyên tử, tránh đua khi nhiều cửa sổ đăng nhập cùng lúc.
- **Gửi email tự động bằng timer trong `MainForm` + cấu hình trong `appsettings.json`:** không cần dịch vụ nền; chống gửi trùng hai lớp (ngày chạy `LastRunDate` và log `EmailLogs` trong ngày).
- **Hoàn tiền là trạng thái của giao dịch, không xóa dòng:** giữ lịch sử đối soát; báo cáo lọc `Status = 'Completed'`; biên nhận in lại vẫn phản ánh trạng thái hoàn tiền.
- **Quét camera tách khỏi luồng nghiệp vụ:** `QrScanForm` chỉ trả chuỗi mã, `QrDecoder` thuần giải mã để unit test bằng ảnh QR; `CheckInPage` dùng chung `LookupMember` như đầu đọc HID.
- **Kiểm thử hai tầng:** xUnit (`tests/GymPro.Tests`, không cần CSDL) cho logic thuần; harness `tools/GymPro.Shots` cho luồng nghiệp vụ + UI thật với SQL Server.
- **Excel không phụ thuộc thư viện ngoài:** OpenXML tối giản đủ cho báo cáo nhiều sheet, công thức, định dạng; đã kiểm chứng bằng `openpyxl`.
- **QRCoder:** thư viện nhỏ gọn tạo QR từ `CardCode`; đầu đọc QR/barcode hoạt động như bàn phím.
