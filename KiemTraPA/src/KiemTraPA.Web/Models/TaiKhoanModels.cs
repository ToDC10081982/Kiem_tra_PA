using System;
using System.ComponentModel.DataAnnotations;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Entity anh xa bang TaiKhoan. Id la BIGINT trong DB -> dung long o C#.
    /// Khi tra ve client qua JSON, LUON dung thuoc tinh IdStr (string) de tranh
    /// mat chinh xac so lon trong JavaScript (Number.MAX_SAFE_INTEGER).
    /// </summary>
    public class TaiKhoanEntity
    {
        public long Id { get; set; }
        public string IdStr => Id.ToString();

        public string HoTen { get; set; }
        public string Email { get; set; }
        public string TenDangNhap { get; set; }

        /// <summary>Khong bao gio tra ve client - chi dung noi bo luc kiem tra dang nhap.</summary>
        public string MatKhauHash { get; set; }
        public string MatKhauSalt { get; set; }

        /// <summary>'Admin','NguoiDanhGia','LanhDaoDuyet'.</summary>
        public string VaiTro { get; set; }

        public long? DonViId { get; set; }
        public string DonViIdStr => DonViId.HasValue ? DonViId.Value.ToString() : null;
        public string TenDonVi { get; set; }

        public bool HieuLuc { get; set; }
        public DateTime NgayTao { get; set; }

        /// <summary>C2/T4: bat buoc doi mat khau o lan dang nhap ke tiep (cot TaiKhoan.PhaiDoiMatKhau,
        /// them o database\23_fix_baocao_donvi.sql). CSDL chua chay script 23 -> false.</summary>
        public bool PhaiDoiMatKhau { get; set; }
        public string NgayTaoStr => NgayTao.ToString("dd/MM/yyyy HH:mm");
    }

    /// <summary>ViewModel cho man hinh dang nhap (Views/Account/Login.cshtml).</summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui long nhap ten dang nhap")]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Vui long nhap mat khau")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool GhiNho { get; set; }

        /// <summary>Url se redirect sau khi dang nhap thanh cong (ReturnUrl).</summary>
        public string ReturnUrl { get; set; }
    }

    /// <summary>ViewModel tao tai khoan moi (du phong cho man hinh quan tri tai khoan sau nay).</summary>
    public class TaoTaiKhoanViewModel
    {
        [Required(ErrorMessage = "Vui long nhap ho ten")]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui long nhap email")]
        [EmailAddress(ErrorMessage = "Email khong hop le")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui long nhap ten dang nhap")]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Vui long nhap mat khau")]
        [DataType(DataType.Password)]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 128 ký tự.")]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Required(ErrorMessage = "Vui long chon vai tro")]
        [Display(Name = "Vai trò")]
        public string VaiTro { get; set; }

        [Display(Name = "Đơn vị")]
        public string DonViId { get; set; } // nhan dang string tu dropdown, parse sang long? o Controller
    }

    /// <summary>C2: ViewModel nguoi dung tu doi mat khau (Views/Account/DoiMatKhau.cshtml).</summary>
    public class DoiMatKhauViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string MatKhauCu { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [DataType(DataType.Password)]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu mới phải có từ 8 đến 128 ký tự.")]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới")]
        [DataType(DataType.Password)]
        [System.ComponentModel.DataAnnotations.Compare("MatKhauMoi", ErrorMessage = "Hai lần nhập mật khẩu mới không khớp.")]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string XacNhanMatKhauMoi { get; set; }

        /// <summary>True khi bi ep doi (lan dang nhap dau / Admin vua dat lai mat khau).</summary>
        public bool BatBuoc { get; set; }
    }
}
