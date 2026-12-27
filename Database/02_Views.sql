/* ============================================================
   GymPro - Views: trạng thái gói, điểm danh, PT, lịch tập,
   thanh toán, doanh thu, tỷ lệ tái đăng ký
   ============================================================ */
USE [GymProDB];
GO

/* ---------- 1. Trạng thái hiệu lực của từng gói tập ---------- */
CREATE OR ALTER VIEW dbo.vw_MembershipDetails
AS
SELECT
    ms.MembershipId,
    ms.MemberId,
    m.MemberCode,
    m.CardCode,
    m.FullName       AS MemberName,
    m.Phone          AS MemberPhone,
    ms.PackageId,
    p.PackageCode,
    p.PackageName,
    p.DurationDays,
    p.Price          AS PackageListPrice,
    ms.StartDate,
    ms.EndDate,
    ms.AmountPaid,
    ms.Status        AS StoredStatus,
    ms.Notes,
    ms.CreatedBy,
    ms.CreatedAt,
    CASE
        WHEN ms.Status = N'Cancelled' THEN N'Cancelled'
        WHEN CAST(GETDATE() AS date) < ms.StartDate THEN N'Upcoming'
        WHEN CAST(GETDATE() AS date) > ms.EndDate THEN N'Expired'
        ELSE N'Active'
    END AS EffectiveStatus,
    DATEDIFF(DAY, CAST(GETDATE() AS date), ms.EndDate) AS DaysRemaining,
    DATEDIFF(DAY, ms.StartDate, ms.EndDate) + 1 AS TotalDays
FROM dbo.Memberships ms
JOIN dbo.Members m ON m.MemberId = ms.MemberId
JOIN dbo.MembershipPackages p ON p.PackageId = ms.PackageId;
GO

/* ---------- 2. Tổng quan hội viên kèm gói tập mới nhất ---------- */
CREATE OR ALTER VIEW dbo.vw_MemberOverview
AS
SELECT
    m.MemberId,
    m.MemberCode,
    m.CardCode,
    m.FullName,
    m.Gender,
    m.DateOfBirth,
    DATEDIFF(YEAR, m.DateOfBirth, CAST(GETDATE() AS date))
        - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.DateOfBirth, CAST(GETDATE() AS date)), m.DateOfBirth) > CAST(GETDATE() AS date)
               THEN 1 ELSE 0 END AS Age,
    m.Phone,
    m.Email,
    m.Address,
    m.JoinDate,
    m.Status         AS MemberStatus,
    m.EmergencyContact,
    m.Notes,
    m.CreatedAt,
    latest.MembershipId,
    latest.PackageId,
    latest.PackageName,
    latest.StartDate  AS MembershipStartDate,
    latest.EndDate    AS MembershipEndDate,
    latest.EffectiveStatus AS MembershipStatus,
    latest.DaysRemaining,
    latest.TotalDays,
    latest.AmountPaid AS LastAmountPaid,
    (SELECT COUNT(*) FROM dbo.CheckIns c WHERE c.MemberId = m.MemberId) AS TotalCheckIns,
    (SELECT COUNT(*) FROM dbo.CheckIns c
      WHERE c.MemberId = m.MemberId AND CAST(c.CheckInTime AS date) = CAST(GETDATE() AS date)) AS CheckInsToday,
    (SELECT COUNT(*) FROM dbo.PtContracts pc WHERE pc.MemberId = m.MemberId AND pc.Status = N'Active') AS ActivePtContracts
FROM dbo.Members m
OUTER APPLY
(
    SELECT TOP (1)
        d.MembershipId, d.PackageId, d.PackageName, d.StartDate, d.EndDate,
        d.EffectiveStatus, d.DaysRemaining, d.TotalDays, d.AmountPaid
    FROM dbo.vw_MembershipDetails d
    WHERE d.MemberId = m.MemberId
    ORDER BY CASE d.EffectiveStatus
                 WHEN N'Active' THEN 0
                 WHEN N'Upcoming' THEN 1
                 WHEN N'Expired' THEN 2
                 ELSE 3
             END,
             d.EndDate DESC,
             d.MembershipId DESC
) latest;
GO

