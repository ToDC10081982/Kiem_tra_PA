using System.ComponentModel.DataAnnotations;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Entity anh xa bang DonVi. Id la BIGINT trong DB -> dung long o C#.
    /// Luon dung IdStr (string) khi tra JSON ve client.
    /// </summary>
    public class DonViEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();

        public string Ma { get; set; }
        public string Ten { get; set; }
        public string CapDonVi { get; set; }
        public bool HieuLuc { get; set; }
    }

    /// <summary>ViewModel them/sua Don vi (form Views/DonVi/Index.cshtml).</summary>
    public class DonViViewModel
    {
        /// <summary>Dang string tu form; "0" hoac rong = them moi.</summary>
        public string Id { get; set; }

        [StringLength(50, ErrorMessage = "Mã đơn vị tối đa 50 ký tự")]
        [Display(Name = "Mã đơn vị")]
        public string Ma { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đơn vị")]
        [StringLength(255, ErrorMessage = "Tên đơn vị tối đa 255 ký tự")]
        [Display(Name = "Tên đơn vị")]
        public string Ten { get; set; }

        [StringLength(50)]
        [Display(Name = "Cấp đơn vị")]
        public string CapDonVi { get; set; }

        [Display(Name = "Hiệu lực")]
        public bool HieuLuc { get; set; } = true;

        /// <summary>Chuyen Id dang string -> long? de truyen vao DataAccess.</summary>
        public long? GetIdAsLong()
        {
            if (long.TryParse(Id, out long result) && result > 0) return result;
            return null;
        }
    }
}
