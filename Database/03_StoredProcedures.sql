/* ============================================================
   GymPro - Stored Procedures nghiệp vụ
   Mã lỗi nghiệp vụ: 51xxx (Data layer chuyển thành BusinessException)
   ============================================================ */
USE [GymProDB];
GO

/* ---------- 1. Tài khoản: xác thực, theo dõi đăng nhập sai, đổi mật khẩu ---------- */
IF OBJECT_ID(N'dbo.sp_AuthenticateUser', N'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_AuthenticateUser;
GO

/* 1a. Bản ghi xác thực theo username (kèm hash PBKDF2/SHA-256, bộ đếm sai, thời điểm khóa) */
CREATE OR ALTER PROCEDURE dbo.sp_User_GetAuthByUsername
    @Username NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserId, Username, FullName, Role, IsActive, CreatedAt,
           PasswordHash, FailedLoginCount, LockoutUntil, LastLoginAt
    FROM dbo.Users
    WHERE Username = @Username;
END
GO

/* 1b. Bản ghi xác thực theo Id (dùng khi đổi mật khẩu) */
CREATE OR ALTER PROCEDURE dbo.sp_User_GetAuthById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserId, Username, FullName, Role, IsActive, CreatedAt,
           PasswordHash, FailedLoginCount, LockoutUntil, LastLoginAt
    FROM dbo.Users
    WHERE UserId = @UserId;
END
GO

/* 1c. Lấy tài khoản theo Id (phân quyền) */
CREATE OR ALTER PROCEDURE dbo.sp_User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserId, Username, FullName, Role, IsActive, CreatedAt
    FROM dbo.Users
    WHERE UserId = @UserId;
END
GO

/* 1d. Ghi nhận một lần đăng nhập sai; đủ số lần thì tạm khóa */
CREATE OR ALTER PROCEDURE dbo.sp_User_RecordLoginFailure
    @UserId         INT,
    @MaxAttempts    INT = 5,
    @LockoutMinutes INT = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.Users
    SET FailedLoginCount = FailedLoginCount + 1,
        LockoutUntil = CASE
            WHEN FailedLoginCount + 1 >= @MaxAttempts
                THEN DATEADD(MINUTE, @LockoutMinutes, SYSDATETIME())
            ELSE LockoutUntil
        END
    WHERE UserId = @UserId;

    SELECT FailedLoginCount, LockoutUntil
    FROM dbo.Users
    WHERE UserId = @UserId;
END
GO

/* 1e. Đăng nhập thành công: xóa bộ đếm sai/khóa, ghi thời điểm đăng nhập, tùy chọn nâng cấp hash */
CREATE OR ALTER PROCEDURE dbo.sp_User_RecordLoginSuccess
    @UserId  INT,
    @NewHash NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET FailedLoginCount = 0,
        LockoutUntil = NULL,
        LastLoginAt = SYSDATETIME(),
        PasswordHash = ISNULL(@NewHash, PasswordHash)
    WHERE UserId = @UserId;
END
GO

/* 1f. Cập nhật mật khẩu mới (AuthService đã kiểm tra mật khẩu hiện tại trước khi gọi) */
CREATE OR ALTER PROCEDURE dbo.sp_User_ChangePassword
    @UserId  INT,
    @NewHash NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Msg NVARCHAR(2048);
    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId AND IsActive = 1)
    BEGIN
        SET @Msg = N'Tài khoản không tồn tại hoặc đã bị vô hiệu hóa.';
        THROW 51070, @Msg, 1;
    END

    UPDATE dbo.Users
    SET PasswordHash = @NewHash
    WHERE UserId = @UserId;
END
GO

