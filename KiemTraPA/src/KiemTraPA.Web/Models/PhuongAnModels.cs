using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using KiemTraPA.Web.Services;

namespace KiemTraPA.Web.Models
{
    // =====================================================================
    // Entity + ViewModel module Ho so phuong an (CLAUDE.md muc 4.1, 5.1, 5.2, 6).
    // Id BIGINT -> string khi ra JSON. Ngay gio -> string "dd/MM/yyyy HH:mm",
    // parse server-side (xem PhuongAnController).
    //
    // Luu y: class PhuongAnBuocItem (STT, NoiDung, ThoiGian, NguoiPhuTrach,
    // HeThongTacDong, ThietBiSuDung, KieuKetNoi) DA TON TAI trong
    // Models\DanhGiaModels.cs (dung chung voi module Danh gia qua
    // sp_DanhGia_GetById_WithChiTiet) - KHONG dinh nghia lai o day.
    // =====================================================================

    public static class TrangThaiPhuongAn
    {
        public const string Nhap = "Nhap";
        public const string ChoDanhGia = "ChoDanhGia";
        public const string DaDanhGia = "DaDanhGia";
        public const string DaDuyet = "DaDuyet";
        public const string TraLai = "TraLai";

        public static readonly string[] TatCa = { Nhap, ChoDanhGia, DaDanhGia, DaDuyet, TraLai };

        public static bool HopLe(string s)
        {
            foreach (var t in TatCa) if (t == s) return true;
            return false;
        }

        public static string TenHienThi(string t)
        {
            switch (t)
            {
                case Nhap: return "Nháp";
                case ChoDanhGia: return "Chờ đánh giá";
                case DaDanhGia: return "Đã đánh giá";
                case DaDuyet: return "Đã duyệt";
                case TraLai: return "Trả lại";
                default: return t ?? "";
            }
        }

        /// <summary>site.css chưa có badge riêng cho Trạng thái -> dùng class màu nền Bootstrap 5 có sẵn qua CDN.</summary>
        public static string CssBadge(string t)
        {
            switch (t)
            {
                case Nhap: return "bg-secondary";
                case ChoDanhGia: return "bg-warning text-dark";
                case DaDanhGia: return "bg-info text-dark";
                case DaDuyet: return "bg-success";
                case TraLai: return "bg-danger";
                default: return "bg-secondary";
            }
        }

        public static List<SelectListItem> Options()
        {
            var list = new List<SelectListItem>();
            foreach (var t in TatCa) list.Add(new SelectListItem { Value = t, Text = TenHienThi(t) });
            return list;
        }
    }

    public static class LoaiHeThongPhuongAn
    {
        public const string IT = "IT";
        public const string OT = "OT";
        public const string IT_OT = "IT_OT";

        public static readonly string[] TatCa = { OT, IT, IT_OT };

        public static bool HopLe(string s) => s == IT || s == OT || s == IT_OT;

        public static string TenHienThi(string s)
        {
            switch (s)
            {
                case IT: return "IT";
                case OT: return "OT";
                case IT_OT: return "IT + OT";
                default: return s ?? "";
            }
        }

        public static List<SelectListItem> Options()
        {
            var list = new List<SelectListItem>();
            foreach (var t in TatCa) list.Add(new SelectListItem { Value = t, Text = TenHienThi(t) });
            return list;
        }
    }

    /// <summary>1 dong man danh sach (muc 5.1) - ket qua sp_PhuongAn_GetList.</summary>
    public class PhuongAnListItem
    {
        public string Id { get; set; }
        public string MaHoSo { get; set; }
        public string DoiCongTacId { get; set; }
        public string TenDoiCongTac { get; set; }
        public long? DonViId { get; set; }
        public string TenDonVi { get; set; }
        public string TenCongViec { get; set; }
        public string DiaDiem { get; set; }
        /// <summary>Da format dd/MM/yyyy HH:mm.</summary>
        public string ThoiGianBatDau { get; set; }
        public string ThoiGianKetThuc { get; set; }
        public string KeHoachTomTat { get; set; }
        public string LoaiHeThong { get; set; }
        public string LoaiHeThongHienThi => LoaiHeThongPhuongAn.TenHienThi(LoaiHeThong);
        public string TrangThai { get; set; }
        public string TrangThaiHienThi => TrangThaiPhuongAn.TenHienThi(TrangThai);
        public string TrangThaiCss => TrangThaiPhuongAn.CssBadge(TrangThai);
        /// <summary>Ket luan cua danh gia hien hanh (LanDanhGia lon nhat); null = chua co danh gia / chua ket luan.</summary>
        public string KetLuan { get; set; }
        public string KetLuanHienThi => string.IsNullOrEmpty(KetLuan) ? "" : KetLuanDanhGia.TenHienThi(KetLuan);
        public string KetLuanCss => string.IsNullOrEmpty(KetLuan) ? "" : KetLuanDanhGia.CssBadge(KetLuan);
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
    }

