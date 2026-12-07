/* =====================================================================
   14_sp_phuongan.sql
   Stored procedure cho module Ho so phuong an (Agent: Doi cong tac + Ho so
   phuong an). Chi doc schema tu 01_schema.sql (bang PhuongAn, PhuongAn_Buoc,
   PhuongAn_File, DoiCongTac, DonVi, DanhGia), KHONG tao/sua bang o day.
   Target: SQL Server 2016+.

   Quy uoc "danh gia hien hanh" cua 1 PhuongAn = ban ghi DanhGia co
   LanDanhGia LON NHAT (ROW_NUMBER() OVER (PARTITION BY PhuongAnId ORDER BY
   LanDanhGia DESC) = 1) - cung quy uoc voi 16_sp_dashboard.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_PhuongAn_File_Delete', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_File_Delete;
IF OBJECT_ID(N'dbo.sp_PhuongAn_File_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_File_Insert;
IF OBJECT_ID(N'dbo.sp_PhuongAn_File_GetByPhuongAnId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_File_GetByPhuongAnId;
IF OBJECT_ID(N'dbo.sp_PhuongAn_Buoc_ReplaceAll', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_Buoc_ReplaceAll;
IF OBJECT_ID(N'dbo.sp_PhuongAn_Buoc_GetByPhuongAnId', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_Buoc_GetByPhuongAnId;
IF OBJECT_ID(N'dbo.sp_PhuongAn_SetTrangThai', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_SetTrangThai;
IF OBJECT_ID(N'dbo.sp_PhuongAn_Update', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_Update;
IF OBJECT_ID(N'dbo.sp_PhuongAn_Insert', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_Insert;
IF OBJECT_ID(N'dbo.sp_PhuongAn_GetById', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_GetById;
IF OBJECT_ID(N'dbo.sp_PhuongAn_GetList', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_GetList;
GO

IF TYPE_ID(N'dbo.tt_PhuongAn_Buoc') IS NOT NULL DROP TYPE dbo.tt_PhuongAn_Buoc;
GO
CREATE TYPE dbo.tt_PhuongAn_Buoc AS TABLE
(
    STT             INT             NOT NULL,
    NoiDung         NVARCHAR(1000)  NOT NULL,
    ThoiGian        NVARCHAR(100)   NULL,
    NguoiPhuTrach   NVARCHAR(255)   NULL,
    HeThongTacDong  NVARCHAR(255)   NULL,
    ThietBiSuDung   NVARCHAR(255)   NULL,
    KieuKetNoi      NVARCHAR(255)   NULL
);
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_GetList : man danh sach ho so (muc 5.1 CLAUDE.md).
   Loc theo doi cong tac / khoang ngay (ThoiGianBatDau) / don vi / trang
   thai / ket luan (cua danh gia hien hanh) / muc vi pham (cua danh gia
   hien hanh). Sap xep ThoiGianBatDau TANG (ho so sap toi han len tren).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_GetList
    @DoiCongTacId   BIGINT          = NULL,
    @TuNgay         DATETIME        = NULL,
    @DenNgay        DATETIME        = NULL,
    @DonViId        BIGINT          = NULL,
    @TrangThai      NVARCHAR(30)    = NULL,
    @KetLuan        NVARCHAR(30)    = NULL,
    @MucViPham      NVARCHAR(20)    = NULL  -- NghiemTrong/Nang/Nhe
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DenNgayChot DATETIME = CASE WHEN @DenNgay IS NULL THEN NULL ELSE DATEADD(DAY, 1, @DenNgay) END;

    ;WITH DanhGiaHienHanh AS
    (
        SELECT  dg.*,
                ROW_NUMBER() OVER (PARTITION BY dg.PhuongAnId ORDER BY dg.LanDanhGia DESC) AS rn
        FROM    dbo.DanhGia dg
    )
    SELECT  pa.Id, pa.MaHoSo, pa.DoiCongTacId, dct.Ten AS TenDoiCongTac,
            pa.DonViId, dv.Ten AS TenDonVi,
            pa.TenCongViec, pa.DiaDiem, pa.ThoiGianBatDau, pa.ThoiGianKetThuc,
            pa.KeHoachTomTat, pa.LoaiHeThong, pa.TrangThai,
            dgh.KetLuan, dgh.SoNghiemTrong, dgh.SoNang, dgh.SoNhe
    FROM    dbo.PhuongAn pa
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
            LEFT JOIN DanhGiaHienHanh dgh ON dgh.PhuongAnId = pa.Id AND dgh.rn = 1
    WHERE   (@DoiCongTacId IS NULL OR pa.DoiCongTacId = @DoiCongTacId)
      AND   (@TuNgay IS NULL OR pa.ThoiGianBatDau >= @TuNgay)
      AND   (@DenNgayChot IS NULL OR pa.ThoiGianBatDau < @DenNgayChot)
      AND   (@DonViId IS NULL OR pa.DonViId = @DonViId)
      AND   (@TrangThai IS NULL OR pa.TrangThai = @TrangThai)
      AND   (@KetLuan IS NULL OR dgh.KetLuan = @KetLuan)
      AND   (
                @MucViPham IS NULL
             OR (@MucViPham = N'NghiemTrong' AND ISNULL(dgh.SoNghiemTrong, 0) > 0)
             OR (@MucViPham = N'Nang'        AND ISNULL(dgh.SoNang, 0) > 0)
             OR (@MucViPham = N'Nhe'         AND ISNULL(dgh.SoNhe, 0) > 0)
            )
    ORDER BY pa.ThoiGianBatDau ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_GetById : 1 ho so (man sua + dau trang man ket qua danh gia)
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_GetById
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  pa.Id, pa.MaHoSo, pa.DoiCongTacId, dct.Ten AS TenDoiCongTac,
            dct.TruongDoi, dct.SoNguoi AS SoNguoiDoi, dct.LoaiDoi, dct.DienThoai AS DienThoaiDoi,
            pa.TenCongViec, pa.DiaDiem, pa.ThoiGianBatDau, pa.ThoiGianKetThuc,
            pa.LoaiHeThong, pa.CapDoHTTT, pa.KeHoachTomTat,
            pa.TruyCapTuXa, pa.TaiKhoanSuDung, pa.SuDungUSB, pa.NhaThauDoiTac,
            pa.SaoLuuTruocKhi, pa.PhuongAnKhoiPhuc, pa.DauMoiBaoCaoSuCo,
            pa.TrangThai, pa.DonViId, dv.Ten AS TenDonVi,
            pa.NguoiTaoId, pa.NgayTao,
            pa.SoCongVanDonVi, pa.NgayCongVanDonVi, pa.SoCongVanPheDuyet, pa.NgayPheDuyet,
            pa.NguoiKyPheDuyet, pa.ChucVuKy, pa.PhongBanXuLy, pa.CoGiamSat
    FROM    dbo.PhuongAn pa
            INNER JOIN dbo.DoiCongTac dct ON dct.Id = pa.DoiCongTacId
            LEFT JOIN dbo.DonVi dv ON dv.Id = pa.DonViId
    WHERE   pa.Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_Insert : tao ho so moi, tu sinh MaHoSo dang PA-{yyyy}-{0001}.
   Dung sp_getapplock (@LockOwner='Transaction') de tranh race condition khi
   nhieu nguoi tao ho so cung luc trong cung nam.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_Insert
    @DoiCongTacId       BIGINT,
    @TenCongViec        NVARCHAR(500),
    @DiaDiem            NVARCHAR(500)   = NULL,
    @ThoiGianBatDau     DATETIME,
    @ThoiGianKetThuc    DATETIME,
    @LoaiHeThong        NVARCHAR(10),
    @CapDoHTTT          NVARCHAR(20)    = NULL,
    @KeHoachTomTat      NVARCHAR(MAX)   = NULL,
    @TruyCapTuXa        BIT             = 0,
    @TaiKhoanSuDung     NVARCHAR(500)   = NULL,
    @SuDungUSB          BIT             = 0,
    @NhaThauDoiTac      NVARCHAR(500)   = NULL,
    @SaoLuuTruocKhi     BIT             = 0,
    @PhuongAnKhoiPhuc   NVARCHAR(MAX)   = NULL,
    @DauMoiBaoCaoSuCo   NVARCHAR(255)   = NULL,
    @SoCongVanDonVi     NVARCHAR(50)    = NULL,
    @NgayCongVanDonVi   DATE            = NULL,
    @SoCongVanPheDuyet  NVARCHAR(50)    = NULL,
    @NgayPheDuyet       DATE            = NULL,
    @NguoiKyPheDuyet    NVARCHAR(255)   = NULL,
    @ChucVuKy           NVARCHAR(255)   = NULL,
    @PhongBanXuLy       NVARCHAR(100)   = NULL,
    @CoGiamSat          BIT             = NULL,
    @DonViId            BIGINT          = NULL,
    @NguoiTaoId         BIGINT          = NULL,
    @NewId              BIGINT OUTPUT,
    @MaHoSo             NVARCHAR(50)    OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.DoiCongTac WHERE Id = @DoiCongTacId)
        THROW 50321, N'Không tìm thấy đội công tác.', 1;
    IF @LoaiHeThong NOT IN (N'IT', N'OT', N'IT_OT')
        THROW 50322, N'Loại hệ thống tác động không hợp lệ (IT/OT/IT_OT).', 1;
    IF @ThoiGianKetThuc <= @ThoiGianBatDau
        THROW 50323, N'Thời gian kết thúc phải sau thời gian bắt đầu.', 1;
    IF LTRIM(RTRIM(ISNULL(@TenCongViec, N''))) = N''
        THROW 50324, N'Tên công việc không được để trống.', 1;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        DECLARE @LockResult INT;
        EXEC @LockResult = sp_getapplock
             @Resource = N'KiemTraPA_PhuongAn_MaHoSo',
             @LockMode = N'Exclusive',
             @LockOwner = N'Transaction',
             @LockTimeout = 5000;
        IF @LockResult < 0
            THROW 50325, N'Không lấy được khóa để sinh mã hồ sơ, vui lòng thử lại.', 1;

        DECLARE @Nam INT = YEAR(GETDATE());
        DECLARE @TienTo NVARCHAR(20) = N'PA-' + CAST(@Nam AS NVARCHAR(4)) + N'-';
        DECLARE @SoTiep INT;

        SELECT  @SoTiep = ISNULL(MAX(CAST(SUBSTRING(MaHoSo, LEN(@TienTo) + 1, 10) AS INT)), 0) + 1
        FROM    dbo.PhuongAn
        WHERE   MaHoSo LIKE @TienTo + N'%'
          AND   LEN(MaHoSo) = LEN(@TienTo) + 4
          AND   ISNUMERIC(SUBSTRING(MaHoSo, LEN(@TienTo) + 1, 10)) = 1;

        SET @MaHoSo = @TienTo + RIGHT(N'0000' + CAST(@SoTiep AS NVARCHAR(10)), 4);

        INSERT INTO dbo.PhuongAn
            (MaHoSo, DoiCongTacId, TenCongViec, DiaDiem, ThoiGianBatDau, ThoiGianKetThuc,
             LoaiHeThong, CapDoHTTT, KeHoachTomTat, TruyCapTuXa, TaiKhoanSuDung, SuDungUSB,
             NhaThauDoiTac, SaoLuuTruocKhi, PhuongAnKhoiPhuc, DauMoiBaoCaoSuCo,
             SoCongVanDonVi, NgayCongVanDonVi, SoCongVanPheDuyet, NgayPheDuyet,
             NguoiKyPheDuyet, ChucVuKy, PhongBanXuLy, CoGiamSat,
             TrangThai, DonViId, NguoiTaoId, NgayTao)
        VALUES
            (@MaHoSo, @DoiCongTacId, @TenCongViec, @DiaDiem, @ThoiGianBatDau, @ThoiGianKetThuc,
             @LoaiHeThong, @CapDoHTTT, @KeHoachTomTat, @TruyCapTuXa, @TaiKhoanSuDung, @SuDungUSB,
             @NhaThauDoiTac, @SaoLuuTruocKhi, @PhuongAnKhoiPhuc, @DauMoiBaoCaoSuCo,
             @SoCongVanDonVi, @NgayCongVanDonVi, @SoCongVanPheDuyet, @NgayPheDuyet,
             @NguoiKyPheDuyet, @ChucVuKy, @PhongBanXuLy, @CoGiamSat,
             N'Nhap', @DonViId, @NguoiTaoId, GETDATE());

        SET @NewId = SCOPE_IDENTITY();

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_Update : sua ho so (khong doi MaHoSo/TrangThai o day).
   Chan sua khi ho so da DaDuyet.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_Update
    @Id                 BIGINT,
    @DoiCongTacId       BIGINT,
    @TenCongViec        NVARCHAR(500),
    @DiaDiem            NVARCHAR(500)   = NULL,
    @ThoiGianBatDau     DATETIME,
    @ThoiGianKetThuc    DATETIME,
    @LoaiHeThong        NVARCHAR(10),
    @CapDoHTTT          NVARCHAR(20)    = NULL,
    @KeHoachTomTat      NVARCHAR(MAX)   = NULL,
    @TruyCapTuXa        BIT             = 0,
    @TaiKhoanSuDung     NVARCHAR(500)   = NULL,
    @SuDungUSB          BIT             = 0,
    @NhaThauDoiTac      NVARCHAR(500)   = NULL,
    @SaoLuuTruocKhi     BIT             = 0,
    @PhuongAnKhoiPhuc   NVARCHAR(MAX)   = NULL,
    @DauMoiBaoCaoSuCo   NVARCHAR(255)   = NULL,
    @SoCongVanDonVi     NVARCHAR(50)    = NULL,
    @NgayCongVanDonVi   DATE            = NULL,
    @SoCongVanPheDuyet  NVARCHAR(50)    = NULL,
    @NgayPheDuyet       DATE            = NULL,
    @NguoiKyPheDuyet    NVARCHAR(255)   = NULL,
    @ChucVuKy           NVARCHAR(255)   = NULL,
    @PhongBanXuLy       NVARCHAR(100)   = NULL,
    @CoGiamSat          BIT             = NULL,
    @DonViId            BIGINT          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TrangThaiHienTai NVARCHAR(30);
    SELECT @TrangThaiHienTai = TrangThai FROM dbo.PhuongAn WHERE Id = @Id;
    IF @TrangThaiHienTai IS NULL
        THROW 50326, N'Không tìm thấy hồ sơ phương án.', 1;
    /* Viec 5 CLAUDE.md: chi cho sua noi dung/file khi ho so dang Nhap hoac TraLai -
       khong chi chan DaDuyet nhu truoc, ma chan luon ca ChoDanhGia/DaDanhGia (dang
       cho/da co nguoi danh gia dua vao noi dung hien tai, sua ngam se lam sai lech
       ket qua danh gia da/dang thuc hien). */
    IF @TrangThaiHienTai NOT IN (N'Nhap', N'TraLai')
    BEGIN
        DECLARE @TenTrangThaiU NVARCHAR(50) = CASE @TrangThaiHienTai
            WHEN N'ChoDanhGia' THEN N'Chờ đánh giá'
            WHEN N'DaDanhGia'  THEN N'Đã đánh giá'
            WHEN N'DaDuyet'    THEN N'Đã duyệt'
            ELSE @TrangThaiHienTai END;
        DECLARE @MsgU NVARCHAR(400) = N'Hồ sơ đang ở trạng thái "' + @TenTrangThaiU
            + N'", không được sửa. Chỉ sửa được khi hồ sơ ở trạng thái Nháp hoặc Trả lại.';
        THROW 50327, @MsgU, 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.DoiCongTac WHERE Id = @DoiCongTacId)
        THROW 50321, N'Không tìm thấy đội công tác.', 1;
    IF @LoaiHeThong NOT IN (N'IT', N'OT', N'IT_OT')
        THROW 50322, N'Loại hệ thống tác động không hợp lệ (IT/OT/IT_OT).', 1;
    IF @ThoiGianKetThuc <= @ThoiGianBatDau
        THROW 50323, N'Thời gian kết thúc phải sau thời gian bắt đầu.', 1;
    IF LTRIM(RTRIM(ISNULL(@TenCongViec, N''))) = N''
        THROW 50324, N'Tên công việc không được để trống.', 1;

    UPDATE dbo.PhuongAn
    SET     DoiCongTacId = @DoiCongTacId,
            TenCongViec = @TenCongViec,
            DiaDiem = @DiaDiem,
            ThoiGianBatDau = @ThoiGianBatDau,
            ThoiGianKetThuc = @ThoiGianKetThuc,
            LoaiHeThong = @LoaiHeThong,
            CapDoHTTT = @CapDoHTTT,
            KeHoachTomTat = @KeHoachTomTat,
            TruyCapTuXa = @TruyCapTuXa,
            TaiKhoanSuDung = @TaiKhoanSuDung,
            SuDungUSB = @SuDungUSB,
            NhaThauDoiTac = @NhaThauDoiTac,
            SaoLuuTruocKhi = @SaoLuuTruocKhi,
            PhuongAnKhoiPhuc = @PhuongAnKhoiPhuc,
            DauMoiBaoCaoSuCo = @DauMoiBaoCaoSuCo,
            SoCongVanDonVi = @SoCongVanDonVi,
            NgayCongVanDonVi = @NgayCongVanDonVi,
            SoCongVanPheDuyet = @SoCongVanPheDuyet,
            NgayPheDuyet = @NgayPheDuyet,
            NguoiKyPheDuyet = @NguoiKyPheDuyet,
            ChucVuKy = @ChucVuKy,
            PhongBanXuLy = @PhongBanXuLy,
            CoGiamSat = @CoGiamSat,
            DonViId = @DonViId
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_SetTrangThai : doi trang thai ho so (vd Nhap/TraLai ->
   ChoDanhGia khi nop ho so). Khong cho doi khi dang DaDuyet (phai qua
   quy trinh DanhGia de mo lai). Cac trang thai ChoDanhGia/DaDanhGia/
   DaDuyet/TraLai con lai do module DanhGia tu set qua SP cua rieng ho
   (xem sp_DanhGia_UpdateKetLuan, sp_DanhGia_Duyet trong 15_sp_danhgia.sql).
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_SetTrangThai
    @Id         BIGINT,
    @TrangThai  NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TrangThai NOT IN (N'Nhap', N'ChoDanhGia', N'DaDanhGia', N'DaDuyet', N'TraLai')
        THROW 50328, N'Trạng thái không hợp lệ.', 1;

    DECLARE @Cu NVARCHAR(30);
    SELECT @Cu = TrangThai FROM dbo.PhuongAn WHERE Id = @Id;
    IF @Cu IS NULL
        THROW 50326, N'Không tìm thấy hồ sơ phương án.', 1;
    IF @Cu = N'DaDuyet'
        THROW 50327, N'Hồ sơ đã được duyệt, không tự đổi trạng thái qua màn hình này.', 1;

    UPDATE dbo.PhuongAn
    SET     TrangThai = @TrangThai
    WHERE   Id = @Id;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_Buoc_GetByPhuongAnId : cac buoc ke hoach thuc hien
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_Buoc_GetByPhuongAnId
    @PhuongAnId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  Id, PhuongAnId, STT, NoiDung, ThoiGian, NguoiPhuTrach,
            HeThongTacDong, ThietBiSuDung, KieuKetNoi
    FROM    dbo.PhuongAn_Buoc
    WHERE   PhuongAnId = @PhuongAnId
    ORDER BY STT ASC;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_Buoc_ReplaceAll : thay toan bo cac buoc ke hoach (xoa het,
   insert lai) trong 1 transaction. Chan sua khi ho so da DaDuyet.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_Buoc_ReplaceAll
    @PhuongAnId BIGINT,
    @Buoc       dbo.tt_PhuongAn_Buoc READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRAN;

        DECLARE @TrangThai NVARCHAR(30);
        SELECT @TrangThai = TrangThai FROM dbo.PhuongAn WITH (UPDLOCK) WHERE Id = @PhuongAnId;
        IF @TrangThai IS NULL
            THROW 50326, N'Không tìm thấy hồ sơ phương án.', 1;
        /* Viec 5 CLAUDE.md: dong bo quy tac voi sp_PhuongAn_Update - khong chi chan DaDuyet. */
        IF @TrangThai NOT IN (N'Nhap', N'TraLai')
        BEGIN
            DECLARE @TenTrangThaiB NVARCHAR(50) = CASE @TrangThai
                WHEN N'ChoDanhGia' THEN N'Chờ đánh giá'
                WHEN N'DaDanhGia'  THEN N'Đã đánh giá'
                WHEN N'DaDuyet'    THEN N'Đã duyệt'
                ELSE @TrangThai END;
            DECLARE @MsgB NVARCHAR(400) = N'Hồ sơ đang ở trạng thái "' + @TenTrangThaiB
                + N'", không được sửa kế hoạch thực hiện. Chỉ sửa được khi hồ sơ ở trạng thái Nháp hoặc Trả lại.';
            THROW 50327, @MsgB, 1;
        END

        DELETE FROM dbo.PhuongAn_Buoc WHERE PhuongAnId = @PhuongAnId;

        INSERT INTO dbo.PhuongAn_Buoc (PhuongAnId, STT, NoiDung, ThoiGian, NguoiPhuTrach, HeThongTacDong, ThietBiSuDung, KieuKetNoi)
        SELECT @PhuongAnId, b.STT, b.NoiDung, b.ThoiGian, b.NguoiPhuTrach, b.HeThongTacDong, b.ThietBiSuDung, b.KieuKetNoi
        FROM @Buoc b
        WHERE LTRIM(RTRIM(ISNULL(b.NoiDung, N''))) <> N'';

        IF @OwnTran = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_File_GetByPhuongAnId : danh sach file dinh kem
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_File_GetByPhuongAnId
    @PhuongAnId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  Id, PhuongAnId, TenFile, DuongDan, LoaiFile, NgayUpload
    FROM    dbo.PhuongAn_File
    WHERE   PhuongAnId = @PhuongAnId
    ORDER BY NgayUpload DESC;
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_File_Insert : ghi nhan 1 file dinh kem da upload len dia
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_File_Insert
    @PhuongAnId BIGINT,
    @TenFile    NVARCHAR(500),
    @DuongDan   NVARCHAR(1000),
    @LoaiFile   NVARCHAR(50)    = NULL,
    @NewId      BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TrangThaiF NVARCHAR(30);
    SELECT @TrangThaiF = TrangThai FROM dbo.PhuongAn WHERE Id = @PhuongAnId;
    IF @TrangThaiF IS NULL
        THROW 50326, N'Không tìm thấy hồ sơ phương án.', 1;
    /* Viec 5 CLAUDE.md: dong bo quy tac voi sp_PhuongAn_Update - khong duoc dinh kem
       them file khi ho so khong con o trang thai Nhap/TraLai. */
    IF @TrangThaiF NOT IN (N'Nhap', N'TraLai')
        THROW 50327, N'Hồ sơ không còn ở trạng thái Nháp/Trả lại, không được đính kèm thêm file.', 1;

    INSERT INTO dbo.PhuongAn_File (PhuongAnId, TenFile, DuongDan, LoaiFile, NgayUpload)
    VALUES (@PhuongAnId, @TenFile, @DuongDan, @LoaiFile, GETDATE());

    SET @NewId = SCOPE_IDENTITY();
