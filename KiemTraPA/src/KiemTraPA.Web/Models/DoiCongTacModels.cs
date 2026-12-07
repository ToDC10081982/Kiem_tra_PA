using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace KiemTraPA.Web.Models
{
    // =====================================================================
    // Entity + ViewModel module Doi cong tac (CLAUDE.md muc 4, 6).
    // Id BIGINT -> string khi ra JSON (tranh mat chinh xac so trong JS).
    // =====================================================================

    /// <summary>Gia tri hop le cho DoiCongTac.LoaiDoi (dung lai o PhuongAn khi xet modifier (c)).</summary>
    public static class LoaiDoiCongTac
    {
        public const string NoiBo = "NoiBo";
        public const string NhaThau = "NhaThau";

        public static bool HopLe(string s) => s == NoiBo || s == NhaThau;

        public static string TenHienThi(string s)
        {
            switch (s)
            {
                case NoiBo: return "Nội bộ";
                case NhaThau: return "Nhà thầu";
                default: return s ?? "";
            }
        }
    }

    /// <summary>Doi cong tac doc tu DB (sp_DoiCongTac_GetList / GetById).</summary>
    public class DoiCongTacEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();
        public string Ten { get; set; }
        public long? DonViId { get; set; }
        public string TenDonVi { get; set; }
        public string TruongDoi { get; set; }
        public int? SoNguoi { get; set; }
        public string LoaiDoi { get; set; }
        public string LoaiDoiHienThi => LoaiDoiCongTac.TenHienThi(LoaiDoi);
        public string DienThoai { get; set; }
        public bool HieuLuc { get; set; }
        /// <summary>Da format dd/MM/yyyy HH:mm.</summary>
        public string NgayTao { get; set; }
    }

    /// <summary>1 dong nhan su trong doi (gui/nhan JSON tu man Index -> modal them/sua).</summary>
    public class NhanSuDoiCongTacItem
    {
        public string HoTen { get; set; }
        public string ChucVu { get; set; }
        public string SoCCCD { get; set; }
    }

    /// <summary>ViewModel them/sua Doi cong tac (modal trong Views/DoiCongTac/Index.cshtml).</summary>
    public class DoiCongTacViewModel
    {
        /// <summary>Dang string tu form; "0"/rong = them moi.</summary>
        public string Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đội công tác")]
        [StringLength(255, ErrorMessage = "Tên đội công tác tối đa 255 ký tự")]
        [Display(Name = "Tên đội công tác")]
        public string Ten { get; set; }

        /// <summary>Dang string tu form; rong = khong gan don vi.</summary>
        public string DonViId { get; set; }

        [StringLength(255)]
        [Display(Name = "Đội trưởng")]
        public string TruongDoi { get; set; }

        [Range(0, 1000, ErrorMessage = "Số người không hợp lệ")]
        [Display(Name = "Số người")]
        public int? SoNguoi { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại đội")]
        [Display(Name = "Loại đội")]
        public string LoaiDoi { get; set; } = LoaiDoiCongTac.NoiBo;

        [StringLength(50)]
        [Display(Name = "Điện thoại")]
        public string DienThoai { get; set; }

        [Display(Name = "Hiệu lực")]
        public bool HieuLuc { get; set; } = true;

        /// <summary>Chuoi JSON (mang NhanSuDoiCongTacItem) do JS sinh tu bang nhan su dong trong modal.</summary>
        public string NhanSuJson { get; set; }

        public long? GetIdAsLong()
        {
            if (long.TryParse(Id, out long result) && result > 0) return result;
            return null;
        }

        public long? GetDonViIdAsLong()
        {
            if (long.TryParse(DonViId, out long result) && result > 0) return result;
            return null;
        }
    }
}
