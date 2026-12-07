/* =====================================================================
   12_sp_vanban.sql — Module quan tri Danh muc Van ban quy dinh (Agent B)
   Chi tao stored procedure. KHONG tao/sua bang dbo.VanBanQuyDinh (da co
   san trong database\01_schema.sql). Target: SQL Server 2016+.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_VanBanQuyDinh_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_VanBanQuyDinh_GetList;
IF OBJECT_ID(N'dbo.sp_VanBanQuyDinh_Upsert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_VanBanQuyDinh_Upsert;
GO

CREATE PROCEDURE dbo.sp_VanBanQuyDinh_GetList
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile
    FROM dbo.VanBanQuyDinh
    ORDER BY Ma;
END
GO

/* Them moi hoac cap nhat theo Ma (UNIQUE) - man hinh quan tri chi can 1 form
   them/sua, nguoi dung nhap dung Ma cu de cap nhat. */
CREATE PROCEDURE dbo.sp_VanBanQuyDinh_Upsert
    @Ma             NVARCHAR(30),
    @TenVanBan      NVARCHAR(500),
    @SoHieu         NVARCHAR(100)   = NULL,
    @NgayHieuLuc    DATE            = NULL,
    @DuongDanFile   NVARCHAR(1000)  = NULL,
    @Id             BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = @Ma)
    BEGIN
        UPDATE dbo.VanBanQuyDinh
        SET TenVanBan = @TenVanBan,
            SoHieu = @SoHieu,
            NgayHieuLuc = @NgayHieuLuc,
            DuongDanFile = @DuongDanFile
        WHERE Ma = @Ma;

        SET @Id = (SELECT Id FROM dbo.VanBanQuyDinh WHERE Ma = @Ma);
    END
    ELSE
    BEGIN
        INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile)
        VALUES (@Ma, @TenVanBan, @SoHieu, @NgayHieuLuc, @DuongDanFile);

        SET @Id = SCOPE_IDENTITY();
    END
END
GO

PRINT N'12_sp_vanban.sql: Da tao xong 2 stored procedure cho module Van ban quy dinh.';
GO
