/* =====================================================================
   23_fix_baocao_donvi.sql
   Dot sua bao mat / nghiep vu theo ra soat doc lap 2026-12-23 (KiemTraPA).
   CHI them cot NULL-able/co DEFAULT va CREATE OR ALTER cac SP - KHONG sua
   script cu, KHONG xoa du lieu. Chay lai nhieu lan an toan (idempotent).

   Yeu cau: SQL Server 2016 SP1 tro len (CREATE OR ALTER).
   Thu tu chay: sau 01..21, TRUOC 22_schema_fa_lien_ket.sql / 24_* (xem 22_).
   Sao luu CSDL truoc khi chay.

   Noi dung:
   (1) TaiKhoan.PhaiDoiMatKhau + sp_TaiKhoan_GetByTenDangNhap (tra them cot)
       + sp_TaiKhoan_SetPhaiDoiMatKhau  -> C2: ep doi mat khau lan dau.
   (2) sp_BaoCao_ThongKeTheoDonVi (+ @DonViId), sp_BaoCao_ChiTietViPham
       (+ @DonViId, @DoiCongTacId, tra them DonViId/DoiCongTacId) -> T2: loc
       theo Id don vi tai CSDL thay vi theo TEN don vi o tang ung dung.
       Ca 3 SP bao cao (them sp_BaoCao_ThongKeTheoDoiCongTac): #4 cot ket luan
       (SoDat/SoDatCoDieuKien/SoKhongDat, KetLuanHoSo) CHI tinh lan danh gia hien
       hanh DA DUYET (khop API /api/fa); so vi pham giu nguyen nhu ban cu.
       #8 @DenNgay chi lay phan ngay (truyen kem gio khong lay du 24h).
   (3) sp_DanhGia_ViPhamLapLai_GetByDanhGiaId: modifier (b) bo cac dong
       MucDo = 'KhuyenNghi' (khong phai vi pham - A5 MucDoViPhamCalculator).
   (4) sp_DanhGia_LuuChiTietVaKetLuan, sp_DanhGia_Duyet -> T5: BAT BUOC
       @KyVongLastModifiedAt khi ban ghi da co LastModifiedAt; Duyet chan
       NguoiDuyetId = NguoiDanhGiaId. Giu nguyen chu ky cu (chi them tham so
       co DEFAULT NULL o cuoi) de ma cu van goi duoc.
   (5) sp_DanhGia_TraBoSung (moi) -> tra ho so yeu cau bo sung.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* =====================================================================
   (1) Tai khoan: bat buoc doi mat khau
   ===================================================================== */
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.TaiKhoan') AND name = N'PhaiDoiMatKhau')
    ALTER TABLE dbo.TaiKhoan ADD PhaiDoiMatKhau BIT NOT NULL
        CONSTRAINT DF_TaiKhoan_PhaiDoiMatKhau DEFAULT (0);
GO

CREATE OR ALTER PROCEDURE dbo.sp_TaiKhoan_GetByTenDangNhap
    @TenDangNhap NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  tk.Id, tk.HoTen, tk.Email, tk.TenDangNhap, tk.MatKhauHash, tk.MatKhauSalt,
            tk.VaiTro, tk.DonViId, tk.HieuLuc, tk.NgayTao, tk.PhaiDoiMatKhau,
            dv.Ten AS TenDonVi
    FROM    dbo.TaiKhoan tk
            LEFT JOIN dbo.DonVi dv ON dv.Id = tk.DonViId
    WHERE   tk.TenDangNhap = @TenDangNhap;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_TaiKhoan_SetPhaiDoiMatKhau
    @Id             BIGINT,
    @PhaiDoiMatKhau BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TaiKhoan
    SET     PhaiDoiMatKhau = @PhaiDoiMatKhau
    WHERE   Id = @Id;
END
GO