/* ---------- 3. Chi tiết lượt điểm danh ---------- */
CREATE OR ALTER VIEW dbo.vw_AttendanceDetails
AS
SELECT
    c.CheckInId,
    c.MemberId,
    m.MemberCode,
    m.FullName AS MemberName,
    m.Phone    AS MemberPhone,
    c.MembershipId,
    p.PackageName,
    c.CheckInTime,
    c.CheckOutTime,
    CAST(c.CheckInTime AS date) AS AttendanceDate,
    CONVERT(VARCHAR(5), c.CheckInTime, 108) AS CheckInTimeText,
    CASE WHEN c.CheckOutTime IS NOT NULL THEN CONVERT(VARCHAR(5), c.CheckOutTime, 108) END AS CheckOutTimeText,
    CASE WHEN c.CheckOutTime IS NOT NULL THEN DATEDIFF(MINUTE, c.CheckInTime, c.CheckOutTime) END AS DurationMinutes,
    CASE WHEN c.CheckOutTime IS NULL THEN N'Đang trong phòng' ELSE N'Đã ra' END AS AttendanceStatus,
    c.Note
FROM dbo.CheckIns c
JOIN dbo.Members m ON m.MemberId = c.MemberId
JOIN dbo.Memberships ms ON ms.MembershipId = c.MembershipId
JOIN dbo.MembershipPackages p ON p.PackageId = ms.PackageId;
GO

/* ---------- 4. Chi tiết hợp đồng PT (kèm số buổi đã xếp lịch) ---------- */
CREATE OR ALTER VIEW dbo.vw_PtContractDetails
AS
WITH Base AS
(
    SELECT
        pc.*,
        (SELECT COUNT(*) FROM dbo.PtSchedules sc
          WHERE sc.ContractId = pc.ContractId AND sc.Status = N'Scheduled') AS ScheduledSessions
    FROM dbo.PtContracts pc
)
SELECT
    pc.ContractId,
    pc.ContractCode,
    pc.MemberId,
    m.MemberCode,
    m.FullName AS MemberName,
    m.Phone    AS MemberPhone,
    pc.TrainerId,
    t.TrainerCode,
    t.FullName AS TrainerName,
    t.Specialization,
    pc.StartDate,
    pc.EndDate,
    pc.TotalSessions,
    pc.UsedSessions,
    pc.TotalSessions - pc.UsedSessions AS RemainingSessions,
    pc.ScheduledSessions,
    pc.TotalSessions - pc.UsedSessions - pc.ScheduledSessions AS AvailableSessions,
    pc.Price,
    pc.Status AS StoredStatus,
    pc.Notes,
    pc.CreatedAt,
    CASE
        WHEN pc.Status <> N'Active' THEN pc.Status
        WHEN CAST(GETDATE() AS date) > pc.EndDate THEN N'Expired'
        ELSE N'Active'
    END AS EffectiveStatus,
    DATEDIFF(DAY, CAST(GETDATE() AS date), pc.EndDate) AS DaysRemaining,
    CAST(CASE WHEN pc.TotalSessions = 0 THEN 0
              ELSE pc.UsedSessions * 100.0 / pc.TotalSessions END AS DECIMAL(5,1)) AS ProgressPercent
FROM Base pc
JOIN dbo.Members m ON m.MemberId = pc.MemberId
JOIN dbo.Trainers t ON t.TrainerId = pc.TrainerId;
GO

/* ---------- 5. Chi tiết lịch tập PT ---------- */
CREATE OR ALTER VIEW dbo.vw_PtScheduleDetails
AS
SELECT
    sc.ScheduleId,
    sc.ScheduleCode,
    sc.ContractId,
    pc.ContractCode,
    sc.MemberId,
    m.MemberCode,
    m.FullName AS MemberName,
    m.Phone    AS MemberPhone,
    sc.TrainerId,
    t.TrainerCode,
    t.FullName AS TrainerName,
    t.Specialization,
    sc.ScheduleDate,
    sc.StartTime,
    sc.EndTime,
    CONVERT(VARCHAR(5), sc.StartTime, 108) AS StartTimeText,
    CONVERT(VARCHAR(5), sc.EndTime, 108)   AS EndTimeText,
    DATEDIFF(MINUTE, sc.StartTime, sc.EndTime) AS DurationMinutes,
    sd.StartDateTime,
    CASE WHEN sd.StartDateTime < SYSDATETIME() THEN 1 ELSE 0 END AS IsPast,
    sc.Room,
    sc.Status,
    sc.Notes,
    sc.CreatedAt
