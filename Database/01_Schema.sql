/* ============================================================
   GymPro - Schema: bảng, ràng buộc, chỉ mục, sequence, trigger
   Bao gồm: hội viên, gói tập, HLV, lịch tập PT, thanh toán, email log
   ============================================================ */
USE [GymProDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------- Sequences sinh mã tự động ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_MemberCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_MemberCode AS INT START WITH 1 INCREMENT BY 1;');
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_CardCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_CardCode AS INT START WITH 1 INCREMENT BY 1;');
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_TrainerCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_TrainerCode AS INT START WITH 1 INCREMENT BY 1;');
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_ContractCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_ContractCode AS INT START WITH 1 INCREMENT BY 1;');
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_ScheduleCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_ScheduleCode AS INT START WITH 1 INCREMENT BY 1;');
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = N'seq_PaymentCode' AND schema_id = SCHEMA_ID(N'dbo'))
    EXEC(N'CREATE SEQUENCE dbo.seq_PaymentCode AS INT START WITH 1 INCREMENT BY 1;');
GO

/* ---------- 1. Users: tài khoản đăng nhập ---------- */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId           INT IDENTITY(1,1) NOT NULL,
        Username         NVARCHAR(50)      NOT NULL,
        PasswordHash     NVARCHAR(200)     NOT NULL,
        FullName         NVARCHAR(100)     NOT NULL,
        Role             NVARCHAR(20)      NOT NULL CONSTRAINT DF_Users_Role DEFAULT N'Staff',
        IsActive         BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
        CreatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
        FailedLoginCount INT               NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT 0,
        LockoutUntil     DATETIME2(0)      NULL,
        LastLoginAt      DATETIME2(0)      NULL,
        CONSTRAINT PK_Users PRIMARY KEY (UserId),
        CONSTRAINT UQ_Users_Username UNIQUE (Username),
        CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Staff')),
        CONSTRAINT CK_Users_PasswordHash CHECK (LEN(PasswordHash) >= 64)
    );
END
GO

/* ---------- Nâng cấp bảo mật tài khoản cho CSDL đã tạo trước đó (idempotent):
   hash PBKDF2 dài hơn 64 ký tự + theo dõi đăng nhập sai / tạm khóa ---------- */
IF COL_LENGTH(N'dbo.Users', N'FailedLoginCount') IS NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Users_PasswordHash' AND parent_object_id = OBJECT_ID(N'dbo.Users'))
        ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_PasswordHash;
    ALTER TABLE dbo.Users ALTER COLUMN PasswordHash NVARCHAR(200) NOT NULL;
    ALTER TABLE dbo.Users ADD
        FailedLoginCount INT          NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT 0,
        LockoutUntil     DATETIME2(0) NULL,
        LastLoginAt      DATETIME2(0) NULL;
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_PasswordHash CHECK (LEN(PasswordHash) >= 64);
END
GO

