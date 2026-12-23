using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Hosting;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>Nguon suy ra tu khoa khop (KHONG tin tieu de X-FA-Nguon).</summary>
    public enum FaNguonKhoa { KhongHopLe = 0, Gateway = 1, Portal = 2 }

    /// <summary>
    /// Bao mat cho API may-goi-may /api/fa/* (FaApiController):
    /// - HAI tep khoa rieng (C6): khoa Gateway (appSettings "FaKhoaFile", mac dinh
    ///   ..\..\..\..\Gateway\logs\.khoa_kiemtrapa) va khoa Portal (appSettings "FaKhoaPortalFile",
    ///   mac dinh ..\..\..\..\Gateway\logs\.khoa_kiemtrapa_portal), tinh tu thu muc web. KHONG doc khoa
    ///   tu Web.config, KHONG ghi khoa vao log.
    /// - Nguon (gateway|portal) SUY RA tu khoa khop. Thieu tep khoa Portal -> chi vo hieu duong Portal
    ///   (tuong tu voi Gateway). Khoa co mat nhung &lt; 32 ky tu, hoac hai khoa TRUNG nhau -> cau hinh sai:
    ///   moi loi goi bi 401, ghi 1 dong log loi cau hinh (khong in khoa, toi da 1 lan / 10 phut).
    /// - So sanh khoa thoi gian hang (bam SHA-256 ca hai ve roi so tung byte, luon so ca 2 khoa).
    /// - Gioi han tan suat don gian trong bo nho: toi da 120 loi goi / 60 giay / nguoi.
    /// </summary>
    public static class FaApiBaoMat
    {
        private const string KhoaGatewayAppSetting = "FaKhoaFile";
        private const string KhoaPortalAppSetting = "FaKhoaPortalFile";
        private const string DuongDanGatewayMacDinh = @"..\..\..\..\Gateway\logs\.khoa_kiemtrapa";
        private const string DuongDanPortalMacDinh = @"..\..\..\..\Gateway\logs\.khoa_kiemtrapa_portal";
        public const int DoDaiKhoaToiThieu = 32;
        public const int GioiHanMoiPhut = 120;

        /// <summary>Trang thai 1 tep khoa da doc (cache theo duong dan + mtime + kich thuoc).</summary>
        private sealed class TepKhoa
        {
            public string DuongDan;
            public DateTime Mtime = DateTime.MinValue;
            public long KichThuoc = -1;
            public bool CoTep;
            public bool QuaNgan;
            public byte[] Bam; // SHA-256 cua khoa (khong giu chuoi khoa goc)
        }

        private static readonly object _khoaLock = new object();
        private static readonly TepKhoa _gateway = new TepKhoa();
        private static readonly TepKhoa _portal = new TepKhoa();
        private static DateTime _logCauHinhLanCuoi = DateTime.MinValue;

        private static readonly object _tanSuatLock = new object();
        private static readonly Dictionary<string, Queue<DateTime>> _tanSuat =
            new Dictionary<string, Queue<DateTime>>(StringComparer.OrdinalIgnoreCase);
        private static DateTime _donDepLanCuoi = DateTime.UtcNow;

        /// <summary>Duong dan tuyet doi toi tep khoa (khong in ra ngoai).</summary>
        private static string DuongDanTepKhoa(string appSetting, string macDinh)
        {
            string cauHinh = ConfigurationManager.AppSettings[appSetting];
            if (string.IsNullOrWhiteSpace(cauHinh)) cauHinh = macDinh;
            cauHinh = cauHinh.Trim();

            if (Path.IsPathRooted(cauHinh)) return Path.GetFullPath(cauHinh);

            string goc = HostingEnvironment.IsHosted
                ? HostingEnvironment.ApplicationPhysicalPath
                : AppDomain.CurrentDomain.BaseDirectory;
            return Path.GetFullPath(Path.Combine(goc ?? "", cauHinh));
        }

        /// <summary>Doc lai tep khoa khi doi duong dan / thoi gian sua / kich thuoc. Goi trong _khoaLock.</summary>
        private static void CapNhat(TepKhoa t, string duongDan)
        {
            var fi = new FileInfo(duongDan);
            if (!fi.Exists)
            {
                t.DuongDan = duongDan; t.CoTep = false; t.QuaNgan = false; t.Bam = null;
                t.Mtime = DateTime.MinValue; t.KichThuoc = -1;
                return;
            }
            if (t.CoTep && string.Equals(t.DuongDan, duongDan, StringComparison.OrdinalIgnoreCase)
                && t.Mtime == fi.LastWriteTimeUtc && t.KichThuoc == fi.Length)
                return;

            string khoa = File.ReadAllText(duongDan, Encoding.UTF8).Trim();
            t.DuongDan = duongDan;
            t.CoTep = khoa.Length > 0;
            t.QuaNgan = khoa.Length > 0 && khoa.Length < DoDaiKhoaToiThieu;
            t.Bam = null;
            if (khoa.Length > 0)
            {
                using (var sha = SHA256.Create())
                    t.Bam = sha.ComputeHash(Encoding.UTF8.GetBytes(khoa));
            }
            t.Mtime = fi.LastWriteTimeUtc;
            t.KichThuoc = fi.Length;
        }

        private static void LogCauHinhSai(string lyDo)
        {
            DateTime now = DateTime.UtcNow;
            if ((now - _logCauHinhLanCuoi).TotalMinutes < 10) return;
            _logCauHinhLanCuoi = now;
            Cls_Log.LogWrite("FaApiBaoMat: CAU HINH KHOA SAI (" + lyDo + "); moi loi goi /api/fa bi tu choi 401 cho toi khi sua tep khoa.");
        }

        private static bool BangNhau(byte[] a, byte[] b)
        {
            if (a == null || b == null) return false;
            int khac = a.Length ^ b.Length;
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++) khac |= a[i] ^ b[i];
            return khac == 0;
        }

        /// <summary>
        /// Suy ra nguon tu khoa trong tieu de X-FA-Khoa: Gateway / Portal / KhongHopLe.
        /// Cau hinh sai (khoa ngan, hai khoa trung) -> KhongHopLe cho MOI loi goi.
        /// </summary>
        public static FaNguonKhoa XacDinhNguon(string khoaGuiLen)
        {
            byte[] bamGw, bamPt;
            try
            {
                string dgGw = DuongDanTepKhoa(KhoaGatewayAppSetting, DuongDanGatewayMacDinh);
                string dgPt = DuongDanTepKhoa(KhoaPortalAppSetting, DuongDanPortalMacDinh);
                lock (_khoaLock)
                {
                    CapNhat(_gateway, dgGw);
                    CapNhat(_portal, dgPt);
                    if (_gateway.QuaNgan || _portal.QuaNgan)
                    {
                        LogCauHinhSai("khoa ngan hon " + DoDaiKhoaToiThieu + " ky tu");
                        return FaNguonKhoa.KhongHopLe;
                    }
                    if (_gateway.Bam != null && _portal.Bam != null && BangNhau(_gateway.Bam, _portal.Bam))
                    {
                        LogCauHinhSai("khoa Gateway va khoa Portal trung nhau");
                        return FaNguonKhoa.KhongHopLe;
                    }
                    bamGw = _gateway.Bam;
                    bamPt = _portal.Bam;
                }
            }
            catch (Exception ex)
            {
                // Chi ghi loai loi, khong ghi noi dung tep.
                Cls_Log.LogWrite("FaApiBaoMat: khong doc duoc tep khoa FA (" + ex.GetType().Name + ").");
                return FaNguonKhoa.KhongHopLe;
            }

            if (string.IsNullOrEmpty(khoaGuiLen)) return FaNguonKhoa.KhongHopLe;
            byte[] gui;
            using (var sha = SHA256.Create())
                gui = sha.ComputeHash(Encoding.UTF8.GetBytes(khoaGuiLen.Trim()));

            // Luon so ca 2 (thoi gian khong phu thuoc khoa nao khop).
            bool laGw = BangNhau(bamGw, gui);
            bool laPt = BangNhau(bamPt, gui);
            if (laGw) return FaNguonKhoa.Gateway;
            if (laPt) return FaNguonKhoa.Portal;
            return FaNguonKhoa.KhongHopLe;
        }

        /// <summary>Giu cho ma cu: true neu khoa dung (bat ky nguon nao).</summary>
        public static bool KhoaDung(string khoaGuiLen) => XacDinhNguon(khoaGuiLen) != FaNguonKhoa.KhongHopLe;

        /// <summary>
        /// Ghi nhan 1 loi goi cua nguoi; tra false neu vuot GioiHanMoiPhut trong 60 giay gan nhat.
        /// </summary>
        public static bool ChoPhepTanSuat(string nguoi)
        {
            string k = (nguoi ?? "").Trim();
            if (k.Length == 0) k = "(rong)";
            DateTime now = DateTime.UtcNow;
            DateTime moc = now.AddSeconds(-60);

            lock (_tanSuatLock)
            {
                // Don dep dinh ky de tu dien khong phinh ra theo ten nguoi la.
                if ((now - _donDepLanCuoi).TotalMinutes >= 5)
                {
                    var xoa = new List<string>();
                    foreach (var kv in _tanSuat)
                    {
                        while (kv.Value.Count > 0 && kv.Value.Peek() < moc) kv.Value.Dequeue();
                        if (kv.Value.Count == 0) xoa.Add(kv.Key);
                    }
                    foreach (var x in xoa) _tanSuat.Remove(x);
                    _donDepLanCuoi = now;
                }

                Queue<DateTime> q;
                if (!_tanSuat.TryGetValue(k, out q))
                {
                    q = new Queue<DateTime>();
                    _tanSuat[k] = q;
                }
                while (q.Count > 0 && q.Peek() < moc) q.Dequeue();
                if (q.Count >= GioiHanMoiPhut) return false;
                q.Enqueue(now);
                return true;
            }
        }

        /// <summary>SHA-256 dang hex thuong (64 ky tu).</summary>
        public static string Sha256Hex(byte[] duLieu)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(duLieu ?? new byte[0]);
                var sb = new StringBuilder(64);
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