FROM dbo.PtSchedules sc
JOIN dbo.PtContracts pc ON pc.ContractId = sc.ContractId
JOIN dbo.Members m ON m.MemberId = sc.MemberId
JOIN dbo.Trainers t ON t.TrainerId = sc.TrainerId
CROSS APPLY
(
    SELECT DATEADD(MINUTE, DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), sc.StartTime), CAST(sc.ScheduleDate AS DATETIME2(0))) AS StartDateTime
) sd;
GO

/* ---------- 6. Khối lượng công việc của huấn luyện viên ---------- */
CREATE OR ALTER VIEW dbo.vw_TrainerWorkload
AS
SELECT
    t.TrainerId,
    t.TrainerCode,
    t.FullName,
    t.Gender,
    t.Phone,
    t.Email,
    t.Specialization,
    t.HireDate,
    t.Bio,
    t.Status,
    COUNT(DISTINCT CASE WHEN pc.Status = N'Active' THEN pc.ContractId END) AS ActiveContracts,
    COUNT(DISTINCT pc.ContractId) AS TotalContracts,
    COUNT(s.SessionId) AS TotalSessionsDone,
    ISNULL(SUM(CASE
        WHEN s.SessionDate >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
         AND s.SessionDate <  DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
        THEN 1 ELSE 0 END), 0) AS SessionsThisMonth,
    ISNULL(SUM(CASE
        WHEN s.SessionDate >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
         AND s.SessionDate <  DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
        THEN s.DurationMinutes ELSE 0 END), 0) AS MinutesThisMonth
FROM dbo.Trainers t
LEFT JOIN dbo.PtContracts pc ON pc.TrainerId = t.TrainerId
LEFT JOIN dbo.PtSessions s ON s.ContractId = pc.ContractId
GROUP BY t.TrainerId, t.TrainerCode, t.FullName, t.Gender, t.Phone, t.Email,
         t.Specialization, t.HireDate, t.Bio, t.Status;
GO

/* ---------- 7. Chi tiết giao dịch thanh toán ---------- */
CREATE OR ALTER VIEW dbo.vw_PaymentDetails
AS
SELECT
    pay.PaymentId,
    pay.PaymentCode,
    pay.MemberId,
    m.MemberCode,
    m.FullName AS MemberName,
    pay.PaymentType,
    pay.ReferenceId,
    CASE
        WHEN pay.PaymentType = N'PT' THEN N'Hợp đồng ' + ISNULL(pc.ContractCode, N'') + N' - HLV ' + ISNULL(t.FullName, N'')
        WHEN ms.MembershipId IS NOT NULL THEN N'Gói ' + ISNULL(p.PackageName, N'')
        ELSE N'Thanh toán'
    END AS Description,
    pay.Amount,
    pay.PaymentMethod,
    pay.PaidAt,
    pay.Notes,
    ISNULL(u.FullName, N'Hệ thống') AS CreatedByName,
    pay.Status,
    pay.RefundedAt,
    pay.RefundAmount,
    pay.RefundReason,
    ISNULL(ru.FullName, N'') AS RefundedByName
FROM dbo.Payments pay
JOIN dbo.Members m ON m.MemberId = pay.MemberId
LEFT JOIN dbo.Memberships ms ON pay.PaymentType <> N'PT' AND ms.MembershipId = pay.ReferenceId
LEFT JOIN dbo.MembershipPackages p ON p.PackageId = ms.PackageId
LEFT JOIN dbo.PtContracts pc ON pay.PaymentType = N'PT' AND pc.ContractId = pay.ReferenceId
LEFT JOIN dbo.Trainers t ON t.TrainerId = pc.TrainerId
LEFT JOIN dbo.Users u ON u.UserId = pay.CreatedBy
LEFT JOIN dbo.Users ru ON ru.UserId = pay.RefundedBy;
GO

/* ---------- 8. Doanh thu theo tháng (từ bảng Payments) ---------- */
CREATE OR ALTER VIEW dbo.vw_MonthlyRevenue
AS
WITH RevenueSource AS
(
    SELECT
        DATEFROMPARTS(YEAR(pay.PaidAt), MONTH(pay.PaidAt), 1) AS RevenueMonth,
        pay.Amount AS Amount,
        CASE WHEN pay.PaymentType = N'PT' THEN N'PT' ELSE N'Membership' END AS SourceType
    FROM dbo.Payments pay
    WHERE pay.Status = N'Completed'
)
SELECT
    RevenueMonth,
    YEAR(RevenueMonth)  AS RevenueYear,
    MONTH(RevenueMonth) AS RevenueMonthNo,
    SUM(Amount) AS TotalRevenue,
    SUM(CASE WHEN SourceType = N'Membership' THEN Amount ELSE 0 END) AS MembershipRevenue,
    SUM(CASE WHEN SourceType = N'PT' THEN Amount ELSE 0 END) AS PtRevenue,
    COUNT(*) AS TransactionCount
