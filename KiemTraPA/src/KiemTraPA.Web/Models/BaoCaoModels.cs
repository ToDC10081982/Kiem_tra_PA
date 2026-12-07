using System.Collections.Generic;
using System.Web.Mvc;

namespace KiemTraPA.Web.Models
{
    /// <summary>Bo loc man hinh Bao cao thong ke. Ngay dang string dd/MM/yyyy.</summary>
    public class BaoCaoFilterModel
    {
        /// <summary>dd/MM/yyyy - mac dinh ngay dau thang hien tai.</summary>
        public string TuNgay { get; set; }
        /// <summary>dd/MM/yyyy - mac dinh ngay hien tai.</summary>
        public string DenNgay { get; set; }
        /// <summary>BIGINT -> string. Rong/null = tat ca don vi.</summary>
        public string DonViId { get; set; }
        /// <summary>BIGINT -> string. Rong/null = tat ca doi cong tac.</summary>
        public string DoiCongTacId { get; set; }
        /// <summary>NghiemTrong/Nang/Nhe/KhuyenNghi - chi dung cho bang chi tiet vi pham.</summary>
        public string MucDo { get; set; }
        /// <summary>Nhom tieu chi A..K - chi dung cho bang chi tiet vi pham.</summary>
        public string Nhom { get; set; }
    }

    public class ThongKeDonViRowModel
    {
        public string DonViId { get; set; }
        public string TenDonVi { get; set; }
        public int TongHoSo { get; set; }
        public int SoDat { get; set; }
        public int SoDatCoDieuKien { get; set; }
        public int SoKhongDat { get; set; }
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
    }

    public class ThongKeDoiCongTacRowModel
    {
        public string DoiCongTacId { get; set; }
        public string TenDoiCongTac { get; set; }
        public string LoaiDoi { get; set; }
        public string TenDonVi { get; set; }
        public int TongHoSo { get; set; }
        public int SoDat { get; set; }
        public int SoDatCoDieuKien { get; set; }
        public int SoKhongDat { get; set; }
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
    }

    /// <summary>1 dong chi tiet vi pham - dung cho bang tren man hinh va xuat Excel.</summary>
    public class ChiTietViPhamRowModel
    {
        public string MaHoSo { get; set; }
        public string TenCongViec { get; set; }
        public string TenDoiCongTac { get; set; }
        public string TenDonVi { get; set; }
        /// <summary>dd/MM/yyyy HH:mm.</summary>
        public string ThoiGianBatDau { get; set; }
        public string MaTieuChi { get; set; }
        public string Nhom { get; set; }
        public string TenNhom { get; set; }
        public string NoiDungTieuChi { get; set; }
        public string DieuKhoanCanCu { get; set; }
        public string MucDo { get; set; }
        public string MucDoHienThi { get; set; }
        public string BangChung { get; set; }
        public string KhuyenNghi { get; set; }
        /// <summary>dd/MM/yyyy.</summary>
        public string NgayDanhGia { get; set; }
        public string KetLuanHoSo { get; set; }
        public string KetLuanHoSoHienThi { get; set; }
    }

    /// <summary>ViewModel day du cho GET BaoCao/Index.</summary>
    public class BaoCaoIndexViewModel
    {
        public BaoCaoFilterModel Filter { get; set; } = new BaoCaoFilterModel();
        public List<SelectListItem> DonViOptions { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> DoiCongTacOptions { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> MucDoOptions { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> NhomOptions { get; set; } = new List<SelectListItem>();

        public List<ThongKeDonViRowModel> ThongKeTheoDonVi { get; set; } = new List<ThongKeDonViRowModel>();
        public List<ThongKeDoiCongTacRowModel> ThongKeTheoDoiCongTac { get; set; } = new List<ThongKeDoiCongTacRowModel>();
        public List<ChiTietViPhamRowModel> ChiTietViPham { get; set; } = new List<ChiTietViPhamRowModel>();
    }
}
