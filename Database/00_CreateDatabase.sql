/* ============================================================
   GymPro - Tạo cơ sở dữ liệu (idempotent)
   Chạy trên SQL Server Express / Developer / Enterprise
   ============================================================ */
IF DB_ID(N'GymProDB') IS NULL
BEGIN
    PRINT N'Đang tạo cơ sở dữ liệu GymProDB...';
    CREATE DATABASE [GymProDB];
END
ELSE
    PRINT N'Cơ sở dữ liệu GymProDB đã tồn tại.';
GO