/* ---------- 2. Đăng ký / gia hạn gói tập + ghi nhận thanh toán ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Membership_Register
    @MemberId        INT,
    @PackageId       INT,
    @StartDate       DATE = NULL,
    @AmountPaid      DECIMAL(18,0) = NULL,
    @PaymentMethod   NVARCHAR(20) = N'Cash',
    @Notes           NVARCHAR(300) = NULL,
    @CreatedBy       INT = NULL,
    @NewMembershipId INT OUTPUT,
    @PaymentId       INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS date);
    DECLARE @MemberStatus NVARCHAR(20);
    DECLARE @PackageActive BIT;
    DECLARE @DurationDays INT;
    DECLARE @Price DECIMAL(18,0);
    DECLARE @EndDate DATE;
    DECLARE @Msg NVARCHAR(2048);
    DECLARE @PaymentType NVARCHAR(20);

    IF @StartDate IS NULL SET @StartDate = @Today;

    IF @PaymentMethod NOT IN (N'Cash', N'BankTransfer', N'Card', N'EWallet')
    BEGIN
        SET @Msg = N'Phương thức thanh toán không hợp lệ.';
        THROW 51017, @Msg, 1;
    END

    SELECT @MemberStatus = Status FROM dbo.Members WHERE MemberId = @MemberId;
    IF @MemberStatus IS NULL
    BEGIN
        SET @Msg = N'Hội viên không tồn tại.';
        THROW 51010, @Msg, 1;
    END
    IF @MemberStatus <> N'Active'
    BEGIN
        SET @Msg = N'Không thể đăng ký gói cho hội viên đang bị khóa hoặc đã nghỉ.';
        THROW 51013, @Msg, 1;
    END

    SELECT @PackageActive = IsActive, @DurationDays = DurationDays, @Price = Price
    FROM dbo.MembershipPackages
    WHERE PackageId = @PackageId;

    IF @PackageActive IS NULL
    BEGIN
        SET @Msg = N'Gói tập không tồn tại.';
        THROW 51011, @Msg, 1;
    END
    IF @PackageActive = 0
    BEGIN
        SET @Msg = N'Gói tập đã ngừng kinh doanh, vui lòng chọn gói khác.';
        THROW 51011, @Msg, 1;
    END

    SET @EndDate = DATEADD(DAY, @DurationDays - 1, @StartDate);

    IF EXISTS (
        SELECT 1 FROM dbo.Memberships ms
        WHERE ms.MemberId = @MemberId
          AND ms.Status = N'Active'
          AND ms.StartDate <= @EndDate
          AND @StartDate <= ms.EndDate
    )
    BEGIN
        SET @Msg = N'Khoảng thời gian của gói mới bị trùng với gói tập khác của hội viên. Hãy chọn ngày bắt đầu khác hoặc dùng chế độ gia hạn nối tiếp.';
        THROW 51012, @Msg, 1;
    END

    IF @AmountPaid IS NULL SET @AmountPaid = @Price;
    IF @AmountPaid < 0
    BEGIN
        SET @Msg = N'Số tiền thanh toán không được âm.';
        THROW 51014, @Msg, 1;
    END

    SET @PaymentType = CASE WHEN EXISTS (SELECT 1 FROM dbo.Memberships WHERE MemberId = @MemberId)
                            THEN N'Renewal' ELSE N'Membership' END;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Memberships (MemberId, PackageId, StartDate, EndDate, AmountPaid, Status, Notes, CreatedBy)
        VALUES (@MemberId, @PackageId, @StartDate, @EndDate, @AmountPaid, N'Active', @Notes, @CreatedBy);

        SET @NewMembershipId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.Payments (MemberId, PaymentType, ReferenceId, Amount, PaymentMethod, Notes, CreatedBy)
        VALUES (@MemberId, @PaymentType, @NewMembershipId, @AmountPaid, @PaymentMethod, @Notes, @CreatedBy);

        SET @PaymentId = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 3. Nâng cấp gói tập (hủy gói hiện tại, kích hoạt gói cao hơn từ hôm nay) ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Membership_Upgrade
    @MembershipId    INT,
    @NewPackageId    INT,
    @AmountPaid      DECIMAL(18,0) = NULL,
    @PaymentMethod   NVARCHAR(20) = N'Cash',
    @Notes           NVARCHAR(300) = NULL,
    @CreatedBy       INT = NULL,
    @NewMembershipId INT OUTPUT,
    @PaymentId       INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS date);
    DECLARE @Msg NVARCHAR(2048);
    DECLARE @MemberId INT, @OldPackageId INT, @OldStart DATE, @OldEnd DATE, @OldStatus NVARCHAR(20), @OldPackageName NVARCHAR(100), @OldPrice DECIMAL(18,0), @OldDuration INT;
    DECLARE @NewPackageName NVARCHAR(100), @NewPrice DECIMAL(18,0), @NewDuration INT, @NewActive BIT;
    DECLARE @NewStart DATE, @NewEnd DATE, @DefaultFee DECIMAL(18,0);

    IF @PaymentMethod NOT IN (N'Cash', N'BankTransfer', N'Card', N'EWallet')
    BEGIN
        SET @Msg = N'Phương thức thanh toán không hợp lệ.';
        THROW 51017, @Msg, 1;
    END

    SELECT
        @MemberId = ms.MemberId, @OldPackageId = ms.PackageId, @OldStart = ms.StartDate, @OldEnd = ms.EndDate, @OldStatus = ms.Status
    FROM dbo.Memberships ms
    WHERE ms.MembershipId = @MembershipId;

    IF @MemberId IS NULL
    BEGIN
        SET @Msg = N'Không tìm thấy gói tập cần nâng cấp.';
        THROW 51060, @Msg, 1;
    END
    IF @OldStatus <> N'Active' OR @Today < @OldStart OR @Today > @OldEnd
    BEGIN
        SET @Msg = N'Chỉ có thể nâng cấp gói tập đang trong thời gian hiệu lực.';
        THROW 51061, @Msg, 1;
    END

    DECLARE @MemberStatus NVARCHAR(20);
    SELECT @MemberStatus = Status FROM dbo.Members WHERE MemberId = @MemberId;
    IF @MemberStatus <> N'Active'
    BEGIN
        SET @Msg = N'Không thể nâng cấp gói cho hội viên đang bị khóa hoặc đã nghỉ.';
        THROW 51013, @Msg, 1;
    END

    SELECT @OldPackageName = PackageName, @OldPrice = Price, @OldDuration = DurationDays
    FROM dbo.MembershipPackages WHERE PackageId = @OldPackageId;

    SELECT @NewPackageName = PackageName, @NewPrice = Price, @NewDuration = DurationDays, @NewActive = IsActive
    FROM dbo.MembershipPackages WHERE PackageId = @NewPackageId;

    IF @NewPackageName IS NULL OR @NewActive = 0
    BEGIN
        SET @Msg = N'Gói tập nâng cấp không tồn tại hoặc đã ngừng kinh doanh.';
        THROW 51062, @Msg, 1;
    END
    IF @NewPackageId = @OldPackageId OR (@NewPrice <= @OldPrice AND @NewDuration <= @OldDuration)
    BEGIN
        SET @Msg = N'Gói mới phải cao hơn gói hiện tại về giá bán hoặc thời hạn.';
        THROW 51063, @Msg, 1;
    END
    IF EXISTS (
        SELECT 1 FROM dbo.Memberships ms
        WHERE ms.MemberId = @MemberId AND ms.MembershipId <> @MembershipId
          AND ms.Status = N'Active' AND ms.EndDate >= @Today
    )
    BEGIN
        SET @Msg = N'Hội viên đang có gói tập khác xếp lịch tiếp theo. Vui lòng xử lý gói đó trước khi nâng cấp.';
        THROW 51064, @Msg, 1;
    END

    SET @NewStart = @Today;
    SET @NewEnd = DATEADD(DAY, @NewDuration - 1, @NewStart);
    SET @DefaultFee = CASE WHEN @NewPrice > @OldPrice THEN @NewPrice - @OldPrice ELSE 0 END;
    IF @AmountPaid IS NULL SET @AmountPaid = @DefaultFee;
    IF @AmountPaid < 0
    BEGIN
        SET @Msg = N'Phí nâng cấp không được âm.';
        THROW 51065, @Msg, 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.Memberships
        SET Status = N'Cancelled',
            Notes = LEFT(ISNULL(Notes + N' | ', N'') + N'Đã nâng cấp lên ' + @NewPackageName, 300)
        WHERE MembershipId = @MembershipId;

        INSERT INTO dbo.Memberships (MemberId, PackageId, StartDate, EndDate, AmountPaid, Status, Notes, CreatedBy)
        VALUES (@MemberId, @NewPackageId, @NewStart, @NewEnd, @NewPrice, N'Active',
                COALESCE(@Notes, N'Nâng cấp từ ' + @OldPackageName + N' lên ' + @NewPackageName), @CreatedBy);

        SET @NewMembershipId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.Payments (MemberId, PaymentType, ReferenceId, Amount, PaymentMethod, Notes, CreatedBy)
        VALUES (@MemberId, N'Upgrade', @NewMembershipId, @AmountPaid, @PaymentMethod,
                N'Nâng cấp gói ' + @OldPackageName + N' → ' + @NewPackageName, @CreatedBy);

        SET @PaymentId = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 4. Hủy gói tập ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Membership_Cancel
    @MembershipId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Status NVARCHAR(20);
    DECLARE @Msg NVARCHAR(2048);

    SELECT @Status = Status FROM dbo.Memberships WHERE MembershipId = @MembershipId;
    IF @Status IS NULL
    BEGIN
        SET @Msg = N'Không tìm thấy gói tập cần hủy.';
        THROW 51015, @Msg, 1;
    END
    IF @Status = N'Cancelled'
    BEGIN
        SET @Msg = N'Gói tập này đã được hủy trước đó.';
        THROW 51016, @Msg, 1;
    END

    UPDATE dbo.Memberships
    SET Status = N'Cancelled'
    WHERE MembershipId = @MembershipId;
END
GO

/* ---------- 5. Điểm danh vào phòng tập ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Member_CheckIn
    @MemberId  INT,
    @Note      NVARCHAR(200) = NULL,
    @CreatedBy INT = NULL,
    @CheckInId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(SYSDATETIME() AS date);
    DECLARE @MemberStatus NVARCHAR(20);
    DECLARE @MembershipId INT;
    DECLARE @EndDate DATE;
    DECLARE @NextStart DATE;
    DECLARE @Msg NVARCHAR(2048);

    SELECT @MemberStatus = Status FROM dbo.Members WHERE MemberId = @MemberId;
    IF @MemberStatus IS NULL
    BEGIN
        SET @Msg = N'Hội viên không tồn tại.';
        THROW 51020, @Msg, 1;
    END
    IF @MemberStatus <> N'Active'
    BEGIN
        SET @Msg = N'Tài khoản hội viên đang bị khóa hoặc đã nghỉ, không thể điểm danh.';
        THROW 51020, @Msg, 1;
    END

    SELECT TOP (1)
        @MembershipId = ms.MembershipId,
        @EndDate = ms.EndDate
    FROM dbo.Memberships ms
    WHERE ms.MemberId = @MemberId
      AND ms.Status = N'Active'
      AND ms.StartDate <= @Today
      AND ms.EndDate >= @Today
    ORDER BY ms.EndDate DESC;

    IF @MembershipId IS NULL
    BEGIN
        SELECT TOP (1) @NextStart = ms.StartDate
        FROM dbo.Memberships ms
        WHERE ms.MemberId = @MemberId
          AND ms.Status = N'Active'
          AND ms.StartDate > @Today
        ORDER BY ms.StartDate;

        IF @NextStart IS NOT NULL
            SET @Msg = N'Gói tập của hội viên chưa bắt đầu (bắt đầu từ ngày ' + CONVERT(NVARCHAR(10), @NextStart, 103) + N').';
        ELSE
            SET @Msg = N'Hội viên không có gói tập còn hiệu lực. Vui lòng gia hạn gói trước khi điểm danh.';
        THROW 51021, @Msg, 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.CheckIns WHERE MemberId = @MemberId AND CheckOutTime IS NULL)
    BEGIN
        SET @Msg = N'Hội viên đang ở trong phòng tập và chưa check-out.';
        THROW 51022, @Msg, 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.CheckIns (MemberId, MembershipId, CheckInTime, Note)
        VALUES (@MemberId, @MembershipId, SYSDATETIME(), @Note);

        SET @CheckInId = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SET @Msg = N'Hội viên đang có lượt check-in chưa check-out.';
            THROW 51022, @Msg, 1;
        END;

        THROW;
    END CATCH
END
GO

/* ---------- 6. Check-out ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Member_CheckOut
    @CheckInId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CheckOutTime DATETIME2(0);
    DECLARE @Msg NVARCHAR(2048);

    SELECT @CheckOutTime = CheckOutTime FROM dbo.CheckIns WHERE CheckInId = @CheckInId;
    IF @CheckOutTime IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.CheckIns WHERE CheckInId = @CheckInId)
    BEGIN
        SET @Msg = N'Không tìm thấy lượt điểm danh.';
        THROW 51023, @Msg, 1;
    END
    IF @CheckOutTime IS NOT NULL
    BEGIN
        SET @Msg = N'Lượt điểm danh này đã được check-out trước đó.';
        THROW 51024, @Msg, 1;
    END

    UPDATE dbo.CheckIns
    SET CheckOutTime = SYSDATETIME()
    WHERE CheckInId = @CheckInId;
END
GO

/* ---------- 7. Tạo hợp đồng huấn luyện cá nhân (PT) + thanh toán ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtContract_Create
    @MemberId      INT,
    @TrainerId     INT,
    @StartDate     DATE = NULL,
    @EndDate       DATE = NULL,
    @TotalSessions INT,
    @Price         DECIMAL(18,0),
    @PaymentMethod NVARCHAR(20) = N'Cash',
    @Notes         NVARCHAR(300) = NULL,
    @CreatedBy     INT = NULL,
    @ContractId    INT OUTPUT,
    @PaymentId     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS date);
    DECLARE @MemberStatus NVARCHAR(20);
    DECLARE @TrainerStatus NVARCHAR(20);
    DECLARE @Msg NVARCHAR(2048);

    IF @PaymentMethod NOT IN (N'Cash', N'BankTransfer', N'Card', N'EWallet')
    BEGIN
        SET @Msg = N'Phương thức thanh toán không hợp lệ.';
        THROW 51017, @Msg, 1;
    END

    IF @StartDate IS NULL SET @StartDate = @Today;
    IF @EndDate IS NULL SET @EndDate = DATEADD(DAY, 89, @StartDate);

    SELECT @MemberStatus = Status FROM dbo.Members WHERE MemberId = @MemberId;
    IF @MemberStatus IS NULL
    BEGIN
        SET @Msg = N'Hội viên không tồn tại.';
        THROW 51030, @Msg, 1;
    END
    IF @MemberStatus <> N'Active'
    BEGIN
        SET @Msg = N'Không thể tạo hợp đồng PT cho hội viên đang bị khóa hoặc đã nghỉ.';
        THROW 51030, @Msg, 1;
    END

    SELECT @TrainerStatus = Status FROM dbo.Trainers WHERE TrainerId = @TrainerId;
    IF @TrainerStatus IS NULL
    BEGIN
        SET @Msg = N'Huấn luyện viên không tồn tại.';
        THROW 51034, @Msg, 1;
    END
    IF @TrainerStatus <> N'Active'
    BEGIN
        SET @Msg = N'Huấn luyện viên hiện không sẵn sàng nhận hợp đồng mới.';
        THROW 51034, @Msg, 1;
    END

    IF @EndDate < @StartDate
    BEGIN
        SET @Msg = N'Ngày kết thúc hợp đồng phải sau hoặc bằng ngày bắt đầu.';
        THROW 51035, @Msg, 1;
    END
    IF @TotalSessions NOT BETWEEN 1 AND 200
    BEGIN
        SET @Msg = N'Số buổi tập phải từ 1 đến 200 buổi.';
        THROW 51036, @Msg, 1;
    END
    IF @Price < 0
    BEGIN
        SET @Msg = N'Giá trị hợp đồng không được âm.';
        THROW 51037, @Msg, 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.PtContracts (MemberId, TrainerId, StartDate, EndDate, TotalSessions, UsedSessions, Price, Status, Notes, CreatedBy)
        VALUES (@MemberId, @TrainerId, @StartDate, @EndDate, @TotalSessions, 0, @Price, N'Active', @Notes, @CreatedBy);

        SET @ContractId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.Payments (MemberId, PaymentType, ReferenceId, Amount, PaymentMethod, Notes, CreatedBy)
        VALUES (@MemberId, N'PT', @ContractId, @Price, @PaymentMethod, N'Thanh toán hợp đồng PT', @CreatedBy);

        SET @PaymentId = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 8. Ghi nhận hoàn thành 1 buổi tập PT (không qua lịch) ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtSession_Complete
    @ContractId      INT,
    @SessionDate     DATETIME2(0) = NULL,
    @DurationMinutes INT = 60,
    @Notes           NVARCHAR(300) = NULL,
    @CreatedBy       INT = NULL,
    @SessionId       INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSDATETIME();
    IF @SessionDate IS NULL SET @SessionDate = @Now;

    DECLARE @Status NVARCHAR(20);
    DECLARE @StartDate DATE;
    DECLARE @EndDate DATE;
    DECLARE @TotalSessions INT;
    DECLARE @UsedSessions INT;
    DECLARE @ScheduledSessions INT;
    DECLARE @Msg NVARCHAR(2048);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT
            @Status = Status,
            @StartDate = StartDate,
            @EndDate = EndDate,
            @TotalSessions = TotalSessions,
            @UsedSessions = UsedSessions
        FROM dbo.PtContracts WITH (UPDLOCK, HOLDLOCK)
        WHERE ContractId = @ContractId;

        IF @Status IS NULL
        BEGIN
            SET @Msg = N'Hợp đồng PT không tồn tại.';
            THROW 51038, @Msg, 1;
        END
        IF @Status <> N'Active'
        BEGIN
            SET @Msg = N'Hợp đồng PT không còn hiệu lực (đã hoàn thành, đã hủy hoặc đã hết hạn).';
            THROW 51031, @Msg, 1;
        END
        IF @UsedSessions >= @TotalSessions
        BEGIN
            SET @Msg = N'Hợp đồng PT đã sử dụng hết số buổi tập.';
            THROW 51031, @Msg, 1;
        END

        SELECT @ScheduledSessions = COUNT(*) FROM dbo.PtSchedules WITH (UPDLOCK, HOLDLOCK)
        WHERE ContractId = @ContractId AND Status = N'Scheduled';
        IF @UsedSessions + @ScheduledSessions >= @TotalSessions
        BEGIN
            SET @Msg = N'Các buổi còn lại của hợp đồng đã được xếp lịch. Vui lòng hoàn thành từ trang Lịch tập PT.';
            THROW 51042, @Msg, 1;
        END

        IF CAST(@SessionDate AS date) > @EndDate
        BEGIN
            SET @Msg = N'Hợp đồng PT đã hết hạn, không thể ghi nhận thêm buổi tập.';
            THROW 51032, @Msg, 1;
        END
        IF CAST(@SessionDate AS date) < @StartDate
        BEGIN
            SET @Msg = N'Ngày tập không được trước ngày bắt đầu hợp đồng.';
            THROW 51033, @Msg, 1;
        END
        IF @SessionDate > DATEADD(MINUTE, 5, @Now)
        BEGIN
            SET @Msg = N'Thời gian buổi tập không được ở tương lai.';
            THROW 51039, @Msg, 1;
        END
        IF @DurationMinutes NOT BETWEEN 15 AND 300
        BEGIN
            SET @Msg = N'Thời lượng buổi tập phải từ 15 đến 300 phút.';
            THROW 51040, @Msg, 1;
        END

        INSERT INTO dbo.PtSessions (ContractId, ScheduleId, SessionDate, DurationMinutes, Notes, CreatedBy)
        VALUES (@ContractId, NULL, @SessionDate, @DurationMinutes, @Notes, @CreatedBy);

        SET @SessionId = CONVERT(INT, SCOPE_IDENTITY());

        UPDATE dbo.PtContracts
        SET UsedSessions = UsedSessions + 1,
            Status = CASE WHEN UsedSessions + 1 >= TotalSessions THEN N'Completed' ELSE Status END
        WHERE ContractId = @ContractId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 9. Xếp lịch tập PT ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtSchedule_Create
    @ContractId      INT,
    @ScheduleDate    DATE = NULL,
    @StartTime       TIME(0),
    @DurationMinutes INT = 60,
    @Room            NVARCHAR(50) = NULL,
    @Notes           NVARCHAR(300) = NULL,
    @CreatedBy       INT = NULL,
    @ScheduleId      INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSDATETIME();
    DECLARE @Msg NVARCHAR(2048);
    IF @ScheduleDate IS NULL SET @ScheduleDate = CAST(@Now AS date);

    IF @DurationMinutes NOT BETWEEN 15 AND 300
    BEGIN
        SET @Msg = N'Thời lượng buổi tập phải từ 15 đến 300 phút.';
        THROW 51054, @Msg, 1;
    END

    DECLARE @StartDateTime DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), @StartTime), CAST(@ScheduleDate AS DATETIME2(0)));
    DECLARE @EndDateTime DATETIME2(0) = DATEADD(MINUTE, @DurationMinutes, @StartDateTime);

    IF @StartDateTime <= @Now
    BEGIN
        SET @Msg = N'Thời gian xếp lịch phải ở tương lai.';
        THROW 51049, @Msg, 1;
    END
    IF CAST(@EndDateTime AS date) <> @ScheduleDate
    BEGIN
        SET @Msg = N'Khung giờ tập vượt quá ngày đã chọn. Vui lòng chọn giờ bắt đầu sớm hơn.';
        THROW 51054, @Msg, 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @MemberId INT, @TrainerId INT, @Status NVARCHAR(20), @StartDate DATE, @EndDate DATE, @Total INT, @Used INT;
        SELECT
            @MemberId = pc.MemberId, @TrainerId = pc.TrainerId, @Status = pc.Status,
            @StartDate = pc.StartDate, @EndDate = pc.EndDate, @Total = pc.TotalSessions, @Used = pc.UsedSessions
        FROM dbo.PtContracts pc WITH (UPDLOCK, HOLDLOCK)
        WHERE pc.ContractId = @ContractId;

        IF @Status IS NULL
        BEGIN
            SET @Msg = N'Hợp đồng PT không tồn tại.';
            THROW 51038, @Msg, 1;
        END
        IF @Status <> N'Active'
        BEGIN
            SET @Msg = N'Hợp đồng PT không còn hiệu lực để xếp lịch.';
            THROW 51047, @Msg, 1;
        END
        IF @ScheduleDate < @StartDate OR @ScheduleDate > @EndDate
        BEGIN
            SET @Msg = N'Ngày tập phải nằm trong thời hạn hợp đồng (' + CONVERT(NVARCHAR(10), @StartDate, 103) + N' - ' + CONVERT(NVARCHAR(10), @EndDate, 103) + N').';
            THROW 51049, @Msg, 1;
        END

        DECLARE @MemberStatus NVARCHAR(20), @TrainerStatus NVARCHAR(20);
        SELECT @MemberStatus = Status FROM dbo.Members WHERE MemberId = @MemberId;
        IF @MemberStatus <> N'Active'
        BEGIN
            SET @Msg = N'Hội viên đang bị khóa hoặc đã nghỉ, không thể xếp lịch tập.';
            THROW 51053, @Msg, 1;
        END
        SELECT @TrainerStatus = Status FROM dbo.Trainers WHERE TrainerId = @TrainerId;
        IF @TrainerStatus <> N'Active'
        BEGIN
            SET @Msg = N'Huấn luyện viên hiện không sẵn sàng nhận lịch tập mới.';
            THROW 51052, @Msg, 1;
        END

        DECLARE @Scheduled INT = (SELECT COUNT(*) FROM dbo.PtSchedules WHERE ContractId = @ContractId AND Status = N'Scheduled');
        IF @Used + @Scheduled >= @Total
        BEGIN
            SET @Msg = N'Hợp đồng không còn buổi trống để xếp lịch (đã tập ' + CAST(@Used AS NVARCHAR(10)) + N'/' + CAST(@Total AS NVARCHAR(10)) + N' buổi, đã xếp lịch ' + CAST(@Scheduled AS NVARCHAR(10)) + N' buổi).';
            THROW 51048, @Msg, 1;
        END

        IF EXISTS (
            SELECT 1 FROM dbo.PtSchedules
            WHERE TrainerId = @TrainerId AND ScheduleDate = @ScheduleDate AND Status = N'Scheduled'
              AND StartTime < CAST(@EndDateTime AS TIME(0)) AND @StartTime < EndTime
        )
        BEGIN
            SET @Msg = N'Khoảng giờ này huấn luyện viên đã có lịch tập khác.';
            THROW 51050, @Msg, 1;
        END

    IF EXISTS (
        SELECT 1 FROM dbo.PtSchedules
        WHERE MemberId = @MemberId AND ScheduleDate = @ScheduleDate AND Status = N'Scheduled'
          AND StartTime < CAST(@EndDateTime AS TIME(0)) AND @StartTime < EndTime
    )
    BEGIN
        SET @Msg = N'Hội viên đã có lịch tập khác trùng khung giờ này.';
        THROW 51051, @Msg, 1;
    END

    SET @Room = NULLIF(LTRIM(RTRIM(@Room)), N'');
    IF @Room IS NOT NULL AND EXISTS (
        SELECT 1 FROM dbo.PtSchedules
        WHERE ScheduleDate = @ScheduleDate AND Status = N'Scheduled'
          AND Room IS NOT NULL AND LTRIM(RTRIM(Room)) = @Room
          AND StartTime < CAST(@EndDateTime AS TIME(0)) AND @StartTime < EndTime
    )
    BEGIN
        SET @Msg = N'Phòng tập "' + @Room + N'" đã có lịch khác trùng khung giờ này.';
        THROW 51055, @Msg, 1;
    END

        INSERT INTO dbo.PtSchedules (ContractId, MemberId, TrainerId, ScheduleDate, StartTime, EndTime, Room, Status, Notes, CreatedBy)
        VALUES (@ContractId, @MemberId, @TrainerId, @ScheduleDate, @StartTime, CAST(@EndDateTime AS TIME(0)), @Room, N'Scheduled', @Notes, @CreatedBy);

        SET @ScheduleId = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 10. Hoàn thành buổi tập theo lịch (tạo PtSession + trừ buổi hợp đồng) ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtSchedule_Complete
    @ScheduleId INT,
    @Notes      NVARCHAR(300) = NULL,
    @CreatedBy  INT = NULL,
    @SessionId  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSDATETIME();
    DECLARE @Msg NVARCHAR(2048);

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ContractId INT, @Status NVARCHAR(20), @ScheduleDate DATE, @StartTime TIME(0), @EndTime TIME(0), @SchedNotes NVARCHAR(300);
        SELECT
            @ContractId = ContractId, @Status = Status, @ScheduleDate = ScheduleDate,
            @StartTime = StartTime, @EndTime = EndTime, @SchedNotes = Notes
        FROM dbo.PtSchedules WITH (UPDLOCK, HOLDLOCK)
        WHERE ScheduleId = @ScheduleId;

        IF @ContractId IS NULL
        BEGIN
            SET @Msg = N'Lịch tập không tồn tại.';
            THROW 51044, @Msg, 1;
        END
        IF @Status <> N'Scheduled'
        BEGIN
            SET @Msg = N'Lịch tập không ở trạng thái chờ hoàn thành.';
            THROW 51045, @Msg, 1;
        END

        DECLARE @SchedDateTime DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), @StartTime), CAST(@ScheduleDate AS DATETIME2(0)));
        IF @SchedDateTime > DATEADD(MINUTE, 15, @Now)
        BEGIN
            SET @Msg = N'Chưa đến giờ tập của lịch này. Chỉ có thể hoàn thành khi đã đến giờ (hoặc trong vòng 15 phút trước giờ bắt đầu).';
            THROW 51046, @Msg, 1;
        END

        DECLARE @CStatus NVARCHAR(20), @Total INT, @Used INT, @CStart DATE, @CEnd DATE;
        SELECT @CStatus = Status, @Total = TotalSessions, @Used = UsedSessions, @CStart = StartDate, @CEnd = EndDate
        FROM dbo.PtContracts WITH (UPDLOCK, HOLDLOCK)
        WHERE ContractId = @ContractId;

        IF @CStatus <> N'Active'
        BEGIN
            SET @Msg = N'Hợp đồng PT không còn hiệu lực.';
            THROW 51047, @Msg, 1;
        END
        IF @Used >= @Total
        BEGIN
            SET @Msg = N'Hợp đồng PT đã sử dụng hết số buổi tập.';
            THROW 51031, @Msg, 1;
        END
        IF @ScheduleDate > @CEnd
        BEGIN
            SET @Msg = N'Hợp đồng PT đã hết hạn, không thể ghi nhận buổi tập.';
            THROW 51032, @Msg, 1;
        END
        IF @ScheduleDate < @CStart
        BEGIN
            SET @Msg = N'Ngày tập không được trước ngày bắt đầu hợp đồng.';
            THROW 51033, @Msg, 1;
        END

        INSERT INTO dbo.PtSessions (ContractId, ScheduleId, SessionDate, DurationMinutes, Notes, CreatedBy)
        VALUES (@ContractId, @ScheduleId, @SchedDateTime, DATEDIFF(MINUTE, @StartTime, @EndTime), COALESCE(@Notes, @SchedNotes), @CreatedBy);

        SET @SessionId = CONVERT(INT, SCOPE_IDENTITY());

        UPDATE dbo.PtContracts
        SET UsedSessions = UsedSessions + 1,
            Status = CASE WHEN UsedSessions + 1 >= TotalSessions THEN N'Completed' ELSE Status END
        WHERE ContractId = @ContractId;

        UPDATE dbo.PtSchedules
        SET Status = N'Completed', UpdatedAt = SYSDATETIME()
        WHERE ScheduleId = @ScheduleId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 11. Hủy lịch tập PT ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtSchedule_Cancel
    @ScheduleId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Status NVARCHAR(20);
    DECLARE @Msg NVARCHAR(2048);

    SELECT @Status = Status FROM dbo.PtSchedules WHERE ScheduleId = @ScheduleId;
    IF @Status IS NULL
    BEGIN
        SET @Msg = N'Lịch tập không tồn tại.';
        THROW 51044, @Msg, 1;
    END
    IF @Status <> N'Scheduled'
    BEGIN
        SET @Msg = N'Chỉ có thể hủy lịch tập đang ở trạng thái chờ hoàn thành.';
        THROW 51045, @Msg, 1;
    END

    UPDATE dbo.PtSchedules
    SET Status = N'Cancelled', UpdatedAt = SYSDATETIME()
    WHERE ScheduleId = @ScheduleId;
END
GO

/* ---------- 12. Hủy hợp đồng PT ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_PtContract_Cancel
    @ContractId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Status NVARCHAR(20);
    DECLARE @Msg NVARCHAR(2048);

    SELECT @Status = Status FROM dbo.PtContracts WHERE ContractId = @ContractId;
    IF @Status IS NULL
    BEGIN
        SET @Msg = N'Hợp đồng PT không tồn tại.';
        THROW 51038, @Msg, 1;
    END
    IF @Status <> N'Active'
    BEGIN
        SET @Msg = N'Chỉ có thể hủy hợp đồng PT đang ở trạng thái hiệu lực.';
        THROW 51041, @Msg, 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.PtContracts
        SET Status = N'Cancelled'
        WHERE ContractId = @ContractId;

        /* Giải phóng các lịch tập đang chờ của hợp đồng để HLV không bị chiếm khung giờ */
        UPDATE dbo.PtSchedules
        SET Status = N'Cancelled', UpdatedAt = SYSDATETIME()
        WHERE ContractId = @ContractId AND Status = N'Scheduled';

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------- 13. Báo cáo: tổng hợp KPI theo khoảng thời gian (doanh thu từ Payments) ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Report_GetSummary
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDateTime DATETIME2(0) = CAST(@FromDate AS DATETIME2(0));
    DECLARE @ToExclusive  DATETIME2(0) = CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0));

    ;WITH Kpi AS
    (
        SELECT
            ISNULL((SELECT SUM(Amount) FROM dbo.Payments
                    WHERE PaymentType <> N'PT' AND Status = N'Completed'
                      AND PaidAt >= @FromDateTime AND PaidAt < @ToExclusive), 0) AS MembershipRevenue,
            ISNULL((SELECT SUM(Amount) FROM dbo.Payments
                    WHERE PaymentType = N'PT' AND Status = N'Completed'
                      AND PaidAt >= @FromDateTime AND PaidAt < @ToExclusive), 0) AS PtRevenue,
            (SELECT COUNT(*) FROM dbo.Members WHERE JoinDate BETWEEN @FromDate AND @ToDate) AS NewMembers,
            (SELECT COUNT(*) FROM dbo.CheckIns WHERE CheckInTime >= @FromDateTime AND CheckInTime < @ToExclusive) AS CheckIns,
            (SELECT COUNT(*) FROM dbo.PtSessions WHERE SessionDate >= @FromDateTime AND SessionDate < @ToExclusive) AS PtSessions,
            ISNULL((SELECT CAST(AVG(CAST(DATEDIFF(MINUTE, CheckInTime, CheckOutTime) AS DECIMAL(10,1))) AS DECIMAL(10,1))
                    FROM dbo.CheckIns
                    WHERE CheckOutTime IS NOT NULL AND CheckInTime >= @FromDateTime AND CheckInTime < @ToExclusive), 0) AS AvgDurationMinutes
    )
    SELECT
        MembershipRevenue,
        PtRevenue,
        MembershipRevenue + PtRevenue AS TotalRevenue,
        NewMembers,
        CheckIns,
        PtSessions,
        AvgDurationMinutes
    FROM Kpi;