    /// <summary>1 file dinh kem (ket qua sp_PhuongAn_File_GetByPhuongAnId).</summary>
    public class PhuongAnFileItem
    {
        public string Id { get; set; }
        public string TenFile { get; set; }
        public string DuongDan { get; set; }
        public string LoaiFile { get; set; }
        /// <summary>Da format dd/MM/yyyy HH:mm.</summary>
        public string NgayUpload { get; set; }
        /// <summary>Chi duoc nap khi lay qua GetFileById (sp_PhuongAn_File_GetById) - dung de kiem tra IDOR theo don vi truoc khi tra noi dung/file cho client.</summary>
        public string PhuongAnId { get; set; }
        public long? DonViId { get; set; }
    }

    /// <summary>Ho so day du doc tu DB (sp_PhuongAn_GetById) - dung de nap form sua.</summary>
    public class PhuongAnDetailEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();
        public string MaHoSo { get; set; }
        public long DoiCongTacId { get; set; }
        public string TenDoiCongTac { get; set; }
        public string TruongDoi { get; set; }
        public int? SoNguoiDoi { get; set; }
        public string LoaiDoi { get; set; }
        public string DienThoaiDoi { get; set; }
        public string TenCongViec { get; set; }
        public string DiaDiem { get; set; }
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime ThoiGianKetThuc { get; set; }
        public string LoaiHeThong { get; set; }
        public string CapDoHTTT { get; set; }
        public string KeHoachTomTat { get; set; }
        public bool TruyCapTuXa { get; set; }
        public string TaiKhoanSuDung { get; set; }
        public bool SuDungUSB { get; set; }
        public string NhaThauDoiTac { get; set; }
        public bool SaoLuuTruocKhi { get; set; }
        public string PhuongAnKhoiPhuc { get; set; }
        public string DauMoiBaoCaoSuCo { get; set; }
        public string TrangThai { get; set; }
        public long? DonViId { get; set; }
        public string TenDonVi { get; set; }
        public long? NguoiTaoId { get; set; }
        public DateTime NgayTao { get; set; }

        // ---- Cong van 2 cap (CLAUDE.md muc 13.1 - database\05_schema_congvan.sql) ----
        public string SoCongVanDonVi { get; set; }
        public DateTime? NgayCongVanDonVi { get; set; }
        public string SoCongVanPheDuyet { get; set; }
        public DateTime? NgayPheDuyet { get; set; }
        public string NguoiKyPheDuyet { get; set; }
        public string ChucVuKy { get; set; }
        public string PhongBanXuLy { get; set; }

