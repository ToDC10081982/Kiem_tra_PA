/* =====================================================================
   18_sp_taikhoan_bosung.sql
   Bo sung stored procedure cho man hinh quan tri Tai khoan (menu "Tài
   khoản" trong _Layout.cshtml, truoc day chua co Controller/SP tuong ung).
   Khong sua 01_schema.sql, khong sua lai cac SP da co trong 10_sp_core.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_GetList : danh sach tai khoan cho man hinh quan tri (khong
   tra ve MatKhauHash/MatKhauSalt o day - Controller se khong map 2 cot
   nay ra JSON cho client du SP co tra ve)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_GetList;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_GetList
    @DonViId BIGINT = NULL,
    @ChiLayHieuLuc BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  tk.Id, tk.HoTen, tk.Email, tk.TenDangNhap,
            tk.MatKhauHash, tk.MatKhauSalt, -- Controller khong tra 2 cot nay ra JSON
            tk.VaiTro, tk.DonViId, tk.HieuLuc, tk.NgayTao,
            dv.Ten AS TenDonVi
    FROM    dbo.TaiKhoan tk
            LEFT JOIN dbo.DonVi dv ON dv.Id = tk.DonViId
    WHERE   (@DonViId IS NULL OR tk.DonViId = @DonViId)
            AND (@ChiLayHieuLuc IS NULL OR tk.HieuLuc = @ChiLayHieuLuc)
    ORDER BY tk.HoTen ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_UpdateVaiTro : Admin doi vai tro / don vi cua 1 tai khoan
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_UpdateVaiTro', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_UpdateVaiTro;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_UpdateVaiTro
    @Id         BIGINT,
    @VaiTro     NVARCHAR(50),
    @DonViId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TaiKhoan
    SET     VaiTro = @VaiTro,
            DonViId = @DonViId
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_TaiKhoan_UpdatePassword : Admin dat lai mat khau cho 1 tai khoan
   (hash/salt da duoc tinh san o C# bang ClaimsHelper.Hash/GenerateSalt,
   SP chi luu, khong tu tinh hash)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_TaiKhoan_UpdatePassword', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TaiKhoan_UpdatePassword;
GO
CREATE PROCEDURE dbo.sp_TaiKhoan_UpdatePassword
    @Id             BIGINT,
    @MatKhauHash    NVARCHAR(255),
    @MatKhauSalt    NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TaiKhoan
    SET     MatKhauHash = @MatKhauHash,
            MatKhauSalt = @MatKhauSalt
    WHERE   Id = @Id;
END
GO

PRINT N'18_sp_taikhoan_bosung.sql: Da tao xong 3 stored procedure bo sung cho quan tri Tai khoan.';
GO