FROM RevenueSource
GROUP BY RevenueMonth;
GO

/* ---------- 9. Hiệu quả kinh doanh của từng gói tập ---------- */
CREATE OR ALTER VIEW dbo.vw_PackagePerformance
AS
SELECT
    p.PackageId,
    p.PackageCode,
    p.PackageName,
    p.DurationDays,
    p.Price,
    p.Description,
    p.IsActive,
    COUNT(DISTINCT ms.MembershipId) AS TotalSold,
    COUNT(DISTINCT CASE WHEN ms.Status <> N'Cancelled' THEN ms.MembershipId END) AS ValidSold,
    ISNULL(SUM(pay.Amount), 0) AS TotalRevenue,
    COUNT(DISTINCT CASE WHEN ms.Status = N'Active'
                          AND CAST(GETDATE() AS date) BETWEEN ms.StartDate AND ms.EndDate
                         THEN ms.MembershipId END) AS ActiveSubscribers
FROM dbo.MembershipPackages p
LEFT JOIN dbo.Memberships ms ON ms.PackageId = p.PackageId
LEFT JOIN dbo.Payments pay ON pay.ReferenceId = ms.MembershipId
                          AND pay.PaymentType IN (N'Membership', N'Renewal', N'Upgrade')
                          AND pay.Status = N'Completed'
GROUP BY p.PackageId, p.PackageCode, p.PackageName, p.DurationDays, p.Price, p.Description, p.IsActive;
GO

/* ---------- 10. Tỷ lệ hội viên tái đăng ký theo tháng ---------- */
CREATE OR ALTER VIEW dbo.vw_RenewalRateByMonth
AS
WITH Expired AS
(
    SELECT
        ms.MemberId,
        DATEFROMPARTS(YEAR(ms.EndDate), MONTH(ms.EndDate), 1) AS DueMonth,
        CASE WHEN EXISTS
        (
            SELECT 1
            FROM dbo.Memberships n
            WHERE n.MemberId = ms.MemberId
              AND n.MembershipId <> ms.MembershipId
              AND n.Status <> N'Cancelled'
              AND n.StartDate > ms.StartDate
              AND n.StartDate >= DATEADD(DAY, -30, ms.EndDate)
              AND n.StartDate <= DATEADD(DAY, 30, ms.EndDate)
        ) THEN 1 ELSE 0 END AS IsRenewed
    FROM dbo.Memberships ms
    WHERE ms.Status <> N'Cancelled'
),
PerMember AS
(
    SELECT DueMonth, MemberId, MAX(IsRenewed) AS Renewed
    FROM Expired
    GROUP BY DueMonth, MemberId
)
SELECT
    DueMonth AS RenewalMonth,
    YEAR(DueMonth)  AS RenewalYear,
    MONTH(DueMonth) AS RenewalMonthNo,
    COUNT(*) AS DueMembers,
    SUM(Renewed) AS RenewedMembers,
    COUNT(*) - SUM(Renewed) AS LostMembers,
    CAST(SUM(Renewed) * 100.0 / NULLIF(COUNT(*), 0) AS DECIMAL(5,1)) AS RenewalRate
FROM PerMember
GROUP BY DueMonth;
GO

/* ---------- 11. Thống kê điểm danh theo ngày ---------- */
CREATE OR ALTER VIEW dbo.vw_DailyAttendance
AS
SELECT
    CAST(CheckInTime AS date) AS AttendanceDate,
    COUNT(*) AS TotalCheckIns,
    COUNT(DISTINCT MemberId) AS UniqueMembers,
    CAST(AVG(CAST(DATEDIFF(MINUTE, CheckInTime, ISNULL(CheckOutTime, SYSDATETIME())) AS DECIMAL(10,1))) AS DECIMAL(10,1)) AS AvgDurationMinutes
FROM dbo.CheckIns
GROUP BY CAST(CheckInTime AS date);
GO
