/* =====================================================================
   10_sp_core.sql
   Stored procedure cho phan "core" do Agent A phu trach:
   - Danh muc DonVi
   - TaiKhoan (dang nhap)
   - NhatKyThaoTac (audit)
   Cac module khac (PhuongAn, TieuChi, DanhGia...) tu viet SP rieng
   trong file SP rieng cua ho (vi du database\20_sp_phuongan.sql),
   KHONG dua vao file nay va KHONG sua 01_schema.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   sp_DonVi_GetList : lay danh sach don vi (danh muc dropdown / quan tri)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_DonVi_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DonVi_GetList;
GO
CREATE PROCEDURE dbo.sp_DonVi_GetList
    @ChiLayHieuLuc BIT = NULL  -- NULL: lay tat ca; 1: chi lay don vi con hieu luc
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  Id, Ma, Ten, CapDonVi, HieuLuc
    FROM    dbo.DonVi
    WHERE   (@ChiLayHieuLuc IS NULL OR HieuLuc = @ChiLayHieuLuc)
    ORDER BY Ten ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_DonVi_Upsert : them moi (Id = 0/NULL) hoac cap nhat don vi
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_DonVi_Upsert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DonVi_Upsert;
GO
CREATE PROCEDURE dbo.sp_DonVi_Upsert
    @Id         BIGINT = NULL,
    @Ma         NVARCHAR(50),
    @Ten        NVARCHAR(255),
    @CapDonVi   NVARCHAR(50) = NULL,
    @HieuLuc    BIT = 1,
    @NewId      BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @Id IS NULL OR @Id = 0
    BEGIN
        INSERT INTO dbo.DonVi (Ma, Ten, CapDonVi, HieuLuc)
        VALUES (@Ma, @Ten, @CapDonVi, @HieuLuc);

        SET @NewId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.DonVi
        SET     Ma = @Ma,
                Ten = @Ten,
                CapDonVi = @CapDonVi,
                HieuLuc = @HieuLuc
        WHERE   Id = @Id;

        SET @NewId = @Id;
    END
END
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_GetByTenDangNhap : lay tai khoan theo ten dang nhap (dung
   cho man hinh dang nhap)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_GetByTenDangNhap', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_GetByTenDangNhap;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_GetByTenDangNhap
    @TenDangNhap NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  tk.Id, tk.HoTen, tk.Email, tk.TenDangNhap, tk.MatKhauHash, tk.MatKhauSalt,
            tk.VaiTro, tk.DonViId, tk.HieuLuc, tk.NgayTao,
            dv.Ten AS TenDonVi
    FROM    dbo.TaiKhoan tk
            LEFT JOIN dbo.DonVi dv ON dv.Id = tk.DonViId
    WHERE   tk.TenDangNhap = @TenDangNhap;
END
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_Insert : tao tai khoan moi (dung luc seed admin hoac Admin
   tao nguoi dung moi)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_Insert;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_Insert
    @HoTen          NVARCHAR(255),
    @Email          NVARCHAR(255),
    @TenDangNhap    NVARCHAR(100),
    @MatKhauHash    NVARCHAR(255),
    @MatKhauSalt    NVARCHAR(255),
    @VaiTro         NVARCHAR(50),
    @DonViId        BIGINT = NULL,
    @NewId          BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap = @TenDangNhap OR Email = @Email)
    BEGIN
        RAISERROR(N'Ten dang nhap hoac Email da ton tai.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.TaiKhoan (HoTen, Email, TenDangNhap, MatKhauHash, MatKhauSalt, VaiTro, DonViId, HieuLuc, NgayTao)
    VALUES (@HoTen, @Email, @TenDangNhap, @MatKhauHash, @MatKhauSalt, @VaiTro, @DonViId, 1, GETDATE());

    SET @NewId = SCOPE_IDENTITY();
END
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_UpdateHieuLuc : khoa/mo khoa tai khoan
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_UpdateHieuLuc', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_UpdateHieuLuc;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_UpdateHieuLuc
    @Id         BIGINT,
    @HieuLuc    BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TaiKhoan
    SET     HieuLuc = @HieuLuc
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_NhatKyThaoTac_Insert : ghi nhat ky thao tac (audit trail)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_NhatKyThaoTac_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_NhatKyThaoTac_Insert;
GO
CREATE PROCEDURE dbo.sp_NhatKyThaoTac_Insert
    @TaiKhoanId     BIGINT = NULL,
    @HanhDong       NVARCHAR(255),
    @DoiTuong       NVARCHAR(255) = NULL,
    @DoiTuongId     BIGINT = NULL,
    @ChiTiet        NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.NhatKyThaoTac (TaiKhoanId, HanhDong, DoiTuong, DoiTuongId, ThoiGian, ChiTiet)
    VALUES (@TaiKhoanId, @HanhDong, @DoiTuong, @DoiTuongId, GETDATE(), @ChiTiet);
END
GO

PRINT N'10_sp_core.sql: Da tao xong 6 stored procedure core.';
GO
