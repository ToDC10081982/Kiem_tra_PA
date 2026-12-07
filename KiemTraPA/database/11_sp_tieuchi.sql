/* =====================================================================
   11_sp_tieuchi.sql — Module quan tri Danh muc Tieu chi (Agent B)
   Chi tao stored procedure. KHONG tao/sua bang dbo.TieuChi (da co san trong
   database\01_schema.sql). Quy uoc ten: sp_{Bang}_{HanhDong}, giong cach
   dat ten cua cac module khac trong cay nay (xem 10_sp_core.sql,
   15_sp_danhgia.sql, 16_sp_dashboard.sql, 17_sp_baocao.sql).
   Target: SQL Server 2016+.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_TieuChi_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_GetList;
IF OBJECT_ID(N'dbo.sp_TieuChi_GetActive', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_GetActive;
IF OBJECT_ID(N'dbo.sp_TieuChi_GetById', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_GetById;
IF OBJECT_ID(N'dbo.sp_TieuChi_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_Insert;
IF OBJECT_ID(N'dbo.sp_TieuChi_Update', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_Update;
IF OBJECT_ID(N'dbo.sp_TieuChi_SetHieuLuc', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TieuChi_SetHieuLuc;
GO

/* ---------------------------------------------------------------------
   Danh sach Tieu chi theo bo loc Nhom / NguonApDung / HieuLuc - man hinh
   quan tri (Views\TieuChi\Index.cshtml). Tham so NULL = khong loc theo cot do.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_TieuChi_GetList
    @Nhom           NVARCHAR(10)  = NULL,
    @NguonApDung    NVARCHAR(50)  = NULL,
    @HieuLuc        BIT           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh,
           DeXuat, DieuKienApDung, ThuTu, PhienBan, HieuLuc
    FROM dbo.TieuChi
    WHERE (@Nhom IS NULL OR Nhom = @Nhom)
      AND (@NguonApDung IS NULL OR NguonApDung = @NguonApDung)
      AND (@HieuLuc IS NULL OR HieuLuc = @HieuLuc)
    ORDER BY Nhom, ThuTu, Ma;
END
GO

/* ---------------------------------------------------------------------
   Chi lay Tieu chi dang HieuLuc = 1 (khong loc dieu kien ap dung theo ho
   so - viec do do sp_DanhGia_TieuChiApDung_GetByPhuongAnId trong
   15_sp_danhgia.sql dam nhiem). Dung cho man hinh quan tri can liet ke
   toan bo tieu chi dang hieu luc (vi du dropdown chon tieu chi).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_TieuChi_GetActive
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh,
           DeXuat, DieuKienApDung, ThuTu, PhienBan, HieuLuc
    FROM dbo.TieuChi
    WHERE HieuLuc = 1
    ORDER BY Nhom, ThuTu, Ma;
END
GO

CREATE PROCEDURE dbo.sp_TieuChi_GetById
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh,
           DeXuat, DieuKienApDung, ThuTu, PhienBan, HieuLuc
    FROM dbo.TieuChi
    WHERE Id = @Id;
END
GO

CREATE PROCEDURE dbo.sp_TieuChi_Insert
    @Ma             NVARCHAR(30),
    @Nhom           NVARCHAR(10),
    @TenNhom        NVARCHAR(255)  = NULL,
    @NoiDung        NVARCHAR(MAX),
    @DieuKhoanCanCu NVARCHAR(500)  = NULL,
    @NguonApDung    NVARCHAR(50),
    @MucDoMacDinh   NVARCHAR(20),
    @DeXuat         BIT            = 0,
    @DieuKienApDung NVARCHAR(255)  = NULL,
    @ThuTu          INT            = 0,
    @NewId          BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh,
                             DeXuat, DieuKienApDung, ThuTu)
    VALUES (@Ma, @Nhom, @TenNhom, @NoiDung, @DieuKhoanCanCu, @NguonApDung, @MucDoMacDinh,
            @DeXuat, @DieuKienApDung, @ThuTu);
    SET @NewId = SCOPE_IDENTITY();
END
GO

/* Cap nhat noi dung tieu chi. Tang PhienBan moi lan sua de truy vet (xem
   DanhGia.PhienBanTieuChi - bien ban danh gia cu van tham chieu dung
   phien ban tieu chi tai thoi diem danh gia). */
CREATE PROCEDURE dbo.sp_TieuChi_Update
    @Id             BIGINT,
    @TenNhom        NVARCHAR(255)  = NULL,
    @NoiDung        NVARCHAR(MAX),
    @DieuKhoanCanCu NVARCHAR(500)  = NULL,
    @NguonApDung    NVARCHAR(50),
    @MucDoMacDinh   NVARCHAR(20),
    @DeXuat         BIT,
    @DieuKienApDung NVARCHAR(255)  = NULL,
    @ThuTu          INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.TieuChi
    SET TenNhom = @TenNhom,
        NoiDung = @NoiDung,
        DieuKhoanCanCu = @DieuKhoanCanCu,
        NguonApDung = @NguonApDung,
        MucDoMacDinh = @MucDoMacDinh,
        DeXuat = @DeXuat,
        DieuKienApDung = @DieuKienApDung,
        ThuTu = @ThuTu,
        PhienBan = PhienBan + 1
    WHERE Id = @Id;
END
GO

/* Bat/tat hieu luc (khong doi noi dung) - dung cho nut "Ngung ap dung / Kich hoat lai". */
CREATE PROCEDURE dbo.sp_TieuChi_SetHieuLuc
    @Id         BIGINT,
    @HieuLuc    BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.TieuChi SET HieuLuc = @HieuLuc WHERE Id = @Id;
END
GO

PRINT N'11_sp_tieuchi.sql: Da tao xong 6 stored procedure cho module Tieu chi.';
GO
