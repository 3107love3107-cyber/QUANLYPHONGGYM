# Cơ sở dữ liệu GymProDB (SQL Server)

Script nằm trong `Database/`, chạy theo thứ tự:

1. `00_CreateDatabase.sql` — tạo `GymProDB` nếu chưa có.
2. `01_Schema.sql` — sequence, 11 bảng, ràng buộc, chỉ mục, 2 trigger.
3. `02_Views.sql` — 11 view.
4. `03_StoredProcedures.sql` — 21 stored procedure.
5. `04_SeedData.sql` — dữ liệu mẫu (chỉ chạy khi `Users` rỗng; có transaction + `XACT_ABORT`).

## 1. Bảng & ràng buộc

### 1.1 `Users`
`UserId` PK; `Username` UNIQUE; **`PasswordHash NVARCHAR(200)`** (`CHECK LEN >= 64`) — mật khẩu mới lưu dạng **PBKDF2-HMAC-SHA256** `PBKDF2$100000$<saltBase64>$<hashBase64>`, hash SHA-256 hex cũ (seed) vẫn được chấp nhận và tự nâng cấp khi đăng nhập; `FullName`; `Role` (`Admin/Staff`); `IsActive`; `CreatedAt`; **`FailedLoginCount INT`** (mặc định 0); **`LockoutUntil DATETIME2(0) NULL`** (tạm khóa đến thời điểm); **`LastLoginAt DATETIME2(0) NULL`**.
Nâng cấp idempotent cho CSDL cũ: khối `IF COL_LENGTH(N'dbo.Users', N'FailedLoginCount') IS NULL` trong `01_Schema.sql` (bỏ CHECK cũ, đổi kiểu `PasswordHash`, thêm 3 cột, tạo lại CHECK).

### 1.2 `Members`
| Cột | Ghi chú |
|---|---|
| `MemberId` | PK identity |
| `MemberCode` | UNIQUE, mặc định `'MEM' + RIGHT('0000' + seq_MemberCode, 4)` |
| **`CardCode`** | UNIQUE, mặc định `'CARD' + RIGHT('000000' + seq_CardCode, 6)` — mã in trên QR của thẻ hội viên |
| `FullName`, `Gender`, `DateOfBirth` | `CHECK Gender IN (N'Nam', N'Nữ', N'Khác')`; `CHECK DateOfBirth` trong 1900–2100 |
| `Phone` | UNIQUE; `CHECK LIKE '0%' AND LEN BETWEEN 10 AND 11` |
| `Email`, `Address`, `EmergencyContact`, `Notes` | nullable |
| `JoinDate` | mặc định `CAST(GETDATE() AS date)` |
| `Status` | `CHECK IN ('Active','Locked','Inactive')` |
| `CreatedAt`, `UpdatedAt` | |

### 1.3 `MembershipPackages`
`PackageId` PK; `PackageCode` UNIQUE; `PackageName`; `DurationDays` (`CHECK 1..3650`); `Price DECIMAL(18,0)` (`CHECK >= 0`); `Description`; `IsActive`; `CreatedAt/UpdatedAt`.

### 1.4 `Memberships` (gói tập của hội viên)
`MembershipId` PK; `MemberId`, `PackageId` FK; `StartDate`, `EndDate` (`CHECK EndDate >= StartDate`); `AmountPaid >= 0` (giá trị gói tại thời điểm bán); `Status` (`Active` = chưa hủy, `Cancelled` = đã hủy/đã nâng cấp); `Notes`, `CreatedBy`, `CreatedAt`.
Chỉ mục: `IX_Memberships_Member_Dates (MemberId, StartDate, EndDate) INCLUDE (Status, PackageId, AmountPaid)`.

### 1.5 `Trainers`
`TrainerId` PK; `TrainerCode` UNIQUE (`PTxxxx`); `FullName`, `Gender`, `Phone` (UNIQUE, CHECK), `Email`, `Specialization`, `HireDate`, `Bio`; `Status` (`Active/OnLeave/Inactive`); `CreatedAt/UpdatedAt`.

