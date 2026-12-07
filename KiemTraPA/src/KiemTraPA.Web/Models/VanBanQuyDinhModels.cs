using System;
using System.ComponentModel.DataAnnotations;

namespace KiemTraPA.Web.Models
{
    /// <summary>Entity anh xa bang dbo.VanBanQuyDinh. Id BIGINT -> long o C#.</summary>
    public class VanBanQuyDinhEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();

        public string Ma { get; set; }
        public string TenVanBan { get; set; }
        public string SoHieu { get; set; }
        public DateTime? NgayHieuLuc { get; set; }

        /// <summary>Ngay hieu luc dang string dd/MM/yyyy cho client (quy uoc chung toan he thong).</summary>
        public string NgayHieuLucStr => NgayHieuLuc.HasValue ? NgayHieuLuc.Value.ToString("dd/MM/yyyy") : null;

        public string DuongDanFile { get; set; }

        /// <summary>Ten file hien thi (bo phan duong dan thu muc) dung cho link mo file.</summary>
        public string TenFileHienThi
        {
            get
            {
                if (string.IsNullOrEmpty(DuongDanFile)) return string.Empty;
                var parts = DuongDanFile.Replace('/', '\\').Split('\\');
                return parts[parts.Length - 1];
            }
        }
    }

    /// <summary>ViewModel them/cap nhat Van ban quy dinh (Views/VanBanQuyDinh/Index.cshtml).</summary>
    public class VanBanQuyDinhViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mã văn bản")]
        [StringLength(30)]
        public string Ma { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên văn bản")]
        [StringLength(500)]
        public string TenVanBan { get; set; }

        [StringLength(100)]
        public string SoHieu { get; set; }

        /// <summary>Nhap theo dd/MM/yyyy, co the rong (vd CV5808, TIER1 khong co ngay hieu luc ro rang).</summary>
        public string NgayHieuLucStr { get; set; }

        [StringLength(1000)]
        public string DuongDanFile { get; set; }

        /// <summary>Parse dd/MM/yyyy (quy uoc chung); rong/khong hop le -> null.</summary>
        public DateTime? GetNgayHieuLuc()
        {
            if (string.IsNullOrWhiteSpace(NgayHieuLucStr)) return null;
            DateTime kq;
            if (DateTime.TryParseExact(NgayHieuLucStr.Trim(), "dd/MM/yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out kq))
            {
                return kq;
            }
            return null;
        }
    }
}
