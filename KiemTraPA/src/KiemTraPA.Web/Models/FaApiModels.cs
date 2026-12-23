using System;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Tai khoan KiemTraPA duoc anh xa tu tieu de X-FA-Nguoi (cot TaiKhoan.FaTenDangNhap).
    /// Vai tro va DonViId LUON doc lai tu CSDL moi loi goi, khong tin tieu de nao khac.
    /// </summary>
    public class FaTaiKhoan
    {
        public long Id { get; set; }
        public string HoTen { get; set; }
        public string TenDangNhap { get; set; }
        public string VaiTro { get; set; }
        public long? DonViId { get; set; }
        public string TenDonVi { get; set; }
        public bool HieuLuc { get; set; }

        public bool LaAdmin => string.Equals(VaiTro, "Admin", StringComparison.OrdinalIgnoreCase);

        /// <summary>Vai tro duoc lap ho so moi (giong PhuongAnController.Save: Admin, NguoiDanhGia).</summary>
        public bool DuocNap => LaAdmin || string.Equals(VaiTro, "NguoiDanhGia", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>1 tep nap qua POST /api/fa/ho-so (da kiem tra magic bytes, kich thuoc).</summary>
    public class FaTepNap
    {
        public string TenGoc { get; set; }
        public string TenLuu { get; set; }
        public string LoaiFile { get; set; }
        public string Sha256 { get; set; }
        public long KichThuoc { get; set; }
        public byte[] DuLieu { get; set; }
    }
}