### 1.6 `PtContracts` (hợp đồng PT)
`ContractId` PK; `ContractCode` UNIQUE (`PTCxxxx`); `MemberId`, `TrainerId` FK; `StartDate <= EndDate`; `TotalSessions` (`1..200`); `UsedSessions` (`0..TotalSessions`); `Price >= 0`; `Status` (`Active/Completed/Cancelled`); `Notes`, `CreatedBy`, `CreatedAt`.
Chỉ mục: `(TrainerId, Status)`, `(MemberId, Status)`.

### 1.7 `PtSchedules` (lịch tập với PT — **mới**)
| Cột | Ghi chú |
|---|---|
| `ScheduleId` | PK identity |
| `ScheduleCode` | UNIQUE, mặc định `'SCH' + RIGHT('0000' + seq_ScheduleCode, 4)` |
| `ContractId`, `MemberId`, `TrainerId` | FK → `PtContracts`, `Members`, `Trainers` |
| `ScheduleDate` | `DATE` |
| `StartTime`, `EndTime` | `TIME(0)`, `CHECK EndTime > StartTime` |
| `Room` | `NVARCHAR(50)` nullable |
| `Status` | `CHECK IN ('Scheduled','Completed','Cancelled')` |
| `Notes`, `CreatedBy`, `CreatedAt`, `UpdatedAt` | |

Chỉ mục: `(TrainerId, ScheduleDate, Status)`, `(MemberId, ScheduleDate, Status)`, `(ContractId, Status)`.

### 1.8 `PtSessions` (buổi tập thực tế)
`SessionId` PK; `ContractId` FK; **`ScheduleId` FK nullable → `PtSchedules`** (nếu hoàn thành từ lịch); `SessionDate DATETIME2(0)`; `DurationMinutes` (`CHECK 15..300`); `Notes`; `CreatedBy`; `CreatedAt`.
Chỉ mục: `(ContractId, SessionDate)`; **unique filtered index `UX_PtSessions_Schedule (ScheduleId) WHERE ScheduleId IS NOT NULL`** — mỗi lịch tập chỉ sinh tối đa 1 buổi thực tế.

### 1.9 `CheckIns` (điểm danh)
`CheckInId` PK; `MemberId`, `MembershipId` FK; `CheckInTime`; `CheckOutTime NULL`; `Note`; `CHECK (CheckOutTime IS NULL OR CheckOutTime >= CheckInTime)`.
- `IX_CheckIns_Time (CheckInTime) INCLUDE (MemberId, MembershipId, CheckOutTime)`.
- **`UX_CheckIns_OpenMember`**: unique filtered index trên `MemberId WHERE CheckOutTime IS NULL` — mỗi hội viên tối đa một lượt đang ở trong phòng.

### 1.10 `Payments` (thanh toán — **mới**)
| Cột | Ghi chú |
|---|---|
| `PaymentId` | PK identity |
| `PaymentCode` | UNIQUE, mặc định `'PAY' + RIGHT('000000' + seq_PaymentCode, 6)` |
| `MemberId` | FK → `Members` |
| `PaymentType` | `CHECK IN ('Membership','Renewal','Upgrade','PT')` |
| `ReferenceId` | `MembershipId` (với Membership/Renewal/Upgrade) hoặc `ContractId` (với PT) |
| `Amount` | `DECIMAL(18,0)`, `CHECK >= 0` |
| `PaymentMethod` | `CHECK IN ('Cash','BankTransfer','Card','EWallet')` |
| `PaidAt` | `DATETIME2(0)` mặc định `SYSDATETIME()` |
| `Notes`, `CreatedBy` | |
| **`Status`** | `NVARCHAR(20)` mặc định `'Completed'`, `CHECK IN ('Completed','Refunded')` |
| **`RefundedAt`** | `DATETIME2(0) NULL` — thời điểm hoàn tiền |
| **`RefundAmount`** | `DECIMAL(18,0) NULL` — số tiền hoàn (hiện hoàn toàn bộ = `Amount`) |
| **`RefundReason`** | `NVARCHAR(300) NULL` — lý do hoàn tiền |
| **`RefundedBy`** | `INT NULL` FK → `Users` — người thực hiện hoàn tiền |

