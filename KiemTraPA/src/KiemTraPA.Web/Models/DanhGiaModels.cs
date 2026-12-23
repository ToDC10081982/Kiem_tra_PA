using System;
using System.Collections.Generic;
using System.Linq;
using KiemTraPA.Web.Services;

namespace KiemTraPA.Web.Models
{
    // =====================================================================
    // Entity + ViewModel module Danh gia phuong an (man 5.3 CLAUDE.md).
    // ID BIGINT -> string khi ra view/JSON. Ngay -> string "dd/MM/yyyy HH:mm".
    // =====================================================================

    public static class TrangThaiDanhGia
    {
        public const string DangDanhGia = "DangDanhGia";
        public const string ChoDuyet = "ChoDuyet";
        public const string DaDuyet = "DaDuyet";
        /// <summary>Loi nghiep vu (1): lan danh gia da dong vi tra ho so yeu cau bo sung (sp_DanhGia_TraBoSung).</summary>
        public const string TraBoSung = "TraBoSung";

        public static string TenHienThi(string t)
        {
            switch (t)
            {
                case DangDanhGia: return "Đang đánh giá";
                case ChoDuyet: return "Chờ duyệt";
                case DaDuyet: return "Đã duyệt";
                case TraBoSung: return "Đã trả hồ sơ bổ sung";
                default: return t ?? "";
            }
        }
    }

    /// <summary>Tieu chi ap dung (ket qua sp_DanhGia_TieuChiApDung_GetByPhuongAnId).</summary>
    public class TieuChiApDung
    {
        public string Id { get; set; }
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string TenNhom { get; set; }
        public string NoiDung { get; set; }
        public string DieuKhoanCanCu { get; set; }
        public string NguonApDung { get; set; }
        public string MucDoMacDinh { get; set; }
        public bool DeXuat { get; set; }
        public string DieuKienApDung { get; set; }
        public int ThuTu { get; set; }
        public int PhienBan { get; set; }
    }

    /// <summary>Header 1 lan danh gia (DanhGia + PhuongAn + DoiCongTac).</summary>
    public class DanhGiaHeader
    {
        public string Id { get; set; }
        public string PhuongAnId { get; set; }
        public int LanDanhGia { get; set; }
        public string NguoiDanhGiaId { get; set; }
        public string TenNguoiDanhGia { get; set; }
        public string KetLuan { get; set; }
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
        public string TrangThai { get; set; }
        public string NgayDanhGia { get; set; }
        public DateTime? NgayDanhGiaRaw { get; set; }
        public int PhienBanTieuChi { get; set; }
        public string NguoiDuyetId { get; set; }
        public string TenNguoiDuyet { get; set; }
        public string NgayDuyet { get; set; }
        public string GhiChuDuyet { get; set; }
        /// <summary>Dung lam gia tri khoi tao kiem soat tranh chap (optimistic lock) khi nap
        /// man hinh Checklist — xem DanhGiaController.LuuChiTiet, 21_sp_danhgia_fix_lastmodifiedat.sql.</summary>
        public DateTime? LastModifiedAt { get; set; }

        public string MaHoSo { get; set; }
        public string TenCongViec { get; set; }
        public string DiaDiem { get; set; }
        public string ThoiGianBatDau { get; set; }
        public string ThoiGianKetThuc { get; set; }
        public string LoaiHeThong { get; set; }
        public string CapDoHTTT { get; set; }
        public string KeHoachTomTat { get; set; }
        public bool TruyCapTuXa { get; set; }
        public bool SuDungUSB { get; set; }
        public string NhaThauDoiTac { get; set; }
        public string TrangThaiPhuongAn { get; set; }
        public long? DonViId { get; set; }
        public string TenDonVi { get; set; }
        public string DoiCongTacId { get; set; }
        public string TenDoiCongTac { get; set; }
        public string LoaiDoi { get; set; }
        public string TruongDoi { get; set; }
    }

