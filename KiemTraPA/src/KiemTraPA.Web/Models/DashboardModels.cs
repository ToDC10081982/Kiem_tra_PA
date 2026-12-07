using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Tham so loc dung chung cho man hinh Dashboard (filter tren cung).
    /// Ngay dang string dd/MM/yyyy (quy uoc chung toan he thong) - parse/format
    /// server-side trong Controller, KHONG bind DateTime truc tiep tu client.
    /// </summary>
    public class DashboardFilterModel
    {
        /// <summary>dd/MM/yyyy - mac dinh ngay dau thang hien tai.</summary>
        public string TuNgay { get; set; }

        /// <summary>dd/MM/yyyy - mac dinh ngay hien tai.</summary>
        public string DenNgay { get; set; }

        /// <summary>BIGINT -> string. Rong/null = tat ca don vi.</summary>
        public string DonViId { get; set; }
    }

    public class DashboardKpiModel
    {
        public int TongHoSo { get; set; }
        public int SoChoDanhGia { get; set; }
        public int SoDaDuyet { get; set; }
        public int SoKhongDatThangNay { get; set; }
        public int SoNghiemTrongThangNay { get; set; }
        public int SoNangThangNay { get; set; }
        public int SoNheThangNay { get; set; }
    }

    /// <summary>1 dong trong khoi "Ho so sap den han".</summary>
    public class HoSoSapDenHanModel
    {
        /// <summary>BIGINT -> string.</summary>
        public string Id { get; set; }
        public string MaHoSo { get; set; }
        public string TenCongViec { get; set; }
        public string TenDoiCongTac { get; set; }
        public string TenDonVi { get; set; }

        /// <summary>dd/MM/yyyy HH:mm.</summary>
        public string ThoiGianBatDau { get; set; }
        /// <summary>dd/MM/yyyy HH:mm.</summary>
        public string ThoiGianKetThuc { get; set; }

        public string TrangThai { get; set; }
        public string TrangThaiHienThi { get; set; }
        public string LoaiHeThong { get; set; }
        public bool DaDanhGia { get; set; }

        /// <summary>True = con duoi 24h (hoac da qua gio bat dau) MA chua co danh gia nao.</summary>
        public bool CanhBaoGap { get; set; }
    }

    /// <summary>ViewModel day du cho GET Dashboard/Index (render lan dau, khong qua AJAX).</summary>
    public class DashboardIndexViewModel
    {
        public DashboardFilterModel Filter { get; set; } = new DashboardFilterModel();
        public DashboardKpiModel Kpi { get; set; } = new DashboardKpiModel();
        public List<HoSoSapDenHanModel> DanhSachSapDenHan { get; set; } = new List<HoSoSapDenHanModel>();
        public List<SelectListItem> DonViOptions { get; set; } = new List<SelectListItem>();
    }

    // ===================== DTO tra JSON cho Chart.js (action GetChartData) =====================

    public class PhanBoMucViPhamDto
    {
        public int NghiemTrong { get; set; }
        public int Nang { get; set; }
        public int Nhe { get; set; }
    }

    /// <summary>1 thang trong chart xu huong.</summary>
    public class XuHuongThangDto
    {
        /// <summary>Nhan hien thi tren truc X, dang "MM/yyyy".</summary>
        public string Nhan { get; set; }
        public int TongDanhGia { get; set; }
        public int SoDat { get; set; }
        public int SoDatCoDieuKien { get; set; }
        public int SoKhongDat { get; set; }
    }

    public class TopDoiViPhamDto
    {
        public string TenDoiCongTac { get; set; }
        public string TenDonVi { get; set; }
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int TongViPhamNang { get; set; }
    }

    public class PhanBoITOTDto
    {
        public string LoaiHeThong { get; set; }
        public int SoLuong { get; set; }
    }

    /// <summary>
    /// Payload day du tra ve tu GET Dashboard/GetChartData: goc la du lieu cho 4 chart,
    /// nhung gop them Kpi + SapDenHan de man hinh co the lam moi TOAN BO khoi dong (KPI,
    /// danh sach sap den han, 4 chart) chi bang 1 lan AJAX khi doi filter - khong reload trang.
    /// </summary>
    public class DashboardChartDataResult
    {
        public DashboardKpiModel Kpi { get; set; }
        public List<HoSoSapDenHanModel> SapDenHan { get; set; }
        public PhanBoMucViPhamDto PhanBoMucViPham { get; set; }
        public List<XuHuongThangDto> XuHuongThang { get; set; }
        public List<TopDoiViPhamDto> TopDoiViPham { get; set; }
        public List<PhanBoITOTDto> PhanBoITOT { get; set; }
    }
}