END
GO

/* ---------- 14. Báo cáo: doanh thu theo gói tập (từ Payments, GROUP BY) ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Report_GetRevenueByPackage
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDateTime DATETIME2(0) = CAST(@FromDate AS DATETIME2(0));
    DECLARE @ToExclusive  DATETIME2(0) = CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0));

    SELECT
        p.PackageId,
        p.PackageCode,
        p.PackageName,
        COUNT(DISTINCT ms.MembershipId) AS SoldCount,
        SUM(pay.Amount) AS Revenue
    FROM dbo.Payments pay
    JOIN dbo.Memberships ms ON ms.MembershipId = pay.ReferenceId
    JOIN dbo.MembershipPackages p ON p.PackageId = ms.PackageId
    WHERE pay.PaymentType IN (N'Membership', N'Renewal', N'Upgrade')
      AND pay.Status = N'Completed'
      AND pay.PaidAt >= @FromDateTime
      AND pay.PaidAt < @ToExclusive
    GROUP BY p.PackageId, p.PackageCode, p.PackageName
    ORDER BY Revenue DESC, p.PackageName;
END
GO

/* ---------- 15. Báo cáo: top huấn luyện viên theo buổi tập ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Report_GetTopTrainers
    @FromDate DATE,
    @ToDate   DATE,
    @Top      INT = 5
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDateTime DATETIME2(0) = CAST(@FromDate AS DATETIME2(0));
    DECLARE @ToExclusive  DATETIME2(0) = CAST(DATEADD(DAY, 1, @ToDate) AS DATETIME2(0));

    SELECT TOP (@Top)
        t.TrainerId,
        t.TrainerCode,
        t.FullName,
        t.Specialization,
        COUNT(s.SessionId) AS Sessions,
        ISNULL(SUM(s.DurationMinutes), 0) AS Minutes
    FROM dbo.Trainers t
    LEFT JOIN dbo.PtContracts pc ON pc.TrainerId = t.TrainerId
    LEFT JOIN dbo.PtSessions s ON s.ContractId = pc.ContractId
                              AND s.SessionDate >= @FromDateTime
                              AND s.SessionDate < @ToExclusive
    GROUP BY t.TrainerId, t.TrainerCode, t.FullName, t.Specialization
    ORDER BY Sessions DESC, Minutes DESC, t.FullName;
END
GO

/* ---------- 17. Hoàn tiền giao dịch thanh toán ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_Payment_Refund
    @PaymentId  INT,
    @Reason     NVARCHAR(300) = NULL,
    @RefundedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Msg NVARCHAR(2048);
    DECLARE @Status NVARCHAR(20);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Status = Status
        FROM dbo.Payments WITH (UPDLOCK, HOLDLOCK)
        WHERE PaymentId = @PaymentId;

        IF @Status IS NULL
        BEGIN
            SET @Msg = N'Giao dịch thanh toán không tồn tại.';
            THROW 51080, @Msg, 1;
        END
        IF @Status = N'Refunded'
        BEGIN
            SET @Msg = N'Giao dịch này đã được hoàn tiền trước đó.';
            THROW 51081, @Msg, 1;
        END

        UPDATE dbo.Payments
        SET Status       = N'Refunded',
            RefundedAt   = SYSDATETIME(),
            RefundAmount = Amount,
            RefundReason = NULLIF(LTRIM(RTRIM(@Reason)), N''),
            RefundedBy   = @RefundedBy
        WHERE PaymentId = @PaymentId
          AND Status = N'Completed';

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Msg = N'Giao dịch này đã được hoàn tiền trước đó.';
            THROW 51081, @Msg, 1;
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
