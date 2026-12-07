/* =====================================================================
   15_sp_danhgia.sql — Module Danh gia phuong an (Agent D)
   Chi tao stored procedure + 1 table type (tham so TVP). KHONG tao/sua bang.
   Target: SQL Server 2016+.

   QUY UOC LUU MUC DO (quan trong cho module bao cao):
   - DanhGia_ChiTiet.MucDo luu MUC GOC do nguoi danh gia xac nhan/sua
     (truoc modifier nang bac). Ly do: schema khong co cot thu hai; neu luu
     muc da nang bac thi moi lan luu lai se bi nang bac chong.
   - Muc CUOI (sau modifier a/b/c) do Services\MucDoViPhamCalculator tinh;
     tong so vi pham SAU modifier duoc luu o DanhGia.SoNghiemTrong/SoNang/SoNhe.
     Thong ke theo muc: dung cac cot tong cua DanhGia, khong dem lai tu
     DanhGia_ChiTiet.MucDo.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* Xoa SP truoc (de drop duoc table type ma SP tham chieu) */
IF OBJECT_ID(N'dbo.sp_DanhGia_TieuChiApDung_GetByPhuongAnId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_TieuChiApDung_GetByPhuongAnId;
IF OBJECT_ID(N'dbo.sp_DanhGia_GetLichSuByPhuongAnId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_GetLichSuByPhuongAnId;
IF OBJECT_ID(N'dbo.sp_DanhGia_ViPhamLapLai_GetByDanhGiaId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_ViPhamLapLai_GetByDanhGiaId;
IF OBJECT_ID(N'dbo.sp_DanhGia_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_Insert;
IF OBJECT_ID(N'dbo.sp_DanhGia_ChiTiet_ReplaceAll', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_ChiTiet_ReplaceAll;
IF OBJECT_ID(N'dbo.sp_DanhGia_UpdateKetLuan', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_UpdateKetLuan;
IF OBJECT_ID(N'dbo.sp_DanhGia_Duyet', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_Duyet;
IF OBJECT_ID(N'dbo.sp_DanhGia_GetById_WithChiTiet', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_GetById_WithChiTiet;
IF OBJECT_ID(N'dbo.sp_DanhGia_LuuChiTietVaKetLuan', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_LuuChiTietVaKetLuan;
IF OBJECT_ID(N'dbo.sp_DanhGia_ChiTiet_GetSnapshot', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_ChiTiet_GetSnapshot;
IF OBJECT_ID(N'dbo.sp_DanhGia_PhuongAn_GetCoGiamSat', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_PhuongAn_GetCoGiamSat;
GO

IF TYPE_ID(N'dbo.tt_DanhGia_ChiTiet') IS NOT NULL DROP TYPE dbo.tt_DanhGia_ChiTiet;
IF TYPE_ID(N'dbo.tt_DanhGia_ChiTiet_Snapshot') IS NOT NULL DROP TYPE dbo.tt_DanhGia_ChiTiet_Snapshot;
GO
CREATE TYPE dbo.tt_DanhGia_ChiTiet AS TABLE
(
    TieuChiId   BIGINT          NOT NULL,
    KetQua      NVARCHAR(30)    NOT NULL,
    MucDo       NVARCHAR(20)    NULL,
    BangChung   NVARCHAR(MAX)   NULL,
    KhuyenNghi  NVARCHAR(MAX)   NULL
);
GO

/* TVP dung cho sp_DanhGia_Duyet: dong bang (snapshot) noi dung/dieu khoan tieu chi va muc vi pham
   (goc + sau dieu chinh) tai thoi diem duyet - xem cot moi DanhGia_ChiTiet trong
   06_schema_snapshot_giamsat.sql va ghi chu dau sp_DanhGia_Duyet ben duoi. */
CREATE TYPE dbo.tt_DanhGia_ChiTiet_Snapshot AS TABLE
(
    TieuChiId           BIGINT          NOT NULL PRIMARY KEY,
    NoiDungSnapshot      NVARCHAR(MAX)   NULL,
    DieuKhoanSnapshot    NVARCHAR(500)   NULL,
    MucDoGoc             NVARCHAR(20)    NULL,
    MucDoSauDieuChinh    NVARCHAR(20)    NULL
);
GO

/* ---------------------------------------------------------------------
   Sinh checklist: tieu chi dang hieu luc, ap dung cho ho so.
   DieuKienApDung = CSV tag (OT,NhaThau,TruyCapTuXa,USB); NULL/'' = luon ap dung;
   co tag thi ap dung khi khop IT NHAT 1 tag voi co cua phuong an.
   Cac co @CoXxx = NULL -> tu suy tu PhuongAn/DoiCongTac.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_TieuChiApDung_GetByPhuongAnId
    @PhuongAnId     BIGINT,
    @CoOT           BIT = NULL,
    @CoNhaThau      BIT = NULL,
    @CoTruyCapTuXa  BIT = NULL,
    @CoUSB          BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        @CoOT          = ISNULL(@CoOT, CASE WHEN pa.LoaiHeThong IN (N'OT', N'IT_OT') THEN 1 ELSE 0 END),
        @CoNhaThau     = ISNULL(@CoNhaThau, CASE WHEN d.LoaiDoi = N'NhaThau'
                                                  OR LEN(LTRIM(RTRIM(ISNULL(pa.NhaThauDoiTac, N'')))) > 0
                                                 THEN 1 ELSE 0 END),
        @CoTruyCapTuXa = ISNULL(@CoTruyCapTuXa, pa.TruyCapTuXa),
        @CoUSB         = ISNULL(@CoUSB, pa.SuDungUSB)
    FROM dbo.PhuongAn pa
    INNER JOIN dbo.DoiCongTac d ON d.Id = pa.DoiCongTacId
    WHERE pa.Id = @PhuongAnId;

    SET @CoOT = ISNULL(@CoOT, 0);
    SET @CoNhaThau = ISNULL(@CoNhaThau, 0);
    SET @CoTruyCapTuXa = ISNULL(@CoTruyCapTuXa, 0);
    SET @CoUSB = ISNULL(@CoUSB, 0);

    SELECT
        tc.Id, tc.Ma, tc.Nhom, tc.TenNhom, tc.NoiDung, tc.DieuKhoanCanCu, tc.NguonApDung,
        tc.MucDoMacDinh, tc.DeXuat, tc.DieuKienApDung, tc.ThuTu, tc.PhienBan
    FROM dbo.TieuChi tc
    CROSS APPLY (SELECT N',' + REPLACE(ISNULL(tc.DieuKienApDung, N''), N' ', N'') + N',' AS Tags) t
    WHERE tc.HieuLuc = 1
      AND (
            tc.DieuKienApDung IS NULL
         OR LTRIM(RTRIM(tc.DieuKienApDung)) = N''
         OR (@CoOT = 1          AND t.Tags LIKE N'%,' + N'OT' + N',%')
         OR (@CoNhaThau = 1     AND t.Tags LIKE N'%,' + N'NhaThau' + N',%')
         OR (@CoTruyCapTuXa = 1 AND t.Tags LIKE N'%,' + N'TruyCapTuXa' + N',%')
         OR (@CoUSB = 1         AND t.Tags LIKE N'%,' + N'USB' + N',%')
      )
    ORDER BY tc.Nhom, tc.ThuTu, tc.Ma;
END
GO

/* ---------------------------------------------------------------------
   Lich su danh gia cua 1 phuong an (so sanh giua cac lan nop lai).
   RS1: thong tin phuong an; RS2: cac lan danh gia; RS3: chi tiet cua tat ca cac lan.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_GetLichSuByPhuongAnId
    @PhuongAnId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT pa.Id, pa.MaHoSo, pa.TenCongViec, pa.DonViId, pa.DoiCongTacId, d.Ten AS TenDoiCongTac,
           pa.TrangThai AS TrangThaiPhuongAn
    FROM dbo.PhuongAn pa
    INNER JOIN dbo.DoiCongTac d ON d.Id = pa.DoiCongTacId
    WHERE pa.Id = @PhuongAnId;

    SELECT dg.Id, dg.PhuongAnId, dg.LanDanhGia, dg.NguoiDanhGiaId, nd.HoTen AS TenNguoiDanhGia,
           dg.KetLuan, dg.SoNghiemTrong, dg.SoNang, dg.SoNhe, dg.TrangThai, dg.NgayDanhGia,
           dg.PhienBanTieuChi, dg.NguoiDuyetId, du.HoTen AS TenNguoiDuyet, dg.NgayDuyet, dg.GhiChuDuyet
    FROM dbo.DanhGia dg
    LEFT JOIN dbo.TaiKhoan nd ON nd.Id = dg.NguoiDanhGiaId
    LEFT JOIN dbo.TaiKhoan du ON du.Id = dg.NguoiDuyetId
    WHERE dg.PhuongAnId = @PhuongAnId
    ORDER BY dg.LanDanhGia;

    SELECT ct.Id, ct.DanhGiaId, ct.TieuChiId, tc.Ma, tc.Nhom, tc.TenNhom, tc.NoiDung, tc.ThuTu,
           ct.KetQua, ct.MucDo, ct.BangChung, ct.KhuyenNghi
    FROM dbo.DanhGia_ChiTiet ct
    INNER JOIN dbo.DanhGia dg ON dg.Id = ct.DanhGiaId
    INNER JOIN dbo.TieuChi tc ON tc.Id = ct.TieuChiId
    WHERE dg.PhuongAnId = @PhuongAnId
    ORDER BY tc.Nhom, tc.ThuTu, tc.Ma, dg.LanDanhGia;
END
GO

/* ---------------------------------------------------------------------
   Modifier (b): TieuChiId da tung KhongDat o cac DanhGia TRUOC DO cua
   PhuongAn KHAC cung DoiCongTacId. Chi tinh danh gia da hoan tat
   (ChoDuyet/DaDuyet) va NgayDanhGia som hon danh gia dang xet (assumption A4).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_ViPhamLapLai_GetByDanhGiaId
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
      AND ct.KetQua = N'KhongDat';
END
GO

/* ---------------------------------------------------------------------
   Tao lan danh gia moi (LanDanhGia = max+1). Neu phuong an dang co 1 danh gia
   chua duyet (DangDanhGia/ChoDuyet) thi tra ve Id cua danh gia do (@DaTonTai=1)
   de tranh tao trung.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_Insert
    @PhuongAnId         BIGINT,
    @NguoiDanhGiaId     BIGINT,
    @PhienBanTieuChi    INT,
    @Id                 BIGINT OUTPUT,
    @DaTonTai           BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF NOT EXISTS (SELECT 1 FROM dbo.PhuongAn WHERE Id = @PhuongAnId)
            THROW 50001, N'Không tìm thấy phương án.', 1;

        SET @DaTonTai = 0;
        SET @Id = NULL;
        SELECT TOP 1 @Id = Id
        FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK)
        WHERE PhuongAnId = @PhuongAnId AND TrangThai IN (N'DangDanhGia', N'ChoDuyet')
        ORDER BY LanDanhGia DESC;

        IF @Id IS NOT NULL
        BEGIN
            SET @DaTonTai = 1;
        END
        ELSE
        BEGIN
            DECLARE @Lan INT;
            SELECT @Lan = ISNULL(MAX(LanDanhGia), 0) + 1
            FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK)
            WHERE PhuongAnId = @PhuongAnId;

            INSERT INTO dbo.DanhGia (PhuongAnId, LanDanhGia, NguoiDanhGiaId, KetLuan,
                                     SoNghiemTrong, SoNang, SoNhe, TrangThai, NgayDanhGia, PhienBanTieuChi, LastModifiedAt)
            VALUES (@PhuongAnId, @Lan, @NguoiDanhGiaId, NULL, 0, 0, 0, N'DangDanhGia', GETDATE(), @PhienBanTieuChi, GETDATE());

            SET @Id = SCOPE_IDENTITY();
        END

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ---------------------------------------------------------------------
   Thay toan bo chi tiet cua 1 danh gia (xoa het, insert lai) trong 1 transaction.
   MucDo = muc GOC nguoi danh gia chon (xem ghi chu dau file).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_ChiTiet_ReplaceAll
    @DanhGiaId  BIGINT,
    @ChiTiet    dbo.tt_DanhGia_ChiTiet READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        DECLARE @TrangThai NVARCHAR(30);
        SELECT @TrangThai = TrangThai FROM dbo.DanhGia WITH (UPDLOCK) WHERE Id = @DanhGiaId;

        IF @TrangThai IS NULL
            THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @TrangThai = N'DaDuyet'
            THROW 50003, N'Đánh giá đã được duyệt, không được sửa.', 1;

        DELETE FROM dbo.DanhGia_ChiTiet WHERE DanhGiaId = @DanhGiaId;

        INSERT INTO dbo.DanhGia_ChiTiet (DanhGiaId, TieuChiId, KetQua, MucDo, BangChung, KhuyenNghi)
        SELECT @DanhGiaId, c.TieuChiId, c.KetQua,
               CASE WHEN c.KetQua = N'KhongDat' THEN c.MucDo ELSE NULL END,
               c.BangChung, c.KhuyenNghi
        FROM @ChiTiet c;

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ---------------------------------------------------------------------
   Cap nhat tong vi pham (SAU modifier) + ket luan de xuat + trang thai.
   @TrangThai: DangDanhGia (luu nhap) | ChoDuyet (hoan tat danh gia).
   Khi ChoDuyet: NgayDanhGia = thoi diem hoan tat; PhuongAn.TrangThai = DaDanhGia.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_UpdateKetLuan
    @Id             BIGINT,
    @KetLuan        NVARCHAR(30),
    @SoNghiemTrong  INT,
    @SoNang         INT,
    @SoNhe          INT,
    @TrangThai      NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF @TrangThai NOT IN (N'DangDanhGia', N'ChoDuyet')
            THROW 50004, N'Trạng thái không hợp lệ.', 1;
        IF @KetLuan IS NOT NULL AND @KetLuan NOT IN (N'Dat', N'DatCoDieuKien', N'KhongDat')
            THROW 50005, N'Kết luận không hợp lệ.', 1;
        IF @TrangThai = N'ChoDuyet' AND @KetLuan IS NULL
            THROW 50006, N'Chưa có kết luận, không thể hoàn tất đánh giá.', 1;

        DECLARE @Cu NVARCHAR(30), @PhuongAnId BIGINT;
        SELECT @Cu = TrangThai, @PhuongAnId = PhuongAnId FROM dbo.DanhGia WITH (UPDLOCK) WHERE Id = @Id;
        IF @Cu IS NULL THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @Cu = N'DaDuyet' THROW 50003, N'Đánh giá đã được duyệt, không được sửa.', 1;

        UPDATE dbo.DanhGia
        SET KetLuan = @KetLuan,
            SoNghiemTrong = @SoNghiemTrong,
            SoNang = @SoNang,
            SoNhe = @SoNhe,
            TrangThai = @TrangThai,
            NgayDanhGia = CASE WHEN @TrangThai = N'ChoDuyet' THEN GETDATE() ELSE NgayDanhGia END
        WHERE Id = @Id;

        IF @TrangThai = N'ChoDuyet'
            UPDATE dbo.PhuongAn SET TrangThai = N'DaDanhGia' WHERE Id = @PhuongAnId;

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ---------------------------------------------------------------------
   Lanh dao duyet ket luan (co the override KetLuan; tinh hop le cua override
   da kiem tra o MucDoViPhamCalculator.KiemTraKetLuanDuyet phia server).
   PhuongAn.TrangThai: KhongDat -> TraLai (phai sua phuong an), con lai -> DaDuyet.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_Duyet
    @Id                 BIGINT,
    @NguoiDuyetId       BIGINT,
    @KetLuan            NVARCHAR(30),
    @GhiChuDuyet        NVARCHAR(1000),
    -- SQL Server KHONG cho phep gan DEFAULT cho tham so TVP READONLY (loi cu: "Incorrect
    -- syntax near '='" khi tao SP - phat hien 2026-12-07 khi chay thu script nay, SP nay
    -- chua bao gio tao duoc tren bat ky DB nao truoc do). Khong can default vi caller duy
    -- nhat (DanhGiaController.Duyet) LUON truyen TVP nay (co the la bang rong) - xem
    -- BuildSnapshotTable.
    @ChiTietSnapshot    dbo.tt_DanhGia_ChiTiet_Snapshot READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        IF @KetLuan NOT IN (N'Dat', N'DatCoDieuKien', N'KhongDat')
            THROW 50005, N'Kết luận không hợp lệ.', 1;

        DECLARE @Cu NVARCHAR(30), @PhuongAnId BIGINT;
        SELECT @Cu = TrangThai, @PhuongAnId = PhuongAnId FROM dbo.DanhGia WITH (UPDLOCK) WHERE Id = @Id;
        IF @Cu IS NULL THROW 50002, N'Không tìm thấy lần đánh giá.', 1;
        IF @Cu <> N'ChoDuyet' THROW 50007, N'Chỉ duyệt được đánh giá ở trạng thái Chờ duyệt.', 1;

        UPDATE dbo.DanhGia
        SET TrangThai = N'DaDuyet',
            KetLuan = @KetLuan,
            NguoiDuyetId = @NguoiDuyetId,
            NgayDuyet = GETDATE(),
            GhiChuDuyet = @GhiChuDuyet
        WHERE Id = @Id;

        /* Viec 1 (CLAUDE.md muc 7/9): dong bang noi dung/dieu khoan tieu chi va muc vi pham
           (goc + sau dieu chinh) tai thoi diem duyet, luu vao 4 cot moi cua DanhGia_ChiTiet
           (06_schema_snapshot_giamsat.sql). Tu luc nay KetQua/BienBan/XuatWord cua ho so DaDuyet
           phai doc cac cot nay, khong tinh/doc lai tu PhuongAn/DoiCongTac/TieuChi hien tai
           (xem DanhGiaController.TaoViewModel). Neu @ChiTietSnapshot la bang RONG (0 dong)
           thi khong cot nao duoc ghi - khong loi, chi la khong co snapshot nao de ap. */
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

/* ---------------------------------------------------------------------
   Lay 1 danh gia kem chi tiet.
   RS1: header (DanhGia + PhuongAn + DoiCongTac + DonVi)
   RS2: chi tiet (join TieuChi)
   RS3: cac buoc ke hoach thuc hien
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_GetById_WithChiTiet
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PhuongAnId BIGINT = (SELECT PhuongAnId FROM dbo.DanhGia WHERE Id = @Id);

    SELECT dg.Id, dg.PhuongAnId, dg.LanDanhGia, dg.NguoiDanhGiaId, nd.HoTen AS TenNguoiDanhGia,
           dg.KetLuan, dg.SoNghiemTrong, dg.SoNang, dg.SoNhe, dg.TrangThai, dg.NgayDanhGia,
           dg.PhienBanTieuChi, dg.NguoiDuyetId, du.HoTen AS TenNguoiDuyet, dg.NgayDuyet, dg.GhiChuDuyet,
           pa.MaHoSo, pa.TenCongViec, pa.DiaDiem, pa.ThoiGianBatDau, pa.ThoiGianKetThuc,
           pa.LoaiHeThong, pa.CapDoHTTT, pa.KeHoachTomTat, pa.TruyCapTuXa, pa.SuDungUSB,
           pa.NhaThauDoiTac, pa.TrangThai AS TrangThaiPhuongAn, pa.DonViId,
           dv.Ten AS TenDonVi,
           pa.DoiCongTacId, d.Ten AS TenDoiCongTac, d.LoaiDoi, d.TruongDoi
    FROM dbo.DanhGia dg
    INNER JOIN dbo.PhuongAn pa ON pa.Id = dg.PhuongAnId
    INNER JOIN dbo.DoiCongTac d ON d.Id = pa.DoiCongTacId
    LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
    LEFT JOIN dbo.TaiKhoan nd ON nd.Id = dg.NguoiDanhGiaId
    LEFT JOIN dbo.TaiKhoan du ON du.Id = dg.NguoiDuyetId
    WHERE dg.Id = @Id;

    SELECT ct.Id, ct.DanhGiaId, ct.TieuChiId, tc.Ma, tc.Nhom, tc.TenNhom, tc.NoiDung,
           tc.DieuKhoanCanCu, tc.NguonApDung, tc.MucDoMacDinh, tc.DeXuat, tc.ThuTu,
           ct.KetQua, ct.MucDo, ct.BangChung, ct.KhuyenNghi
    FROM dbo.DanhGia_ChiTiet ct
    INNER JOIN dbo.TieuChi tc ON tc.Id = ct.TieuChiId
    WHERE ct.DanhGiaId = @Id
    ORDER BY tc.Nhom, tc.ThuTu, tc.Ma;

    SELECT b.Id, b.STT, b.NoiDung, b.ThoiGian, b.NguoiPhuTrach, b.HeThongTacDong, b.ThietBiSuDung, b.KieuKetNoi
    FROM dbo.PhuongAn_Buoc b
    WHERE b.PhuongAnId = @PhuongAnId
    ORDER BY b.STT;
END
GO

/* ---------------------------------------------------------------------
   Viec 3 (CLAUDE.md muc 9 buoc 4): thay toan bo chi tiet + cap nhat tong/ket
   luan trong 1 SP (1 transaction), co kiem soat tranh chap don gian qua
   DanhGia.LastModifiedAt (06_schema_snapshot_giamsat.sql). Goi lai 2 SP da co
   (sp_DanhGia_ChiTiet_ReplaceAll, sp_DanhGia_UpdateKetLuan) qua EXEC - 2 SP do
   da tu nhan biet dang nam trong transaction cua caller (@OwnTran) nen khong
   tu COMMIT/ROLLBACK giua duong.
   @KyVongLastModifiedAt = NULL (client chua gui, vi Views\DanhGia\Checklist.cshtml
   chua duoc cap nhat de doc/gui lai gia tri nay - ngoai pham vi sua doi lan nay)
   -> BO QUA kiem tra tranh chap, giu dung hanh vi hien tai (khong regress).
   Khi co gia tri -> so khop UPDLOCK/HOLDLOCK voi ban ghi hien tai; khong khop
   thi THROW 50008 (loi 5xxxx -> DanhGiaController.LoiChoNguoiDung da tu lo
   nguyen message nay ra client).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_LuuChiTietVaKetLuan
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

        IF @KyVongLastModifiedAt IS NOT NULL
        BEGIN
            DECLARE @HienTai DATETIME;
            SELECT @HienTai = LastModifiedAt FROM dbo.DanhGia WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DanhGiaId;
            IF @HienTai IS NULL OR @HienTai <> @KyVongLastModifiedAt
                THROW 50008, N'Dữ liệu đã bị người khác sửa, vui lòng tải lại trang.', 1;
        END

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

/* ---------------------------------------------------------------------
   Viec 1: doc snapshot da dong bang luc duyet cho 1 lan danh gia (dung cho
   DanhGiaController.TaoViewModel khi TrangThai = DaDuyet).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_ChiTiet_GetSnapshot
    @DanhGiaId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TieuChiId, NoiDungSnapshot, DieuKhoanSnapshot, MucDoGoc, MucDoSauDieuChinh
    FROM dbo.DanhGia_ChiTiet
    WHERE DanhGiaId = @DanhGiaId;
END
GO

/* ---------------------------------------------------------------------
   Viec 4: doc PhuongAn.CoGiamSat (06_schema_snapshot_giamsat.sql) cho modifier
   (c) trong MucDoViPhamCalculator.ThoaDieuKienC. BIT NULL -> NULL = chua khai
   bao (xem ghi chu A2 trong Services\MucDoViPhamCalculator.cs).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_DanhGia_PhuongAn_GetCoGiamSat
    @PhuongAnId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CoGiamSat FROM dbo.PhuongAn WHERE Id = @PhuongAnId;
END
GO

PRINT N'15_sp_danhgia.sql: Da tao xong SP module Danh gia.';
GO
