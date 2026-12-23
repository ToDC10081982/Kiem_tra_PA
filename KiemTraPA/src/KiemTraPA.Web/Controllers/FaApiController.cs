using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;
using KiemTraPA.Web.Services;
using Newtonsoft.Json;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// API may-goi-may cho he thong Fault_Analysis (Gateway tro ly LibreChat, Portal nap ho so).
    /// Route: api/fa/* (App_Start\RouteConfig.cs, dang ky TRUOC route mac dinh).
    ///
    /// Xac thuc (moi action tru Health / KhongTimThay):
    ///   - Chi Request.IsLocal.
    ///   - Khong qua proxy: co X-Forwarded-For / Forwarded / Via -> 403 (khong dat sau reverse proxy).
    ///   - X-FA-Khoa: so sanh thoi gian hang voi HAI khoa doc tu TEP (Helpers\FaApiBaoMat): khoa
    ///     Gateway hoac khoa Portal. Nguon (gateway|portal) SUY RA tu khoa khop; tieu de X-FA-Nguon
    ///     chi ghi nhat ky, KHONG dung de quyet quyen. Chi khoa Portal duoc POST api/fa/ho-so.
    ///   - X-FA-Nguoi: ten tai khoan cong FA (ma hoa URL, giai ma truoc khi dung) -> TaiKhoan.FaTenDangNhap. Vai tro + DonViId LUON
    ///     doc tu CSDL moi loi goi. Nguoi khong phai Admin bi ep dung DonViId cua ho.
    ///   - KHONG dung cookie FormsAuth, KHONG dung [Authorize]/AntiForgery (khoa tieu de rieng
    ///     thay cho cookie: trinh duyet khong tu gui tieu de nay, nen khong co CSRF).
    /// Chi doc + lap ho so Nhap. Khong co endpoint doi trang thai / nop / danh gia / duyet /
    /// sua tieu chi / tai khoan / xoa.
    /// </summary>
    [ValidateInput(false)] // JSON ra, khong render HTML; tu_khoa co the chua '<'.
    public class FaApiController : Controller
    {
        private const int MaxTep = 5;
        private const long MaxKichThuocTep = 20L * 1024 * 1024;
        private const int CatChuoi = 300;
        private const string LinkGocMacDinh = "http://localhost:8400";

        private static readonly string[] TrangThaiHopLe = { "Nhap", "ChoDanhGia", "DaDanhGia", "DaDuyet", "TraLai" };
        private static readonly string[] KetLuanHopLe = { "Dat", "DatCoDieuKien", "KhongDat" };
        private static readonly string[] MucHopLe = { "NghiemTrong", "Nang", "Nhe", "KhuyenNghi" };
        private static readonly string[] TheoHopLe = { "don_vi", "doi", "nhom", "muc", "thang", "ket_luan" };

        private static readonly Dictionary<string, string> TenTrangThai = new Dictionary<string, string>
        {
            { "Nhap", "Nháp" }, { "ChoDanhGia", "Chờ đánh giá" }, { "DaDanhGia", "Đã đánh giá" },
            { "DaDuyet", "Đã duyệt" }, { "TraLai", "Trả lại" }
        };
        private static readonly Dictionary<string, string> TenKetLuan = new Dictionary<string, string>
        {
            { "Dat", "Đạt" }, { "DatCoDieuKien", "Đạt có điều kiện" }, { "KhongDat", "Không đạt" },
            { "ChuaDuyet", "Chưa có đánh giá đã duyệt" }
        };
        private static readonly Dictionary<string, string> TenMuc = new Dictionary<string, string>
        {
            { "NghiemTrong", "Nghiêm trọng" }, { "Nang", "Nặng" }, { "Nhe", "Nhẹ" }, { "KhuyenNghi", "Khuyến nghị" }
        };

        private static readonly JsonSerializerSettings JsonCfg = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Include,
            Formatting = Formatting.None,
            DateFormatString = "yyyy-MM-dd'T'HH:mm:ss"
        };

        private readonly Cls_sqlFaApi _sql = new Cls_sqlFaApi();

        // Trang thai cua 1 request (controller MVC duoc tao moi cho moi request).
        private FaTaiKhoan _tk;
        private string _nguon;       // suy ra tu khoa khop: gateway | portal
        private string _nguonTieuDe; // gia tri tieu de X-FA-Nguon (chi ghi nhat ky)
        private string _nguoi;
        private string _hanhDong;
        private string _doiTuong;
        private long? _doiTuongId;
        private long? _donViPhamVi;
        private bool _boQuaNhatKy;
        private string _chiTietThem; // them vao nhat ky (vd sha256 tep, so tieu chi) - KHONG chua noi dung

        // ================================================================ xac thuc

        protected override void OnActionExecuting(ActionExecutingContext ctx)
        {
            base.OnActionExecuting(ctx);
            Response.SuppressFormsAuthenticationRedirect = true;
            Response.TrySkipIisCustomErrors = true;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            string action = ctx.ActionDescriptor.ActionName;
            _hanhDong = "FA_API:" + action;

            if (action == "Health" || action == "KhongTimThay")
            {
                _boQuaNhatKy = true;
                return;
            }

            if (!Request.IsLocal)
            {
                ctx.Result = Loi(403, "chi_cho_phep_localhost");
                return;
            }

            // H: khong ho tro dat sau reverse proxy (IsLocal se sai nghia) -> tu choi.
            if (!string.IsNullOrEmpty(Request.Headers["X-Forwarded-For"]) || !string.IsNullOrEmpty(Request.Headers["Forwarded"])
                || !string.IsNullOrEmpty(Request.Headers["Via"]) || !string.IsNullOrEmpty(Request.Headers["X-Real-IP"]))
            {
                ctx.Result = Loi(403, "khong_ho_tro_proxy");
                return;
            }

            string nguoiGoc = GiaiMaNguoi(Request.Headers["X-FA-Nguoi"]);
            _nguoi = LamSachTen(nguoiGoc);
            _nguonTieuDe = LamSachTen(Request.Headers["X-FA-Nguon"]).ToLowerInvariant();

            var nguonKhoa = FaApiBaoMat.XacDinhNguon(Request.Headers["X-FA-Khoa"]);
            if (nguonKhoa == FaNguonKhoa.KhongHopLe)
            {
                ctx.Result = Loi(401, "khoa_sai");
                return;
            }
            // Nguon SUY RA tu khoa khop (C6); X-FA-Nguon chi de ghi nhat ky.
            _nguon = nguonKhoa == FaNguonKhoa.Portal ? "portal" : "gateway";

            if (nguoiGoc.Length == 0 || nguoiGoc.Length > 100 || nguoiGoc != _nguoi)
            {
                ctx.Result = Loi(403, "chua_co_tai_khoan_kiemtrapa");
                return;
            }

            if (!FaApiBaoMat.ChoPhepTanSuat(_nguoi))
            {
                Response.AppendHeader("Retry-After", "60");
                ctx.Result = Loi(429, "qua_nhieu_yeu_cau");
                return;
            }

            var ds = _sql.TaiKhoanTheoTenFa(_nguoi);
            if (ds.Count != 1)
            {
                if (ds.Count > 1)
                    Cls_Log.LogWrite("FaApi: ten cong FA '" + _nguoi + "' anh xa toi nhieu tai khoan KiemTraPA - tu choi.");
                ctx.Result = Loi(403, "chua_co_tai_khoan_kiemtrapa");
                return;
            }

            var tk = ds[0];
            if (!tk.HieuLuc)
            {
                _tk = tk;
                ctx.Result = Loi(403, "tai_khoan_khong_hieu_luc");
                return;
            }
            if (!tk.LaAdmin && !tk.DonViId.HasValue)
            {
                _tk = tk;
                ctx.Result = Loi(403, "tai_khoan_chua_gan_don_vi");
                return;
            }

            _tk = tk;
        }

        protected override void OnResultExecuted(ResultExecutedContext ctx)
        {
            base.OnResultExecuted(ctx);
            if (_boQuaNhatKy) return;
            GhiNhatKy(Response.StatusCode);
        }

        protected override void OnException(ExceptionContext ctx)
        {
            ctx.ExceptionHandled = true;
            if (LaRequestQuaLon(ctx.Exception))
            {
                // H: vuot maxRequestLength (Web.config <location path="api/fa">) -> JSON 413.
                Cls_Log.LogWrite("FaApiController [" + _hanhDong + "] request qua lon (vuot maxRequestLength).");
                ctx.Result = Loi(413, "tep_qua_lon");
                if (!_boQuaNhatKy) GhiNhatKy(413);
                return;
            }
            Cls_Log.LogWrite("FaApiController [" + _hanhDong + "] loi: " + ctx.Exception);
            ctx.Result = Loi(500, "loi_he_thong");
            if (!_boQuaNhatKy) GhiNhatKy(500);
        }

        private static bool LaRequestQuaLon(Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
            {
                var he = e as HttpException;
                if (he != null && (he.WebEventCode == System.Web.Management.WebEventCodes.RuntimeErrorPostTooLarge
                                   || he.GetHttpCode() == 413))
                    return true;
            }
            return false;
        }

        private static readonly object _logTuChoiLock = new object();
        private static DateTime _logTuChoiMoc = DateTime.MinValue;
        private static int _logTuChoiDem;

        private void GhiNhatKy(int status)
        {
            // Khong ghi noi dung ho so, khong ghi khoa. Chi: nguon, nguoi, don vi pham vi, ma trang thai.
            string chiTiet = "nguon=" + (_nguon ?? "") +
                             (!string.IsNullOrEmpty(_nguonTieuDe) && _nguonTieuDe != _nguon ? "; nguon_tieu_de=" + _nguonTieuDe : "") +
                             "; nguoi=" + (_nguoi ?? "") +
                             "; don_vi=" + (_donViPhamVi.HasValue ? _donViPhamVi.Value.ToString() : (_tk != null && _tk.LaAdmin ? "tat_ca" : "")) +
                             "; http=" + status +
                             (string.IsNullOrEmpty(_chiTietThem) ? "" : "; " + _chiTietThem);
            if (_tk == null)
            {
                // H: loi goi chua xac dinh duoc tai khoan (khoa sai / 403 / proxy...) KHONG ghi audit vao CSDL
                // (tranh bi dung de lam day bang nhat ky); chi ghi log tep, toi da 30 dong / phut.
                lock (_logTuChoiLock)
                {
                    DateTime now = DateTime.UtcNow;
                    if ((now - _logTuChoiMoc).TotalSeconds >= 60) { _logTuChoiMoc = now; _logTuChoiDem = 0; }
                    if (++_logTuChoiDem > 30) return;
                }
                Cls_Log.LogWrite("FaApi tu choi [" + (_hanhDong ?? "FA_API") + "] " + chiTiet);
                return;
            }
            Cls_Log.WriteAudit(_tk.Id, _hanhDong ?? "FA_API", _doiTuong, _doiTuongId, chiTiet);
        }

        // ================================================================ health / 404

        [HttpGet]
        public ActionResult Health()
        {
            return Json200(new { ok = true, dich_vu = "kiemtrapa" });
        }

        public ActionResult KhongTimThay()
        {
            Response.SuppressFormsAuthenticationRedirect = true;
            return Loi(404, "khong_tim_thay");
        }

        /// <summary>Phuong thuc khong khop (vd POST api/fa/health) -> 404 JSON thay vi trang loi HTML.</summary>
        protected override void HandleUnknownAction(string actionName)
        {
            new FaJsonResult(404, new Dictionary<string, object> { { "loi", "khong_tim_thay" } }).ExecuteResult(ControllerContext);
        }

        // ================================================================ GET api/fa/ho-so

        [HttpGet]
        public ActionResult DanhSach(string tu_khoa, string don_vi, string doi, string trang_thai, string ket_luan,
            string tu_ngay, string den_ngay, string gioi_han)
        {
            _doiTuong = "PhuongAn";

            long? donViId;
            ActionResult loi;
            if (!TryPhamVi(don_vi, out donViId, out loi)) return loi;

            trang_thai = Rong(trang_thai);
            ket_luan = Rong(ket_luan);
            if (trang_thai != null && !TrangThaiHopLe.Contains(trang_thai)) return Loi(400, "trang_thai_khong_hop_le");
            if (ket_luan != null && !KetLuanHopLe.Contains(ket_luan)) return Loi(400, "ket_luan_khong_hop_le");

            DateTime? tuNgay, denNgay;
            if (!TryNgay(tu_ngay, out tuNgay) || !TryNgay(den_ngay, out denNgay)) return Loi(400, "ngay_khong_hop_le");

            int gioiHan = GioiHan(gioi_han, 15, 30);

            var ds = _sql.HoSoDanhSach(_tk, donViId, EscapeLike(tu_khoa), EscapeLike(doi), trang_thai, ket_luan, tuNgay, denNgay, gioiHan);
            int tong = ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 ? Convert.ToInt32(ds.Tables[0].Rows[0]["Tong"]) : 0;

            var hoSo = new List<object>();
            if (ds.Tables.Count > 1)
            {
                foreach (DataRow r in ds.Tables[1].Rows)
                    hoSo.Add(HoSoTomTat(r));
            }

            return Json200(new Dictionary<string, object>
            {
                { "tong", tong },
                { "ho_so", hoSo },
                { "pham_vi", PhamViJson(donViId) },
                { "do_moi", DoMoi() },
                { "nguon", "KiemTraPA" }
            });
        }

        private Dictionary<string, object> HoSoTomTat(DataRow r)
        {
            bool daDuyet = r["LanDuyet"] != DBNull.Value;
            string ketLuan = daDuyet ? S(r, "KetLuanDuyet") : null;
            string trangThai = S(r, "TrangThai");

            var d = new Dictionary<string, object>
            {
                { "ma", S(r, "MaHoSo") },
                { "doi", S(r, "TenDoi") },
                { "don_vi", S(r, "TenDonVi") },
                { "cong_viec", Cat(S(r, "TenCongViec"), CatChuoi) },
                { "dia_diem", Cat(S(r, "DiaDiem"), CatChuoi) },
                { "tu", Iso(r, "ThoiGianBatDau") },
                { "den", Iso(r, "ThoiGianKetThuc") },
                { "loai_he_thong", S(r, "LoaiHeThong") },
                { "trang_thai", trangThai },
                { "trang_thai_ten", Ten(TenTrangThai, trangThai) },
                { "ket_luan", ketLuan },
                { "ket_luan_ten", Ten(TenKetLuan, ketLuan) },
                { "da_duyet", daDuyet },
                { "vi_pham", daDuyet
                    ? new Dictionary<string, object>
                      {
                          { "nghiem_trong", I(r, "SoNghiemTrongDuyet") },
                          { "nang", I(r, "SoNangDuyet") },
                          { "nhe", I(r, "SoNheDuyet") }
                      }
                    : null }
            };

            // G: da co lan duyet nhung ho so co lan danh gia MOI HON chua duyet (hoac dang xu ly lai).
            if (daDuyet && (I(r, "LanMoi") > I(r, "LanDuyet") || (trangThai != "DaDuyet" && trangThai != "TraLai")))
            {
                d["co_danh_gia_moi_hon_chua_duyet"] = true;
                d["ghi_chu"] = GhiChuDgMoiHon;
            }

            // Chua duyet: chi kem "de xuat" (nhan ro), khong bao gio dien vao ket_luan / vi_pham.
            // Nguon gateway (tro ly): KHONG tra de xuat (tranh bi doc nhu ket luan), chi trang_thai_danh_gia.
            if (!daDuyet && r["LanMoi"] != DBNull.Value && _nguon == "gateway")
                d["trang_thai_danh_gia"] = S(r, "TrangThaiDgMoi");
            else if (!daDuyet && r["LanMoi"] != DBNull.Value)
            {
                string deXuat = S(r, "KetLuanMoi");
                d["ket_luan_de_xuat"] = deXuat;
                d["ket_luan_de_xuat_ten"] = Ten(TenKetLuan, deXuat);
                d["trang_thai_danh_gia"] = S(r, "TrangThaiDgMoi");
                d["vi_pham_de_xuat"] = new Dictionary<string, object>
                {
                    { "nghiem_trong", I(r, "SoNghiemTrongMoi") },
                    { "nang", I(r, "SoNangMoi") },
                    { "nhe", I(r, "SoNheMoi") }
                };
            }
            return d;
        }

        private const string GhiChuDgMoiHon =
            "Kết luận dưới đây là của lần đã duyệt trước, hồ sơ đã có lần đánh giá mới chưa duyệt.";

        // ================================================================ GET api/fa/ho-so/{ma}

        [HttpGet]
        public ActionResult ChiTiet(string ma, string don_vi)
        {
            _doiTuong = "PhuongAn";
            ma = Rong(ma);
            if (ma == null || ma.Length > 50) return Loi(400, "ma_khong_hop_le");

            long? donViId;
            ActionResult loi;
            if (!TryPhamVi(don_vi, out donViId, out loi)) return loi;

            var ds = _sql.HoSoChiTiet(_tk, donViId, ma);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return Loi(404, "khong_tim_thay");

            DataRow h = ds.Tables[0].Rows[0];
            long paId = Convert.ToInt64(h["Id"]);
            _doiTuongId = paId;
            string linkGoc = LinkGoc();
            string trangThai = S(h, "TrangThai");

            var buoc = new List<object>();
            if (ds.Tables.Count > 1)
                foreach (DataRow r in ds.Tables[1].Rows)
                    buoc.Add(new Dictionary<string, object>
                    {
                        { "stt", I(r, "STT") },
                        { "noi_dung", Cat(S(r, "NoiDung"), CatChuoi) },
                        { "thoi_gian", Cat(S(r, "ThoiGian"), CatChuoi) },
                        { "he_thong", Cat(S(r, "HeThongTacDong"), CatChuoi) }
                    });

            Dictionary<string, object> danhGia = null;
            bool dgDaDuyet = false;
            long? dgId = null;
            int tongViPham = 0;
            if (ds.Tables.Count > 2 && ds.Tables[2].Rows.Count > 0)
            {
                DataRow g = ds.Tables[2].Rows[0];
                dgId = Convert.ToInt64(g["Id"]);
                dgDaDuyet = string.Equals(S(g, "TrangThai"), "DaDuyet", StringComparison.Ordinal);
                tongViPham = I(g, "TongViPham");
                string kl = S(g, "KetLuan");
                danhGia = new Dictionary<string, object>
                {
                    { "lan", I(g, "LanDanhGia") },
                    { "ket_luan", dgDaDuyet ? kl : null },
                    { "ket_luan_ten", dgDaDuyet ? Ten(TenKetLuan, kl) : null },
                    { "da_duyet", dgDaDuyet },
                    { "nguoi_duyet", dgDaDuyet ? S(g, "NguoiDuyet") : null },
                    { "ngay", dgDaDuyet && g["NgayDuyet"] != DBNull.Value ? Iso(g, "NgayDuyet") : Iso(g, "NgayDanhGia") },
                    { "phien_ban_tieu_chi", I(g, "PhienBanTieuChi") },
                    { "trang_thai", S(g, "TrangThai") }
                };
                if (!dgDaDuyet && _nguon != "gateway")
                {
                    danhGia["ket_luan_de_xuat"] = kl;
                    danhGia["ket_luan_de_xuat_ten"] = Ten(TenKetLuan, kl);
                }
            }

            var viPham = new List<object>();
            if (ds.Tables.Count > 3)
                foreach (DataRow r in ds.Tables[3].Rows)
                {
                    string muc = S(r, "Muc");
                    viPham.Add(new Dictionary<string, object>
                    {
                        { "ma_tieu_chi", S(r, "MaTieuChi") },
                        { "muc", muc },
                        { "muc_ten", Ten(TenMuc, muc) },
                        { "dieu_khoan", Cat(S(r, "DieuKhoan"), CatChuoi) },
                        { "noi_dung", Cat(S(r, "NoiDung"), CatChuoi) },
                        { "khuyen_nghi", Cat(S(r, "KhuyenNghi"), CatChuoi) },
                        { "bang_chung", Cat(S(r, "BangChung"), CatChuoi) }
                    });
                }

            var lichSu = new List<object>();
            int lanMoiNhat = 0;
            if (ds.Tables.Count > 4)
                foreach (DataRow r in ds.Tables[4].Rows)
                {
                    lanMoiNhat = Math.Max(lanMoiNhat, I(r, "LanDanhGia"));
                    bool duyet = string.Equals(S(r, "TrangThai"), "DaDuyet", StringComparison.Ordinal);
                    lichSu.Add(new Dictionary<string, object>
                    {
                        { "lan", I(r, "LanDanhGia") },
                        { "ket_luan", S(r, "KetLuanDuyet") },
                        { "da_duyet", duyet },
                        { "ngay", duyet && r["NgayDuyet"] != DBNull.Value ? Iso(r, "NgayDuyet") : Iso(r, "NgayDanhGia") }
                    });
                }

            string linkHoSo = linkGoc + "/PhuongAn/Form/" + paId;
            // DanhGiaController.KetQua nhan tham so ten "danhGiaId" (khong phai "id") nen dung query string.
            string link = dgId.HasValue ? linkGoc + "/DanhGia/KetQua?danhGiaId=" + dgId.Value : linkHoSo;

            var kq = new Dictionary<string, object>
            {
                { "ma", S(h, "MaHoSo") },
                { "doi", S(h, "TenDoi") },
                { "loai_doi", S(h, "LoaiDoi") },
                { "don_vi", S(h, "TenDonVi") },
                { "cong_viec", Cat(S(h, "TenCongViec"), CatChuoi) },
                { "dia_diem", Cat(S(h, "DiaDiem"), CatChuoi) },
                { "tu", Iso(h, "ThoiGianBatDau") },
                { "den", Iso(h, "ThoiGianKetThuc") },
                { "loai_he_thong", S(h, "LoaiHeThong") },
                { "cap_do_httt", S(h, "CapDoHTTT") },
                { "ke_hoach_tom_tat", Cat(S(h, "KeHoachTomTat"), CatChuoi) },
                { "trang_thai", trangThai },
                { "trang_thai_ten", Ten(TenTrangThai, trangThai) },
                { "ket_luan", dgDaDuyet ? danhGia["ket_luan"] : null },
                { "da_duyet", dgDaDuyet },
                { "so_tep", I(h, "SoTep") },
                { "cac_buoc", buoc },
                { "danh_gia", danhGia },
                // vi_pham CHI tu danh gia da duyet (du lieu snapshot luc duyet).
                { "vi_pham", dgDaDuyet ? viPham : new List<object>() },
                { "vi_pham_tong", dgDaDuyet ? tongViPham : 0 },
                { "lich_su", lichSu },
                { "link", link },
                { "link_ho_so", linkHoSo },
                { "pham_vi", PhamViJson(donViId) },
                { "do_moi", DoMoi() },
                { "nguon", "KiemTraPA" }
            };
            if (!dgDaDuyet && dgId.HasValue && _nguon == "gateway")
            {
                // G: tro ly khong nhan de xuat chua duyet (chi trang thai), tranh doc nhu ket luan.
                kq["ghi_chu"] = "Đánh giá chưa được duyệt: chưa có kết luận chính thức.";
            }
            else if (!dgDaDuyet && dgId.HasValue)
            {
                kq["vi_pham_de_xuat"] = viPham;
                kq["vi_pham_de_xuat_tong"] = tongViPham;
                kq["ghi_chu"] = "Đánh giá chưa được duyệt: kết luận và vi phạm chỉ là đề xuất, chưa có giá trị chính thức.";
            }
            if (dgDaDuyet && (lanMoiNhat > I(ds.Tables[2].Rows[0], "LanDanhGia") || (trangThai != "DaDuyet" && trangThai != "TraLai")))
            {
                kq["co_danh_gia_moi_hon_chua_duyet"] = true;
                kq["ghi_chu"] = GhiChuDgMoiHon;
            }
            return Json200(kq);
        }

        // ================================================================ GET api/fa/tieu-chi

        [HttpGet]
        public ActionResult TieuChi(string ma, string tu_khoa, string nhom, string muc, string nguon, string gioi_han)
        {
            _doiTuong = "TieuChi";
            muc = Rong(muc);
            if (muc != null && !MucHopLe.Contains(muc)) return Loi(400, "muc_khong_hop_le");
            ma = Rong(ma);
            nhom = Rong(nhom);
            if ((ma != null && ma.Length > 30) || (nhom != null && nhom.Length > 10)) return Loi(400, "tham_so_qua_dai");

            int gioiHan = GioiHan(gioi_han, 30, 60);
            var ds = _sql.TieuChiDanhSach(ma, EscapeLike(tu_khoa), nhom, muc, EscapeLike(nguon), gioiHan);
            int tong = ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 ? Convert.ToInt32(ds.Tables[0].Rows[0]["Tong"]) : 0;

            var list = new List<object>();
            if (ds.Tables.Count > 1)
                foreach (DataRow r in ds.Tables[1].Rows)
                {
                    string m = S(r, "MucDoMacDinh");
                    list.Add(new Dictionary<string, object>
                    {
                        { "ma", S(r, "Ma") },
                        { "nhom", S(r, "Nhom") },
                        { "ten_nhom", S(r, "TenNhom") },
                        { "noi_dung", Cat(S(r, "NoiDung"), 600) },
                        { "dieu_khoan", Cat(S(r, "DieuKhoanCanCu"), CatChuoi) },
                        { "nguon_ap_dung", S(r, "NguonApDung") },
                        { "muc_mac_dinh", m },
                        { "muc_mac_dinh_ten", Ten(TenMuc, m) },
                        { "de_xuat", r["DeXuat"] != DBNull.Value && Convert.ToBoolean(r["DeXuat"]) }
                    });
                }

            return Json200(new Dictionary<string, object>
            {
                { "tong", tong },
                { "tieu_chi", list },
                { "do_moi", DoMoi() },
                { "nguon", "KiemTraPA" }
            });
        }

        // ================================================================ GET api/fa/thong-ke

        [HttpGet]
        public ActionResult ThongKe(string theo, string tu_ngay, string den_ngay, string don_vi)
        {
            _doiTuong = "ThongKe";
            theo = Rong(theo);
            if (theo == null) return Loi(400, "thieu_theo");
            theo = theo.ToLowerInvariant();
            if (!TheoHopLe.Contains(theo)) return Loi(400, "theo_khong_hop_le");

            long? donViId;
            ActionResult loi;
            if (!TryPhamVi(don_vi, out donViId, out loi)) return loi;

            DateTime? tuNgay, denNgay;
            if (!TryNgay(tu_ngay, out tuNgay) || !TryNgay(den_ngay, out denNgay)) return Loi(400, "ngay_khong_hop_le");

            var ds = _sql.ThongKe(_tk, donViId, theo, tuNgay, denNgay);
            var dong = new List<object>();
            if (ds.Tables.Count > 0)
                foreach (DataRow r in ds.Tables[0].Rows)
                {
                    string nhan = S(r, "Nhan");
                    var d = new Dictionary<string, object>();
                    if (theo == "ket_luan")
                    {
                        d["ma"] = nhan;
                        d["nhan"] = Ten(TenKetLuan, nhan) ?? nhan;
                    }
                    else if (theo == "muc")
                    {
                        d["ma"] = nhan;
                        d["nhan"] = Ten(TenMuc, nhan) ?? nhan;
                    }
                    else d["nhan"] = nhan;
                    d["so_ho_so"] = I(r, "SoHoSo");
                    if (theo != "ket_luan") d["so_vi_pham"] = I(r, "SoViPham");
                    dong.Add(d);
                }
            int tongHoSo = ds.Tables.Count > 1 && ds.Tables[1].Rows.Count > 0 ? Convert.ToInt32(ds.Tables[1].Rows[0]["TongHoSo"]) : 0;

            return Json200(new Dictionary<string, object>
            {
                { "theo", theo },
                { "dong", dong },
                { "tong_ho_so", tongHoSo },
                { "ghi_chu", "Chỉ đếm. Số vi phạm và kết luận chỉ tính từ đánh giá đã duyệt." },
                { "pham_vi", PhamViJson(donViId) },
                { "do_moi", DoMoi() },
                { "nguon", "KiemTraPA" }
            });
        }

        // ================================================================ POST api/fa/ho-so (nap)

        [HttpPost]
        public ActionResult Nap()
        {
            _doiTuong = "PhuongAn";
            // C6: nguon suy ra tu KHOA (khoa Portal), khong tu tieu de X-FA-Nguon.
            if (_nguon != "portal") return Loi(403, "chi_portal_duoc_nap");
            if (!_tk.DuocNap) return Loi(403, "vai_tro_khong_duoc_nap");

            string plan = (Request.Headers["Idempotency-Key"] ?? "").Trim();
            if (!Regex.IsMatch(plan, @"^[A-Za-z0-9._:\-]{4,100}$")) return Loi(400, "idempotency_key_khong_hop_le");

            // 1) Doc + kiem tra truong (Unvalidated: ke hoach co the chua '<').
            var form = Request.Unvalidated.Form;
            string tenDoi = Rong(form["ten_doi"]);
            string tenCongViec = Rong(form["ten_cong_viec"]);
            string diaDiem = Rong(form["dia_diem"]);
            string donViTs = Rong(form["don_vi"]);
            string loaiHeThong = Rong(form["loai_he_thong"]);
            string loaiDoi = Rong(form["loai_doi"]);
            string keHoach = Rong(form["ke_hoach_tom_tat"]);
            string nhaThauDoiTac = Rong(form["nha_thau_doi_tac"]);
            var canhBao = new List<string>();

            if (tenDoi == null) return Loi(400, "thieu_ten_doi");
            if (tenDoi.Length > 255) return Loi(400, "ten_doi_qua_dai");
            if (tenCongViec == null) return Loi(400, "thieu_ten_cong_viec");
            if (tenCongViec.Length > 500) return Loi(400, "ten_cong_viec_qua_dai");
            if (diaDiem != null && diaDiem.Length > 500) return Loi(400, "dia_diem_qua_dai");
            if (keHoach != null && keHoach.Length > 20000) return Loi(400, "ke_hoach_qua_dai");
            if (nhaThauDoiTac != null && nhaThauDoiTac.Length > 500) return Loi(400, "nha_thau_doi_tac_qua_dai");

            DateTime? tuLuc, denLuc;
            if (!TryNgay(form["tu_luc"], out tuLuc) || !TryNgay(form["den_luc"], out denLuc)) return Loi(400, "thoi_gian_khong_hop_le");
            if (!tuLuc.HasValue || !denLuc.HasValue) return Loi(400, "thieu_thoi_gian");
            if (denLuc.Value <= tuLuc.Value) return Loi(400, "den_luc_phai_sau_tu_luc");

            bool loaiHeThongChuaKhai = loaiHeThong == null;
            if (loaiHeThong == null)
            {
                // Cot PhuongAn.LoaiHeThong NOT NULL (IT/OT/IT_OT). Chua khai -> ghi IT_OT (gia dinh
                // than trong nhat: co OT thi tieu chi OT duoc ap dung) va canh bao de nguoi danh gia sua.
                loaiHeThong = "IT_OT";
                canhBao.Add("Chưa khai loại hệ thống; tạm ghi IT_OT (thận trọng). Người đánh giá cần sửa lại trên hồ sơ.");
            }
            else
            {
                loaiHeThong = loaiHeThong.ToUpperInvariant();
                if (loaiHeThong != "IT" && loaiHeThong != "OT" && loaiHeThong != "IT_OT") return Loi(400, "loai_he_thong_khong_hop_le");
            }

            bool loaiDoiMacDinh = false;
            if (loaiDoi == null) { loaiDoi = "NoiBo"; loaiDoiMacDinh = true; }
            else if (loaiDoi != "NoiBo" && loaiDoi != "NhaThau") return Loi(400, "loai_doi_khong_hop_le");

            // D: co dieu kien. Thieu co -> ghi gia tri THAN TRONG (bat: tieu chi dieu kien van ap dung) + canh bao.
            bool? coNhaThau, truyCapTuXa, dungUsb;
            if (!TryCo(form["co_nha_thau"], out coNhaThau)) return Loi(400, "co_nha_thau_khong_hop_le");
            if (!TryCo(form["truy_cap_tu_xa"], out truyCapTuXa)) return Loi(400, "truy_cap_tu_xa_khong_hop_le");
            if (!TryCo(form["dung_usb"], out dungUsb)) return Loi(400, "dung_usb_khong_hop_le");

            bool truyCapGhi = truyCapTuXa ?? true;
            if (!truyCapTuXa.HasValue)
                canhBao.Add("Chưa khai có truy cập từ xa; tạm ghi CÓ (thận trọng, tiêu chí truy cập từ xa vẫn được áp dụng). Người đánh giá cần sửa lại trên hồ sơ.");
            bool usbGhi = dungUsb ?? true;
            if (!dungUsb.HasValue)
                canhBao.Add("Chưa khai có dùng USB/thiết bị lưu trữ; tạm ghi CÓ (thận trọng, tiêu chí USB vẫn được áp dụng). Người đánh giá cần sửa lại trên hồ sơ.");

            // CoNhaThau cua ho so = LoaiDoi 'NhaThau' HOAC NhaThauDoiTac khong rong (sp_DanhGia_TieuChiApDung_GetByPhuongAnId).
            string nhaThauGhi = nhaThauDoiTac;
            if (coNhaThau != false && nhaThauGhi == null && loaiDoi != "NhaThau")
            {
                nhaThauGhi = NhaThauChuaRo;
                canhBao.Add(coNhaThau == true
                    ? "Có nhà thầu/đối tác nhưng chưa khai tên; tạm ghi \"" + NhaThauChuaRo + "\". Người đánh giá cần bổ sung."
                    : "Chưa khai có nhà thầu/đối tác; tạm ghi CÓ (thận trọng, tiêu chí nhà thầu vẫn được áp dụng) với tên \"" + NhaThauChuaRo + "\". Người đánh giá cần sửa lại trên hồ sơ.");
            }
            else if (coNhaThau == false && (nhaThauDoiTac != null || (loaiDoi == "NhaThau" && !loaiDoiMacDinh)))
                canhBao.Add("Khai không có nhà thầu/đối tác nhưng lại gửi tên nhà thầu hoặc loai_doi=NhaThau; hồ sơ vẫn được coi là CÓ nhà thầu (thận trọng). Người đánh giá cần kiểm tra.");

            // 2) Don vi: nguoi khong phai Admin LUON dung don vi cua minh.
            long donViId;
            if (donViTs != null)
            {
                long id;
                string loiDv = GiaiDonVi(donViTs, out id);
                if (loiDv != null) return Loi(400, loiDv);
                if (!_tk.LaAdmin && (!_tk.DonViId.HasValue || id != _tk.DonViId.Value))
                    return Loi(403, "khong_duoc_chon_don_vi_khac");
                donViId = id;
            }
            else if (_tk.DonViId.HasValue) donViId = _tk.DonViId.Value;
            else return Loi(400, "thieu_don_vi");
            _donViPhamVi = donViId;

            // 3) Tep: 0-5, .docx/.doc/.pdf, <= 20MB, dung magic bytes.
            var tep = new List<FaTepNap>();
            for (int i = 0; i < Request.Files.Count; i++)
            {
                HttpPostedFileBase f = Request.Files[i];
                if (f == null || f.ContentLength <= 0 || string.IsNullOrEmpty(f.FileName)) continue;
                if (tep.Count >= MaxTep) return Loi(400, "qua_5_tep");
                if (f.ContentLength > MaxKichThuocTep) return Loi(400, "tep_qua_20mb");

                string tenGoc = TenTepAnToan(f.FileName);
                string ext = (Path.GetExtension(tenGoc) ?? "").ToLowerInvariant();
                if (ext != ".pdf" && ext != ".doc" && ext != ".docx") return Loi(400, "chi_nhan_docx_doc_pdf");

                byte[] duLieu;
                using (var ms = new MemoryStream())
                {
                    f.InputStream.CopyTo(ms);
                    duLieu = ms.ToArray();
                }
                if (duLieu.LongLength > MaxKichThuocTep) return Loi(400, "tep_qua_20mb");
                if (!DungMagic(ext, duLieu)) return Loi(400, "noi_dung_tep_khong_dung_dinh_dang");

                tep.Add(new FaTepNap
                {
                    TenGoc = tenGoc,
                    TenLuu = Guid.NewGuid().ToString("N") + ext,
                    LoaiFile = ext.Trim('.').ToUpperInvariant(),
                    Sha256 = FaApiBaoMat.Sha256Hex(duLieu),
                    KichThuoc = duLieu.LongLength,
                    DuLieu = duLieu
                });
            }

            // 4) Bam payload (truong + sha256 tung tep): cung Idempotency-Key ma khac noi dung -> 409.
            var bamNguon = new StringBuilder();
            foreach (var kv in new[]
            {
                new KeyValuePair<string, string>("ten_doi", tenDoi), new KeyValuePair<string, string>("ten_cong_viec", tenCongViec),
                new KeyValuePair<string, string>("dia_diem", diaDiem), new KeyValuePair<string, string>("don_vi", donViId.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("loai_he_thong", loaiHeThongChuaKhai ? null : loaiHeThong),
                new KeyValuePair<string, string>("loai_doi", loaiDoiMacDinh ? null : loaiDoi), new KeyValuePair<string, string>("ke_hoach_tom_tat", keHoach),
                new KeyValuePair<string, string>("nha_thau_doi_tac", nhaThauDoiTac),
                new KeyValuePair<string, string>("co_nha_thau", coNhaThau?.ToString()), new KeyValuePair<string, string>("truy_cap_tu_xa", truyCapTuXa?.ToString()),
                new KeyValuePair<string, string>("dung_usb", dungUsb?.ToString()),
                new KeyValuePair<string, string>("tu_luc", tuLuc.Value.ToString("o", CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("den_luc", denLuc.Value.ToString("o", CultureInfo.InvariantCulture))
            })
                bamNguon.Append(kv.Key).Append('=').Append(kv.Value == null ? "\u0001" : kv.Value.Replace("\u0000", "")).Append('\u0000');
            foreach (var t in tep) bamNguon.Append("tep=").Append(t.TenGoc).Append('|').Append(t.Sha256).Append('\u0000');
            string payloadSha = FaApiBaoMat.Sha256Hex(Encoding.UTF8.GetBytes(bamNguon.ToString()));

            // 5) Trung Idempotency-Key -> tra lai ket qua cu (cung noi dung), khong tao them.
            var cu = _sql.NapTheoPlan(plan);
            if (cu.Tables.Count > 0 && cu.Tables[0].Rows.Count > 0) return KetQuaNapCu(cu, payloadSha);

            DonThuMucTamCu();

            // 6) Ghi tep vao thu muc tam truoc; CSDL ghi trong 1 transaction; xong moi chuyen vao
            //    ~/App_Data/Uploads/{PhuongAnId}/ (cung cho luong web cu doc DuongDan).
            string tenTam = Guid.NewGuid().ToString("N");
            string thuMucTam = Server.MapPath("~/App_Data/Uploads/_fa_tam/" + tenTam);
            DataSet ds;
            try
            {
                if (tep.Count > 0)
                {
                    Directory.CreateDirectory(thuMucTam);
                    foreach (var t in tep) System.IO.File.WriteAllBytes(Path.Combine(thuMucTam, t.TenLuu), t.DuLieu);
                }

                try
                {
                    ds = _sql.NapTaoHoSo(plan, _tk.Id, donViId, _nguon, tenDoi, loaiDoi, tenCongViec, diaDiem,
                        tuLuc.Value, denLuc.Value, loaiHeThong, keHoach, truyCapGhi, usbGhi, nhaThauGhi, payloadSha, tep);
                }
                catch (SqlException ex) when (ex.Number >= 50000)
                {
                    XoaThuMuc(thuMucTam);
                    // H: khong tra SqlException.Message; chi ma loi + thong diep co dinh.
                    Cls_Log.LogWrite("FaApi.Nap: SP tu choi so " + ex.Number + ".");
                    return JsonTrangThai(400, new Dictionary<string, object>
                    {
                        { "loi", "du_lieu_khong_hop_le" }, { "ma_loi_csdl", ex.Number }, { "chi_tiet", ThongDiepLoiNap(ex.Number) }
                    });
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                {
                    // Dua tranh cung PlanId (khong nen xay ra vi SP da khoa) -> tra ket qua cu.
                    XoaThuMuc(thuMucTam);
                    var cu2 = _sql.NapTheoPlan(plan);
                    if (cu2.Tables.Count > 0 && cu2.Tables[0].Rows.Count > 0) return KetQuaNapCu(cu2, payloadSha);
                    throw;
                }
            }
            catch
            {
                XoaThuMuc(thuMucTam);
                throw;
            }

            DataRow kq = ds.Tables[0].Rows[0];
            long paId = Convert.ToInt64(kq["PhuongAnId"]);
            string maHoSo = S(kq, "MaHoSo");
            bool daCo = Convert.ToBoolean(kq["DaCo"]);
            bool doiMoi = Convert.ToBoolean(kq["DoiMoi"]);
            string loaiDoiThucTe = S(kq, "LoaiDoiThucTe");
            _doiTuongId = paId;

            if (daCo)
            {
                XoaThuMuc(thuMucTam);
                return KetQuaNapCu(_sql.NapTheoPlan(plan), payloadSha);
            }

            // D: loi chuyen tep / thieu tep vat ly -> ok:false (207), GIU thu muc tam de quan tri xu ly.
            var tepLoi = new List<string>();
            if (tep.Count > 0)
            {
                string thuMucDich = Server.MapPath("~/App_Data/Uploads/" + paId);
                try { Directory.CreateDirectory(thuMucDich); }
                catch (Exception ex) { Cls_Log.LogWrite("FaApi.Nap: khong tao duoc thu muc ho so " + paId + ": " + ex.GetType().Name); }
                foreach (var t in tep)
                {
                    string dich = Path.Combine(thuMucDich, t.TenLuu);
                    try
                    {
                        System.IO.File.Move(Path.Combine(thuMucTam, t.TenLuu), dich);
                    }
                    catch (Exception ex)
                    {
                        Cls_Log.LogWrite("FaApi.Nap: khong chuyen duoc tep vao thu muc ho so " + paId + ": " + ex.GetType().Name);
                    }
                    if (!System.IO.File.Exists(dich)) tepLoi.Add(t.TenGoc);
                }
                if (tepLoi.Count == 0) XoaThuMuc(thuMucTam);
                else Cls_Log.LogWrite("FaApi.Nap: ho so " + paId + " thieu " + tepLoi.Count + " tep vat ly; GIU thu muc tam App_Data/Uploads/_fa_tam/" + tenTam + " de quan tri chuyen tay.");
            }

            if (doiMoi)
                canhBao.Add("Đã tạo đội công tác mới '" + tenDoi + "'" +
                            (loaiDoiMacDinh ? " với loại đội mặc định Nội bộ; nếu là nhà thầu, người đánh giá cần sửa lại." : "."));
            else if (!loaiDoiMacDinh && loaiDoiThucTe != null && !string.Equals(loaiDoiThucTe, loaiDoi, StringComparison.Ordinal))
                canhBao.Add("Đội công tác '" + tenDoi + "' đã có sẵn với loại đội " + Ten(TenLoaiDoi, loaiDoiThucTe) +
                            ", KHÁC loai_doi=" + loaiDoi + " gửi lên; hồ sơ được gắn vào đội có sẵn (loại đội không đổi). Người đánh giá cần kiểm tra.");

            if (ds.Tables.Count > 2)
                foreach (DataRow r in ds.Tables[2].Rows)
                    canhBao.Add("Tệp '" + S(r, "TenFile") + "' trùng nội dung (sha256) với tệp đã nạp ở hồ sơ " + S(r, "MaHoSo") + ".");

            var tepJson = new List<object>();
            if (ds.Tables.Count > 1)
                foreach (DataRow r in ds.Tables[1].Rows)
                    tepJson.Add(new Dictionary<string, object>
                    {
                        { "ten", S(r, "TenFile") },
                        { "sha256", S(r, "Sha256") },
                        { "kich_thuoc", Convert.ToInt64(r["KichThuoc"]) }
                    });

            var traVe = new Dictionary<string, object>
            {
                { "ok", tepLoi.Count == 0 },
                { "ma_ho_so", maHoSo },
                { "da_co", false },
                { "trang_thai", "Nhap" },
                { "link", LinkGoc() + "/PhuongAn/Form/" + paId },
                { "tep", tepJson },
                { "canh_bao", canhBao }
            };
            if (tepLoi.Count > 0)
            {
                traVe["loi"] = "tep_chua_luu_du";
                traVe["tep_loi"] = tepLoi;
                canhBao.Add("Hồ sơ đã tạo nhưng " + tepLoi.Count + " tệp chưa lưu được vào thư mục hồ sơ; quản trị cần kiểm tra App_Data/Uploads (thư mục tạm được giữ lại).");
                _chiTietThem = "tep_loi=" + tepLoi.Count;
                return JsonTrangThai(207, traVe);
            }
            return Json200(traVe);
        }

        private const string NhaThauChuaRo = "(Chưa rõ tên nhà thầu/đối tác - cần kiểm tra)";

        private static readonly Dictionary<string, string> TenLoaiDoi = new Dictionary<string, string>
        {
            { "NoiBo", "Nội bộ" }, { "NhaThau", "Nhà thầu" }
        };

        /// <summary>Thong diep CO DINH theo so loi THROW cua SP (khong tra SqlException.Message ra ngoai).</summary>
        private static string ThongDiepLoiNap(int so)
        {
            switch (so)
            {
                case 50321: return "Không tìm thấy đội công tác.";
                case 50322: return "Loại hệ thống không hợp lệ (IT/OT/IT_OT).";
                case 50323: return "Thời gian kết thúc phải sau thời gian bắt đầu.";
                case 50324: return "Tên công việc không được để trống.";
                case 50325:
                case 50914: return "Hệ thống đang bận ghi hồ sơ khác, vui lòng thử lại.";
                case 50913: return "Tên đội công tác không được để trống.";
                default: return "Dữ liệu không hợp lệ.";
            }
        }

        private static readonly object _donTamLock = new object();
        private static DateTime _donTamLanCuoi = DateTime.MinValue;

        /// <summary>D: xoa thu muc con cua App_Data/Uploads/_fa_tam cu hon 24 gio (toi da 1 lan / gio).</summary>
        private void DonThuMucTamCu()
        {
            lock (_donTamLock)
            {
                if ((DateTime.UtcNow - _donTamLanCuoi).TotalHours < 1) return;
                _donTamLanCuoi = DateTime.UtcNow;
            }
            try
            {
                string goc = Server.MapPath("~/App_Data/Uploads/_fa_tam");
                if (!Directory.Exists(goc)) return;
                DateTime moc = DateTime.UtcNow.AddHours(-24);
                int xoa = 0;
                foreach (var d in new DirectoryInfo(goc).GetDirectories())
                {
                    if (!Regex.IsMatch(d.Name, "^[0-9a-f]{32}$")) continue; // chi thu muc do Nap tao
                    if (d.LastWriteTimeUtc >= moc || d.CreationTimeUtc >= moc) continue;
                    try { d.Delete(true); xoa++; }
                    catch (Exception ex) { Cls_Log.LogWrite("FaApi: khong xoa duoc thu muc tam cu (" + ex.GetType().Name + ")."); }
                }
                if (xoa > 0) Cls_Log.LogWrite("FaApi: da xoa " + xoa + " thu muc tam _fa_tam cu hon 24 gio.");
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("FaApi: loi don thu muc tam (" + ex.GetType().Name + ").");
            }
        }

        private ActionResult KetQuaNapCu(DataSet cu, string payloadSha)
        {
            DataRow r0 = cu.Tables[0].Rows[0];
            long paId = Convert.ToInt64(r0["PhuongAnId"]);
            long? dv = r0["DonViId"] == DBNull.Value ? (long?)null : Convert.ToInt64(r0["DonViId"]);
            _doiTuongId = paId;

            // Key da dung cho ho so cua don vi khac -> khong lo thong tin ho so do.
            if (!_tk.LaAdmin && (!dv.HasValue || !_tk.DonViId.HasValue || dv.Value != _tk.DonViId.Value))
            {
                _doiTuongId = null;
                return Loi(409, "idempotency_key_da_dung");
            }

            // D: cung key nhung KHAC noi dung (truong / tep) -> 409 (ban ghi cu chua co bam thi bo qua).
            string bamCu = S(r0, "PayloadSha256");
            if (!string.IsNullOrEmpty(bamCu) && !string.Equals(bamCu.Trim(), payloadSha, StringComparison.OrdinalIgnoreCase))
                return Loi(409, "idempotency_key_da_dung");

            // D: khong tin bang - kiem tung tep vat ly con tren dia.
            var tepJson = new List<object>();
            var tepLoi = new List<string>();
            if (cu.Tables.Count > 1)
                foreach (DataRow r in cu.Tables[1].Rows)
                {
                    tepJson.Add(new Dictionary<string, object>
                    {
                        { "ten", S(r, "TenFile") },
                        { "sha256", S(r, "Sha256") },
                        { "kich_thuoc", Convert.ToInt64(r["KichThuoc"]) }
                    });
                    string dd = S(r, "DuongDan");
                    bool coTep = false;
                    try { coTep = dd != null && dd.StartsWith("~/App_Data/Uploads/", StringComparison.Ordinal) && System.IO.File.Exists(Server.MapPath(dd)); }
                    catch (Exception) { coTep = false; }
                    if (!coTep) tepLoi.Add(S(r, "TenFile"));
                }

            var traVe = new Dictionary<string, object>
            {
                { "ok", tepLoi.Count == 0 },
                { "ma_ho_so", S(r0, "MaHoSo") },
                { "da_co", true },
                { "link", LinkGoc() + "/PhuongAn/Form/" + paId },
                { "tep", tepJson },
                { "canh_bao", new List<string>() }
            };
            if (tepLoi.Count > 0)
            {
                traVe["loi"] = "tep_chua_luu_du";
                traVe["tep_loi"] = tepLoi;
                ((List<string>)traVe["canh_bao"]).Add("Hồ sơ đã có nhưng " + tepLoi.Count + " tệp không còn trên đĩa; quản trị cần kiểm tra App_Data/Uploads.");
                return JsonTrangThai(207, traVe);
            }
            return Json200(traVe);
        }

        // ================================================================ POST/GET api/fa/kiem-tra-so-bo

        /// <summary>
        /// Kiem tra SO BO ATTT 1 tep phuong an (Services\SoBoKiemTraService). Khong luu ho so, khong ghi
        /// danh gia. Tra 202 ngay {job, trang_thai, so_tieu_chi}; ket qua lay qua GET api/fa/kiem-tra-so-bo/{job}.
        /// Chi Admin / NguoiDanhGia. Nguon gateway hoac portal (da kiem o OnActionExecuting).
        /// </summary>
        [HttpPost]
        public ActionResult KiemTraSoBo()
        {
            _doiTuong = "KiemTraSoBo";
            _donViPhamVi = _tk.DonViId;
            if (!_tk.DuocNap) return Loi(403, "vai_tro_khong_duoc_kiem_tra");

            string idem = Rong(Request.Headers["Idempotency-Key"]);
            if (idem != null && !Regex.IsMatch(idem, @"^[A-Za-z0-9._:\-]{4,100}$")) return Loi(400, "idempotency_key_khong_hop_le");

            // E: kiem "ban" TRUOC khi doc/bam tep va tai tieu chi (khong ton tai nguyen khi may dang ban).
            var ban = SoBoKiemTraService.KiemBan(_tk.Id, idem);
            if (ban != SoBoKiemTraService.KetQuaTao.DaTao)
                return LoiBan(ban);

            // Dung 1 tep, truong "tep".
            int soTep = 0;
            for (int i = 0; i < Request.Files.Count; i++)
            {
                var x = Request.Files[i];
                if (x != null && x.ContentLength > 0) soTep++;
            }
            HttpPostedFileBase f = Request.Files["tep"];
            if (f == null || f.ContentLength <= 0 || string.IsNullOrEmpty(f.FileName)) return Loi(400, "thieu_tep");
            if (soTep > 1) return Loi(400, "chi_nhan_1_tep");
            if (f.ContentLength > MaxKichThuocTep) return Loi(400, "tep_qua_20mb");

            string ext = (Path.GetExtension(TenTepAnToan(f.FileName)) ?? "").ToLowerInvariant();
            if (ext == ".doc")
                return JsonTrangThai(400, new Dictionary<string, object>
                {
                    { "loi", "doc_cu_khong_ho_tro" },
                    { "thong_bao", "Tệp .doc (Word 97-2003) chưa trích được chữ. Hãy lưu lại thành .docx hoặc .pdf rồi gửi lại." }
                });
            if (ext != ".docx" && ext != ".pdf") return Loi(400, "chi_nhan_docx_pdf");

            byte[] duLieu;
            using (var ms = new MemoryStream())
            {
                f.InputStream.CopyTo(ms);
                duLieu = ms.ToArray();
            }
            if (duLieu.LongLength > MaxKichThuocTep) return Loi(400, "tep_qua_20mb");
            if (!DungMagic(ext, duLieu)) return Loi(400, "noi_dung_tep_khong_dung_dinh_dang");

            // Co dieu kien: rong = chua khai (AI goi y; khong ro thi van ap dung tieu chi dieu kien).
            var form = Request.Unvalidated.Form;
            var co = new SoBoCoDieuKien();
            string lht = Rong(form["loai_he_thong"]);
            if (lht != null)
            {
                lht = lht.ToUpperInvariant();
                if (lht != "IT" && lht != "OT" && lht != "IT_OT") return Loi(400, "loai_he_thong_khong_hop_le");
                co.LoaiHeThong = lht;
                co.NguonCo["loai_he_thong"] = "nguoi_gui";
            }
            bool? b;
            if (!TryCo(form["co_nha_thau"], out b)) return Loi(400, "co_nha_thau_khong_hop_le");
            co.CoNhaThau = b; if (b.HasValue) co.NguonCo["co_nha_thau"] = "nguoi_gui";
            if (!TryCo(form["truy_cap_tu_xa"], out b)) return Loi(400, "truy_cap_tu_xa_khong_hop_le");
            co.TruyCapTuXa = b; if (b.HasValue) co.NguonCo["truy_cap_tu_xa"] = "nguoi_gui";
            if (!TryCo(form["dung_usb"], out b)) return Loi(400, "dung_usb_khong_hop_le");
            co.DungUsb = b; if (b.HasValue) co.NguonCo["dung_usb"] = "nguoi_gui";

            string sha = FaApiBaoMat.Sha256Hex(duLieu);
            var tieuChi = SoBoKiemTraService.TaiTieuChiHienHanh();
            if (tieuChi.Count == 0) return Loi(503, "chua_co_tieu_chi");
            _chiTietThem = "sha256=" + sha + "; kich_thuoc=" + duLieu.LongLength + "; loai=" + ext + "; so_tieu_chi=" + tieuChi.Count;

            SoBoJob job;
            var kq = SoBoKiemTraService.TaoJob(_tk.Id, _nguoi, idem, duLieu, ext, sha, tieuChi, co, out job);
            switch (kq)
            {
                case SoBoKiemTraService.KetQuaTao.KhoaDaDung:
                    return Loi(409, "idempotency_key_da_dung");
                case SoBoKiemTraService.KetQuaTao.DaTao:
                case SoBoKiemTraService.KetQuaTao.DaCo:
                    break;
                default:
                    return LoiBan(kq);
            }
            _chiTietThem += "; job=" + job.Id + (kq == SoBoKiemTraService.KetQuaTao.DaCo ? "; da_co=1" : "");

            return JsonTrangThai(202, new Dictionary<string, object>
            {
                { "job", job.Id },
                { "trang_thai", job.Chup().TrangThai },
                { "so_tieu_chi", job.SoTieuChi },
                { "da_co", kq == SoBoKiemTraService.KetQuaTao.DaCo }
            });
        }

        [HttpGet]
        public ActionResult KiemTraSoBoKetQua(string job)
        {
            _doiTuong = "KiemTraSoBo";
            _donViPhamVi = _tk.DonViId;
            if (!_tk.DuocNap) return Loi(403, "vai_tro_khong_duoc_kiem_tra");

            Guid g;
            if (!Guid.TryParse((job ?? "").Trim(), out g)) return Loi(404, "khong_tim_thay");
            var j = SoBoKiemTraService.LayJob(g.ToString("D"), _tk.Id);
            if (j == null) return Loi(404, "khong_tim_thay");
            _chiTietThem = "job=" + j.Id;
            return Json200(SoBoKiemTraService.DungJson(j.Chup()));
        }

        /// <summary>429 "may_ban" (ma loi cu giu nguyen) kem ly_do cu the.</summary>
        private ActionResult LoiBan(SoBoKiemTraService.KetQuaTao kq)
        {
            Response.AppendHeader("Retry-After", "60");
            string lyDo = kq == SoBoKiemTraService.KetQuaTao.TaiKhoanDangChay ? "tai_khoan_dang_co_lan_kiem_tra_chua_xong"
                        : kq == SoBoKiemTraService.KetQuaTao.TaiKhoanDay ? "tai_khoan_da_co_5_ket_qua_moi"
                        : "may_chu_ai_dang_ban";
            return JsonTrangThai(429, new Dictionary<string, object> { { "loi", "may_ban" }, { "ly_do", lyDo } });
        }

        /// <summary>Rong -> null (chua khai). true/false/1/0/co/khong -> gia tri. Khac -> false (sai).</summary>
        private static bool TryCo(string s, out bool? v)
        {
            v = null;
            s = (s ?? "").Trim().ToLowerInvariant();
            if (s.Length == 0) return true;
            if (s == "true" || s == "1" || s == "co" || s == "có") { v = true; return true; }
            if (s == "false" || s == "0" || s == "khong" || s == "không") { v = false; return true; }
            return false;
        }

        // ================================================================ tien ich

        /// <summary>
        /// Pham vi don vi cho cac GET: nguoi khong phai Admin bi ep DonViId cua ho (bo qua ?don_vi=);
        /// Admin: ?don_vi= (Id/Ma/Ten) hoac bo trong = tat ca.
        /// </summary>
        private bool TryPhamVi(string donViThamSo, out long? donViId, out ActionResult loi)
        {
            loi = null;
            if (!_tk.LaAdmin)
            {
                donViId = _tk.DonViId;
                _donViPhamVi = donViId;
                return true;
            }
            donViId = null;
            string v = Rong(donViThamSo);
            if (v == null) return true;

            long id;
            string loiDv = GiaiDonVi(v, out id);
            if (loiDv != null) { loi = Loi(400, loiDv); return false; }
            donViId = id;
            _donViPhamVi = id;
            return true;
        }

        private string GiaiDonVi(string giaTri, out long id)
        {
            id = 0;
            if (giaTri.Length > 255) return "don_vi_khong_hop_le";
            var dt = _sql.DonViResolve(giaTri);
            if (dt.Rows.Count == 0) return "don_vi_khong_ton_tai";
            if (dt.Rows.Count > 1) return "don_vi_mo_ho";
            id = Convert.ToInt64(dt.Rows[0]["Id"]);
            return null;
        }

        private object PhamViJson(long? donViId)
        {
            if (!_tk.LaAdmin)
                return new Dictionary<string, object> { { "don_vi", _tk.TenDonVi }, { "theo_tai_khoan", true } };
            return new Dictionary<string, object> { { "don_vi", donViId.HasValue ? (object)donViId.Value : "tat_ca" }, { "theo_tai_khoan", false } };
        }

        private static readonly Regex IsoNgay = new Regex(@"^\d{4}-\d{2}-\d{2}([T ]\d{2}:\d{2}(:\d{2}(\.\d{1,7})?)?)?(Z|[+\-]\d{2}:?\d{2})?$", RegexOptions.Compiled);

        /// <summary>Chuoi rong -> null (hop le). Sai dinh dang ISO 8601 -> false.</summary>
        private static bool TryNgay(string s, out DateTime? d)
        {
            d = null;
            s = (s ?? "").Trim();
            if (s.Length == 0) return true;
            if (!IsoNgay.IsMatch(s)) return false;
            DateTimeOffset dto;
            if (!DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dto)) return false;
            DateTime local = dto.LocalDateTime;
            if (local.Year < 1900 || local.Year > 2100) return false;
            d = local;
            return true;
        }

        private static int GioiHan(string s, int macDinh, int toiDa)
        {
            int v;
            if (!int.TryParse((s ?? "").Trim(), out v) || v < 1) return macDinh;
            return v > toiDa ? toiDa : v;
        }

        private static string Rong(string s)
        {
            s = (s ?? "").Trim();
            return s.Length == 0 ? null : s;
        }

        /// <summary>Escape ky tu dac biet cua LIKE (SP dung ESCAPE '\'); gioi han 200 ky tu.</summary>
        private static string EscapeLike(string s)
        {
            s = Rong(s);
            if (s == null) return null;
            if (s.Length > 200) s = s.Substring(0, 200);
            return s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }

        private static string Cat(string s, int n)
        {
            if (s == null) return null;
            s = s.Trim();
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }

        private static string S(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col], CultureInfo.InvariantCulture) : null;

        private static int I(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt32(r[col]) : 0;

        private static string Iso(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value
                ? Convert.ToDateTime(r[col]).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)
                : null;

        private static string Ten(Dictionary<string, string> bang, string ma)
        {
            if (ma == null) return null;
            string t;
            return bang.TryGetValue(ma, out t) ? t : ma;
        }

        private static string DoMoi() => DateTimeOffset.Now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

        private static string LinkGoc()
        {
            string v = ConfigurationManager.AppSettings["FaLinkGoc"];
            return (string.IsNullOrWhiteSpace(v) ? LinkGocMacDinh : v.Trim()).TrimEnd('/');
        }

        /// <summary>X-FA-Nguoi duoc gui dang ma hoa URL (urllib.parse.quote): giai ma truoc khi dung. Loi -> chuoi rong.</summary>
        private static string GiaiMaNguoi(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0 || s.Length > 300) return "";
            try { return Uri.UnescapeDataString(s).Trim(); }
            catch (UriFormatException) { return ""; }
        }

        /// <summary>Ten tai khoan cong FA: chi giu [A-Za-z0-9._@-], toi da 100 ky tu (dung cho log va tra CSDL).</summary>
        private static string LamSachTen(string s)
        {
            s = (s ?? "").Trim();
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (sb.Length >= 100) break;
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '@' || c == '-')
                    sb.Append(c);
            }
            return sb.ToString();
        }

        private static string TenTepAnToan(string fileName)
        {
            string ten;
            try { ten = Path.GetFileName(fileName); }
            catch (ArgumentException) { ten = null; }
            if (string.IsNullOrWhiteSpace(ten))
            {
                // Ten co ky tu la: lay phan sau dau '\' hoac '/' cuoi cung.
                ten = (fileName ?? "").Replace('\\', '/');
                int k = ten.LastIndexOf('/');
                if (k >= 0) ten = ten.Substring(k + 1);
            }
            foreach (char c in Path.GetInvalidFileNameChars()) ten = ten.Replace(c, '_');
            ten = ten.Trim();
            if (ten.Length > 200)
            {
                string ext = Path.GetExtension(ten) ?? "";
                ten = ten.Substring(0, 200 - ext.Length) + ext;
            }
            return ten.Length == 0 ? "tep" : ten;
        }

        private static bool DungMagic(string ext, byte[] b)
        {
            if (b == null || b.Length < 4) return false;
            switch (ext)
            {
                case ".pdf": return b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46;   // %PDF
                case ".docx": return b[0] == 0x50 && b[1] == 0x4B;                                    // PK (zip)
                case ".doc": return b[0] == 0xD0 && b[1] == 0xCF && b[2] == 0x11 && b[3] == 0xE0;    // OLE2
                default: return false;
            }
        }

        private static void XoaThuMuc(string thuMuc)
        {
            try
            {
                if (!string.IsNullOrEmpty(thuMuc) && Directory.Exists(thuMuc)) Directory.Delete(thuMuc, true);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("FaApi: khong xoa duoc thu muc tam (" + ex.GetType().Name + ").");
            }
        }

        // ================================================================ JSON

        private ActionResult Json200(object data) => new FaJsonResult(200, data);

        private ActionResult JsonTrangThai(int status, object data) => new FaJsonResult(status, data);

        private ActionResult Loi(int status, string ma) =>
            new FaJsonResult(status, new Dictionary<string, object> { { "loi", ma } });

        /// <summary>Ket qua JSON UTF-8 (Newtonsoft, khoa snake_case dung nhu khai bao, ngay ISO 8601).</summary>
        private class FaJsonResult : ActionResult
        {
            private readonly int _status;
            private readonly object _data;

            public FaJsonResult(int status, object data)
            {
                _status = status;
                _data = data;
            }

            public override void ExecuteResult(ControllerContext context)
            {
                var resp = context.HttpContext.Response;
                resp.SuppressFormsAuthenticationRedirect = true;
                resp.TrySkipIisCustomErrors = true;
                resp.StatusCode = _status;
                resp.ContentType = "application/json";
                resp.ContentEncoding = new UTF8Encoding(false);
                resp.Write(JsonConvert.SerializeObject(_data, JsonCfg));
            }
        }
    }
}