    /// <summary>Dong chi tiet doc tu DB (join TieuChi).</summary>
    public class DanhGiaChiTietEntity
    {
        public string Id { get; set; }
        public string DanhGiaId { get; set; }
        public string TieuChiId { get; set; }
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string TenNhom { get; set; }
        public string NoiDung { get; set; }
        public string DieuKhoanCanCu { get; set; }
        public string NguonApDung { get; set; }
        public string MucDoMacDinh { get; set; }
        public bool DeXuat { get; set; }
        public int ThuTu { get; set; }
        public string KetQua { get; set; }
        /// <summary>Muc GOC nguoi danh gia chon (truoc modifier) — xem ghi chu 15_sp_danhgia.sql.</summary>
        public string MucDo { get; set; }
        public string BangChung { get; set; }
        public string KhuyenNghi { get; set; }
    }

    public class PhuongAnBuocItem
    {
        public int STT { get; set; }
        public string NoiDung { get; set; }
        public string ThoiGian { get; set; }
        public string NguoiPhuTrach { get; set; }
        public string HeThongTacDong { get; set; }
        public string ThietBiSuDung { get; set; }
        public string KieuKetNoi { get; set; }
    }

    /// <summary>Du lieu tho 1 lan danh gia (RS1+RS2+RS3 cua sp_DanhGia_GetById_WithChiTiet).</summary>
    public class DanhGiaDayDu
    {
        public DanhGiaHeader Header { get; set; }
        public List<DanhGiaChiTietEntity> ChiTiet { get; set; } = new List<DanhGiaChiTietEntity>();
        public List<PhuongAnBuocItem> CacBuoc { get; set; } = new List<PhuongAnBuocItem>();
    }

    /// <summary>Dong hien thi tren Checklist / KetQua / BienBan.</summary>
    public class ChiTietViewModel
    {
        public string TieuChiId { get; set; }
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string TenNhom { get; set; }
        public string TenTieuChi { get; set; }
        public string DieuKhoanCanCu { get; set; }
        public string NguonApDung { get; set; }
        public bool DeXuat { get; set; }
        public string MucDoMacDinh { get; set; }
        public string KetQua { get; set; }
        /// <summary>Muc nguoi danh gia chon (goc).</summary>
        public string MucDoGoc { get; set; }
        /// <summary>Muc cuoi sau modifier (hien thi, mau badge).</summary>
        public string MucDo { get; set; }
        public bool DaNangBac { get; set; }
        public string LyDoNangBac { get; set; }
        public string BangChung { get; set; }
        public string KhuyenNghi { get; set; }

        public string KetQuaHienThi => KetQuaTieuChi.TenHienThi(KetQua);
        public string MucDoHienThi => MucDoViPham.TenHienThi(MucDo);
        public string MucDoCss => MucDoViPham.CssBadge(MucDo);
    }

    public class NhomChiTietViewModel
    {
        public string Nhom { get; set; }
        public string TenNhom { get; set; }
        public List<ChiTietViewModel> Items { get; set; } = new List<ChiTietViewModel>();
    }

    /// <summary>ViewModel man Checklist, KetQua (5.3) va BienBan.</summary>
    public class DanhGiaViewModel
    {
        public DanhGiaHeader Header { get; set; }
        public List<ChiTietViewModel> ChiTiet { get; set; } = new List<ChiTietViewModel>();
        public List<PhuongAnBuocItem> CacBuoc { get; set; } = new List<PhuongAnBuocItem>();
        /// <summary>File dinh kem cua PhuongAn - de hien thi nut "Xem nội dung" tren Checklist
        /// (xem PhuongAnController.XemNoiDungFile, Services\DocxTextExtractor.cs).</summary>
        public List<PhuongAnFileItem> Files { get; set; } = new List<PhuongAnFileItem>();
        public KetQuaTinhToan TinhToan { get; set; }

