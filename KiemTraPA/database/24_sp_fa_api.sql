/* =====================================================================
   24_sp_fa_api.sql
   Stored procedure RIENG cho API may-goi-may /api/fa/... (FaApiController).
   Chay SAU 22_schema_fa_lien_ket.sql (can cot TaiKhoan.FaTenDangNhap, bang
   FaNap (+PayloadSha256), FaNap_Tep) va sau 13_/14_ (goi lai sp_DoiCongTac_Insert,
   sp_PhuongAn_Insert).

   Quy tac pham vi (KHONG dung lai cac SP cu coi @DonViId NULL = tat ca):
   - Moi SP doc du lieu ho so nhan @LaAdmin va @DonViId KHONG co gia tri mac
     dinh (caller bat buoc truyen). @LaAdmin = 0 ma @DonViId NULL -> THROW.
   - @LaAdmin = 0: chi thay ho so co PhuongAn.DonViId = @DonViId (ho so
     khong gan don vi KHONG lo ra ngoai, chat hon ClaimsHelper.CoQuyenDonVi).
   - @LaAdmin = 1: @DonViId NULL = tat ca don vi; co gia tri = loc don vi do.
   - Ket luan chi lay tu danh gia DA DUYET (DanhGia.TrangThai = 'DaDuyet',
     lan duyet moi nhat). Danh gia chua duyet chi tra ve de "de xuat".
   - Chi doc / lap ho so Nhap. Khong co SP nao doi trang thai, nop, danh gia,
     duyet, sua tieu chi / tai khoan, xoa.
   Target: SQL Server 2016+. Idempotent (DROP + CREATE nhu cac script cu).
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_FaApi_TaiKhoan_GetByFa', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_TaiKhoan_GetByFa;
IF OBJECT_ID(N'dbo.sp_FaApi_DonVi_Resolve', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_DonVi_Resolve;
IF OBJECT_ID(N'dbo.sp_FaApi_HoSo_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_HoSo_GetList;
IF OBJECT_ID(N'dbo.sp_FaApi_HoSo_GetByMa', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_HoSo_GetByMa;
IF OBJECT_ID(N'dbo.sp_FaApi_TieuChi_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_TieuChi_GetList;
IF OBJECT_ID(N'dbo.sp_FaApi_ThongKe', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_ThongKe;
IF OBJECT_ID(N'dbo.sp_FaApi_Nap_GetByPlan', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_Nap_GetByPlan;
IF OBJECT_ID(N'dbo.sp_FaApi_Nap_TaoHoSo', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_FaApi_Nap_TaoHoSo;
GO

IF TYPE_ID(N'dbo.tt_FaApi_Tep') IS NOT NULL DROP TYPE dbo.tt_FaApi_Tep;
GO
CREATE TYPE dbo.tt_FaApi_Tep AS TABLE
(
    ThuTu       INT             NOT NULL,
    TenFile     NVARCHAR(500)   NOT NULL,   -- ten goc (da cat duong dan)
    TenLuu      NVARCHAR(100)   NOT NULL,   -- {guid}.{ext} tren dia
    LoaiFile    NVARCHAR(50)    NULL,       -- PDF/DOC/DOCX
    Sha256      CHAR(64)        NOT NULL,
    KichThuoc   BIGINT          NOT NULL
);
GO

/* ---------------------------------------------------------------------
   sp_FaApi_TaiKhoan_GetByFa : tai khoan KiemTraPA duoc anh xa voi ten tai
   khoan cong FA. Khong tra ve hash/salt mat khau.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_TaiKhoan_GetByFa
    @FaTenDangNhap NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    -- TOP 2: caller tu choi neu 1 ten cong FA anh xa toi hon 1 tai khoan.
    SELECT TOP 2 tk.Id, tk.HoTen, tk.TenDangNhap, tk.VaiTro, tk.DonViId, tk.HieuLuc,
            dv.Ten AS TenDonVi
    FROM    dbo.TaiKhoan tk
            LEFT JOIN dbo.DonVi dv ON dv.Id = tk.DonViId
    WHERE   tk.FaTenDangNhap IS NOT NULL
      AND   tk.FaTenDangNhap = @FaTenDangNhap;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_DonVi_Resolve : tim don vi theo Id (so), Ma hoac Ten. Tra toi da
   2 dong de caller phat hien ten trung (mo ho).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_DonVi_Resolve
    @GiaTri NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @v NVARCHAR(255) = LTRIM(RTRIM(ISNULL(@GiaTri, N'')));
    IF @v = N'' RETURN;

    DECLARE @IdSo BIGINT = TRY_CONVERT(BIGINT, @v);
    IF @IdSo IS NOT NULL
    BEGIN
        SELECT Id, Ten, Ma FROM dbo.DonVi WHERE Id = @IdSo;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.DonVi WHERE Ma = @v)
    BEGIN
        SELECT TOP 2 Id, Ten, Ma FROM dbo.DonVi WHERE Ma = @v ORDER BY Id;
        RETURN;
    END

    SELECT TOP 2 Id, Ten, Ma FROM dbo.DonVi WHERE LTRIM(RTRIM(Ten)) = @v ORDER BY Id;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_HoSo_GetList : danh sach ho so trong pham vi nguoi hoi.
   RS1: Tong (so ho so khop bo loc, truoc khi cat @GioiHan)
   RS2: toi da @GioiHan (1..30) dong, moi nhat (ThoiGianBatDau) truoc.
   @TuKhoa / @Doi: caller da escape %, _, [ bang ky tu '\'.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_HoSo_GetList
    @LaAdmin    BIT,
    @DonViId    BIGINT,
    @TuKhoa     NVARCHAR(200)   = NULL,
    @Doi        NVARCHAR(255)   = NULL,
    @TrangThai  NVARCHAR(30)    = NULL,
    @KetLuan    NVARCHAR(30)    = NULL,
    @TuNgay     DATETIME        = NULL,
    @DenNgay    DATETIME        = NULL,
    @GioiHan    INT             = 15
AS
BEGIN
    SET NOCOUNT ON;

    IF @LaAdmin IS NULL OR (@LaAdmin = 0 AND @DonViId IS NULL)
        THROW 50901, N'Thiếu phạm vi đơn vị của người hỏi.', 1;

    IF @GioiHan IS NULL OR @GioiHan < 1 SET @GioiHan = 15;
    IF @GioiHan > 30 SET @GioiHan = 30;
    IF LTRIM(RTRIM(ISNULL(@TuKhoa, N''))) = N'' SET @TuKhoa = NULL;
    IF LTRIM(RTRIM(ISNULL(@Doi, N''))) = N'' SET @Doi = NULL;
    IF LTRIM(RTRIM(ISNULL(@TrangThai, N''))) = N'' SET @TrangThai = NULL;
    IF LTRIM(RTRIM(ISNULL(@KetLuan, N''))) = N'' SET @KetLuan = NULL;

    -- #8: chi lay PHAN NGAY cua @DenNgay (den_ngay kem gio khong lay du 24h).
    DECLARE @DenNgayChot DATETIME = CASE WHEN @DenNgay IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(CAST(@DenNgay AS DATE) AS DATETIME)) END;

    ;WITH DgDuyet AS
    (
        SELECT  dg.PhuongAnId, dg.LanDanhGia, dg.KetLuan, dg.SoNghiemTrong, dg.SoNang, dg.SoNhe,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
        WHERE   dg.TrangThai = N'DaDuyet'
    ),
    DgMoi AS
    (
        SELECT  dg.PhuongAnId, dg.LanDanhGia, dg.KetLuan, dg.TrangThai, dg.SoNghiemTrong, dg.SoNang, dg.SoNhe,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT  pa.Id, pa.MaHoSo, dct.Ten AS TenDoi, dv.Ten AS TenDonVi,
            pa.TenCongViec, pa.DiaDiem, pa.ThoiGianBatDau, pa.ThoiGianKetThuc,
            pa.LoaiHeThong, pa.TrangThai,
            d1.LanDanhGia AS LanDuyet, d1.KetLuan AS KetLuanDuyet,
            d1.SoNghiemTrong AS SoNghiemTrongDuyet, d1.SoNang AS SoNangDuyet, d1.SoNhe AS SoNheDuyet,
            d2.LanDanhGia AS LanMoi, d2.TrangThai AS TrangThaiDgMoi, d2.KetLuan AS KetLuanMoi,
            d2.SoNghiemTrong AS SoNghiemTrongMoi, d2.SoNang AS SoNangMoi, d2.SoNhe AS SoNheMoi
    INTO    #kq
    FROM    dbo.PhuongAn pa
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
            LEFT JOIN DgDuyet d1 ON d1.PhuongAnId = pa.Id AND d1.rn = 1
            LEFT JOIN DgMoi d2 ON d2.PhuongAnId = pa.Id AND d2.rn = 1
    WHERE   (
                (@LaAdmin = 1 AND (@DonViId IS NULL OR pa.DonViId = @DonViId))
             OR (@LaAdmin = 0 AND pa.DonViId = @DonViId)
            )
      AND   (@TuNgay IS NULL OR pa.ThoiGianBatDau >= @TuNgay)
      AND   (@DenNgayChot IS NULL OR pa.ThoiGianBatDau < @DenNgayChot)
      AND   (@TrangThai IS NULL OR pa.TrangThai = @TrangThai)
      AND   (@KetLuan IS NULL OR d1.KetLuan = @KetLuan)
      AND   (@Doi IS NULL OR dct.Ten LIKE N'%' + @Doi + N'%' ESCAPE N'\')
      AND   (
                @TuKhoa IS NULL
             OR pa.MaHoSo      LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR pa.TenCongViec LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR pa.DiaDiem     LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR dct.Ten        LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
            );

    SELECT COUNT(1) AS Tong FROM #kq;

    SELECT TOP (@GioiHan) *
    FROM    #kq
    ORDER BY ThoiGianBatDau DESC, Id DESC;

    DROP TABLE #kq;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_HoSo_GetByMa : 1 ho so theo MaHoSo, trong pham vi nguoi hoi.
   Ngoai pham vi / khong ton tai -> RS1 rong (caller tra 404, khong lo ton tai).
   RS1: thong tin ho so (khong co dien thoai doi, CCCD, duong dan tep)
   RS2: toi da 30 buoc ke hoach
   RS3: danh gia hien thi (lan DA DUYET moi nhat; neu chua co thi lan moi nhat, DaDuyet = 0)
   RS4: toi da 40 vi pham (KhongDat, muc NghiemTrong/Nang/Nhe) cua danh gia o RS3,
        uu tien cot snapshot (NoiDungSnapshot, DieuKhoanSnapshot, MucDoSauDieuChinh)
   RS5: lich su cac lan danh gia (ket luan chi hien khi DaDuyet)
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_HoSo_GetByMa
    @LaAdmin    BIT,
    @DonViId    BIGINT,
    @MaHoSo     NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    IF @LaAdmin IS NULL OR (@LaAdmin = 0 AND @DonViId IS NULL)
        THROW 50901, N'Thiếu phạm vi đơn vị của người hỏi.', 1;

    DECLARE @PaId BIGINT;
    SELECT  @PaId = pa.Id
    FROM    dbo.PhuongAn pa
    WHERE   pa.MaHoSo = LTRIM(RTRIM(@MaHoSo))
      AND   (
                (@LaAdmin = 1 AND (@DonViId IS NULL OR pa.DonViId = @DonViId))
             OR (@LaAdmin = 0 AND pa.DonViId = @DonViId)
            );

    DECLARE @DgId BIGINT = NULL, @DaDuyet BIT = 0;
    IF @PaId IS NOT NULL
    BEGIN
        SELECT TOP 1 @DgId = Id FROM dbo.DanhGia
        WHERE PhuongAnId = @PaId AND TrangThai = N'DaDuyet'
        ORDER BY LanDanhGia DESC;

        IF @DgId IS NOT NULL
            SET @DaDuyet = 1;
        ELSE
            SELECT TOP 1 @DgId = Id FROM dbo.DanhGia
            WHERE PhuongAnId = @PaId
            ORDER BY LanDanhGia DESC;
    END

    -- RS1
    SELECT  pa.Id, pa.MaHoSo, dct.Ten AS TenDoi, dct.LoaiDoi, dv.Ten AS TenDonVi,
            pa.TenCongViec, pa.DiaDiem, pa.ThoiGianBatDau, pa.ThoiGianKetThuc,
            pa.LoaiHeThong, pa.CapDoHTTT, pa.KeHoachTomTat, pa.TrangThai, pa.NgayTao,
            (SELECT COUNT(1) FROM dbo.PhuongAn_File f WHERE f.PhuongAnId = pa.Id) AS SoTep,
            @DgId AS DanhGiaHienThiId, @DaDuyet AS DaDuyet
    FROM    dbo.PhuongAn pa
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
    WHERE   pa.Id = @PaId;

    IF @PaId IS NULL RETURN;

    -- RS2
    SELECT TOP 30 STT, NoiDung, ThoiGian, HeThongTacDong
    FROM    dbo.PhuongAn_Buoc
    WHERE   PhuongAnId = @PaId
    ORDER BY STT ASC, Id ASC;

    -- RS3
    SELECT  dg.Id, dg.LanDanhGia, dg.KetLuan, dg.TrangThai, dg.NgayDanhGia, dg.NgayDuyet,
            dg.PhienBanTieuChi, dg.SoNghiemTrong, dg.SoNang, dg.SoNhe,
            nd.HoTen AS NguoiDuyet,
            (SELECT COUNT(1)
             FROM   dbo.DanhGia_ChiTiet c
             WHERE  c.DanhGiaId = dg.Id
               AND  c.KetQua = N'KhongDat'
               AND  COALESCE(c.MucDoSauDieuChinh, c.MucDo) IN (N'NghiemTrong', N'Nang', N'Nhe')) AS TongViPham
    FROM    dbo.DanhGia dg
            LEFT JOIN dbo.TaiKhoan nd ON nd.Id = dg.NguoiDuyetId
    WHERE   dg.Id = @DgId;

    -- RS4
    SELECT TOP 40
            tc.Ma AS MaTieuChi,
            COALESCE(ct.MucDoSauDieuChinh, ct.MucDo) AS Muc,
            COALESCE(ct.DieuKhoanSnapshot, tc.DieuKhoanCanCu) AS DieuKhoan,
            COALESCE(ct.NoiDungSnapshot, tc.NoiDung) AS NoiDung,
            ct.KhuyenNghi, ct.BangChung
    FROM    dbo.DanhGia_ChiTiet ct
            INNER JOIN dbo.TieuChi tc ON tc.Id = ct.TieuChiId
    WHERE   ct.DanhGiaId = @DgId
      AND   ct.KetQua = N'KhongDat'
      AND   COALESCE(ct.MucDoSauDieuChinh, ct.MucDo) IN (N'NghiemTrong', N'Nang', N'Nhe')
    ORDER BY CASE COALESCE(ct.MucDoSauDieuChinh, ct.MucDo)
                WHEN N'NghiemTrong' THEN 1 WHEN N'Nang' THEN 2 ELSE 3 END,
             tc.Nhom, tc.ThuTu, tc.Ma;

    -- RS5
    SELECT  dg.LanDanhGia, dg.TrangThai,
            CASE WHEN dg.TrangThai = N'DaDuyet' THEN dg.KetLuan ELSE NULL END AS KetLuanDuyet,
            dg.NgayDanhGia, dg.NgayDuyet
    FROM    dbo.DanhGia dg
    WHERE   dg.PhuongAnId = @PaId
    ORDER BY dg.LanDanhGia ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_TieuChi_GetList : bo tieu chi dang hieu luc (danh muc chung, khong
   thuoc don vi nao nen khong nhan @DonViId). RS1 Tong, RS2 toi da @GioiHan (<=60).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_TieuChi_GetList
    @Ma         NVARCHAR(30)    = NULL,
    @TuKhoa     NVARCHAR(200)   = NULL,
    @Nhom       NVARCHAR(10)    = NULL,
    @Muc        NVARCHAR(20)    = NULL,
    @Nguon      NVARCHAR(50)    = NULL,
    @GioiHan    INT             = 30
AS
BEGIN
    SET NOCOUNT ON;

    IF @GioiHan IS NULL OR @GioiHan < 1 SET @GioiHan = 30;
    IF @GioiHan > 60 SET @GioiHan = 60;
    IF LTRIM(RTRIM(ISNULL(@Ma, N''))) = N'' SET @Ma = NULL;
    IF LTRIM(RTRIM(ISNULL(@TuKhoa, N''))) = N'' SET @TuKhoa = NULL;
    IF LTRIM(RTRIM(ISNULL(@Nhom, N''))) = N'' SET @Nhom = NULL;
    IF LTRIM(RTRIM(ISNULL(@Muc, N''))) = N'' SET @Muc = NULL;
    IF LTRIM(RTRIM(ISNULL(@Nguon, N''))) = N'' SET @Nguon = NULL;

    SELECT  tc.Id, tc.Ma, tc.Nhom, tc.TenNhom, tc.NoiDung, tc.DieuKhoanCanCu, tc.NguonApDung,
            tc.MucDoMacDinh, tc.DeXuat, tc.ThuTu
    INTO    #tc
    FROM    dbo.TieuChi tc
    WHERE   tc.HieuLuc = 1
      AND   (@Ma IS NULL OR tc.Ma = @Ma)
      AND   (@Nhom IS NULL OR tc.Nhom = @Nhom)
      AND   (@Muc IS NULL OR tc.MucDoMacDinh = @Muc)
      AND   (@Nguon IS NULL OR tc.NguonApDung LIKE N'%' + @Nguon + N'%' ESCAPE N'\')
      AND   (
                @TuKhoa IS NULL
             OR tc.Ma             LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR tc.NoiDung        LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR tc.DieuKhoanCanCu LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
             OR tc.TenNhom        LIKE N'%' + @TuKhoa + N'%' ESCAPE N'\'
            );

    SELECT COUNT(1) AS Tong FROM #tc;

    SELECT TOP (@GioiHan) * FROM #tc ORDER BY Nhom, ThuTu, Ma;

    DROP TABLE #tc;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_ThongKe : chi DEM, trong pham vi nguoi hoi, theo ThoiGianBatDau.
   @Theo: don_vi | doi | nhom | muc | thang | ket_luan
   So vi pham chi tinh tu danh gia DA DUYET moi nhat cua moi ho so.
   ket_luan: ho so chua co danh gia da duyet gom vao nhom 'ChuaDuyet'.
   RS1: Nhan, SoHoSo, SoViPham (NULL voi ket_luan)    RS2: TongHoSo
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_ThongKe
    @LaAdmin    BIT,
    @DonViId    BIGINT,
    @Theo       NVARCHAR(20),
    @TuNgay     DATETIME        = NULL,
    @DenNgay    DATETIME        = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @LaAdmin IS NULL OR (@LaAdmin = 0 AND @DonViId IS NULL)
        THROW 50901, N'Thiếu phạm vi đơn vị của người hỏi.', 1;
    IF @Theo IS NULL OR @Theo NOT IN (N'don_vi', N'doi', N'nhom', N'muc', N'thang', N'ket_luan')
        THROW 50902, N'Tham số theo không hợp lệ (don_vi|doi|nhom|muc|thang|ket_luan).', 1;

    -- #8: chi lay PHAN NGAY cua @DenNgay (den_ngay kem gio khong lay du 24h).
    DECLARE @DenNgayChot DATETIME = CASE WHEN @DenNgay IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(CAST(@DenNgay AS DATE) AS DATETIME)) END;

    ;WITH DgDuyet AS
    (
        SELECT  dg.Id, dg.PhuongAnId, dg.KetLuan,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
        WHERE   dg.TrangThai = N'DaDuyet'
    )
    SELECT  pa.Id AS PhuongAnId,
            ISNULL(dv.Ten, N'(Chưa gán đơn vị)') AS TenDonVi,
            dct.Ten AS TenDoi,
            CONVERT(CHAR(7), pa.ThoiGianBatDau, 126) AS Thang,
            d.Id AS DgDuyetId,
            d.KetLuan AS KetLuanDuyet
    INTO    #pa
    FROM    dbo.PhuongAn pa
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
            LEFT JOIN DgDuyet d ON d.PhuongAnId = pa.Id AND d.rn = 1
    WHERE   (
                (@LaAdmin = 1 AND (@DonViId IS NULL OR pa.DonViId = @DonViId))
             OR (@LaAdmin = 0 AND pa.DonViId = @DonViId)
            )
      AND   (@TuNgay IS NULL OR pa.ThoiGianBatDau >= @TuNgay)
      AND   (@DenNgayChot IS NULL OR pa.ThoiGianBatDau < @DenNgayChot);

    SELECT  p.PhuongAnId,
            tc.Nhom,
            tc.TenNhom,
            COALESCE(ct.MucDoSauDieuChinh, ct.MucDo) AS Muc
    INTO    #vp
    FROM    #pa p
            INNER JOIN dbo.DanhGia_ChiTiet ct ON ct.DanhGiaId = p.DgDuyetId
            INNER JOIN dbo.TieuChi tc ON tc.Id = ct.TieuChiId
    WHERE   ct.KetQua = N'KhongDat'
      AND   COALESCE(ct.MucDoSauDieuChinh, ct.MucDo) IN (N'NghiemTrong', N'Nang', N'Nhe');

    SELECT  p.*, ISNULL(x.SoVp, 0) AS SoVp
    INTO    #pa2
    FROM    #pa p
            LEFT JOIN (SELECT PhuongAnId, COUNT(1) AS SoVp FROM #vp GROUP BY PhuongAnId) x
                ON x.PhuongAnId = p.PhuongAnId;

    IF @Theo = N'don_vi'
        SELECT TenDonVi AS Nhan, COUNT(1) AS SoHoSo, SUM(SoVp) AS SoViPham
        FROM #pa2 GROUP BY TenDonVi ORDER BY COUNT(1) DESC, TenDonVi;
    ELSE IF @Theo = N'doi'
        SELECT TenDoi AS Nhan, COUNT(1) AS SoHoSo, SUM(SoVp) AS SoViPham
        FROM #pa2 GROUP BY TenDoi ORDER BY COUNT(1) DESC, TenDoi;
    ELSE IF @Theo = N'thang'
        SELECT Thang AS Nhan, COUNT(1) AS SoHoSo, SUM(SoVp) AS SoViPham
        FROM #pa2 GROUP BY Thang ORDER BY Thang;
    ELSE IF @Theo = N'ket_luan'
        SELECT ISNULL(KetLuanDuyet, N'ChuaDuyet') AS Nhan, COUNT(1) AS SoHoSo, CAST(NULL AS INT) AS SoViPham
        FROM #pa2 GROUP BY ISNULL(KetLuanDuyet, N'ChuaDuyet') ORDER BY COUNT(1) DESC;
    ELSE IF @Theo = N'nhom'
        SELECT Nhom + ISNULL(N' - ' + MAX(TenNhom), N'') AS Nhan,
               COUNT(DISTINCT PhuongAnId) AS SoHoSo, COUNT(1) AS SoViPham
        FROM #vp GROUP BY Nhom ORDER BY COUNT(1) DESC, Nhom;
    ELSE -- muc
        SELECT Muc AS Nhan, COUNT(DISTINCT PhuongAnId) AS SoHoSo, COUNT(1) AS SoViPham
        FROM #vp GROUP BY Muc
        ORDER BY CASE Muc WHEN N'NghiemTrong' THEN 1 WHEN N'Nang' THEN 2 ELSE 3 END;

    SELECT COUNT(1) AS TongHoSo FROM #pa2;

    DROP TABLE #vp;
    DROP TABLE #pa2;
    DROP TABLE #pa;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_Nap_GetByPlan : ket qua cu cua 1 Idempotency-Key (PlanId).
   RS1: 0/1 dong (PhuongAnId, MaHoSo, DonViId, TaiKhoanId, PayloadSha256)
   RS2: tep da nap (kem DuongDan de API kiem tep vat ly con tren dia)
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_Nap_GetByPlan
    @PlanId NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  n.Id AS FaNapId, n.PhuongAnId, pa.MaHoSo, n.DonViId, n.TaiKhoanId, n.PayloadSha256
    FROM    dbo.FaNap n
            INNER JOIN dbo.PhuongAn pa ON pa.Id = n.PhuongAnId
    WHERE   n.PlanId = @PlanId;

    SELECT  t.TenFile, t.Sha256, t.KichThuoc, f.DuongDan
    FROM    dbo.FaNap_Tep t
            INNER JOIN dbo.FaNap n ON n.Id = t.FaNapId
            LEFT JOIN dbo.PhuongAn_File f ON f.Id = t.PhuongAnFileId
    WHERE   n.PlanId = @PlanId
    ORDER BY t.Id;
END
GO

/* ---------------------------------------------------------------------
   sp_FaApi_Nap_TaoHoSo : tao 1 ho so Nhap tu Portal, trong 1 transaction:
   (1) khoa ung dung (serialize moi lan nap qua API);
   (2) PlanId da co -> tra lai ket qua cu (DaCo = 1), khong tao gi them;
   (3) tim doi cong tac cung ten (HieuLuc = 1) trong @DonViId, chua co thi tao
       qua sp_DoiCongTac_Insert;
   (4) tao PhuongAn qua sp_PhuongAn_Insert (MaHoSo tu sinh, TrangThai 'Nhap'
       ep cung trong SP do), NguoiTaoId = @TaiKhoanId, DonViId = @DonViId,
       TruyCapTuXa / SuDungUSB / NhaThauDoiTac do API chon (than trong khi chua khai);
   (5) ghi FaNap, PhuongAn_File (DuongDan ~/App_Data/Uploads/{Id}/{TenLuu},
       cung dinh dang luong web cu) va FaNap_Tep (sha256).
   Tep vat ly do caller ghi vao thu muc tam truoc, chuyen vao dung cho sau khi
   SP thanh cong.
   RS1: PhuongAnId, MaHoSo, DaCo, DoiMoi, LoaiDoiThucTe (loai doi cua doi gan vao)
   RS2: tep (TenFile, Sha256, KichThuoc)
   RS3: tep trung sha256 trong cung don vi (Sha256, TenFile, MaHoSo) - chi canh bao.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_FaApi_Nap_TaoHoSo
    @PlanId         NVARCHAR(100),
    @TaiKhoanId     BIGINT,
    @DonViId        BIGINT,
    @Nguon          NVARCHAR(20),
    @TenDoi         NVARCHAR(255),
    @LoaiDoi        NVARCHAR(20),
    @TenCongViec    NVARCHAR(500),
    @DiaDiem        NVARCHAR(500),
    @TuLuc          DATETIME,
    @DenLuc         DATETIME,
    @LoaiHeThong    NVARCHAR(10),
    @KeHoachTomTat  NVARCHAR(MAX),
    @TruyCapTuXa    BIT,
    @SuDungUSB      BIT,
    @NhaThauDoiTac  NVARCHAR(500),
    @PayloadSha256  CHAR(64),
    @Tep            dbo.tt_FaApi_Tep READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF LTRIM(RTRIM(ISNULL(@PlanId, N''))) = N''
        THROW 50910, N'Thiếu Idempotency-Key.', 1;
    IF @TaiKhoanId IS NULL
        THROW 50911, N'Thiếu tài khoản người nạp.', 1;
    IF @DonViId IS NULL
        THROW 50912, N'Thiếu đơn vị của hồ sơ.', 1;
    IF LTRIM(RTRIM(ISNULL(@TenDoi, N''))) = N''
        THROW 50913, N'Tên đội công tác không được để trống.', 1;

    DECLARE @PaId BIGINT = NULL, @MaHoSo NVARCHAR(50) = NULL, @DaCo BIT = 0, @DoiMoi BIT = 0;
    DECLARE @FaNapId BIGINT = NULL, @DoiId BIGINT = NULL, @LoaiDoiThucTe NVARCHAR(20) = NULL;
    DECLARE @Trung TABLE (Sha256 CHAR(64), TenFile NVARCHAR(500), MaHoSo NVARCHAR(50));

    BEGIN TRY
        BEGIN TRAN;

        DECLARE @LockResult INT;
        EXEC @LockResult = sp_getapplock
             @Resource = N'KiemTraPA_FaNap',
             @LockMode = N'Exclusive',
             @LockOwner = N'Transaction',
             @LockTimeout = 10000;
        IF @LockResult < 0
            THROW 50914, N'Không lấy được khóa nạp hồ sơ, vui lòng thử lại.', 1;

        SELECT @FaNapId = n.Id, @PaId = n.PhuongAnId, @MaHoSo = pa.MaHoSo
        FROM   dbo.FaNap n INNER JOIN dbo.PhuongAn pa ON pa.Id = n.PhuongAnId
        WHERE  n.PlanId = @PlanId;

        IF @FaNapId IS NOT NULL
        BEGIN
            SET @DaCo = 1;
            COMMIT;
        END
        ELSE
        BEGIN
            INSERT INTO @Trung (Sha256, TenFile, MaHoSo)
            SELECT DISTINCT t.Sha256, t.TenFile, pa.MaHoSo
            FROM   @Tep t
                   INNER JOIN dbo.FaNap_Tep ft ON ft.Sha256 = t.Sha256 AND ft.DonViId = @DonViId
                   INNER JOIN dbo.PhuongAn pa ON pa.Id = ft.PhuongAnId;

            SELECT TOP 1 @DoiId = Id, @LoaiDoiThucTe = LoaiDoi
            FROM   dbo.DoiCongTac
            WHERE  DonViId = @DonViId
              AND  HieuLuc = 1
              AND  LTRIM(RTRIM(Ten)) = LTRIM(RTRIM(@TenDoi))
            ORDER BY Id;

            IF @DoiId IS NULL
            BEGIN
                DECLARE @TenDoiSach NVARCHAR(255) = LTRIM(RTRIM(@TenDoi));
                EXEC dbo.sp_DoiCongTac_Insert
                     @Ten = @TenDoiSach,
                     @DonViId = @DonViId,
                     @TruongDoi = NULL,
                     @SoNguoi = NULL,
                     @LoaiDoi = @LoaiDoi,
                     @DienThoai = NULL,
                     @NewId = @DoiId OUTPUT;
                SET @DoiMoi = 1;
                SET @LoaiDoiThucTe = @LoaiDoi;
            END

            EXEC dbo.sp_PhuongAn_Insert
                 @DoiCongTacId = @DoiId,
                 @TenCongViec = @TenCongViec,
                 @DiaDiem = @DiaDiem,
                 @ThoiGianBatDau = @TuLuc,
                 @ThoiGianKetThuc = @DenLuc,
                 @LoaiHeThong = @LoaiHeThong,
                 @KeHoachTomTat = @KeHoachTomTat,
                 @TruyCapTuXa = @TruyCapTuXa,
                 @SuDungUSB = @SuDungUSB,
                 @NhaThauDoiTac = @NhaThauDoiTac,
                 @DonViId = @DonViId,
                 @NguoiTaoId = @TaiKhoanId,
                 @NewId = @PaId OUTPUT,
                 @MaHoSo = @MaHoSo OUTPUT;

            INSERT INTO dbo.FaNap (PlanId, PhuongAnId, TaiKhoanId, DonViId, Nguon, NgayTao, PayloadSha256)
            VALUES (@PlanId, @PaId, @TaiKhoanId, @DonViId, ISNULL(@Nguon, N'portal'), GETDATE(), @PayloadSha256);
            SET @FaNapId = SCOPE_IDENTITY();

            DECLARE @Goc NVARCHAR(100) = N'~/App_Data/Uploads/' + CAST(@PaId AS NVARCHAR(20)) + N'/';
            DECLARE @Map TABLE (FileId BIGINT, DuongDan NVARCHAR(1000));

            INSERT INTO dbo.PhuongAn_File (PhuongAnId, TenFile, DuongDan, LoaiFile, NgayUpload)
            OUTPUT inserted.Id, inserted.DuongDan INTO @Map (FileId, DuongDan)
            SELECT @PaId, t.TenFile, @Goc + t.TenLuu, t.LoaiFile, GETDATE()
            FROM   @Tep t;

            INSERT INTO dbo.FaNap_Tep (FaNapId, PhuongAnId, PhuongAnFileId, DonViId, TenFile, Sha256, KichThuoc, NgayTao)
            SELECT @FaNapId, @PaId, m.FileId, @DonViId, t.TenFile, t.Sha256, t.KichThuoc, GETDATE()
            FROM   @Map m
                   INNER JOIN @Tep t ON @Goc + t.TenLuu = m.DuongDan;

            COMMIT;
        END
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    SELECT @PaId AS PhuongAnId, @MaHoSo AS MaHoSo, @DaCo AS DaCo, @DoiMoi AS DoiMoi, @LoaiDoiThucTe AS LoaiDoiThucTe;

    SELECT  t.TenFile, t.Sha256, t.KichThuoc
    FROM    dbo.FaNap_Tep t
    WHERE   t.FaNapId = @FaNapId
    ORDER BY t.Id;

    SELECT Sha256, TenFile, MaHoSo FROM @Trung ORDER BY MaHoSo, TenFile;
END
GO

PRINT N'24_sp_fa_api.sql: Da tao 8 stored procedure + 1 table type cho API /api/fa.';
GO