Ràng buộc: `CK_Payments_Status`, `CK_Payments_Refund` (`Status <> 'Refunded' OR (RefundedAt IS NOT NULL AND RefundAmount IS NOT NULL AND 0 <= RefundAmount <= Amount)`).
Chỉ mục: `(PaidAt) INCLUDE (PaymentType, Amount, ReferenceId)`, `(MemberId, PaidAt)`, `(ReferenceId, PaymentType)`.
CSDL đã tạo trước khi bổ sung hoàn tiền được nâng cấp idempotent bằng khối `IF COL_LENGTH(N'dbo.Payments', N'Status') IS NULL` trong `01_Schema.sql`.

**Doanh thu chỉ tính giao dịch `Status = 'Completed'`**: `vw_MonthlyRevenue`, `vw_PackagePerformance`, `sp_Report_GetSummary`, `sp_Report_GetRevenueByPackage` đều lọc `Status = N'Completed'`; `vw_PaymentDetails` trả thêm `Status`, `RefundedAt`, `RefundAmount`, `RefundReason`, `RefundedByName`.

### 1.11 `EmailLogs` (lịch sử email nhắc hạn — **mới**)
`LogId` PK; `MemberId` FK; `MembershipId` FK nullable; `EmailTo`; `Subject`; `Status` (`Sent/Simulated/Failed`); `ErrorMessage`; `SentAt`; `CreatedBy`.
Chỉ mục: `(MembershipId, SentAt DESC)`, `(SentAt DESC)`.

### 1.12 Sequence (6)
`seq_MemberCode`, `seq_CardCode`, `seq_TrainerCode`, `seq_ContractCode`, `seq_ScheduleCode`, `seq_PaymentCode`.

### 1.13 Trigger (2)
- **`trg_Memberships_PreventOverlap`** (`AFTER INSERT, UPDATE` trên `Memberships`): nếu hai bản ghi `Status='Active'` cùng `MemberId` có `[StartDate, EndDate]` giao nhau → `ROLLBACK` + `THROW 51002`.
- **`trg_PtSchedules_PreventOverlap`** (`AFTER INSERT, UPDATE` trên `PtSchedules`): lịch `Status='Scheduled'` trùng ngày và giao khoảng `[StartTime, EndTime)` với lịch `Scheduled` khác cùng `TrainerId` → `THROW 51050`; cùng `MemberId` → `THROW 51051`; cùng `Room` (khác rỗng, so sau `LTRIM/RTRIM`) → `THROW 51055`.

## 2. View (11)

| View | Mục đích / điểm nhấn |
|---|---|
| `vw_MembershipDetails` | Gói của hội viên kèm `CardCode`, `PackageListPrice`, `EffectiveStatus` (`Active/Upcoming/Expired/Cancelled`), `DaysRemaining = DATEDIFF(DAY, CAST(GETDATE() AS date), EndDate)`, `TotalDays`. |
| `vw_MemberOverview` | Hồ sơ hội viên (kèm `CardCode`) + gói mới nhất (ưu tiên Active → Upcoming → Expired → Cancelled qua `OUTER APPLY … TOP 1`), `Age` chính xác, `TotalCheckIns`, `CheckInsToday`, `ActivePtContracts`. |
| `vw_AttendanceDetails` | Lượt điểm danh kèm tên hội viên, gói, giờ `CONVERT(VARCHAR(5), …, 108)`, `DurationMinutes = DATEDIFF(MINUTE, …)`, trạng thái tiếng Việt. |
| `vw_PtContractDetails` | Hợp đồng PT kèm `RemainingSessions = Total − Used`, **`ScheduledSessions`** (đếm `PtSchedules` Status='Scheduled'), **`AvailableSessions = Total − Used − Scheduled`**, `EffectiveStatus`, `ProgressPercent`. |
| **`vw_PtScheduleDetails`** | Lịch tập kèm mã hợp đồng, hội viên, HLV, `StartTimeText`/`EndTimeText`, `DurationMinutes`, `StartDateTime` (tính bằng `DATEADD` + `DATEDIFF`), `IsPast` so với `SYSDATETIME()`. |
| `vw_TrainerWorkload` | `GROUP BY` HLV; `COUNT(DISTINCT CASE WHEN Status='Active' THEN ContractId END)`; buổi & phút trong tháng bằng `DATEFROMPARTS` + `DATEADD(MONTH, 1, …)`. |
| **`vw_PaymentDetails`** | Giao dịch thanh toán kèm hội viên, loại, mô tả (tên gói hoặc mã HĐ + HLV), phương thức, người tạo. |
| `vw_MonthlyRevenue` | **Nguồn `Payments`**: `DATEFROMPARTS(YEAR(PaidAt), MONTH(PaidAt), 1)`; `GROUP BY` tháng; `TotalRevenue`, `MembershipRevenue` (Membership/Renewal/Upgrade), `PtRevenue` (PT), `TransactionCount`. |
| `vw_PackagePerformance` | `GROUP BY` gói; `COUNT(DISTINCT MembershipId)` cho lượt bán/đang tập; doanh thu `SUM(Payments.Amount)` của các payment gói. |
| **`vw_RenewalRateByMonth`** | Tỷ lệ tái đăng ký theo tháng (xem công thức mục 4). |
| `vw_DailyAttendance` | `GROUP BY CAST(CheckInTime AS date)`: lượt, hội viên duy nhất, thời lượng trung bình. |

