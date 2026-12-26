using System;
using System.Collections.Concurrent;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Cau noi dang nhap mot lan (SSO) tu cong chung (Portal) sang KiemTraPA.
    ///
    /// Portal (da dang nhap nguoi dung, vd 1npt\ten) chuyen trinh duyet toi /Account/SsoPortal?t=&lt;the&gt;.
    /// The = base64url(payload) + "." + hex(HMAC-SHA256(khoa, "kiemtrapa-sso-v1\0" + payload)), payload =
    /// "v1|&lt;ten cong&gt;|&lt;het han, giay Unix&gt;|&lt;nonce&gt;". Khoa dung chung nam trong TEP
    /// (appSettings "SsoKhoaFile", mac dinh ..\..\..\..\Portal\logs\.khoa_sso_kiemtrapa), Portal tao, KiemTraPA CHI DOC;
    /// khong in, khong ghi log. The song HanGiay giay va dung DUOC MOT LAN (nonce nho trong bo nho).
    /// Khong tu tao tai khoan: ten cong phai da anh xa vao TaiKhoan.FaTenDangNhap (cung quy tac voi api/fa/*).
    /// </summary>
    public static class SsoPortal
    {
        public const int HanGiay = 20;
        public const int DoDaiKhoaToiThieu = 32;
        private const string Mien = "kiemtrapa-sso-v1\0";
        private static readonly Regex TenHopLe = new Regex(@"^[\w.\-]{1,100}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex NonceHopLe = new Regex(@"^[0-9a-f]{16,64}$", RegexOptions.Compiled);
        private static readonly ConcurrentDictionary<string, long> _daDung = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

        public enum KetQua { HopLe, TatSso, TheSai, HetHan, DaDung }

        private static string DuongDanKhoa()
        {
            string cauHinh = ConfigurationManager.AppSettings["SsoKhoaFile"];
            if (string.IsNullOrWhiteSpace(cauHinh)) cauHinh = @"..\..\..\..\Portal\logs\.khoa_sso_kiemtrapa";
            if (Path.IsPathRooted(cauHinh)) return cauHinh;
            string goc = HostingEnvironment.MapPath("~") ?? AppDomain.CurrentDomain.BaseDirectory;
            return Path.GetFullPath(Path.Combine(goc, cauHinh));
        }

        /// <summary>Khoa (UTF-8) hoac null neu chua co tep / qua ngan: SSO tat.</summary>
        private static byte[] DocKhoa()
        {
            try
            {
                string p = DuongDanKhoa();
                if (!File.Exists(p)) return null;
                string k = File.ReadAllText(p, Encoding.ASCII).Trim();
                return k.Length >= DoDaiKhoaToiThieu ? Encoding.UTF8.GetBytes(k) : null;
            }
            catch (Exception) { return null; }
        }

        private static string Hex(byte[] b) => BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();

        private static byte[] GiaiB64Url(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; case 1: return null; }
            return Convert.FromBase64String(s);
        }

        /// <summary>So sanh thoi gian hang (bam SHA-256 hai ve roi so tung byte).</summary>
        private static bool BangNhau(string a, string b)
        {
            using (var sha = SHA256.Create())
            {
                byte[] x = sha.ComputeHash(Encoding.UTF8.GetBytes(a ?? ""));
                byte[] y = sha.ComputeHash(Encoding.UTF8.GetBytes(b ?? ""));
                int d = 0;
                for (int i = 0; i < x.Length; i++) d |= x[i] ^ y[i];
                return d == 0;
            }
        }

        public static string Ky(byte[] khoa, string payload)
        {
            using (var h = new HMACSHA256(khoa))
                return Hex(h.ComputeHash(Encoding.UTF8.GetBytes(Mien + payload)));
        }

        /// <summary>Kiem the. HopLe -> tenCong la ten tai khoan cong (da kiem dinh dang). Dung the = danh dau nonce.</summary>
        public static KetQua XacThuc(string the, long bayGioUnix, out string tenCong)
        {
            tenCong = null;
            byte[] khoa = DocKhoa();
            if (khoa == null) return KetQua.TatSso;
            if (string.IsNullOrEmpty(the) || the.Length > 600) return KetQua.TheSai;
            string[] phan = the.Split('.');
            if (phan.Length != 2) return KetQua.TheSai;
            byte[] pb;
            try { pb = GiaiB64Url(phan[0]); } catch (FormatException) { return KetQua.TheSai; }
            if (pb == null || pb.Length == 0 || pb.Length > 400) return KetQua.TheSai;
            string payload = Encoding.UTF8.GetString(pb);
            if (!BangNhau(Ky(khoa, payload), phan[1].ToLowerInvariant())) return KetQua.TheSai;

            string[] f = payload.Split('|');
            long het;
            if (f.Length != 4 || f[0] != "v1" || !TenHopLe.IsMatch(f[1]) || !NonceHopLe.IsMatch(f[3]) || !long.TryParse(f[2], out het))
                return KetQua.TheSai;
            if (bayGioUnix > het || het - bayGioUnix > HanGiay + 5) return KetQua.HetHan;   // qua han, hoac han dai bat thuong

            foreach (var k in _daDung.Where(kv => kv.Value < bayGioUnix).Select(kv => kv.Key).ToList())
            { long bo; _daDung.TryRemove(k, out bo); }
            if (!_daDung.TryAdd(f[3], het)) return KetQua.DaDung;
            tenCong = f[1];
            return KetQua.HopLe;
        }
    }
}