END
GO

/* ---------------------------------------------------------------------
   sp_PhuongAn_File_Delete : xoa 1 file dinh kem (Viec 2 + Viec 5 CLAUDE.md).
   @PhuongAnId la gia tri client gui len (khong tin tuong) - SP tu kiem tra file
   @Id co THUC SU thuoc @PhuongAnId do khong (chong IDOR xoa file cua ho so khac
   bang cach doi tham so phuongAnId tren request), va chan xoa neu ho so khong
   con o trang thai Nhap/TraLai. Tra ve @DuongDan (OUTPUT) TRUOC khi xoa de
   controller xoa file vat ly tren dia sau khi SP chay xong.
   --------------------------------------------------------------------- */
CREATE PROCEDURE dbo.sp_PhuongAn_File_Delete
    @Id         BIGINT,
    @PhuongAnId BIGINT,
    @DuongDan   NVARCHAR(1000) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PhuongAnIdThuc BIGINT, @TrangThai NVARCHAR(30);
    SELECT  @PhuongAnIdThuc = f.PhuongAnId, @TrangThai = pa.TrangThai, @DuongDan = f.DuongDan
    FROM    dbo.PhuongAn_File f
            INNER JOIN dbo.PhuongAn pa ON pa.Id = f.PhuongAnId
    WHERE   f.Id = @Id;

    IF @PhuongAnIdThuc IS NULL
        THROW 50331, N'Không tìm thấy file đính kèm.', 1;
    IF @PhuongAnIdThuc <> @PhuongAnId
        THROW 50332, N'File đính kèm không thuộc hồ sơ phương án này.', 1;
    IF @TrangThai NOT IN (N'Nhap', N'TraLai')
    BEGIN
        DECLARE @TenTrangThaiD NVARCHAR(50) = CASE @TrangThai
            WHEN N'ChoDanhGia' THEN N'Chờ đánh giá'
            WHEN N'DaDanhGia'  THEN N'Đã đánh giá'
            WHEN N'DaDuyet'    THEN N'Đã duyệt'
            ELSE @TrangThai END;
        DECLARE @MsgD NVARCHAR(400) = N'Hồ sơ đang ở trạng thái "' + @TenTrangThaiD
            + N'", không được xóa file đính kèm. Chỉ xóa được khi hồ sơ ở trạng thái Nháp hoặc Trả lại.';
        THROW 50327, @MsgD, 1;
    END

    DELETE FROM dbo.PhuongAn_File WHERE Id = @Id;
END
GO

PRINT N'14_sp_phuongan.sql: Da tao xong 10 stored procedure + 1 table type module Phuong An.';
GO