## 3. Stored procedure (21)

Mã lỗi nghiệp vụ `51xxx` được `SqlGuard` chuyển thành `BusinessException`.

| Procedure | Tham số chính | Quy tắc & mã lỗi |
|---|---|---|
| **`sp_User_GetAuthByUsername`** | `@Username` | Bản ghi xác thực: thông tin tài khoản + `PasswordHash` + `FailedLoginCount` + `LockoutUntil` + `LastLoginAt` (kể cả tài khoản bị khóa — `AuthService` tự kiểm tra). `sp_AuthenticateUser` cũ đã được thay thế/bỏ. |
| **`sp_User_GetAuthById`** | `@UserId` | Như trên theo `UserId` — dùng khi đổi mật khẩu để xác thực mật khẩu hiện tại trong ứng dụng. |
| **`sp_User_GetById`** | `@UserId` | Trả thông tin tài khoản (kể cả `Role`, `IsActive`) — dùng cho `AccessControl.Demand` kiểm tra quyền theo vai trò. |
| **`sp_User_RecordLoginFailure`** | `@UserId`, `@MaxAttempts` (5), `@LockoutMinutes` (15) | Tăng `FailedLoginCount`; khi đạt `@MaxAttempts` thì `LockoutUntil = SYSDATETIME() + @LockoutMinutes`; trả về `FailedLoginCount`, `LockoutUntil`. |
| **`sp_User_RecordLoginSuccess`** | `@UserId`, `@NewHash?` | Đặt lại `FailedLoginCount = 0`, `LockoutUntil = NULL`, ghi `LastLoginAt`, và nếu có `@NewHash` thì nâng cấp hash (SHA-256 cũ → PBKDF2). |
| **`sp_User_ChangePassword`** | `@UserId`, `@NewHash` | 51070 tài khoản không tồn tại/bị khóa. Cập nhật `PasswordHash` (AuthService đã xác thực mật khẩu hiện tại bằng `PasswordHasher.Verify` trước khi gọi). |
| `sp_Membership_Register` | `@MemberId`, `@PackageId`, `@StartDate?`, `@AmountPaid?`, `@PaymentMethod?`, `@Notes?`, `@CreatedBy?`, `@NewMembershipId OUTPUT`, `@PaymentId OUTPUT` | 51017 phương thức thanh toán sai; 51010/51013 hội viên; 51011 gói; 51012 trùng thời gian; 51014 tiền âm. `EndDate = DATEADD(DAY, DurationDays − 1, StartDate)`. Transaction: INSERT `Memberships` + INSERT `Payments` (loại `Renewal` nếu hội viên đã từng có gói, ngược lại `Membership`). |
| **`sp_Membership_Upgrade`** | `@MembershipId`, `@NewPackageId`, `@AmountPaid?`, `@PaymentMethod?`, `@Notes?`, `@CreatedBy?`, `@NewMembershipId OUTPUT`, `@PaymentId OUTPUT` | 51060 không tìm thấy; 51061 gói cũ không đang hiệu lực; 51013 hội viên bị khóa/nghỉ; 51062 gói mới không tồn tại/ngừng bán; 51063 không phải nâng cấp (giá và thời hạn đều không cao hơn); 51064 còn gói khác `Active` có `EndDate >= hôm nay`; 51065 phí âm. Hủy gói cũ, tạo gói mới từ hôm nay (`AmountPaid = giá niêm yết`), ghi payment `Upgrade` = phí chênh lệch. |
| `sp_Membership_Cancel` | `@MembershipId` | 51015 không tìm thấy; 51016 đã hủy. |
| `sp_Member_CheckIn` | `@MemberId`, `@Note?`, `@CreatedBy?`, `@CheckInId OUTPUT` | 51020 hội viên không tồn tại/khóa; 51021 không có gói hiệu lực (phân biệt gói chưa bắt đầu); 51022 đang có lượt chưa check-out (kể cả khi đụng unique index). |
| `sp_Member_CheckOut` | `@CheckInId` | 51023 không tìm thấy; 51024 đã check-out. |
| `sp_PtContract_Create` | `@MemberId`, `@TrainerId`, `@StartDate?`, `@EndDate?`, `@TotalSessions`, `@Price`, `@PaymentMethod?`, `@Notes?`, `@CreatedBy?`, `@ContractId OUTPUT`, `@PaymentId OUTPUT` | 51017 phương thức; 51030 hội viên; 51034 HLV; 51035 ngày; 51036 số buổi; 51037 giá. Transaction: INSERT `PtContracts` + `Payments` loại `PT`. |
| `sp_PtSession_Complete` | `@ContractId`, `@SessionDate?`, `@DurationMinutes`, `@Notes?`, `@CreatedBy?`, `@SessionId OUTPUT` | Khóa hợp đồng `UPDLOCK, HOLDLOCK`; 51038 không tồn tại; 51031 không Active/hết buổi; **51042 các buổi còn lại đã được xếp lịch**; 51032 quá hạn; 51033 trước ngày bắt đầu; 51039 tương lai; 51040 thời lượng. INSERT `PtSessions (ScheduleId = NULL)` + tăng `UsedSessions`, tự `Completed`. |
| **`sp_PtSchedule_Create`** | `@ContractId`, `@ScheduleDate?`, `@StartTime`, `@DurationMinutes`, `@Room?`, `@Notes?`, `@CreatedBy?`, `@ScheduleId OUTPUT` | 51054 thời lượng/khung giờ vượt ngày; 51049 thời gian quá khứ hoặc ngoài thời hạn hợp đồng; 51038/51047 hợp đồng; 51053 hội viên khóa/nghỉ; 51052 HLV không sẵn sàng; **51048 hết buổi trống** (`Used + Scheduled >= Total`); 51050 trùng lịch HLV; 51051 trùng lịch hội viên; **51055 trùng phòng tập** cùng ngày & giao khung giờ (tên phòng được `LTRIM/RTRIM`, rỗng coi như không xếp phòng). |
| **`sp_PtSchedule_Complete`** | `@ScheduleId`, `@Notes?`, `@CreatedBy?`, `@SessionId OUTPUT` | 51044 không tồn tại; 51045 không ở `Scheduled`; **51046 chưa đến giờ** (cho phép trước 15 phút); 51047/51031/51032/51033 hợp đồng; INSERT `PtSessions (ScheduleId)` + tăng `UsedSessions` + tự `Completed` + cập nhật lịch `Completed`. |
| **`sp_PtSchedule_Cancel`** | `@ScheduleId` | 51044 không tồn tại; 51045 không ở `Scheduled`; chuyển `Cancelled` (giải phóng buổi trống & khung giờ). |
| `sp_PtContract_Cancel` | `@ContractId` | 51038 không tồn tại; 51041 không ở `Active`. Transaction: chuyển hợp đồng `Cancelled` và **tự hủy toàn bộ lịch `Scheduled`** của hợp đồng để giải phóng khung giờ HLV. |
| **`sp_Payment_Refund`** | `@PaymentId`, `@Reason?`, `@RefundedBy?` | 51080 không tồn tại; 51081 đã hoàn tiền (hoặc `@@ROWCOUNT = 0` khi cập nhật). Transaction + `UPDLOCK/HOLDLOCK`: `Status = 'Refunded'`, `RefundedAt = SYSDATETIME()`, `RefundAmount = Amount`, `RefundReason` (trim, NULL nếu rỗng), `RefundedBy`. Không tự hủy gói/hợp đồng liên quan. |
| `sp_Report_GetSummary` | `@FromDate`, `@ToDate` | Doanh thu gói/PT từ `Payments` (`Status = 'Completed'`); hội viên mới; lượt điểm danh; buổi PT; thời lượng trung bình; `CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0))` bao trọn ngày kết thúc. |
| `sp_Report_GetRevenueByPackage` | `@FromDate`, `@ToDate` | `Payments` (`Status = 'Completed'`) + `Memberships` + `MembershipPackages`; `GROUP BY` gói; `COUNT(DISTINCT MembershipId)`, `SUM(pay.Amount)`; sắp theo doanh thu giảm dần. |
| `sp_Report_GetTopTrainers` | `@FromDate`, `@ToDate`, `@Top` | `LEFT JOIN` HLV – hợp đồng – buổi tập trong kỳ, `GROUP BY`, `ORDER BY Sessions DESC, Minutes DESC`. |

