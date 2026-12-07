/* =====================================================================
   13_sp_doicongtac.sql
   Stored procedure cho module Doi cong tac (Agent: Doi cong tac + Ho so
   phuong an). Chi doc schema tu 01_schema.sql (bang DoiCongTac,
   DoiCongTac_NhanSu), KHONG tao/sua bang o day.
   Target: SQL Server 2016+.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_DoiCongTac_NhanSu_ReplaceAll', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_NhanSu_ReplaceAll;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_NhanSu_GetByDoiId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_NhanSu_GetByDoiId;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_SetHieuLuc', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_SetHieuLuc;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_Update', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_Update;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_Insert;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_GetById', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_GetById;
IF OBJECT_ID(N'dbo.sp_DoiCongTac_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DoiCongTac_GetList;
GO

IF TYPE_ID(N'dbo.tt_DoiCongTac_NhanSu') IS NOT NULL DROP TYPE dbo.tt_DoiCongTac_NhanSu;
GO
CREATE TYPE dbo.tt_DoiCongTac_NhanSu AS TABLE
(
    HoTen       NVARCHAR(255)   NOT NULL,
    ChucVu      NVARCHAR(100)   NULL,
    SoCCCD      NVARCHAR(50)    NULL
);
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_GetList : danh sach doi cong tac (man quan tri + dropdown
   man nhap Phuong An). @ChiLayHieuLuc NULL = lay tat ca.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_GetList
    @ChiLayHieuLuc  BIT             = NULL,
    @DonViId        BIGINT          = NULL,
    @LoaiDoi        NVARCHAR(20)    = NULL,
    @TuKhoa         NVARCHAR(255)   = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  d.Id, d.Ten, d.DonViId, dv.Ten AS TenDonVi, d.TruongDoi, d.SoNguoi,
            d.LoaiDoi, d.DienThoai, d.HieuLuc, d.NgayTao
    FROM    dbo.DoiCongTac d
            LEFT JOIN dbo.DonVi dv ON dv.Id = d.DonViId
    WHERE   (@ChiLayHieuLuc IS NULL OR d.HieuLuc = @ChiLayHieuLuc)
      AND   (@DonViId IS NULL OR d.DonViId = @DonViId)
      AND   (@LoaiDoi IS NULL OR d.LoaiDoi = @LoaiDoi)
      AND   (@TuKhoa IS NULL OR LTRIM(RTRIM(@TuKhoa)) = N''
             OR d.Ten LIKE N'%' + @TuKhoa + N'%'
             OR d.TruongDoi LIKE N'%' + @TuKhoa + N'%')
    ORDER BY d.Ten ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_GetById : 1 doi cong tac (man sua)
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_GetById
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  d.Id, d.Ten, d.DonViId, dv.Ten AS TenDonVi, d.TruongDoi, d.SoNguoi,
            d.LoaiDoi, d.DienThoai, d.HieuLuc, d.NgayTao
    FROM    dbo.DoiCongTac d
            LEFT JOIN dbo.DonVi dv ON dv.Id = d.DonViId
    WHERE   d.Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_Insert : tao doi cong tac moi
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_Insert
    @Ten        NVARCHAR(255),
    @DonViId    BIGINT          = NULL,
    @TruongDoi  NVARCHAR(255)   = NULL,
    @SoNguoi    INT             = NULL,
    @LoaiDoi    NVARCHAR(20),
    @DienThoai  NVARCHAR(50)    = NULL,
    @NewId      BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @LoaiDoi NOT IN (N'NoiBo', N'NhaThau')
        THROW 50301, N'Loại đội công tác không hợp lệ (NoiBo/NhaThau).', 1;
    IF LTRIM(RTRIM(ISNULL(@Ten, N''))) = N''
        THROW 50302, N'Tên đội công tác không được để trống.', 1;

    INSERT INTO dbo.DoiCongTac (Ten, DonViId, TruongDoi, SoNguoi, LoaiDoi, DienThoai, HieuLuc, NgayTao)
    VALUES (@Ten, @DonViId, @TruongDoi, @SoNguoi, @LoaiDoi, @DienThoai, 1, GETDATE());

    SET @NewId = SCOPE_IDENTITY();
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_Update : sua thong tin doi cong tac (khong doi HieuLuc o day)
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_Update
    @Id         BIGINT,
    @Ten        NVARCHAR(255),
    @DonViId    BIGINT          = NULL,
    @TruongDoi  NVARCHAR(255)   = NULL,
    @SoNguoi    INT             = NULL,
    @LoaiDoi    NVARCHAR(20),
    @DienThoai  NVARCHAR(50)    = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.DoiCongTac WHERE Id = @Id)
        THROW 50303, N'Không tìm thấy đội công tác.', 1;
    IF @LoaiDoi NOT IN (N'NoiBo', N'NhaThau')
        THROW 50301, N'Loại đội công tác không hợp lệ (NoiBo/NhaThau).', 1;
    IF LTRIM(RTRIM(ISNULL(@Ten, N''))) = N''
        THROW 50302, N'Tên đội công tác không được để trống.', 1;

    UPDATE dbo.DoiCongTac
    SET     Ten = @Ten,
            DonViId = @DonViId,
            TruongDoi = @TruongDoi,
            SoNguoi = @SoNguoi,
            LoaiDoi = @LoaiDoi,
            DienThoai = @DienThoai
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_SetHieuLuc : khoa/mo khoa doi cong tac
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_SetHieuLuc
    @Id         BIGINT,
    @HieuLuc    BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.DoiCongTac
    SET     HieuLuc = @HieuLuc
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_NhanSu_GetByDoiId : danh sach nhan su cua 1 doi
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_NhanSu_GetByDoiId
    @DoiCongTacId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  Id, DoiCongTacId, HoTen, ChucVu, SoCCCD
    FROM    dbo.DoiCongTac_NhanSu
    WHERE   DoiCongTacId = @DoiCongTacId
    ORDER BY Id ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_DoiCongTac_NhanSu_ReplaceAll : thay toan bo danh sach nhan su cua 1 doi
   (xoa het, insert lai) trong 1 transaction - cung mau voi
   sp_DanhGia_ChiTiet_ReplaceAll (15_sp_danhgia.sql).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DoiCongTac_NhanSu_ReplaceAll
    @DoiCongTacId   BIGINT,
    @NhanSu         dbo.tt_DoiCongTac_NhanSu READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF NOT EXISTS (SELECT 1 FROM dbo.DoiCongTac WHERE Id = @DoiCongTacId)
            THROW 50303, N'Không tìm thấy đội công tác.', 1;

        DELETE FROM dbo.DoiCongTac_NhanSu WHERE DoiCongTacId = @DoiCongTacId;

        INSERT INTO dbo.DoiCongTac_NhanSu (DoiCongTacId, HoTen, ChucVu, SoCCCD)
        SELECT @DoiCongTacId, n.HoTen, n.ChucVu, n.SoCCCD
        FROM @NhanSu n
        WHERE LTRIM(RTRIM(ISNULL(n.HoTen, N''))) <> N'';

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

PRINT N'13_sp_doicongtac.sql: Da tao xong 7 stored procedure + 1 table type module Doi cong tac.';
GO
