/* =====================================================================
   17_sp_baocao.sql
   Stored procedure cho module Bao cao thong ke (Agent E - Dashboard & Bao cao).
   Chi doc schema tu 01_schema.sql, KHONG tao/sua bang o day.

   Quy uoc chung: "danh gia hien hanh" cua mot PhuongAn = ban ghi DanhGia
   co LanDanhGia LON NHAT (ROW_NUMBER() OVER (PARTITION BY PhuongAnId
   ORDER BY LanDanhGia DESC) = 1), de tranh dem trung cac lan nop lai.
   Khoang ngay @TuNgay/@DenNgay loc theo PhuongAn.ThoiGianBatDau (pham vi
   ho so dua vao bao cao); @DenNgay duoc hieu la het ngay (+1 ngay, loai <).
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   sp_BaoCao_ThongKeTheoDonVi : theo tung DonVi - tong ho so trong khoang
   ngay, so Dat/DatCoDieuKien/KhongDat va tong vi pham theo muc (danh gia
   hien hanh cua cac ho so do). Tra ve tat ca DonVi (ke ca khong co ho so
   trong ky, cac cot so se la 0) de bao cao the hien day du don vi.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_BaoCao_ThongKeTheoDonVi', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_BaoCao_ThongKeTheoDonVi;
GO
CREATE PROCEDURE dbo.sp_BaoCao_ThongKeTheoDonVi
    @TuNgay     DATETIME,
    @DenNgay    DATETIME
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, @DenNgay);

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT
        dv.Id  AS DonViId,
        dv.Ten AS TenDonVi,
        COUNT(DISTINCT pa.Id) AS TongHoSo,
        SUM(CASE WHEN dgh.KetLuan = N'Dat'           THEN 1 ELSE 0 END) AS SoDat,
        SUM(CASE WHEN dgh.KetLuan = N'DatCoDieuKien' THEN 1 ELSE 0 END) AS SoDatCoDieuKien,
        SUM(CASE WHEN dgh.KetLuan = N'KhongDat'      THEN 1 ELSE 0 END) AS SoKhongDat,
        ISNULL(SUM(dgh.SoNghiemTrong), 0) AS SoNghiemTrong,
        ISNULL(SUM(dgh.SoNang), 0)        AS SoNang,
        ISNULL(SUM(dgh.SoNhe), 0)         AS SoNhe
    FROM    dbo.DonVi dv
            LEFT JOIN dbo.PhuongAn pa
                ON pa.DonViId = dv.Id
               AND pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
            LEFT JOIN DanhGiaHienHanh dgh
                ON dgh.PhuongAnId = pa.Id AND dgh.rn = 1
    GROUP BY dv.Id, dv.Ten
    ORDER BY dv.Ten;
END
GO

/* ---------------------------------------------------------------------
   sp_BaoCao_ThongKeTheoDoiCongTac : theo tung DoiCongTac (loc tuy chon
   theo @DonViId) - tong ho so trong khoang ngay, so Dat/DatCoDieuKien/
   KhongDat va tong vi pham theo muc (danh gia hien hanh).
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_BaoCao_ThongKeTheoDoiCongTac', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_BaoCao_ThongKeTheoDoiCongTac;
GO
CREATE PROCEDURE dbo.sp_BaoCao_ThongKeTheoDoiCongTac
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @DonViId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, @DenNgay);

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT
        dct.Id      AS DoiCongTacId,
        dct.Ten     AS TenDoiCongTac,
        dct.LoaiDoi,
        dv.Ten      AS TenDonVi,
        COUNT(DISTINCT pa.Id) AS TongHoSo,
        SUM(CASE WHEN dgh.KetLuan = N'Dat'           THEN 1 ELSE 0 END) AS SoDat,
        SUM(CASE WHEN dgh.KetLuan = N'DatCoDieuKien' THEN 1 ELSE 0 END) AS SoDatCoDieuKien,
        SUM(CASE WHEN dgh.KetLuan = N'KhongDat'      THEN 1 ELSE 0 END) AS SoKhongDat,
        ISNULL(SUM(dgh.SoNghiemTrong), 0) AS SoNghiemTrong,
        ISNULL(SUM(dgh.SoNang), 0)        AS SoNang,
        ISNULL(SUM(dgh.SoNhe), 0)         AS SoNhe
    FROM    dbo.DoiCongTac dct
            LEFT JOIN dbo.DonVi dv ON dv.Id = dct.DonViId
            LEFT JOIN dbo.PhuongAn pa
                ON pa.DoiCongTacId = dct.Id
               AND pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
            LEFT JOIN DanhGiaHienHanh dgh
                ON dgh.PhuongAnId = pa.Id AND dgh.rn = 1
    WHERE   (@DonViId IS NULL OR dct.DonViId = @DonViId)
    GROUP BY dct.Id, dct.Ten, dct.LoaiDoi, dv.Ten
    ORDER BY dv.Ten, dct.Ten;
END
GO

/* ---------------------------------------------------------------------
   sp_BaoCao_ChiTietViPham : danh sach chi tiet tung DanhGia_ChiTiet co
   KetQua = 'KhongDat' thuoc danh gia hien hanh, kem ten doi/ho so/tieu
   chi/muc/dieu khoan - dung de xuat Excel chi tiet va man hinh loc.
   @MucDo / @Nhom = NULL nghia la khong loc theo tieu chi do.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_BaoCao_ChiTietViPham', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_BaoCao_ChiTietViPham;
GO
CREATE PROCEDURE dbo.sp_BaoCao_ChiTietViPham
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @MucDo      NVARCHAR(20) = NULL,
    @Nhom       NVARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, @DenNgay);

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT
        pa.MaHoSo,
        pa.TenCongViec,
        dct.Ten            AS TenDoiCongTac,
        dv.Ten             AS TenDonVi,
        pa.ThoiGianBatDau,
        tc.Ma              AS MaTieuChi,
        tc.Nhom,
        tc.TenNhom,
        tc.NoiDung         AS NoiDungTieuChi,
        tc.DieuKhoanCanCu,
        ct.MucDo,
        ct.BangChung,
        ct.KhuyenNghi,
        dgh.NgayDanhGia,
        dgh.KetLuan        AS KetLuanHoSo
    FROM    DanhGiaHienHanh dgh
            INNER JOIN dbo.PhuongAn pa        ON pa.Id = dgh.PhuongAnId
            INNER JOIN dbo.DoiCongTac dct      ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv             ON dv.Id = pa.DonViId
            INNER JOIN dbo.DanhGia_ChiTiet ct  ON ct.DanhGiaId = dgh.Id
            INNER JOIN dbo.TieuChi tc          ON tc.Id = ct.TieuChiId
    WHERE   dgh.rn = 1
            AND ct.KetQua = N'KhongDat'
            AND pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
            AND (@MucDo IS NULL OR ct.MucDo = @MucDo)
            AND (@Nhom IS NULL OR tc.Nhom = @Nhom)
    ORDER BY dgh.NgayDanhGia DESC, pa.MaHoSo, tc.Ma;
END
GO

/* ---------------------------------------------------------------------
   sp_BaoCao_GetDoiCongTacList : danh sach doi cong tac (tuy chon loc theo
   DonViId) - dung rieng cho dropdown loc cua man hinh Bao cao. Khong thay
   the SP CRUD doi cong tac (module DoiCongTac tu quan ly SP rieng).
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_BaoCao_GetDoiCongTacList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_BaoCao_GetDoiCongTacList;
GO
CREATE PROCEDURE dbo.sp_BaoCao_GetDoiCongTacList
    @DonViId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  dct.Id, dct.Ten, dct.DonViId, dv.Ten AS TenDonVi
    FROM    dbo.DoiCongTac dct
            LEFT JOIN dbo.DonVi dv ON dv.Id = dct.DonViId
    WHERE   dct.HieuLuc = 1
            AND (@DonViId IS NULL OR dct.DonViId = @DonViId)
    ORDER BY dct.Ten;
END
GO

PRINT N'17_sp_baocao.sql: Da tao xong 4 stored procedure BaoCao.';
GO