## 4. Công thức tỷ lệ tái đăng ký (`vw_RenewalRateByMonth`)

- Với mỗi gói không bị hủy (`Status <> 'Cancelled'`), xét **tháng đến hạn** = tháng của `EndDate`.
- Một hội viên được coi là **tái đăng ký** trong tháng đó nếu tồn tại gói khác không bị hủy của cùng hội viên có `StartDate` **sau `StartDate` của gói cũ** và nằm trong khoảng **±30 ngày quanh `EndDate` cũ**: `DATEADD(DAY, -30, EndDate) <= StartDate <= DATEADD(DAY, 30, EndDate)`. Nhờ vậy gói nối tiếp (`EndDate + 1`) và cả **gia hạn sớm** (gói mới bắt đầu trước khi gói cũ kết thúc nhưng sau ngày bắt đầu của gói cũ) đều được tính; gói mới bắt đầu quá 30 ngày sau khi hết hạn không được tính.
- `DueMembers` = số hội viên distinct có gói kết thúc trong tháng; `RenewedMembers` = số hội viên trong đó có tái đăng ký; `LostMembers = Due − Renewed`; `RenewalRate = Renewed * 100.0 / Due`.
- Lưu ý: tháng hiện tại có thể còn hội viên chưa đến hạn gia hạn trong 30 ngày tới nên tỷ lệ tháng hiện tại là tạm tính.

