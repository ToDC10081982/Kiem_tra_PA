/* =====================================================================
   21_sp_danhgia_fix_lastmodifiedat.sql
   Fix lo hong khoa hoi so khi dang danh gia (CLAUDE.md muc 14, hang muc
   "khoa ho so khi dang danh gia" — audit 2026-12-07 xac nhan: co che
   optimistic-lock o sp_DanhGia_LuuChiTietVaKetLuan (15_sp_danhgia.sql)
   da hoat dong dung, nhung sp_DanhGia_GetById_WithChiTiet (RS1, dung de
   nap man hinh Checklist) CHUA tra ve DanhGia.LastModifiedAt, nen Checklist
   khong co gia tri khoi tao de gui len lan luu dau tien cua MOI lan mo
   trang (hai nguoi cung mo trang cung luc van co the ghi de nhau).

   Script nay CHI re-create 1 SP da co (khong sua 15_sp_danhgia.sql theo
   dung quy uoc "script DB chi them, khong sua lai script da chay production"
   — CLAUDE.md muc 3/15 Principle VII), them dung 1 cot dg.LastModifiedAt
   vao RS1, giu nguyen toan bo con lai (RS2, RS3) y nhu 15_sp_danhgia.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_DanhGia_GetById_WithChiTiet', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DanhGia_GetById_WithChiTiet;
GO

/* ---------------------------------------------------------------------
   Lay 1 danh gia kem chi tiet.
   RS1: header (DanhGia + PhuongAn + DoiCongTac + DonVi) — THEM dg.LastModifiedAt
        de Views\DanhGia\Checklist.cshtml co gia tri khoi tao dung khi nap trang,
        kiem soat tranh chap (sp_DanhGia_LuuChiTietVaKetLuan) moi thuc su co hieu
        luc tu lan luu DAU TIEN cua moi lan mo trang, khong chi tu lan luu thu 2
        trong cung 1 phien lam viec.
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
           dg.LastModifiedAt,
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

PRINT N'21_sp_danhgia_fix_lastmodifiedat.sql: Da them dg.LastModifiedAt vao RS1 cua sp_DanhGia_GetById_WithChiTiet.';
