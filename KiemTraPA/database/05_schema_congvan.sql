/* =====================================================================
   05_schema_congvan.sql
   Bo sung cac truong cong van 2 cap (don vi gui -> PTC1 phe duyet) vao
   bang PhuongAn (CLAUDE.md muc 13.1 - du lieu PA mau thuc te). Chi ALTER
   TABLE them cot NULL duoc, KHONG sua lai 01_schema.sql.

   Luu y thu tu chay: 14_sp_phuongan.sql (sp_PhuongAn_Insert/Update/GetById)
   da tham chieu san cac cot nay - SQL Server hoan toan cho phep CREATE
   PROCEDURE truoc khi cot ton tai (deferred name resolution), script nay
   (20) chi can chay truoc LUC THUC THI cac SP do trong thuc te, khong
   bat buoc chay truoc khi 14 duoc CREATE.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.PhuongAn', N'SoCongVanDonVi') IS NULL
    ALTER TABLE dbo.PhuongAn ADD SoCongVanDonVi NVARCHAR(50) NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'NgayCongVanDonVi') IS NULL
    ALTER TABLE dbo.PhuongAn ADD NgayCongVanDonVi DATE NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'SoCongVanPheDuyet') IS NULL
    ALTER TABLE dbo.PhuongAn ADD SoCongVanPheDuyet NVARCHAR(50) NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'NgayPheDuyet') IS NULL
    ALTER TABLE dbo.PhuongAn ADD NgayPheDuyet DATE NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'NguoiKyPheDuyet') IS NULL
    ALTER TABLE dbo.PhuongAn ADD NguoiKyPheDuyet NVARCHAR(255) NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'ChucVuKy') IS NULL
    ALTER TABLE dbo.PhuongAn ADD ChucVuKy NVARCHAR(255) NULL;
GO
IF COL_LENGTH(N'dbo.PhuongAn', N'PhongBanXuLy') IS NULL
    ALTER TABLE dbo.PhuongAn ADD PhongBanXuLy NVARCHAR(100) NULL;
GO

PRINT N'05_schema_congvan.sql: Da them 7 cot cong van 2 cap vao bang PhuongAn.';
GO