```sql
-- Trích vw_RenewalRateByMonth
WITH Expired AS (
    SELECT ms.MemberId, DATEFROMPARTS(YEAR(ms.EndDate), MONTH(ms.EndDate), 1) AS DueMonth,
           CASE WHEN EXISTS (
               SELECT 1 FROM dbo.Memberships n
               WHERE n.MemberId = ms.MemberId AND n.MembershipId <> ms.MembershipId
                 AND n.Status <> N'Cancelled'
                 AND n.StartDate > ms.StartDate
                 AND n.StartDate >= DATEADD(DAY, -30, ms.EndDate)
                 AND n.StartDate <= DATEADD(DAY, 30, ms.EndDate)
           ) THEN 1 ELSE 0 END AS IsRenewed
    FROM dbo.Memberships ms WHERE ms.Status <> N'Cancelled'
),
PerMember AS (
    SELECT DueMonth, MemberId, MAX(IsRenewed) AS Renewed
    FROM Expired GROUP BY DueMonth, MemberId
)
SELECT DueMonth AS RenewalMonth, COUNT(*) AS DueMembers, SUM(Renewed) AS RenewedMembers,
       COUNT(*) - SUM(Renewed) AS LostMembers,
       CAST(SUM(Renewed) * 100.0 / NULLIF(COUNT(*), 0) AS DECIMAL(5,1)) AS RenewalRate
FROM PerMember GROUP BY DueMonth;
```

## 5. Truy vấn tổng hợp & hàm ngày giờ tiêu biểu