/* Tai khoan 'admin' tao boi ban cu (mat khau mac dinh cong khai trong ma nguon) ma CHUA
   tung doi mat khau thi khong biet duoc tu CSDL - KHONG tu ep o day (co the khoa nham admin
   dang dung). Quan tri tu dat lai mat khau admin sau khi chay script (xem HUONG_DAN). */

/* =====================================================================
   (2) Bao cao: loc theo Id don vi
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_BaoCao_ThongKeTheoDonVi
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @DonViId    BIGINT = NULL   -- NULL = tat ca don vi (CHI Admin; BaoCaoController tu ep)
AS
BEGIN
    SET NOCOUNT ON;

    -- #8: chi lay PHAN NGAY cua @DenNgay (truyen kem gio khong duoc lay du 24h).
    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, CAST(CAST(@DenNgay AS DATE) AS DATETIME));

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
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'Dat'           THEN 1 ELSE 0 END) AS SoDat,
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'DatCoDieuKien' THEN 1 ELSE 0 END) AS SoDatCoDieuKien,
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'KhongDat'      THEN 1 ELSE 0 END) AS SoKhongDat,
        ISNULL(SUM(dgh.SoNghiemTrong), 0) AS SoNghiemTrong,
        ISNULL(SUM(dgh.SoNang), 0)        AS SoNang,
        ISNULL(SUM(dgh.SoNhe), 0)         AS SoNhe
    FROM    dbo.DonVi dv
            LEFT JOIN dbo.PhuongAn pa
                ON pa.DonViId = dv.Id
               AND pa.ThoiGianBatDau >= @TuNgay AND pa.ThoiGianBatDau < @DenNgayChot
            LEFT JOIN DanhGiaHienHanh dgh
                ON dgh.PhuongAnId = pa.Id AND dgh.rn = 1
    WHERE   (@DonViId IS NULL OR dv.Id = @DonViId)
    GROUP BY dv.Id, dv.Ten
    ORDER BY dv.Ten;
END
GO

/* sp_BaoCao_ThongKeTheoDoiCongTac (17_sp_baocao.sql): cung quy tac voi ThongKeTheoDonVi -
   #4 ket luan chi dem lan danh gia DA DUYET, #8 @DenNgay chi lay phan ngay. Giu nguyen chu ky. */
CREATE OR ALTER PROCEDURE dbo.sp_BaoCao_ThongKeTheoDoiCongTac
    @TuNgay     DATETIME,
    @DenNgay    DATETIME,
    @DonViId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, CAST(CAST(@DenNgay AS DATE) AS DATETIME));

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
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'Dat'           THEN 1 ELSE 0 END) AS SoDat,
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'DatCoDieuKien' THEN 1 ELSE 0 END) AS SoDatCoDieuKien,
        SUM(CASE WHEN dgh.TrangThai = N'DaDuyet' AND dgh.KetLuan = N'KhongDat'      THEN 1 ELSE 0 END) AS SoKhongDat,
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

CREATE OR ALTER PROCEDURE dbo.sp_BaoCao_ChiTietViPham
    @TuNgay         DATETIME,
    @DenNgay        DATETIME,
    @MucDo          NVARCHAR(20) = NULL,
    @Nhom           NVARCHAR(10) = NULL,
    @DonViId        BIGINT = NULL,   -- NULL = tat ca don vi (CHI Admin)
    @DoiCongTacId   BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- #8: chi lay PHAN NGAY cua @DenNgay (truyen kem gio khong duoc lay du 24h).
    DECLARE @DenNgayChot DATETIME = DATEADD(DAY, 1, CAST(CAST(@DenNgay AS DATE) AS DATETIME));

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
        -- #4: ket luan chi hien khi lan danh gia hien hanh DA DUYET (giong API /api/fa).
        CASE WHEN dgh.TrangThai = N'DaDuyet' THEN dgh.KetLuan ELSE NULL END AS KetLuanHoSo,
        pa.DonViId,
        pa.DoiCongTacId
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
            AND (@DonViId IS NULL OR pa.DonViId = @DonViId)
            AND (@DoiCongTacId IS NULL OR pa.DoiCongTacId = @DoiCongTacId)
    ORDER BY dgh.NgayDanhGia DESC, pa.MaHoSo, tc.Ma;