        /// <summary>Co giam sat lien tuc khi nha thau/ben thu ba thuc hien (cot CoGiamSat do agent khac tao - 06_schema_snapshot_giamsat.sql).</summary>
        public bool? CoGiamSat { get; set; }
    }

    /// <summary>ViewModel form nhap/sua ho so (man 5.2) - Views/PhuongAn/Form.cshtml.</summary>
    public class PhuongAnViewModel
    {
        // <input type="datetime-local"> luon gui/nhan dung dinh dang ISO "yyyy-MM-ddTHH:mm"
        // (chuan HTML5, khong phu thuoc locale trinh duyet). Truoc day dung o <input
        // type="text"> tu do voi dinh dang "dd/MM/yyyy HH:mm" bat nguoi dung tu go dung tung
        // ky tu (vd go "8/12/2026" thieu HH:mm hoac thieu so 0 dau ngay/thang la bao loi
        // "khong hop le" ma khong ro vi sao) - doi sang datetime-local de trinh duyet tu
        // dua UI chon ngay gio, khong con loi dinh dang. Van giu dinh dang cu lam du phong
        // (DateFormatCu) phong truong hop trinh duyet rat cu hien input nay nhu text thuong.
        private static readonly string[] DateFormats = { "yyyy-MM-ddTHH:mm", "dd/MM/yyyy HH:mm" };

        /// <summary>Dang string tu form; "0"/rong = tao moi.</summary>
        public string Id { get; set; }

        /// <summary>Chi hien thi (readonly) khi sua, server tu sinh khi tao moi.</summary>
        public string MaHoSo { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn đội công tác")]
        [Display(Name = "Đội công tác")]
        public string DoiCongTacId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên công việc")]
        [StringLength(500, ErrorMessage = "Tên công việc tối đa 500 ký tự")]
        [Display(Name = "Tên công việc")]
        public string TenCongViec { get; set; }

        [StringLength(500)]
        [Display(Name = "Địa điểm (TBA, đường dây...)")]
        public string DiaDiem { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập thời gian bắt đầu")]
        [Display(Name = "Thời gian bắt đầu")]
        public string ThoiGianBatDau { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập thời gian kết thúc")]
        [Display(Name = "Thời gian kết thúc")]
        public string ThoiGianKetThuc { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại hệ thống tác động")]
        [Display(Name = "Loại hệ thống tác động")]
        public string LoaiHeThong { get; set; } = LoaiHeThongPhuongAn.OT;

        [StringLength(20)]
        [Display(Name = "Cấp độ HTTT")]
        public string CapDoHTTT { get; set; }

        [Display(Name = "Kế hoạch thực hiện (tóm tắt)")]
        public string KeHoachTomTat { get; set; }

        [Display(Name = "Truy cập từ xa")]
        public bool TruyCapTuXa { get; set; }

        [StringLength(500)]
        [Display(Name = "Tài khoản sử dụng")]
        public string TaiKhoanSuDung { get; set; }

        [Display(Name = "Sử dụng USB / thiết bị lưu trữ ngoài")]
        public bool SuDungUSB { get; set; }

        [StringLength(500)]
        [Display(Name = "Nhà thầu / đối tác")]
        public string NhaThauDoiTac { get; set; }

        [Display(Name = "Sao lưu trước khi thao tác")]
        public bool SaoLuuTruocKhi { get; set; }

        [Display(Name = "Phương án khôi phục")]
        public string PhuongAnKhoiPhuc { get; set; }

        [StringLength(255)]
        [Display(Name = "Đầu mối báo cáo sự cố")]
        public string DauMoiBaoCaoSuCo { get; set; }

        /// <summary>Dang string tu form; rong = khong gan don vi (se lay theo don vi cua doi cong tac neu can).</summary>
        public string DonViId { get; set; }

        public string TrangThai { get; set; }

        /// <summary>JSON (mang PhuongAnBuocItem) do JS sinh tu bang cac buoc ke hoach dong tren form.</summary>
        public string BuocJson { get; set; }

        // ---- Cong van 2 cap (CLAUDE.md muc 13.1) - tat ca tuy chon, dang string "dd/MM/yyyy" ----
        [StringLength(50)]
        [Display(Name = "Số công văn đơn vị gửi")]
        public string SoCongVanDonVi { get; set; }

        [Display(Name = "Ngày công văn đơn vị gửi")]
        public string NgayCongVanDonVi { get; set; }

        [StringLength(50)]
        [Display(Name = "Số công văn PTC1 phê duyệt")]
        public string SoCongVanPheDuyet { get; set; }

        [Display(Name = "Ngày phê duyệt")]
        public string NgayPheDuyet { get; set; }

        [StringLength(255)]
        [Display(Name = "Người ký phê duyệt")]
        public string NguoiKyPheDuyet { get; set; }

        [StringLength(255)]
        [Display(Name = "Chức vụ người ký")]
        public string ChucVuKy { get; set; }

        [StringLength(100)]
        [Display(Name = "Phòng ban xử lý")]
        public string PhongBanXuLy { get; set; }

        /// <summary>Cot CoGiamSat do agent khac tao (06_schema_snapshot_giamsat.sql) - checkbox doc lap, co the null khi khong tick.</summary>
        [Display(Name = "Có giám sát liên tục (khi nhà thầu/bên thứ ba thực hiện)")]
        public bool? CoGiamSat { get; set; }

        public long? GetIdAsLong()
        {
            if (long.TryParse(Id, out long result) && result > 0) return result;
            return null;
        }

        public long GetDoiCongTacIdAsLong()
        {
            long.TryParse(DoiCongTacId, out long result);
            return result;
        }

        public long? GetDonViIdAsLong()
        {
            if (long.TryParse(DonViId, out long result) && result > 0) return result;
            return null;
        }

        public bool TryParseBatDau(out DateTime value) => DateTime.TryParseExact(
            (ThoiGianBatDau ?? "").Trim(), DateFormats,
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out value);

        public bool TryParseKetThuc(out DateTime value) => DateTime.TryParseExact(
            (ThoiGianKetThuc ?? "").Trim(), DateFormats,
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out value);

        private const string DateOnlyFormat = "dd/MM/yyyy";

        /// <summary>Hai truong ngay cong van la TUY CHON: rong = hop le (null), chi loi khi nhap nhung sai dinh dang.</summary>
        public bool TryParseNgayCongVanDonVi(out DateTime? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(NgayCongVanDonVi)) return true;
            DateTime v;
            bool ok = DateTime.TryParseExact(NgayCongVanDonVi.Trim(), DateOnlyFormat,
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out v);
            if (ok) value = v;
            return ok;
        }

        public bool TryParseNgayPheDuyet(out DateTime? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(NgayPheDuyet)) return true;
            DateTime v;
            bool ok = DateTime.TryParseExact(NgayPheDuyet.Trim(), DateOnlyFormat,
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out v);
            if (ok) value = v;
            return ok;
        }

        /// <summary>Parse BuocJson -> danh sach buoc. Ném exception nếu JSON hỏng (controller bắt và báo lỗi).</summary>
        public List<PhuongAnBuocItem> ParseBuoc()
        {
            if (string.IsNullOrWhiteSpace(BuocJson)) return new List<PhuongAnBuocItem>();
            var list = new JavaScriptSerializer { MaxJsonLength = 5 * 1024 * 1024 }.Deserialize<List<PhuongAnBuocItem>>(BuocJson);
            return list ?? new List<PhuongAnBuocItem>();
        }
    }

    /// <summary>Goi lai man Form (GET): du lieu nap san + danh muc dropdown.</summary>
    public class PhuongAnFormViewModel
    {
        public PhuongAnViewModel Model { get; set; } = new PhuongAnViewModel();
        public List<SelectListItem> DoiCongTacOptions { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> DonViOptions { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> LoaiHeThongOptions { get; set; } = LoaiHeThongPhuongAn.Options();
        public List<PhuongAnBuocItem> CacBuoc { get; set; } = new List<PhuongAnBuocItem>();
        public List<PhuongAnFileItem> Files { get; set; } = new List<PhuongAnFileItem>();
        /// <summary>False khi ho so da DaDuyet (chi xem, khong sua).</summary>
        public bool CoTheSua { get; set; } = true;
        public bool LaTaoMoi => string.IsNullOrEmpty(Model?.Id) || Model.Id == "0";
    }

    /// <summary>Filter man danh sach (muc 5.1) - Views/PhuongAn/Index.cshtml.
    /// Ten tham so khop voi query string DashboardController da dung khi lien ket sang
    /// (xem Views/Dashboard/Index.cshtml: TuNgay/DenNgay/DonViId/TrangThai/KetLuan).</summary>
    public class PhuongAnFilterModel
    {
        public string DoiCongTacId { get; set; }
        public string TuNgay { get; set; }
        public string DenNgay { get; set; }
        public string DonViId { get; set; }
        public string TrangThai { get; set; }
        public string KetLuan { get; set; }
        public string MucViPham { get; set; }
    }
}