```sql
-- Doanh thu theo tháng từ Payments (vw_MonthlyRevenue)
WITH RevenueSource AS (
    SELECT DATEFROMPARTS(YEAR(pay.PaidAt), MONTH(pay.PaidAt), 1) AS RevenueMonth,
           pay.Amount,
           CASE WHEN pay.PaymentType = N'PT' THEN N'PT' ELSE N'Membership' END AS SourceType
    FROM dbo.Payments pay
)
SELECT RevenueMonth, SUM(Amount) AS TotalRevenue,
       SUM(CASE WHEN SourceType = N'Membership' THEN Amount ELSE 0 END) AS MembershipRevenue,
       SUM(CASE WHEN SourceType = N'PT' THEN Amount ELSE 0 END) AS PtRevenue,
       COUNT(*) AS TransactionCount
FROM RevenueSource GROUP BY RevenueMonth;

-- Khung giờ điểm danh (ReportRepository)
SELECT DATEPART(HOUR, CheckInTime) AS HourNo, COUNT(*) AS CheckInCount
FROM dbo.CheckIns
WHERE CheckInTime >= CAST(@FromDate AS DATETIME2(0))
  AND CheckInTime <  CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0))
GROUP BY DATEPART(HOUR, CheckInTime) ORDER BY HourNo;

-- Buổi trống của hợp đồng PT (vw_PtContractDetails)
TotalSessions - UsedSessions - (SELECT COUNT(*) FROM dbo.PtSchedules sc
                                WHERE sc.ContractId = pc.ContractId AND sc.Status = N'Scheduled') AS AvailableSessions
```

## 6. Dữ liệu mẫu

- **Users:** `admin`, `letan` (`123456`, seed dùng hash SHA-256 để minh họa tương thích ngược; lần đăng nhập đầu tiên tự nâng cấp sang PBKDF2).
- **5 gói:** GYM01 Tháng 600.000đ; GYM03 Quý 1.600.000đ; GYM06 Nửa năm 2.900.000đ; GYM12 Năm 5.200.000đ; VIP12 VIP 1 năm 8.900.000đ.
- **6 HLV:** 5 Active, 1 OnLeave (Đặng Thảo Vy).
- **28 hội viên** (`MEM0001…MEM0028`, `CARD000001…CARD000028`): 26 Active, 1 Locked, 1 Inactive; 24 người có gói đang hiệu lực (6 người hết hạn trong 1–6 ngày), 2 gói sắp bắt đầu, 2 gói đã hết hạn.
- **54 giao dịch gói** (gồm lịch sử xa để tạo doanh thu 6 tháng và tỷ lệ tái đăng ký đa dạng), **64 giao dịch thanh toán** (54 gói + 10 hợp đồng PT không hủy).
- **205 lượt điểm danh** trong 45 ngày gần nhất (3 lượt đang mở).
- **11 hợp đồng PT** (6 Active, 3 Completed, 1 Cancelled; 1 Active đã quá hạn hiệu lực), **68 buổi tập**.
- **9 lịch tập PT:** 8 `Scheduled` (7 lịch tương lai + 1 lịch quá giờ ngày hôm qua `SCH0007` để demo hoàn thành) + 1 `Cancelled`; tổng số buổi đã xếp không vượt buổi trống của hợp đồng.
- **2 log email mô phỏng** cho 2 hội viên hết hạn sớm nhất.
- Ngày tháng sinh động theo `GETDATE()` tại thời điểm chạy seed.

## 7. Kiểm tra nhanh sau khi tạo CSDL

```sql
USE GymProDB;
SELECT COUNT(*) AS Members, (SELECT COUNT(*) FROM dbo.Payments) AS Payments,
       (SELECT COUNT(*) FROM dbo.PtSchedules) AS Schedules FROM dbo.Members;
SELECT TOP 6 RenewalMonth, DueMembers, RenewedMembers, RenewalRate
FROM dbo.vw_RenewalRateByMonth ORDER BY RenewalMonth DESC;
SELECT TOP 5 MemberCode, CardCode, FullName, MembershipStatus, DaysRemaining
FROM dbo.vw_MemberOverview WHERE MembershipStatus = N'Active' ORDER BY DaysRemaining;
```