END
GO

/* =====================================================================
   (3) Modifier (b) vi pham lap lai: bo dong MucDo = 'KhuyenNghi'
   DanhGia_ChiTiet.MucDo luu muc GOC nguoi danh gia chon (15_sp_danhgia.sql);
   KhongDat + KhuyenNghi khong phai vi pham (A5) nen khong duoc tinh "lap lai".
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_DanhGia_ViPhamLapLai_GetByDanhGiaId
    @DanhGiaId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PhuongAnId BIGINT, @DoiCongTacId BIGINT, @NgayDanhGia DATETIME, @TrangThai NVARCHAR(30);

    SELECT @PhuongAnId = dg.PhuongAnId, @DoiCongTacId = pa.DoiCongTacId,
           @NgayDanhGia = dg.NgayDanhGia, @TrangThai = dg.TrangThai
    FROM dbo.DanhGia dg
    INNER JOIN dbo.PhuongAn pa ON pa.Id = dg.PhuongAnId
    WHERE dg.Id = @DanhGiaId;

    -- Danh gia dang lam: moc so sanh la thoi diem hien tai (se cap nhat khi hoan tat).
    IF @TrangThai = N'DangDanhGia' SET @NgayDanhGia = GETDATE();

    SELECT DISTINCT ct.TieuChiId
    FROM dbo.DanhGia_ChiTiet ct
    INNER JOIN dbo.DanhGia dg ON dg.Id = ct.DanhGiaId
    INNER JOIN dbo.PhuongAn pa ON pa.Id = dg.PhuongAnId
    WHERE pa.DoiCongTacId = @DoiCongTacId
      AND pa.Id <> @PhuongAnId
      AND dg.Id <> @DanhGiaId
      AND dg.TrangThai IN (N'ChoDuyet', N'DaDuyet')
      AND dg.NgayDanhGia < @NgayDanhGia
      AND ct.KetQua = N'KhongDat'
      AND (ct.MucDo IS NULL OR ct.MucDo <> N'KhuyenNghi');
END
GO

/* =====================================================================
   (4) T5: bat buoc LastModifiedAt khi Luu va Duyet
   Quy tac chung: ban ghi DA co LastModifiedAt (moi ban ghi tao tu 06_ tro di)
   -> @KyVongLastModifiedAt BAT BUOC va phai KHOP; thieu hoac lech -> THROW
   50008. Ban ghi cu LastModifiedAt NULL (truoc 06_) -> cho qua mot lan va SP
   tu dat LastModifiedAt, cac lan sau ap dung quy tac.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_DanhGia_LuuChiTietVaKetLuan
    @DanhGiaId              BIGINT,
    @ChiTiet                dbo.tt_DanhGia_ChiTiet READONLY,
    @KetLuan                NVARCHAR(30),
    @SoNghiemTrong          INT,
    @SoNang                 INT,
    @SoNhe                  INT,
    @TrangThai              NVARCHAR(30),
    @KyVongLastModifiedAt   DATETIME = NULL,
    @LastModifiedAtMoi      DATETIME = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        DECLARE @HienTai DATETIME, @Cu NVARCHAR(30);
        SELECT @HienTai = LastModifiedAt, @Cu = TrangThai
        FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DanhGiaId;

        IF @Cu IS NULL
            THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @Cu = N'TraBoSung'
            THROW 50012, N'Lần đánh giá này đã trả hồ sơ yêu cầu bổ sung, không sửa tiếp.', 1;
        IF @HienTai IS NOT NULL AND @KyVongLastModifiedAt IS NULL
            THROW 50008, N'Thiếu mốc phiên bản dữ liệu (trang đã cũ), vui lòng tải lại trang.', 1;
        IF @KyVongLastModifiedAt IS NOT NULL AND (@HienTai IS NULL OR @HienTai <> @KyVongLastModifiedAt)
            THROW 50008, N'Dữ liệu đã bị người khác sửa, vui lòng tải lại trang.', 1;

        EXEC dbo.sp_DanhGia_ChiTiet_ReplaceAll @DanhGiaId = @DanhGiaId, @ChiTiet = @ChiTiet;

        SET @LastModifiedAtMoi = GETDATE();
        EXEC dbo.sp_DanhGia_UpdateKetLuan
            @Id = @DanhGiaId, @KetLuan = @KetLuan, @SoNghiemTrong = @SoNghiemTrong,
            @SoNang = @SoNang, @SoNhe = @SoNhe, @TrangThai = @TrangThai;

        UPDATE dbo.DanhGia SET LastModifiedAt = @LastModifiedAtMoi WHERE Id = @DanhGiaId;

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_DanhGia_Duyet
    @Id                     BIGINT,
    @NguoiDuyetId           BIGINT,
    @KetLuan                NVARCHAR(30),
    @GhiChuDuyet            NVARCHAR(1000),
    -- TVP READONLY khong duoc co DEFAULT (xem ghi chu 15_sp_danhgia.sql).
    @ChiTietSnapshot        dbo.tt_DanhGia_ChiTiet_Snapshot READONLY,
    -- T5: tham so moi, DEFAULT NULL de khong vo chu ky cu; SP tu bat buoc khi ban ghi da co LastModifiedAt.
    @KyVongLastModifiedAt   DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF @KetLuan NOT IN (N'Dat', N'DatCoDieuKien', N'KhongDat')
            THROW 50005, N'Kết luận không hợp lệ.', 1;

        DECLARE @Cu NVARCHAR(30), @PhuongAnId BIGINT, @HienTai DATETIME, @NguoiDanhGiaId BIGINT;
        SELECT @Cu = TrangThai, @PhuongAnId = PhuongAnId, @HienTai = LastModifiedAt, @NguoiDanhGiaId = NguoiDanhGiaId
        FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
        IF @Cu IS NULL THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @Cu <> N'ChoDuyet' THROW 50007, N'Chỉ duyệt được đánh giá ở trạng thái Chờ duyệt.', 1;

        -- T5: tach biet nhiem vu - nguoi lap danh gia khong tu duyet (ke ca Admin).
        IF @NguoiDanhGiaId IS NOT NULL AND @NguoiDanhGiaId = @NguoiDuyetId
            THROW 50010, N'Người lập đánh giá không được tự duyệt kết luận của chính mình.', 1;

        IF @HienTai IS NOT NULL AND @KyVongLastModifiedAt IS NULL
            THROW 50008, N'Thiếu mốc phiên bản dữ liệu (trang đã cũ), vui lòng tải lại trang.', 1;
        IF @KyVongLastModifiedAt IS NOT NULL AND (@HienTai IS NULL OR @HienTai <> @KyVongLastModifiedAt)
            THROW 50008, N'Đánh giá đã được sửa sau khi bạn mở trang, vui lòng tải lại trang trước khi duyệt.', 1;

        UPDATE dbo.DanhGia
        SET TrangThai = N'DaDuyet',
            KetLuan = @KetLuan,
            NguoiDuyetId = @NguoiDuyetId,
            NgayDuyet = GETDATE(),
            GhiChuDuyet = @GhiChuDuyet,
            LastModifiedAt = GETDATE()
        WHERE Id = @Id;

        /* Dong bang noi dung/dieu khoan/muc vi pham tai thoi diem duyet (giong 15_sp_danhgia.sql). */
        UPDATE ct
        SET NoiDungSnapshot = s.NoiDungSnapshot,
            DieuKhoanSnapshot = s.DieuKhoanSnapshot,
            MucDoGoc = s.MucDoGoc,
            MucDoSauDieuChinh = s.MucDoSauDieuChinh
        FROM dbo.DanhGia_ChiTiet ct
        INNER JOIN @ChiTietSnapshot s ON s.TieuChiId = ct.TieuChiId
        WHERE ct.DanhGiaId = @Id;

        UPDATE dbo.PhuongAn
        SET TrangThai = CASE WHEN @KetLuan = N'KhongDat' THEN N'TraLai' ELSE N'DaDuyet' END
        WHERE Id = @PhuongAnId;

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* =====================================================================
   (5) Tra ho so yeu cau bo sung (CLAUDE.md muc 7: "Chua du thong tin" khong
   duoc tinh la Dat - tra ho so yeu cau bo sung).
   - Chi khi DanhGia dang DangDanhGia/ChoDuyet va con >= 1 dong ChuaDuThongTin.
   - DanhGia.TrangThai = 'TraBoSung' (dong lan nay; lan nop lai sp_DanhGia_Insert
     tao LanDanhGia moi vi chi mo lai DangDanhGia/ChoDuyet), KetLuan = NULL,
     GhiChuDuyet = ly do. PhuongAn.TrangThai = 'TraLai' (don vi sua + nop lai).
   - Nhat ky thao tac do DanhGiaController.TraHoSoBoSung ghi (Cls_Log.WriteAudit).
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_DanhGia_TraBoSung
    @Id                     BIGINT,
    @LyDo                   NVARCHAR(1000),
    @KyVongLastModifiedAt   DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF @LyDo IS NULL OR LEN(LTRIM(RTRIM(@LyDo))) < 10
            THROW 50011, N'Phải ghi rõ lý do / nội dung cần bổ sung (tối thiểu 10 ký tự).', 1;

        DECLARE @Cu NVARCHAR(30), @PhuongAnId BIGINT, @HienTai DATETIME;
        SELECT @Cu = TrangThai, @PhuongAnId = PhuongAnId, @HienTai = LastModifiedAt
        FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;

        IF @Cu IS NULL THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @Cu NOT IN (N'DangDanhGia', N'ChoDuyet')
            THROW 50012, N'Chỉ trả hồ sơ bổ sung khi đánh giá đang làm hoặc chờ duyệt.', 1;
        IF @HienTai IS NOT NULL AND @KyVongLastModifiedAt IS NULL
            THROW 50008, N'Thiếu mốc phiên bản dữ liệu (trang đã cũ), vui lòng tải lại trang.', 1;
        IF @KyVongLastModifiedAt IS NOT NULL AND (@HienTai IS NULL OR @HienTai <> @KyVongLastModifiedAt)
            THROW 50008, N'Dữ liệu đã bị người khác sửa, vui lòng tải lại trang.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.DanhGia_ChiTiet WHERE DanhGiaId = @Id AND KetQua = N'ChuaDuThongTin')
            THROW 50013, N'Không còn tiêu chí "Chưa đủ thông tin" nên không trả hồ sơ bổ sung.', 1;

        UPDATE dbo.DanhGia
        SET TrangThai = N'TraBoSung',
            KetLuan = NULL,
            GhiChuDuyet = LEFT(LTRIM(RTRIM(@LyDo)), 1000),
            NgayDanhGia = GETDATE(),
            LastModifiedAt = GETDATE()
        WHERE Id = @Id;

        UPDATE dbo.PhuongAn SET TrangThai = N'TraLai' WHERE Id = @PhuongAnId;

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

PRINT N'23_fix_baocao_donvi.sql: Da them TaiKhoan.PhaiDoiMatKhau, cap nhat 8 SP (TaiKhoan x2, BaoCao x3, DanhGia x3) va tao sp_DanhGia_TraBoSung.';
GO
