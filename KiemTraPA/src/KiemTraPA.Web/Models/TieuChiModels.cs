using System.ComponentModel.DataAnnotations;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Entity anh xa bang dbo.TieuChi. Id la BIGINT trong DB -> dung long o C#.
    /// Luon dung IdStr (string) khi tra JSON ve client (tranh mat chinh xac so trong JS).
    /// DieuKienApDung: CSV tag (OT,NhaThau,TruyCapTuXa,USB) - xem cach doc trong
    /// database\15_sp_danhgia.sql (sp_DanhGia_TieuChiApDung_GetByPhuongAnId).
    /// </summary>
    public class TieuChiEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();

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
        public bool HieuLuc { get; set; }

        /// <summary>CSS class badge muc do (Content/site.css: .badge-nghiem-trong/.badge-nang/.badge-nhe/.badge-khuyen-nghi).</summary>
        public string MucDoBadgeCss
        {
            get
            {
                switch (MucDoMacDinh)
                {
                    case "NghiemTrong": return "badge-nghiem-trong";
                    case "Nang": return "badge-nang";
                    case "Nhe": return "badge-nhe";
                    default: return "badge-khuyen-nghi";
                }
            }
        }

        /// <summary>Ten hien thi tieng Viet cua MucDoMacDinh (de khong hien chuoi enum tho ngoai giao dien).</summary>
        public string MucDoHienThi
        {
            get
            {
                switch (MucDoMacDinh)
                {
                    case "NghiemTrong": return "Nghiêm trọng";
                    case "Nang": return "Nặng";
                    case "Nhe": return "Nhẹ";
                    default: return "Khuyến nghị";
                }
            }
        }
    }

    /// <summary>ViewModel nhan du lieu tu form them/sua Tieu chi (Views/TieuChi/Index.cshtml).</summary>
    public class TieuChiViewModel
    {
        /// <summary>Dang string tu form; "0" hoac rong = them moi.</summary>
        public string Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã tiêu chí")]
        [StringLength(30, ErrorMessage = "Mã tiêu chí tối đa 30 ký tự")]
        public string Ma { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nhóm")]
        [StringLength(10)]
        public string Nhom { get; set; }

        [StringLength(255)]
        public string TenNhom { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung tiêu chí")]
        public string NoiDung { get; set; }

        [StringLength(500)]
        public string DieuKhoanCanCu { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nguồn áp dụng")]
        [StringLength(50)]
        public string NguonApDung { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn mức độ mặc định")]
        [StringLength(20)]
        public string MucDoMacDinh { get; set; }

        public bool DeXuat { get; set; }

        [StringLength(255)]
        public string DieuKienApDung { get; set; }

        public int ThuTu { get; set; }

        /// <summary>Chuyen Id dang string -> long? de truyen vao DataAccess.</summary>
        public long? GetIdAsLong()
        {
            if (long.TryParse(Id, out long result) && result > 0) return result;
            return null;
        }
    }
}