/* ---------- 2. Members: hội viên (kèm mã thẻ QR/barcode) ---------- */
IF OBJECT_ID(N'dbo.Members', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Members
    (
        MemberId         INT IDENTITY(1,1) NOT NULL,
        MemberCode       VARCHAR(20)       NOT NULL
            CONSTRAINT DF_Members_MemberCode DEFAULT ('MEM' + RIGHT('0000' + CAST(NEXT VALUE FOR dbo.seq_MemberCode AS VARCHAR(10)), 4)),
        CardCode         VARCHAR(30)       NOT NULL
            CONSTRAINT DF_Members_CardCode DEFAULT ('CARD' + RIGHT('000000' + CAST(NEXT VALUE FOR dbo.seq_CardCode AS VARCHAR(10)), 6)),
        FullName         NVARCHAR(100)     NOT NULL,
        Gender           NVARCHAR(10)      NOT NULL,
        DateOfBirth      DATE              NOT NULL,
        Phone            VARCHAR(15)       NOT NULL,
        Email            NVARCHAR(100)     NULL,
        Address          NVARCHAR(200)     NULL,
        JoinDate         DATE              NOT NULL CONSTRAINT DF_Members_JoinDate DEFAULT CAST(GETDATE() AS date),
        Status           NVARCHAR(20)      NOT NULL CONSTRAINT DF_Members_Status DEFAULT N'Active',
        EmergencyContact NVARCHAR(150)     NULL,
        Notes            NVARCHAR(500)     NULL,
        CreatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Members_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Members_UpdatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_Members PRIMARY KEY (MemberId),
        CONSTRAINT UQ_Members_MemberCode UNIQUE (MemberCode),
        CONSTRAINT UQ_Members_CardCode UNIQUE (CardCode),
        CONSTRAINT UQ_Members_Phone UNIQUE (Phone),
        CONSTRAINT CK_Members_Gender CHECK (Gender IN (N'Nam', N'Nữ', N'Khác')),
        CONSTRAINT CK_Members_Status CHECK (Status IN (N'Active', N'Locked', N'Inactive')),
        CONSTRAINT CK_Members_Dob CHECK (DateOfBirth >= '1900-01-01' AND DateOfBirth <= '2100-12-31'),
        CONSTRAINT CK_Members_Phone CHECK (Phone LIKE '0%' AND LEN(Phone) BETWEEN 10 AND 11)
    );
END
GO

/* ---------- 3. MembershipPackages: gói tập ---------- */
IF OBJECT_ID(N'dbo.MembershipPackages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MembershipPackages
    (
        PackageId    INT IDENTITY(1,1) NOT NULL,
        PackageCode  VARCHAR(20)       NOT NULL,
        PackageName  NVARCHAR(100)     NOT NULL,
        DurationDays INT               NOT NULL,
        Price        DECIMAL(18,0)     NOT NULL,
        Description  NVARCHAR(300)     NULL,
        IsActive     BIT               NOT NULL CONSTRAINT DF_Packages_IsActive DEFAULT 1,
        CreatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Packages_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Packages_UpdatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_MembershipPackages PRIMARY KEY (PackageId),
        CONSTRAINT UQ_Packages_Code UNIQUE (PackageCode),
        CONSTRAINT CK_Packages_Duration CHECK (DurationDays BETWEEN 1 AND 3650),
        CONSTRAINT CK_Packages_Price CHECK (Price >= 0)
    );
END
GO

/* ---------- 4. Memberships: gói tập của hội viên ---------- */
IF OBJECT_ID(N'dbo.Memberships', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Memberships
    (
        MembershipId INT IDENTITY(1,1) NOT NULL,
        MemberId     INT               NOT NULL,
        PackageId    INT               NOT NULL,
        StartDate    DATE              NOT NULL,
        EndDate      DATE              NOT NULL,
        AmountPaid   DECIMAL(18,0)     NOT NULL,
        Status       NVARCHAR(20)      NOT NULL CONSTRAINT DF_Memberships_Status DEFAULT N'Active',
        Notes        NVARCHAR(300)     NULL,
        CreatedBy    INT               NULL,
        CreatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Memberships_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_Memberships PRIMARY KEY (MembershipId),
        CONSTRAINT FK_Memberships_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_Memberships_Package FOREIGN KEY (PackageId) REFERENCES dbo.MembershipPackages (PackageId),
        CONSTRAINT FK_Memberships_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Memberships_Date CHECK (EndDate >= StartDate),
        CONSTRAINT CK_Memberships_Amount CHECK (AmountPaid >= 0),
        CONSTRAINT CK_Memberships_Status CHECK (Status IN (N'Active', N'Cancelled'))
    );

    CREATE INDEX IX_Memberships_Member_Dates ON dbo.Memberships (MemberId, StartDate, EndDate) INCLUDE (Status, PackageId, AmountPaid);
END
GO

/* ---------- 5. Trainers: huấn luyện viên ---------- */
IF OBJECT_ID(N'dbo.Trainers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Trainers
    (
        TrainerId      INT IDENTITY(1,1) NOT NULL,
        TrainerCode    VARCHAR(20)       NOT NULL
            CONSTRAINT DF_Trainers_TrainerCode DEFAULT ('PT' + RIGHT('0000' + CAST(NEXT VALUE FOR dbo.seq_TrainerCode AS VARCHAR(10)), 4)),
        FullName       NVARCHAR(100)     NOT NULL,
        Gender         NVARCHAR(10)      NOT NULL,
        Phone          VARCHAR(15)       NOT NULL,
        Email          NVARCHAR(100)     NULL,
        Specialization NVARCHAR(100)     NOT NULL,
        HireDate       DATE              NOT NULL CONSTRAINT DF_Trainers_HireDate DEFAULT CAST(GETDATE() AS date),
        Bio            NVARCHAR(400)     NULL,
        Status         NVARCHAR(20)      NOT NULL CONSTRAINT DF_Trainers_Status DEFAULT N'Active',
        CreatedAt      DATETIME2(0)      NOT NULL CONSTRAINT DF_Trainers_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt      DATETIME2(0)      NOT NULL CONSTRAINT DF_Trainers_UpdatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_Trainers PRIMARY KEY (TrainerId),
        CONSTRAINT UQ_Trainers_Code UNIQUE (TrainerCode),
        CONSTRAINT UQ_Trainers_Phone UNIQUE (Phone),
        CONSTRAINT CK_Trainers_Gender CHECK (Gender IN (N'Nam', N'Nữ', N'Khác')),
        CONSTRAINT CK_Trainers_Status CHECK (Status IN (N'Active', N'OnLeave', N'Inactive')),
        CONSTRAINT CK_Trainers_Phone CHECK (Phone LIKE '0%' AND LEN(Phone) BETWEEN 10 AND 11)
    );
END
GO

/* ---------- 6. PtContracts: hợp đồng PT ---------- */
IF OBJECT_ID(N'dbo.PtContracts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PtContracts
    (
        ContractId    INT IDENTITY(1,1) NOT NULL,
        ContractCode  VARCHAR(20)       NOT NULL
            CONSTRAINT DF_PtContracts_Code DEFAULT ('PTC' + RIGHT('0000' + CAST(NEXT VALUE FOR dbo.seq_ContractCode AS VARCHAR(10)), 4)),
        MemberId      INT               NOT NULL,
        TrainerId     INT               NOT NULL,
        StartDate     DATE              NOT NULL,
        EndDate       DATE              NOT NULL,
        TotalSessions INT               NOT NULL,
        UsedSessions  INT               NOT NULL CONSTRAINT DF_PtContracts_Used DEFAULT 0,
        Price         DECIMAL(18,0)     NOT NULL,
        Status        NVARCHAR(20)      NOT NULL CONSTRAINT DF_PtContracts_Status DEFAULT N'Active',
        Notes         NVARCHAR(300)     NULL,
        CreatedBy     INT               NULL,
        CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_PtContracts_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_PtContracts PRIMARY KEY (ContractId),
        CONSTRAINT FK_PtContracts_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_PtContracts_Trainer FOREIGN KEY (TrainerId) REFERENCES dbo.Trainers (TrainerId),
        CONSTRAINT FK_PtContracts_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_PtContracts_Date CHECK (EndDate >= StartDate),
        CONSTRAINT CK_PtContracts_Total CHECK (TotalSessions BETWEEN 1 AND 200),
        CONSTRAINT CK_PtContracts_Used CHECK (UsedSessions >= 0 AND UsedSessions <= TotalSessions),
        CONSTRAINT CK_PtContracts_Price CHECK (Price >= 0),
        CONSTRAINT CK_PtContracts_Status CHECK (Status IN (N'Active', N'Completed', N'Cancelled'))
    );

    CREATE INDEX IX_PtContracts_Trainer ON dbo.PtContracts (TrainerId, Status);
    CREATE INDEX IX_PtContracts_Member ON dbo.PtContracts (MemberId, Status);
END
GO

/* ---------- 7. PtSchedules: lịch tập với PT ---------- */
IF OBJECT_ID(N'dbo.PtSchedules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PtSchedules
    (
        ScheduleId   INT IDENTITY(1,1) NOT NULL,
        ScheduleCode VARCHAR(20)       NOT NULL
            CONSTRAINT DF_PtSchedules_Code DEFAULT ('SCH' + RIGHT('0000' + CAST(NEXT VALUE FOR dbo.seq_ScheduleCode AS VARCHAR(10)), 4)),
        ContractId   INT               NOT NULL,
        MemberId     INT               NOT NULL,
        TrainerId    INT               NOT NULL,
        ScheduleDate DATE              NOT NULL,
        StartTime    TIME(0)           NOT NULL,
        EndTime      TIME(0)           NOT NULL,
        Room         NVARCHAR(50)      NULL,
        Status       NVARCHAR(20)      NOT NULL CONSTRAINT DF_PtSchedules_Status DEFAULT N'Scheduled',
        Notes        NVARCHAR(300)     NULL,
        CreatedBy    INT               NULL,
        CreatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_PtSchedules_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_PtSchedules_UpdatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_PtSchedules PRIMARY KEY (ScheduleId),
        CONSTRAINT FK_PtSchedules_Contract FOREIGN KEY (ContractId) REFERENCES dbo.PtContracts (ContractId),
        CONSTRAINT FK_PtSchedules_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_PtSchedules_Trainer FOREIGN KEY (TrainerId) REFERENCES dbo.Trainers (TrainerId),
        CONSTRAINT FK_PtSchedules_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_PtSchedules_Time CHECK (EndTime > StartTime),
        CONSTRAINT CK_PtSchedules_Status CHECK (Status IN (N'Scheduled', N'Completed', N'Cancelled'))
    );

    CREATE INDEX IX_PtSchedules_Trainer ON dbo.PtSchedules (TrainerId, ScheduleDate, Status);
    CREATE INDEX IX_PtSchedules_Member ON dbo.PtSchedules (MemberId, ScheduleDate, Status);
    CREATE INDEX IX_PtSchedules_Contract ON dbo.PtSchedules (ContractId, Status);
END
GO

/* ---------- 8. PtSessions: buổi tập PT đã hoàn thành ---------- */
IF OBJECT_ID(N'dbo.PtSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PtSessions
    (
        SessionId       INT IDENTITY(1,1) NOT NULL,
        ContractId      INT               NOT NULL,
        ScheduleId      INT               NULL,
        SessionDate     DATETIME2(0)      NOT NULL CONSTRAINT DF_PtSessions_Date DEFAULT SYSDATETIME(),
        DurationMinutes INT               NOT NULL CONSTRAINT DF_PtSessions_Duration DEFAULT 60,
        Notes           NVARCHAR(300)     NULL,
        CreatedBy       INT               NULL,
        CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_PtSessions_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_PtSessions PRIMARY KEY (SessionId),
        CONSTRAINT FK_PtSessions_Contract FOREIGN KEY (ContractId) REFERENCES dbo.PtContracts (ContractId),
        CONSTRAINT FK_PtSessions_Schedule FOREIGN KEY (ScheduleId) REFERENCES dbo.PtSchedules (ScheduleId),
        CONSTRAINT FK_PtSessions_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_PtSessions_Duration CHECK (DurationMinutes BETWEEN 15 AND 300)
    );

    CREATE INDEX IX_PtSessions_Contract ON dbo.PtSessions (ContractId, SessionDate);
    CREATE UNIQUE INDEX UX_PtSessions_Schedule ON dbo.PtSessions (ScheduleId) WHERE ScheduleId IS NOT NULL;
END
GO

/* ---------- 9. CheckIns: điểm danh ---------- */
IF OBJECT_ID(N'dbo.CheckIns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CheckIns
    (
        CheckInId    INT IDENTITY(1,1) NOT NULL,
        MemberId     INT               NOT NULL,
        MembershipId INT               NOT NULL,
        CheckInTime  DATETIME2(0)      NOT NULL CONSTRAINT DF_CheckIns_Time DEFAULT SYSDATETIME(),
        CheckOutTime DATETIME2(0)      NULL,
        Note         NVARCHAR(200)     NULL,
        CONSTRAINT PK_CheckIns PRIMARY KEY (CheckInId),
        CONSTRAINT FK_CheckIns_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_CheckIns_Membership FOREIGN KEY (MembershipId) REFERENCES dbo.Memberships (MembershipId),
        CONSTRAINT CK_CheckIns_Time CHECK (CheckOutTime IS NULL OR CheckOutTime >= CheckInTime)
    );

    CREATE INDEX IX_CheckIns_Time ON dbo.CheckIns (CheckInTime) INCLUDE (MemberId, MembershipId, CheckOutTime);
    /* Mỗi hội viên chỉ có tối đa 1 lượt đang ở trong phòng (chưa check-out) */
    CREATE UNIQUE INDEX UX_CheckIns_OpenMember ON dbo.CheckIns (MemberId) WHERE CheckOutTime IS NULL;
END
GO

/* ---------- 10. Payments: giao dịch thanh toán ---------- */
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Payments
    (
        PaymentId     INT IDENTITY(1,1) NOT NULL,
        PaymentCode   VARCHAR(20)       NOT NULL
            CONSTRAINT DF_Payments_Code DEFAULT ('PAY' + RIGHT('000000' + CAST(NEXT VALUE FOR dbo.seq_PaymentCode AS VARCHAR(10)), 6)),
        MemberId      INT               NOT NULL,
        PaymentType   NVARCHAR(20)      NOT NULL,
        ReferenceId   INT               NULL,
        Amount        DECIMAL(18,0)     NOT NULL,
        PaymentMethod NVARCHAR(20)      NOT NULL CONSTRAINT DF_Payments_Method DEFAULT N'Cash',
        PaidAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Payments_PaidAt DEFAULT SYSDATETIME(),
        Notes         NVARCHAR(300)     NULL,
        CreatedBy     INT               NULL,
        Status        NVARCHAR(20)      NOT NULL CONSTRAINT DF_Payments_Status DEFAULT N'Completed',
        RefundedAt    DATETIME2(0)      NULL,
        RefundAmount  DECIMAL(18,0)     NULL,
        RefundReason  NVARCHAR(300)     NULL,
        RefundedBy    INT               NULL,
        CONSTRAINT PK_Payments PRIMARY KEY (PaymentId),
        CONSTRAINT UQ_Payments_Code UNIQUE (PaymentCode),
        CONSTRAINT FK_Payments_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_Payments_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_Payments_RefundedBy FOREIGN KEY (RefundedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Payments_Type CHECK (PaymentType IN (N'Membership', N'Renewal', N'Upgrade', N'PT')),
        CONSTRAINT CK_Payments_Method CHECK (PaymentMethod IN (N'Cash', N'BankTransfer', N'Card', N'EWallet')),
        CONSTRAINT CK_Payments_Amount CHECK (Amount >= 0),
        CONSTRAINT CK_Payments_Status CHECK (Status IN (N'Completed', N'Refunded')),
        CONSTRAINT CK_Payments_Refund CHECK (Status <> N'Refunded' OR (RefundedAt IS NOT NULL AND RefundAmount IS NOT NULL AND RefundAmount >= 0 AND RefundAmount <= Amount))
    );

    CREATE INDEX IX_Payments_PaidAt ON dbo.Payments (PaidAt) INCLUDE (PaymentType, Amount, ReferenceId);
    CREATE INDEX IX_Payments_Member ON dbo.Payments (MemberId, PaidAt);
    CREATE INDEX IX_Payments_Reference ON dbo.Payments (ReferenceId, PaymentType);
END
GO

/* ---------- Bổ sung cột hoàn tiền cho CSDL đã tạo trước đó (idempotent) ---------- */
IF COL_LENGTH(N'dbo.Payments', N'Status') IS NULL
BEGIN
    ALTER TABLE dbo.Payments ADD
        Status       NVARCHAR(20)  NOT NULL CONSTRAINT DF_Payments_Status DEFAULT N'Completed',
        RefundedAt   DATETIME2(0)  NULL,
        RefundAmount DECIMAL(18,0) NULL,
        RefundReason NVARCHAR(300) NULL,
        RefundedBy   INT           NULL;
    ALTER TABLE dbo.Payments ADD
        CONSTRAINT FK_Payments_RefundedBy FOREIGN KEY (RefundedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Payments_Status CHECK (Status IN (N'Completed', N'Refunded')),
        CONSTRAINT CK_Payments_Refund CHECK (Status <> N'Refunded' OR (RefundedAt IS NOT NULL AND RefundAmount IS NOT NULL AND RefundAmount >= 0 AND RefundAmount <= Amount));
END
GO

/* ---------- 11. EmailLogs: lịch sử gửi email nhắc hết hạn ---------- */
IF OBJECT_ID(N'dbo.EmailLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailLogs
    (
        LogId        INT IDENTITY(1,1) NOT NULL,
        MemberId     INT               NOT NULL,
        MembershipId INT               NULL,
        EmailTo      NVARCHAR(100)     NOT NULL,
        Subject      NVARCHAR(200)     NOT NULL,
        Status       NVARCHAR(20)      NOT NULL,
        ErrorMessage NVARCHAR(500)     NULL,
        SentAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_EmailLogs_SentAt DEFAULT SYSDATETIME(),
        CreatedBy    INT               NULL,
        CONSTRAINT PK_EmailLogs PRIMARY KEY (LogId),
        CONSTRAINT FK_EmailLogs_Member FOREIGN KEY (MemberId) REFERENCES dbo.Members (MemberId),
        CONSTRAINT FK_EmailLogs_Membership FOREIGN KEY (MembershipId) REFERENCES dbo.Memberships (MembershipId),
        CONSTRAINT FK_EmailLogs_User FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_EmailLogs_Status CHECK (Status IN (N'Sent', N'Simulated', N'Failed'))
    );

    CREATE INDEX IX_EmailLogs_Membership ON dbo.EmailLogs (MembershipId, SentAt DESC);
    CREATE INDEX IX_EmailLogs_SentAt ON dbo.EmailLogs (SentAt DESC);
END
GO

/* ---------- Trigger: không cho phép 2 gói trùng thời gian ---------- */
CREATE OR ALTER TRIGGER dbo.trg_Memberships_PreventOverlap
ON dbo.Memberships
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.Memberships m
          ON m.MemberId = i.MemberId
         AND m.MembershipId <> i.MembershipId
        WHERE i.Status = N'Active'
          AND m.Status = N'Active'
          AND i.StartDate <= m.EndDate
          AND m.StartDate <= i.EndDate
    )
    BEGIN
        ROLLBACK TRANSACTION;
        DECLARE @Msg NVARCHAR(2048) = N'Khoảng thời gian của gói tập bị trùng với gói tập khác của cùng hội viên.';
        THROW 51002, @Msg, 1;
    END
END
GO

/* ---------- Trigger: chống trùng lịch PT của HLV / hội viên ---------- */
CREATE OR ALTER TRIGGER dbo.trg_PtSchedules_PreventOverlap
ON dbo.PtSchedules
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.PtSchedules s
          ON s.TrainerId = i.TrainerId
         AND s.ScheduleDate = i.ScheduleDate
         AND s.ScheduleId <> i.ScheduleId
        WHERE i.Status = N'Scheduled'
          AND s.Status = N'Scheduled'
          AND i.StartTime < s.EndTime
          AND s.StartTime < i.EndTime
    )
    BEGIN
        ROLLBACK TRANSACTION;
        DECLARE @Msg1 NVARCHAR(2048) = N'Khoảng giờ này huấn luyện viên đã có lịch tập khác.';
        THROW 51050, @Msg1, 1;
    END

    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.PtSchedules s
          ON s.MemberId = i.MemberId
         AND s.ScheduleDate = i.ScheduleDate
         AND s.ScheduleId <> i.ScheduleId
        WHERE i.Status = N'Scheduled'
          AND s.Status = N'Scheduled'
          AND i.StartTime < s.EndTime
          AND s.StartTime < i.EndTime
    )
    BEGIN
        ROLLBACK TRANSACTION;
        DECLARE @Msg2 NVARCHAR(2048) = N'Hội viên đã có lịch tập khác trùng khung giờ này.';
        THROW 51051, @Msg2, 1;
    END

    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.PtSchedules s
          ON s.ScheduleDate = i.ScheduleDate
         AND s.ScheduleId <> i.ScheduleId
        WHERE i.Status = N'Scheduled'
          AND s.Status = N'Scheduled'
          AND i.Room IS NOT NULL AND LTRIM(RTRIM(i.Room)) <> N''
          AND s.Room IS NOT NULL AND LTRIM(RTRIM(s.Room)) = LTRIM(RTRIM(i.Room))
          AND i.StartTime < s.EndTime
          AND s.StartTime < i.EndTime
    )
    BEGIN
        ROLLBACK TRANSACTION;
        DECLARE @Msg3 NVARCHAR(2048) = N'Phòng tập đã có lịch khác trùng khung giờ này.';
        THROW 51055, @Msg3, 1;
    END
END
GO
