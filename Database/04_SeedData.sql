/* ============================================================
   GymPro - Dữ liệu mẫu (chạy 1 lần, ngày động theo GETDATE())
   Tài khoản demo: admin / 123456  (Quản trị)
                   letan / 123456  (Lễ tân)
   ============================================================ */
USE [GymProDB];
GO

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Users)
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    DECLARE @Today DATE = CAST(GETDATE() AS date);
    DECLARE @Now   DATETIME2(0) = SYSDATETIME();
    DECLARE @PwdHash CHAR(64) = LOWER(CONVERT(CHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(64), '123456')), 2));

    /* ---------- Người dùng ---------- */
    INSERT INTO dbo.Users (Username, PasswordHash, FullName, Role)
    VALUES
        ('admin', @PwdHash, N'Nguyễn Quốc Bảo', N'Admin'),
        ('letan', @PwdHash, N'Trần Ngọc Lan',   N'Staff');

    /* ---------- Gói tập ---------- */
    INSERT INTO dbo.MembershipPackages (PackageCode, PackageName, DurationDays, Price, Description)
    VALUES
        ('GYM01', N'Gói Tháng',      30,  600000,  N'Không giới hạn giờ tập, sử dụng toàn bộ khu vực gym và phòng thay đồ.'),
        ('GYM03', N'Gói Quý',        90,  1600000, N'Tập luyện 3 tháng, tiết kiệm 11% so với gói tháng, tặng 1 buổi đo InBody.'),
        ('GYM06', N'Gói Nửa Năm',    180, 2900000, N'Tập luyện 6 tháng, tặng 2 buổi đánh giá thể trạng cùng HLV.'),
        ('GYM12', N'Gói Năm',        365, 5200000, N'Đồng hành cả năm, miễn phí khóa Group X và 2 buổi PT trải nghiệm.'),
        ('VIP12', N'Gói VIP 1 năm',  365, 8900000, N'Đặc quyền phòng tập VIP, tủ đồ riêng, nước uống miễn phí và 4 buổi PT.');

    /* ---------- Huấn luyện viên ---------- */
    INSERT INTO dbo.Trainers (FullName, Gender, Phone, Email, Specialization, HireDate, Bio, Status)
    VALUES
        (N'Trần Minh Quân', N'Nam', '0912345601', N'quan.trainer@gympro.vn', N'Thể hình & Tăng cơ',    DATEADD(DAY, -1800, @Today), N'Cử nhân Thể dục Thể thao, 8 năm kinh nghiệm huấn luyện tăng cơ và sức mạnh.', N'Active'),
        (N'Nguyễn Thu Hà',  N'Nữ',  '0912345602', N'ha.trainer@gympro.vn',   N'Yoga & Pilates',       DATEADD(DAY, -1450, @Today), N'Chứng chỉ Yoga Quốc tế 500h, chuyên cải thiện linh hoạt và giảm căng thẳng.', N'Active'),
        (N'Lê Hoàng Nam',   N'Nam', '0912345603', N'nam.trainer@gympro.vn',  N'Boxing & Kickboxing',  DATEADD(DAY, -1600, @Today), N'Cựu vận động viên Boxing, chuyên kỹ thuật tấn công và phản xạ.', N'Active'),
        (N'Phạm Mai Anh',    N'Nữ',  '0912345604', N'anh.trainer@gympro.vn',  N'Cardio & Giảm cân',    DATEADD(DAY, -900,  @Today), N'Chuyên gia dinh dưỡng thể thao, xây dựng lộ trình giảm cân khoa học.', N'Active'),
        (N'Võ Đức Huy',     N'Nam', '0912345605', N'huy.trainer@gympro.vn',  N'CrossFit & Functional',DATEADD(DAY, -700,  @Today), N'Huấn luyện viên Functional Training, tập trung sức bền và vận động linh hoạt.', N'Active'),
        (N'Đặng Thảo Vy',   N'Nữ',  '0912345606', N'vy.trainer@gympro.vn',   N'Mobility & Phục hồi',  DATEADD(DAY, -500,  @Today), N'Chuyên viên phục hồi chức năng, hỗ trợ giãn cơ và phòng chấn thương. (Đang nghỉ phép)', N'OnLeave');

    /* ---------- Hội viên ---------- */
    CREATE TABLE #SeedMembers
    (
        Ordinal          INT IDENTITY(1,1) PRIMARY KEY,
        FullName         NVARCHAR(100),
        Gender           NVARCHAR(10),
        DateOfBirth      DATE,
        Phone            VARCHAR(15),
        Email            NVARCHAR(100),
        Address          NVARCHAR(200),
        JoinDaysAgo      INT,
        Status           NVARCHAR(20),
        EmergencyContact NVARCHAR(150),
        Notes            NVARCHAR(500)
    );

    INSERT INTO #SeedMembers (FullName, Gender, DateOfBirth, Phone, Email, Address, JoinDaysAgo, Status, EmergencyContact, Notes)
    VALUES
        (N'Nguyễn Văn An',        N'Nam', '1995-03-12', '0901234501', N'an.nguyen@email.com',     N'12 Lê Lợi, Quận 1, TP.HCM',        120, N'Active',   N'Nguyễn Thị Hoa - 0901111222', N'Mục tiêu tăng 5kg cơ'),
        (N'Trần Thị Bích Ngọc',   N'Nữ',  '1998-07-24', '0901234502', N'ngoc.tran@email.com',     N'45 Hai Bà Trưng, Quận 3, TP.HCM',  115, N'Active',   N'Trần Văn Bình - 0901111223',  N'Yêu thích Yoga'),
        (N'Lê Minh Tuấn',         N'Nam', '1992-11-05', '0901234503', N'tuan.le@email.com',       N'88 Điện Biên Phủ, Bình Thạnh',     110, N'Active',   N'Lê Thị Mai - 0901111224',     NULL),
        (N'Phạm Thị Thu Hương',   N'Nữ',  '1996-02-18', '0901234504', N'huong.pham@email.com',    N'21 Nguyễn Trãi, Quận 5, TP.HCM',   108, N'Active',   N'Phạm Văn Nam - 0901111225',   N'Ca tập buổi tối'),
        (N'Hoàng Đức Thịnh',      N'Nam', '1990-09-30', '0901234505', N'thinh.hoang@email.com',   N'103 Cách Mạng Tháng 8, Quận 10',   100, N'Active',   N'Hoàng Thị Lan - 0901111226',  N'Đang theo PT'),
        (N'Vũ Thị Mai Linh',      N'Nữ',  '2000-05-14', '0901234506', N'linh.vu@email.com',       N'56 Trần Hưng Đạo, Quận 5',          95, N'Active',   N'Vũ Văn Hùng - 0901111227',    NULL),
        (N'Đặng Quốc Huy',        N'Nam', '1994-12-22', '0901234507', N'huy.dang@email.com',      N'77 Phan Xích Long, Phú Nhuận',      90, N'Active',   N'Đặng Thị Thu - 0901111228',   NULL),
        (N'Bùi Thị Kim Oanh',     N'Nữ',  '1997-08-08', '0901234508', N'oanh.bui@email.com',      N'31 Hoàng Diệu, Quận 4, TP.HCM',     85, N'Active',   N'Bùi Văn Tâm - 0901111229',    N'Tập PT giảm cân'),
        (N'Đỗ Văn Long',          N'Nam', '1993-04-17', '0901234509', N'long.do@email.com',       N'19 Xô Viết Nghệ Tĩnh, Bình Thạnh',  80, N'Active',   N'Đỗ Thị Hạnh - 0901111230',    NULL),
        (N'Ngô Thị Thanh Trúc',   N'Nữ',  '1999-10-01', '0901234510', N'truc.ngo@email.com',      N'202 Võ Văn Tần, Quận 3, TP.HCM',    75, N'Active',   N'Ngô Văn Phúc - 0901111231',   NULL),
        (N'Trịnh Công Vinh',      N'Nam', '1991-06-11', '0901234511', N'vinh.trinh@email.com',    N'14 Nguyễn Đình Chiểu, Quận 1',      70, N'Active',   N'Trịnh Thị Nga - 0901111232',  N'Quan tâm Boxing'),
        (N'Lương Thị Ngọc Ánh',   N'Nữ',  '1995-01-27', '0901234512', N'anh.luong@email.com',     N'63 Lý Thường Kiệt, Tân Bình',       68, N'Active',   N'Lương Văn Sơn - 0901111233',  NULL),
        (N'Cao Minh Trí',         N'Nam', '1998-09-19', '0901234513', N'tri.cao@email.com',       N'9 Hồ Xuân Hương, Quận 3, TP.HCM',   60, N'Active',   N'Cao Thị Hồng - 0901111234',   N'Tập CrossFit'),
        (N'Mai Thị Diễm Quỳnh',   N'Nữ',  '2001-03-03', '0901234514', N'quynh.mai@email.com',     N'128 Nam Kỳ Khởi Nghĩa, Quận 3',     58, N'Active',   N'Mai Văn Dũng - 0901111235',   NULL),
        (N'Phan Văn Tài',         N'Nam', '1989-07-07', '0901234515', N'tai.phan@email.com',      N'40 Tân Sơn Nhì, Tân Phú',           55, N'Active',   N'Phan Thị Lệ - 0901111236',    NULL),
        (N'Dương Thị Thảo Nguyên',N'Nữ',  '1996-11-16', '0901234516', N'nguyen.duong@email.com',  N'17 Bạch Đằng, Bình Thạnh',          52, N'Active',   N'Dương Văn Kiên - 0901111237', N'Mục tiêu giảm 6kg'),
        (N'Hồ Nhật Nam',          N'Nam', '2002-02-20', '0901234517', N'nam.ho@email.com',        N'25 Quang Trung, Gò Vấp',            48, N'Active',   N'Hồ Thị Bích - 0901111238',    NULL),
        (N'Lý Thị Huỳnh Như',     N'Nữ',  '1997-05-29', '0901234518', N'nhu.ly@email.com',        N'71 Nguyễn Kiệm, Phú Nhuận',         44, N'Active',   N'Lý Văn Thành - 0901111239',   NULL),
        (N'Tạ Đức Duy',           N'Nam', '1994-08-13', '0901234519', N'duy.ta@email.com',        N'302 Lê Văn Việt, Quận 9',           40, N'Active',   N'Tạ Thị Minh - 0901111240',    NULL),
        (N'Võ Thị Minh Thư',      N'Nữ',  '2000-12-09', '0901234520', N'thu.vo@email.com',        N'11 Ung Văn Khiêm, Bình Thạnh',      36, N'Active',   N'Võ Văn Lộc - 0901111241',     NULL),
        (N'Nguyễn Hoàng Phúc',    N'Nam', '1993-10-25', '0901234521', N'phuc.nguyen@email.com',   N'82 Đinh Tiên Hoàng, Bình Thạnh',    33, N'Active',   N'Nguyễn Thị Thu - 0901111242', NULL),
        (N'Trần Ngọc Hân',        N'Nữ',  '1998-04-06', '0901234522', N'han.tran@email.com',      N'46 Trần Quang Khải, Quận 1',        30, N'Active',   N'Trần Văn Hải - 0901111243',   N'Đang theo PT'),
        (N'Lâm Thành Đạt',        N'Nam', '1991-01-15', '0901234523', N'dat.lam@email.com',       N'15 Nguyễn Văn Cừ, Quận 5',          25, N'Active',   N'Lâm Thị Hoa - 0901111244',    NULL),
        (N'Huỳnh Thị Bảo Trân',   N'Nữ',  '1999-06-30', '0901234524', N'tran.huynh@email.com',    N'90 Nguyễn Thị Thập, Quận 7',        20, N'Active',   N'Huỳnh Văn Đức - 0901111245',  NULL),
        (N'Đinh Quang Khải',      N'Nam', '1990-03-21', '0901234525', N'khai.dinh@email.com',     N'5 Lê Đức Thọ, Gò Vấp',              300, N'Locked',   N'Đinh Thị Nhung - 0901111246', N'Tạm khóa do vi phạm nội quy'),
        (N'Chu Thị Lan Anh',      N'Nữ',  '1995-09-09', '0901234526', N'lananh.chu@email.com',    N'38 Phan Văn Trị, Gò Vấp',           250, N'Inactive', N'Chu Văn Hòa - 0901111247',    N'Đã chuyển công tác'),
        (N'Nguyễn Trọng Nghĩa',   N'Nam', '2001-07-17', '0901234527', N'nghia.nguyen@email.com',  N'64 Nguyễn Oanh, Gò Vấp',             5, N'Active',   N'Nguyễn Thị Tuyết - 0901111248', N'Đăng ký gói trước, tập từ tuần sau'),
        (N'Phạm Ngọc Diệp',       N'Nữ',  '2002-11-11', '0901234528', N'diep.pham@email.com',     N'12 Quang Trung, Gò Vấp',             2, N'Active',   N'Phạm Văn Cường - 0901111249', N'Đăng ký gói trước, tập từ tuần sau');

    INSERT INTO dbo.Members (FullName, Gender, DateOfBirth, Phone, Email, Address, JoinDate, Status, EmergencyContact, Notes, CreatedAt, UpdatedAt)
    SELECT FullName, Gender, DateOfBirth, Phone, Email, Address,
           DATEADD(DAY, -JoinDaysAgo, @Today), Status, EmergencyContact, Notes,
           DATEADD(DAY, -JoinDaysAgo, @Now), DATEADD(DAY, -JoinDaysAgo, @Now)
    FROM #SeedMembers
    ORDER BY Ordinal;

    /* ---------- Kế hoạch gói tập: 28 hội viên ---------- */
    CREATE TABLE #Plan
    (
        MemberOrdinal    INT PRIMARY KEY,
        PackageCode      VARCHAR(20),
        StartOffset      INT,
        PriorPackageCode VARCHAR(20) NULL,
        PriorStartOffset INT NULL
    );

    INSERT INTO #Plan VALUES
        (1,  'GYM01', -28,  NULL,    NULL),
        (2,  'GYM01', -26,  NULL,    NULL),
        (3,  'GYM01', -25,  NULL,    NULL),
        (4,  'GYM01', -23,  NULL,    NULL),
        (5,  'GYM03', -86,  'GYM01', -116),
        (6,  'GYM01', -27,  'GYM01', -91),
        (7,  'GYM03', -45,  'GYM01', -109),
        (8,  'GYM03', -70,  'GYM03', -160),
        (9,  'GYM06', -30,  'GYM01', -95),
        (10, 'GYM06', -100, 'GYM01', -130),
        (11, 'GYM12', -20,  'GYM01', -84),
        (12, 'GYM12', -150, NULL,    NULL),
        (13, 'VIP12', -10,  'GYM03', -131),
        (14, 'GYM03', -15,  'GYM01', -45),
        (15, 'GYM06', -55,  'GYM01', -119),
        (16, 'GYM03', -5,   'GYM01', -65),
        (17, 'GYM01', -12,  'GYM01', -74),
        (18, 'GYM01', -8,   'GYM01', -38),
        (19, 'GYM03', -40,  'GYM01', -105),
        (20, 'GYM06', -22,  'GYM01', -84),
        (21, 'GYM01', -18,  'GYM01', -55),
        (22, 'GYM03', -62,  'GYM01', -92),
        (23, 'GYM01', -14,  'GYM01', -44),
        (24, 'GYM03', -33,  'GYM03', -164),
        (25, 'GYM01', -130, NULL,    NULL),
        (26, 'GYM03', -200, NULL,    NULL),
        (27, 'GYM03', 5,    NULL,    NULL),
        (28, 'GYM06', 10,   NULL,    NULL);

    /* Lịch sử xa hơn (tạo dữ liệu đa dạng cho tỷ lệ tái đăng ký theo tháng) */
    CREATE TABLE #ExtraPlan (MemberOrdinal INT, PackageCode VARCHAR(20), StartOffset INT);
    INSERT INTO #ExtraPlan VALUES
        (5,  'GYM01', -150),
        (8,  'GYM01', -190),
        (10, 'GYM01', -160),
        (12, 'GYM01', -189),
        (15, 'GYM01', -180),
        (22, 'GYM01', -159),
        (25, 'GYM01', -160);

    CREATE TABLE #MemberMap (Ordinal INT PRIMARY KEY, MemberId INT NOT NULL);
    INSERT INTO #MemberMap (Ordinal, MemberId)
    SELECT ROW_NUMBER() OVER (ORDER BY MemberId), MemberId FROM dbo.Members;

    /* Gói cũ xa nhất */
    INSERT INTO dbo.Memberships (MemberId, PackageId, StartDate, EndDate, AmountPaid, Status, Notes, CreatedBy, CreatedAt)
    SELECT
        mm.MemberId, pk.PackageId,
        DATEADD(DAY, e.StartOffset, @Today),
        DATEADD(DAY, e.StartOffset + pk.DurationDays - 1, @Today),
        pk.Price, N'Active', N'Gói cũ đã hoàn tất (lịch sử)', 1,
        DATEADD(HOUR, 9, CAST(DATEADD(DAY, e.StartOffset, @Today) AS DATETIME2(0)))
    FROM #ExtraPlan e
    JOIN #MemberMap mm ON mm.Ordinal = e.MemberOrdinal
    JOIN dbo.MembershipPackages pk ON pk.PackageCode = e.PackageCode;

    /* Gói cũ sát gói hiện tại */
    INSERT INTO dbo.Memberships (MemberId, PackageId, StartDate, EndDate, AmountPaid, Status, Notes, CreatedBy, CreatedAt)
    SELECT
        mm.MemberId, pk.PackageId,
        DATEADD(DAY, p.PriorStartOffset, @Today),
        DATEADD(DAY, p.PriorStartOffset + pk.DurationDays - 1, @Today),
        pk.Price, N'Active', N'Gói cũ đã hoàn tất',
        CASE WHEN p.MemberOrdinal % 3 = 0 THEN 2 ELSE 1 END,
        DATEADD(HOUR, 9, CAST(DATEADD(DAY, p.PriorStartOffset, @Today) AS DATETIME2(0)))
    FROM #Plan p
    JOIN #MemberMap mm ON mm.Ordinal = p.MemberOrdinal
    JOIN dbo.MembershipPackages pk ON pk.PackageCode = p.PriorPackageCode
    WHERE p.PriorStartOffset IS NOT NULL;

    /* Gói hiện tại / sắp tới / đã hết hạn */
    INSERT INTO dbo.Memberships (MemberId, PackageId, StartDate, EndDate, AmountPaid, Status, Notes, CreatedBy, CreatedAt)
    SELECT
        mm.MemberId, pk.PackageId,
        DATEADD(DAY, p.StartOffset, @Today),
        DATEADD(DAY, p.StartOffset + pk.DurationDays - 1, @Today),
        pk.Price, N'Active',
        CASE WHEN p.StartOffset > 0 THEN N'Đăng ký trước, chờ kích hoạt' ELSE N'Đăng ký tại quầy' END,
        CASE WHEN p.MemberOrdinal % 3 = 0 THEN 2 ELSE 1 END,
        CASE WHEN p.StartOffset > 0 THEN @Now
             ELSE DATEADD(HOUR, 9, CAST(DATEADD(DAY, p.StartOffset, @Today) AS DATETIME2(0))) END
    FROM #Plan p
    JOIN #MemberMap mm ON mm.Ordinal = p.MemberOrdinal
    JOIN dbo.MembershipPackages pk ON pk.PackageCode = p.PackageCode;

    /* ---------- Lịch sử điểm danh 45 ngày gần nhất ---------- */
    ;WITH N AS
    (
        SELECT 0 AS n
        UNION ALL
        SELECT n + 1 FROM N WHERE n < 44
    ),
    Candidate AS
    (
        SELECT
            m.MemberId,
            ms.MembershipId,
            DATEADD(MINUTE, 360 + ((m.MemberId * 37 + n.n * 53) % 720),
                    CAST(DATEADD(DAY, -n.n, @Today) AS DATETIME2(0))) AS CheckInTime
        FROM N n
        JOIN dbo.Members m ON m.Status = N'Active'
        CROSS APPLY
        (
            SELECT TOP (1) ms.MembershipId
            FROM dbo.Memberships ms
            WHERE ms.MemberId = m.MemberId
              AND ms.Status = N'Active'
              AND ms.StartDate <= DATEADD(DAY, -n.n, @Today)
              AND ms.EndDate   >= DATEADD(DAY, -n.n, @Today)
            ORDER BY ms.EndDate
        ) ms
        WHERE (m.MemberId * 7 + n.n * 11) % 4 = 0
    )
    INSERT INTO dbo.CheckIns (MemberId, MembershipId, CheckInTime, CheckOutTime, Note)
    SELECT
        MemberId, MembershipId, CheckInTime,
        DATEADD(MINUTE, 55 + ((MemberId * 13) % 45), CheckInTime),
        NULL
    FROM Candidate
    WHERE CheckInTime <= DATEADD(MINUTE, -110, @Now);

    /* 3 hội viên đang tập trong phòng (chưa check-out) */
    INSERT INTO dbo.CheckIns (MemberId, MembershipId, CheckInTime, Note)
    SELECT
        mm.MemberId, ms.MembershipId,
        DATEADD(MINUTE, -x.MinutesAgo, @Now),
        N'Đang tập'
    FROM (VALUES (4, 35), (13, 22), (22, 12)) x(Ordinal, MinutesAgo)
    JOIN #MemberMap mm ON mm.Ordinal = x.Ordinal
    CROSS APPLY
    (
        SELECT TOP (1) MembershipId
        FROM dbo.Memberships
        WHERE MemberId = mm.MemberId
          AND Status = N'Active'
          AND StartDate <= @Today AND EndDate >= @Today
        ORDER BY EndDate DESC
    ) ms;

    /* ---------- Hợp đồng PT ---------- */
    CREATE TABLE #PtPlan
    (
        PlanOrdinal    INT PRIMARY KEY,
        MemberOrdinal  INT NOT NULL,
        TrainerOrdinal INT NOT NULL,
        StartOffset    INT NOT NULL,
        EndOffset      INT NOT NULL,
        TotalSessions  INT NOT NULL,
        UsedSessions   INT NOT NULL,
        Price          DECIMAL(18,0) NOT NULL,
        Status         NVARCHAR(20) NOT NULL,
        SpacingDays    INT NOT NULL
    );

    INSERT INTO #PtPlan VALUES
        (1,  1,  1, -26,  64,  12, 8,  3000000, N'Active',    3),
        (2,  5,  2, -20,  40,  10, 4,  2800000, N'Active',    4),
        (3,  8,  1, -35,  55,  12, 11, 3600000, N'Active',    3),
        (4,  11, 3, -15,  75,  16, 3,  4800000, N'Active',    4),
        (5,  13, 5, -8,   82,  12, 0,  4200000, N'Active',    4),
        (6,  16, 4, -60,  30,  12, 12, 3600000, N'Completed', 4),
        (7,  19, 6, -110, -20, 8,  5,  2400000, N'Active',    7),
        (8,  22, 2, -6,   54,  8,  1,  2400000, N'Active',    3),
        (9,  3,  6, -40,  50,  10, 2,  2500000, N'Cancelled', 5),
        (10, 12, 1, -150, -60, 12, 12, 3600000, N'Completed', 7),
        (11, 9,  4, -95,  -5,  10, 10, 3000000, N'Completed', 8);

    CREATE TABLE #ContractMap (PlanOrdinal INT PRIMARY KEY, ContractId INT NOT NULL);
    CREATE TABLE #TrainerMap (Ordinal INT PRIMARY KEY, TrainerId INT NOT NULL);
    INSERT INTO #TrainerMap (Ordinal, TrainerId)
    SELECT ROW_NUMBER() OVER (ORDER BY TrainerId), TrainerId FROM dbo.Trainers;

    DECLARE @p INT = 1, @pMax INT = (SELECT COUNT(*) FROM #PtPlan);
    DECLARE @mOrd INT, @tOrd INT, @sOff INT, @eOff INT, @total INT, @used INT, @price DECIMAL(18,0), @status NVARCHAR(20), @mId INT, @tId INT, @cId INT;

    WHILE @p <= @pMax
    BEGIN
        SELECT @mOrd = MemberOrdinal, @tOrd = TrainerOrdinal, @sOff = StartOffset, @eOff = EndOffset,
               @total = TotalSessions, @used = UsedSessions, @price = Price, @status = Status
        FROM #PtPlan WHERE PlanOrdinal = @p;

        SELECT @mId = MemberId FROM #MemberMap WHERE Ordinal = @mOrd;
        SELECT @tId = TrainerId FROM #TrainerMap WHERE Ordinal = @tOrd;

        INSERT INTO dbo.PtContracts (MemberId, TrainerId, StartDate, EndDate, TotalSessions, UsedSessions, Price, Status, Notes, CreatedBy, CreatedAt)
        VALUES (@mId, @tId, DATEADD(DAY, @sOff, @Today), DATEADD(DAY, @eOff, @Today), @total, @used, @price, @status,
                CASE WHEN @status = N'Completed' THEN N'Đã hoàn thành đủ số buổi'
                     WHEN @status = N'Cancelled' THEN N'Hủy giữa chừng theo yêu cầu hội viên'
                     ELSE N'Hợp đồng PT tiêu chuẩn' END,
                1,
                DATEADD(HOUR, 10, CAST(DATEADD(DAY, @sOff, @Today) AS DATETIME2(0))));

        SET @cId = CONVERT(INT, SCOPE_IDENTITY());
        INSERT INTO #ContractMap (PlanOrdinal, ContractId) VALUES (@p, @cId);
        SET @p += 1;
    END

    /* Các buổi tập đã hoàn thành tương ứng UsedSessions */
    ;WITH N AS
    (
        SELECT 0 AS n
        UNION ALL
        SELECT n + 1 FROM N WHERE n < 199
    )
    INSERT INTO dbo.PtSessions (ContractId, ScheduleId, SessionDate, DurationMinutes, Notes, CreatedBy)
    SELECT
        cm.ContractId, NULL,
        DATEADD(MINUTE, 420 + ((cm.ContractId * 17 + n.n * 23) % 540),
                CAST(DATEADD(DAY, pp.StartOffset + n.n * pp.SpacingDays, @Today) AS DATETIME2(0))),
        60, N'Buổi tập cá nhân cùng HLV', 1
    FROM #PtPlan pp
    JOIN #ContractMap cm ON cm.PlanOrdinal = pp.PlanOrdinal
    JOIN N n ON n.n < pp.UsedSessions
    OPTION (MAXRECURSION 300);

    /* ---------- Lịch tập PT (Scheduled / Cancelled) ---------- */
    INSERT INTO dbo.PtSchedules (ContractId, MemberId, TrainerId, ScheduleDate, StartTime, EndTime, Room, Status, Notes, CreatedBy)
    SELECT
        c.ContractId, pc.MemberId, pc.TrainerId,
        DATEADD(DAY, v.DayOffset, @Today), v.StartTime, v.EndTime, v.Room, v.Status, v.Notes, 1
    FROM (VALUES
        (1,  1, CAST('07:00' AS TIME(0)), CAST('08:00' AS TIME(0)), N'Phòng PT 1',   N'Scheduled', N'Buổi tập sức mạnh'),
        (1,  3, CAST('08:30' AS TIME(0)), CAST('09:30' AS TIME(0)), N'Phòng PT 1',   N'Scheduled', N'Buổi tập sức mạnh'),
        (2,  1, CAST('09:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'Phòng Yoga',   N'Scheduled', N'Yoga trị liệu'),
        (2,  4, CAST('17:00' AS TIME(0)), CAST('18:00' AS TIME(0)), N'Phòng Yoga',   N'Scheduled', N'Yoga trị liệu'),
        (4,  2, CAST('17:30' AS TIME(0)), CAST('18:30' AS TIME(0)), N'Phòng Boxing', N'Scheduled', N'Kỹ thuật tấn công'),
        (4,  5, CAST('18:00' AS TIME(0)), CAST('19:00' AS TIME(0)), N'Phòng Boxing', N'Scheduled', N'Kỹ thuật tấn công'),
        (8, -1, CAST('18:00' AS TIME(0)), CAST('19:00' AS TIME(0)), N'Phòng Yoga 2', N'Scheduled', N'Buổi tập chưa hoàn thành (quá giờ)'),
        (8,  2, CAST('18:00' AS TIME(0)), CAST('19:00' AS TIME(0)), N'Phòng Yoga 2', N'Scheduled', N'Giãn cơ & phục hồi'),
        (2,  6, CAST('09:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'Phòng Yoga',   N'Cancelled', N'Hội viên bận, hẹn lại')
    ) v(PlanOrdinal, DayOffset, StartTime, EndTime, Room, Status, Notes)
    JOIN #ContractMap c ON c.PlanOrdinal = v.PlanOrdinal
    JOIN dbo.PtContracts pc ON pc.ContractId = c.ContractId;

    /* ---------- Thanh toán: gói tập ---------- */
    ;WITH Ordered AS
    (
        SELECT
            ms.MemberId, ms.MembershipId, ms.AmountPaid, ms.CreatedAt, ms.CreatedBy,
            ROW_NUMBER() OVER (PARTITION BY ms.MemberId ORDER BY ms.StartDate, ms.MembershipId) AS rn
        FROM dbo.Memberships ms
        WHERE ms.Status <> N'Cancelled'
    )
    INSERT INTO dbo.Payments (MemberId, PaymentType, ReferenceId, Amount, PaymentMethod, PaidAt, Notes, CreatedBy)
    SELECT
        MemberId,
        CASE WHEN rn = 1 THEN N'Membership' ELSE N'Renewal' END,
        MembershipId, AmountPaid,
        CASE WHEN MembershipId % 5 = 0 THEN N'BankTransfer' WHEN MembershipId % 7 = 0 THEN N'Card' ELSE N'Cash' END,
        CreatedAt, N'Thanh toán gói tập', CreatedBy
    FROM Ordered;

    /* ---------- Thanh toán: hợp đồng PT ---------- */
    INSERT INTO dbo.Payments (MemberId, PaymentType, ReferenceId, Amount, PaymentMethod, PaidAt, Notes, CreatedBy)
    SELECT
        pc.MemberId, N'PT', pc.ContractId, pc.Price,
        CASE WHEN pc.ContractId % 3 = 0 THEN N'BankTransfer' ELSE N'Cash' END,
        pc.CreatedAt, N'Thanh toán hợp đồng ' + pc.ContractCode, pc.CreatedBy
    FROM dbo.PtContracts pc
    WHERE pc.Status <> N'Cancelled';

    /* ---------- Lịch sử email nhắc hết hạn (mô phỏng) ---------- */
    INSERT INTO dbo.EmailLogs (MemberId, MembershipId, EmailTo, Subject, Status, SentAt, CreatedBy)
    SELECT TOP (2)
        m.MemberId, m.MembershipId, m.Email,
        N'Nhắc gia hạn gói ' + m.PackageName + N' – còn ' + CAST(m.DaysRemaining AS NVARCHAR(10)) + N' ngày',
        N'Simulated', DATEADD(DAY, -1, @Now), 1
    FROM dbo.vw_MemberOverview m
    WHERE m.MembershipStatus = N'Active'
      AND m.DaysRemaining BETWEEN 0 AND 7
      AND m.Email IS NOT NULL
    ORDER BY m.DaysRemaining, m.MemberId;

    COMMIT TRANSACTION;
    PRINT N'Đã tạo dữ liệu mẫu GymProDB thành công.';
END
ELSE
    PRINT N'Dữ liệu mẫu đã tồn tại, bỏ qua bước seed.';
GO
