using System;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Doc thong tin nguoi dung dang nhap tu FormsAuthenticationTicket (UserData dang
    /// JSON) va cung cap ham Hash/GenerateSalt mat khau (PBKDF2) dung chung cho
    /// AccountController va cho viec seed tai khoan Admin luc Application_Start.
    /// </summary>
    public static class ClaimsHelper
    {
        private const string HttpContextCacheKey = "KiemTraPA_ClaimsHelper_TicketData";
        private const int PBKDF2_IterationCount = 100000;
        private const int PBKDF2_HashSize = 32; // 256 bit

        /// <summary>Cau truc du lieu luu trong UserData cua FormsAuthenticationTicket.</summary>
        private class TicketData
        {
            public long UserId { get; set; }
            public long? DonViId { get; set; }
            public string VaiTro { get; set; }
            public string HoTen { get; set; }
        }

        /// <summary>
        /// Tao chuoi JSON de luu vao UserData cua FormsAuthenticationTicket luc dang
        /// nhap thanh cong. AccountController goi ham nay.
        /// </summary>
        public static string BuildUserData(long userId, long? donViId, string vaiTro, string hoTen)
        {
            var data = new TicketData
            {
                UserId = userId,
                DonViId = donViId,
                VaiTro = vaiTro,
                HoTen = hoTen
            };
            var serializer = new JavaScriptSerializer();
            return serializer.Serialize(data);
        }

        private static TicketData GetTicketData()
        {
            var ctx = HttpContext.Current;
            if (ctx == null) return null;

            if (ctx.Items[HttpContextCacheKey] is TicketData cached)
                return cached;

            TicketData result = null;
            try
            {
                var identity = ctx.User?.Identity as FormsIdentity;
                var userData = identity?.Ticket?.UserData;
                if (!string.IsNullOrEmpty(userData))
                {
                    var serializer = new JavaScriptSerializer();
                    result = serializer.Deserialize<TicketData>(userData);
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("ClaimsHelper.GetTicketData loi parse UserData: " + ex.ToString());
            }

            ctx.Items[HttpContextCacheKey] = result;
            return result;
        }

        /// <summary>Id tai khoan dang nhap (BIGINT trong DB -> long? ben C#).</summary>
        public static long? UserId => GetTicketData()?.UserId;

        /// <summary>Id don vi cua tai khoan dang nhap.</summary>
        public static long? DonViId => GetTicketData()?.DonViId;

        /// <summary>Vai tro tai khoan dang nhap: 'Admin','NguoiDanhGia','LanhDaoDuyet'.</summary>
        public static string VaiTro => GetTicketData()?.VaiTro;

        /// <summary>Ho ten nguoi dang nhap (hien thi tren header).</summary>
        public static string HoTen => GetTicketData()?.HoTen;

        /// <summary>Sinh salt ngau nhien (base64) dung khi tao tai khoan moi.</summary>
        public static string GenerateSalt()
        {
            var saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        /// <summary>
        /// Hash mat khau bang PBKDF2 (Rfc2898DeriveBytes), 100000 vong lap.
        /// Dung chung cho AccountController (dang nhap/doi mat khau) va cho
        /// Cls_ConnData.BootstrapAdminIfEmpty (seed tai khoan Admin) de dam bao
        /// khong bao gio lech thuat toan hash.
        /// </summary>
        public static string Hash(string password, string salt)
        {
            if (password == null) password = string.Empty;
            byte[] saltBytes = Convert.FromBase64String(salt);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, PBKDF2_IterationCount))
            {
                byte[] hashBytes = pbkdf2.GetBytes(PBKDF2_HashSize);
                return Convert.ToBase64String(hashBytes);
            }
        }

        /// <summary>So sanh mat khau nguoi dung nhap voi hash/salt da luu.</summary>
        public static bool VerifyPassword(string password, string salt, string expectedHash)
        {
            if (string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(expectedHash)) return false;
            string actualHash = Hash(password, salt);
            return string.Equals(actualHash, expectedHash, StringComparison.Ordinal);
        }

        /// <summary>
        /// Kiem tra nguoi dung dang nhap co 1 trong cac vai tro (csv, vd "Admin,NguoiDanhGia")
        /// hay khong. Helper dung chung cho cac controller (truoc day moi controller tu viet
        /// rieng 1 ham CoVaiTro private giong nhau - gop lai day de tai su dung).
        /// </summary>
        public static bool CoVaiTro(string csvRoles)
        {
            if (string.IsNullOrWhiteSpace(csvRoles)) return false;
            var roles = csvRoles.Split(',').Select(r => r.Trim());
            var vaiTro = VaiTro;
            var user = HttpContext.Current?.User;
            return roles.Any(r => (user != null && user.IsInRole(r)) || string.Equals(vaiTro, r, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Phan quyen theo don vi (chong IDOR - CLAUDE.md "khong tin tham so DonViId do
        /// client gui len"): Admin xem/sua duoc tat ca; nguoi dung khac chi duoc xem/sua
        /// ban ghi cung DonViId voi minh. Ban ghi khong gan don vi (donViIdBanGhi = NULL)
        /// thi cho phep moi nguoi da dang nhap (cung quy uoc voi DanhGiaController.CoQuyenDonVi).
        /// </summary>
        public static bool CoQuyenDonVi(long? donViIdBanGhi)
        {
            if (CoVaiTro("Admin")) return true;
            var donViUser = DonViId;
            if (!donViUser.HasValue) return false;
            return !donViIdBanGhi.HasValue || donViIdBanGhi.Value == donViUser.Value;
        }
    }
}