        /// <summary>Ket luan hien thi: da duyet -> KetLuan luu DB; chua duyet -> de xuat tinh lai.</summary>
        public string KetLuanHienThi { get; set; }
        public bool CoQuyenDuyet { get; set; }
        public bool CoTheSua { get; set; }

        public List<NhomChiTietViewModel> TheoNhom =>
            ChiTiet.GroupBy(c => new { c.Nhom, c.TenNhom })
                   .OrderBy(g => g.Key.Nhom)
                   .Select(g => new NhomChiTietViewModel { Nhom = g.Key.Nhom, TenNhom = g.Key.TenNhom, Items = g.ToList() })
                   .ToList();
    }

    /// <summary>1 dong gui len tu form Checklist (AJAX JSON).</summary>
    public class ChiTietInputModel
    {
        public string TieuChiId { get; set; }
        public string KetQua { get; set; }
        public string MucDo { get; set; }
        public string BangChung { get; set; }
        public string KhuyenNghi { get; set; }
    }

    public class LuuChiTietRequest
    {
        public string DanhGiaId { get; set; }
        /// <summary>True = hoan tat danh gia (chuyen ChoDuyet). False = luu nhap / tinh lai.</summary>
        public bool HoanTat { get; set; }
        /// <summary>True = chi tinh lai tong (preview), khong ghi DB.</summary>
        public bool ChiTinhThu { get; set; }
        public List<ChiTietInputModel> ChiTiet { get; set; } = new List<ChiTietInputModel>();
        /// <summary>Gia tri DanhGia.LastModifiedAt ma client dang co (chuoi round-trip "o" —
        /// ISO 8601, xem DanhGiaController.LuuChiTiet). Dung cho kiem soat tranh chap
        /// (optimistic lock) o sp_DanhGia_LuuChiTietVaKetLuan. Null/rong = bo qua kiem tra
        /// (lan luu dau tien chua co gia tri, hoac hoi so cu truoc khi co tinh nang nay).</summary>
        public string LastModifiedAt { get; set; }
    }

    public class DuyetRequest
    {
        public string DanhGiaId { get; set; }
        public string KetLuan { get; set; }
        public string GhiChuDuyet { get; set; }
        /// <summary>T5: DanhGia.LastModifiedAt luc lanh dao mo trang KetQua (chuoi round-trip "o"). Bat buoc.</summary>
        public string LastModifiedAt { get; set; }
    }

    // ---------- Lich su / so sanh giua cac lan nop lai ----------

    public class LichSuDanhGiaItem
    {
        public string Id { get; set; }
        public int LanDanhGia { get; set; }
        public string TenNguoiDanhGia { get; set; }
        public string KetLuan { get; set; }
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
        public string TrangThai { get; set; }
        public string NgayDanhGia { get; set; }
        public int PhienBanTieuChi { get; set; }
        public string TenNguoiDuyet { get; set; }
        public string NgayDuyet { get; set; }
        public string GhiChuDuyet { get; set; }
    }

    public class LichSuChiTietItem
    {
        public string DanhGiaId { get; set; }
        public string TieuChiId { get; set; }
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string NoiDung { get; set; }
        public int ThuTu { get; set; }
        public string KetQua { get; set; }
        public string MucDo { get; set; }
    }

    public class LichSuDongSoSanh
    {
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string NoiDung { get; set; }
        /// <summary>Key = DanhGiaId; null neu tieu chi khong co trong lan do.</summary>
        public Dictionary<string, LichSuChiTietItem> TheoLan { get; set; } = new Dictionary<string, LichSuChiTietItem>();
        public bool CoThayDoi { get; set; }
    }

    public class LichSuViewModel
    {
        public string PhuongAnId { get; set; }
        public string MaHoSo { get; set; }
        public string TenCongViec { get; set; }
        public string TenDoiCongTac { get; set; }
        public List<LichSuDanhGiaItem> CacLan { get; set; } = new List<LichSuDanhGiaItem>();
        public List<LichSuDongSoSanh> SoSanh { get; set; } = new List<LichSuDongSoSanh>();
    }
}
