/* =====================================================================
   16_sp_dashboard.sql
   Stored procedure cho module Dashboard (Agent E - Dashboard & Bao cao).
   Chi doc schema tu 01_schema.sql, KHONG tao/sua bang o day.

   Quy uoc chung cho tat ca SP trong file nay:
   - "Danh gia hien hanh" cua mot PhuongAn = ban ghi DanhGia co LanDanhGia
     LON NHAT (dung ROW_NUMBER() OVER (PARTITION BY PhuongAnId ORDER BY
     LanDanhGia DESC) = 1) de tranh dem trung cac lan nop lai.
   - Loc theo khoang ngay dung PhuongAn.ThoiGianBatDau (cho thong ke so
     luong ho so) hoac DanhGia.NgayDanhGia (cho thong ke vi pham/ket luan),
     tuy SP - xem ghi chu rieng tung SP.
   - @DonViId = NULL nghia la khong loc theo don vi (tat ca don vi).
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_GetKPI : 4 KPI chinh + so vi pham theo muc trong THANG
   HIEN TAI (GETDATE()), khong phu thuoc @TuNgay/@DenNgay (vi KPI "...
   thang nay" la snapshot thang hien tai). @TuNgay/@DenNgay dung de tinh
   TongHoSo / SoDaDuyet theo PhuongAn.ThoiGianBatDau trong khoang loc.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_GetKPI', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_GetKPI;
GO
CREATE PROCEDURE dbo.sp_Dashboard_GetKPI
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @DonViId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot   DATETIME = DATEADD(DAY, 1, @DenNgay);
    DECLARE @DauThangNay   DATETIME = DATEADD(MONTH, DATEDIFF(MONTH, 0, GETDATE()), 0);
    DECLARE @DauThangSau   DATETIME = DATEADD(MONTH, 1, @DauThangNay);

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT
        (SELECT COUNT(1)
         FROM   dbo.PhuongAn pa
         WHERE  pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS TongHoSo,

        (SELECT COUNT(1)
         FROM   dbo.PhuongAn pa
         WHERE  pa.TrangThai = N'ChoDanhGia'
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoChoDanhGia,

        (SELECT COUNT(1)
         FROM   dbo.PhuongAn pa
         WHERE  pa.TrangThai = N'DaDuyet'
                AND pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoDaDuyet,

        (SELECT COUNT(1)
         FROM   DanhGiaHienHanh dgh
                INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
         WHERE  dgh.rn = 1 AND dgh.KetLuan = N'KhongDat'
                AND dgh.NgayDanhGia >= @DauThangNay AND dgh.NgayDanhGia < @DauThangSau
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoKhongDatThangNay,

        (SELECT ISNULL(SUM(dgh.SoNghiemTrong), 0)
         FROM   DanhGiaHienHanh dgh
                INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
         WHERE  dgh.rn = 1
                AND dgh.NgayDanhGia >= @DauThangNay AND dgh.NgayDanhGia < @DauThangSau
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoNghiemTrongThangNay,

        (SELECT ISNULL(SUM(dgh.SoNang), 0)
         FROM   DanhGiaHienHanh dgh
                INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
         WHERE  dgh.rn = 1
                AND dgh.NgayDanhGia >= @DauThangNay AND dgh.NgayDanhGia < @DauThangSau
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoNangThangNay,

        (SELECT ISNULL(SUM(dgh.SoNhe), 0)
         FROM   DanhGiaHienHanh dgh
                INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
         WHERE  dgh.rn = 1
                AND dgh.NgayDanhGia >= @DauThangNay AND dgh.NgayDanhGia < @DauThangSau
                AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
        ) AS SoNheThangNay;
END
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_GetSapDenHan : top N ho so co ThoiGianBatDau gan nhat ma
   TrangThai chua 'DaDuyet'. CanhBaoGap = 1 neu con duoi 24 gio (hoac da
   qua gio bat dau - DATEDIFF am) MA chua co ban ghi DanhGia nao.
   @DonViId = NULL nghia la khong loc theo don vi (tat ca don vi).
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_GetSapDenHan', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_GetSapDenHan;
GO
CREATE PROCEDURE dbo.sp_Dashboard_GetSapDenHan
    @SoLuong INT = 10,
    @DonViId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  TOP (@SoLuong)
            pa.Id,
            pa.MaHoSo,
            pa.TenCongViec,
            pa.ThoiGianBatDau,
            pa.ThoiGianKetThuc,
            pa.TrangThai,
            pa.LoaiHeThong,
            dct.Ten AS TenDoiCongTac,
            dv.Ten  AS TenDonVi,
            CASE WHEN EXISTS (SELECT 1 FROM dbo.DanhGia dg WHERE dg.PhuongAnId = pa.Id)
                 THEN 1 ELSE 0 END AS DaDanhGia,
            CASE WHEN DATEDIFF(MINUTE, GETDATE(), pa.ThoiGianBatDau) <= 1440
                      AND NOT EXISTS (SELECT 1 FROM dbo.DanhGia dg WHERE dg.PhuongAnId = pa.Id)
                 THEN 1 ELSE 0 END AS CanhBaoGap
    FROM    dbo.PhuongAn pa
            LEFT JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
    WHERE   pa.TrangThai <> N'DaDuyet'
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
    ORDER BY pa.ThoiGianBatDau ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_PhanBoMucViPham : tong SoNghiemTrong/SoNang/SoNhe cua
   danh gia hien hanh, loc theo NgayDanhGia trong khoang @TuNgay..@DenNgay
   va @DonViId (theo PhuongAn.DonViId). Dung cho donut chart.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_PhanBoMucViPham', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_PhanBoMucViPham;
GO
CREATE PROCEDURE dbo.sp_Dashboard_PhanBoMucViPham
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
        ISNULL(SUM(dgh.SoNghiemTrong), 0) AS SoNghiemTrong,
        ISNULL(SUM(dgh.SoNang), 0)        AS SoNang,
        ISNULL(SUM(dgh.SoNhe), 0)         AS SoNhe
    FROM    DanhGiaHienHanh dgh
            INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
    WHERE   dgh.rn = 1
            AND dgh.NgayDanhGia >= @TuNgay AND dgh.NgayDanhGia < @DenNgayChot
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId);
END
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_XuHuongTheoThang : theo tung thang trong @SoThang thang
   gan nhat (tinh ca thang hien tai), tong so danh gia hien hanh va so
   Dat/DatCoDieuKien/KhongDat. Thang khong co danh gia se KHONG xuat hien
   trong ket qua - tang ung dung (Cls_sqlDashboard) phai tu dien vao 0.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_XuHuongTheoThang', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_XuHuongTheoThang;
GO
CREATE PROCEDURE dbo.sp_Dashboard_XuHuongTheoThang
    @SoThang INT = 6,
    @DonViId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TuThang DATETIME = DATEADD(MONTH, -(@SoThang - 1), DATEADD(MONTH, DATEDIFF(MONTH, 0, GETDATE()), 0));

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
        WHERE   dg.NgayDanhGia >= @TuThang
    )
    SELECT
        YEAR(dgh.NgayDanhGia)  AS Nam,
        MONTH(dgh.NgayDanhGia) AS Thang,
        COUNT(1) AS TongDanhGia,
        SUM(CASE WHEN dgh.KetLuan = N'Dat'           THEN 1 ELSE 0 END) AS SoDat,
        SUM(CASE WHEN dgh.KetLuan = N'DatCoDieuKien' THEN 1 ELSE 0 END) AS SoDatCoDieuKien,
        SUM(CASE WHEN dgh.KetLuan = N'KhongDat'      THEN 1 ELSE 0 END) AS SoKhongDat
    FROM    DanhGiaHienHanh dgh
            INNER JOIN dbo.PhuongAn pa ON pa.Id = dgh.PhuongAnId
    WHERE   dgh.rn = 1
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
    GROUP BY YEAR(dgh.NgayDanhGia), MONTH(dgh.NgayDanhGia)
    ORDER BY Nam, Thang;
END
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_TopDoiViPham : top N doi cong tac co tong
   (SoNghiemTrong + SoNang) cao nhat, danh gia hien hanh, loc theo
   NgayDanhGia trong khoang @TuNgay..@DenNgay va @DonViId (theo
   PhuongAn.DonViId, NULL = tat ca don vi). Doi khong co vi pham nang/
   nghiem trong trong ky se khong xuat hien (HAVING > 0).
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_TopDoiViPham', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_TopDoiViPham;
GO
CREATE PROCEDURE dbo.sp_Dashboard_TopDoiViPham
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @SoLuong    INT = 5,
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
    SELECT  TOP (@SoLuong)
            dct.Id  AS DoiCongTacId,
            dct.Ten AS TenDoiCongTac,
            dv.Ten  AS TenDonVi,
            SUM(dgh.SoNghiemTrong) AS SoNghiemTrong,
            SUM(dgh.SoNang)        AS SoNang,
            SUM(dgh.SoNghiemTrong + dgh.SoNang) AS TongViPhamNang
    FROM    DanhGiaHienHanh dgh
            INNER JOIN dbo.PhuongAn pa    ON pa.Id = dgh.PhuongAnId
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv        ON dv.Id = dct.DonViId
    WHERE   dgh.rn = 1
            AND dgh.NgayDanhGia >= @TuNgay AND dgh.NgayDanhGia < @DenNgayChot
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
    GROUP BY dct.Id, dct.Ten, dv.Ten
    HAVING  SUM(dgh.SoNghiemTrong + dgh.SoNang) > 0
    ORDER BY TongViPhamNang DESC;
END
GO

/* ---------------------------------------------------------------------
   sp_Dashboard_PhanBoITOT : dem PhuongAn theo LoaiHeThong (IT/OT/IT_OT),
   loc theo PhuongAn.ThoiGianBatDau trong khoang @TuNgay..@DenNgay va
   @DonViId (NULL = tat ca don vi).
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_Dashboard_PhanBoITOT', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Dashboard_PhanBoITOT;
GO
CREATE PROCEDURE dbo.sp_Dashboard_PhanBoITOT
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @DonViId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, @DenNgay);

    SELECT  pa.LoaiHeThong,
            COUNT(1) AS SoLuong
    FROM    dbo.PhuongAn pa
    WHERE   pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
    GROUP BY pa.LoaiHeThong;
END
GO

PRINT N'16_sp_dashboard.sql: Da tao xong 6 stored procedure Dashboard.';
GO
