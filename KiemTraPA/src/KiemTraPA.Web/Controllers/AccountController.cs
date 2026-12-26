using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Dang nhap / dang xuat he thong. Dung Forms Authentication, luu thong tin
    /// UserId/DonViId/VaiTro/HoTen vao UserData cua ticket (xem ClaimsHelper).
    /// </summary>
    public class AccountController : Controller
    {
        private readonly Cls_sqlTaiKhoan _sqlTaiKhoan = new Cls_sqlTaiKhoan();

        // T4: khoa tam sau 5 lan dang nhap sai lien tiep, trong 10 phut. Luu trong BO NHO
        // (mat khi khoi dong lai ung dung, khong dung chung giua nhieu may chu web) - du cho
        // 1 may chu IIS dang dung; neu sau nay chay nhieu may chu can chuyen sang CSDL.
        // Khoa theo TEN DANG NHAP (chuan hoa chu thuong) - ke tan cong co the co tinh khoa
        // tai khoan nguoi khac 10 phut (chap nhan, ghi ro rui ro trong bao cao).
        private const int SoLanSaiToiDa = 5;
        private static readonly TimeSpan ThoiGianKhoaTam = TimeSpan.FromMinutes(10);
        private static readonly ConcurrentDictionary<string, DemDangNhapSai> _demSai =
            new ConcurrentDictionary<string, DemDangNhapSai>(StringComparer.Ordinal);

        private sealed class DemDangNhapSai
        {
            public int SoLan;
            public DateTime LanSaiCuoi;
            public DateTime? KhoaDen;
        }

        private static string KhoaDem(string tenDangNhap) => (tenDangNhap ?? "").Trim().ToLowerInvariant();

        private static bool DangBiKhoaTam(string khoa, out int soPhutConLai)
        {
            soPhutConLai = 0;
            DemDangNhapSai d;
            if (!_demSai.TryGetValue(khoa, out d)) return false;
            lock (d)
            {
                if (d.KhoaDen.HasValue && d.KhoaDen.Value > DateTime.UtcNow)
                {
                    soPhutConLai = (int)Math.Ceiling((d.KhoaDen.Value - DateTime.UtcNow).TotalMinutes);
                    return true;
                }
            }
            return false;
        }

        private static void GhiNhanSai(string khoa)
        {
            var d = _demSai.GetOrAdd(khoa, _ => new DemDangNhapSai());
            lock (d)
            {
                var now = DateTime.UtcNow;
                // Het thoi gian khoa / lau khong sai nua -> dem lai tu dau.
                if ((d.KhoaDen.HasValue && d.KhoaDen.Value <= now) || now - d.LanSaiCuoi > ThoiGianKhoaTam)
                {
                    d.SoLan = 0;
                    d.KhoaDen = null;
                }
                d.SoLan++;
                d.LanSaiCuoi = now;
                if (d.SoLan >= SoLanSaiToiDa) d.KhoaDen = now.Add(ThoiGianKhoaTam);
            }
            // Don dep don gian de tu dien khong phinh vo han.
            if (_demSai.Count > 5000)
            {
                foreach (var kv in _demSai)
                {
                    if (DateTime.UtcNow - kv.Value.LanSaiCuoi > ThoiGianKhoaTam) { DemDangNhapSai bo; _demSai.TryRemove(kv.Key, out bo); }
                }
            }
        }

        /// <summary>
        /// T4: mo ta an toan ten dang nhap da go sai de ghi nhat ky. Nguoi dung hay go nham mat
        /// khau vao o ten dang nhap -> KHONG ghi nguyen van khi ten do khong ton tai trong CSDL;
        /// chi ghi do dai + 12 ky tu dau cua SHA-256 (du de doi chieu cac lan thu lap lai).
        /// </summary>
        private static string MoTaTenDangNhapAnToan(string tenDangNhap, bool tonTai)
        {
            string t = (tenDangNhap ?? "").Trim();
            if (tonTai) return "Ten dang nhap: " + t;
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(t));
                var hex = BitConverter.ToString(bytes).Replace("-", "").Substring(0, 12).ToLowerInvariant();
                return "Ten dang nhap khong ton tai (khong ghi nguyen van): do dai=" + t.Length + ", sha256=" + hex + "...";
            }
        }

        // GET: /Account/Login
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (Request.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            var model = new LoginViewModel { ReturnUrl = returnUrl };
            return View(model);
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                string khoaDem = KhoaDem(model.TenDangNhap);
                int soPhut;
                if (DangBiKhoaTam(khoaDem, out soPhut))
                {
                    ModelState.AddModelError("", "Đăng nhập sai quá " + SoLanSaiToiDa + " lần. Tài khoản tạm khóa, vui lòng thử lại sau khoảng " + soPhut + " phút.");
                    return View(model);
                }

                TaiKhoanEntity taiKhoan = _sqlTaiKhoan.GetByTenDangNhap(model.TenDangNhap?.Trim());

                if (taiKhoan == null || !ClaimsHelper.VerifyPassword(model.MatKhau, taiKhoan.MatKhauSalt, taiKhoan.MatKhauHash))
                {
                    GhiNhanSai(khoaDem);
                    Cls_Log.WriteAudit(taiKhoan?.Id, "DangNhapThatBai", "TaiKhoan", taiKhoan?.Id,
                        MoTaTenDangNhapAnToan(model.TenDangNhap, taiKhoan != null));
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                    return View(model);
                }

                DemDangNhapSai boDem;
                _demSai.TryRemove(khoaDem, out boDem);

                if (!taiKhoan.HieuLuc)
                {
                    ModelState.AddModelError("", "Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên.");
                    return View(model);
                }

                DangNhapThanhCong(taiKhoan, model.GhiNho);

                Cls_Log.WriteAudit(taiKhoan.Id, "DangNhap", "TaiKhoan", taiKhoan.Id, "Dang nhap thanh cong: " + taiKhoan.TenDangNhap);

                // C2: tai khoan bi bat buoc doi mat khau (admin lan dau / vua bi dat lai) -> sang
                // man doi mat khau truoc (BatBuocDoiMatKhauFilter cung chan moi trang khac).
                if (taiKhoan.PhaiDoiMatKhau)
                    return RedirectToAction("DoiMatKhau");

                if (Url.IsLocalUrl(model.ReturnUrl) && !string.IsNullOrEmpty(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("AccountController.Login loi: " + ex.ToString());
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng nhập. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        // GET: /Account/SsoPortal?t=<the>  -- dang nhap mot lan tu cong chung (Portal). Xem Helpers\SsoPortal.
        // Khong tu tao tai khoan: ten cong phai da anh xa vao TaiKhoan.FaTenDangNhap (dung 1 tai khoan, dang hieu luc).
        [AllowAnonymous]
        public ActionResult SsoPortal(string t)
        {
            try
            {
                string tenCong;
                long bayGio = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                Helpers.SsoPortal.KetQua kq = Helpers.SsoPortal.XacThuc(t, bayGio, out tenCong);
                if (kq != Helpers.SsoPortal.KetQua.HopLe)
                {
                    Cls_Log.WriteAudit(null, "DangNhapSsoTuChoi", "TaiKhoan", null, "SSO tu choi: " + kq);
                    string tb = kq == Helpers.SsoPortal.KetQua.TatSso
                        ? "Đăng nhập một lần chưa được cấu hình trên máy này. Hãy đăng nhập bằng tài khoản KiemTraPA hoặc báo quản trị."
                        : kq == Helpers.SsoPortal.KetQua.HetHan || kq == Helpers.SsoPortal.KetQua.DaDung
                            ? "Liên kết đăng nhập đã hết hạn hoặc đã dùng. Quay lại cổng chung và mở lại KiemTraPA."
                            : "Liên kết đăng nhập không hợp lệ. Quay lại cổng chung và mở lại KiemTraPA.";
                    return TrangSso(tb, 400);
                }

                var ds = new Cls_sqlFaApi().TaiKhoanTheoTenFa(tenCong);
                if (ds.Count != 1)
                {
                    Cls_Log.WriteAudit(null, "DangNhapSsoTuChoi", "TaiKhoan", null,
                        ds.Count == 0 ? "SSO tu choi: ten cong chua anh xa" : "SSO tu choi: ten cong anh xa mo ho");
                    return TrangSso(ds.Count == 0
                        ? "Tài khoản cổng chung của bạn chưa được gán vào KiemTraPA. Nhờ quản trị KiemTraPA gán (cột FaTenDangNhap)."
                        : "Tài khoản cổng chung của bạn khớp nhiều tài khoản KiemTraPA. Nhờ quản trị sửa lại.", 403);
                }

                TaiKhoanEntity taiKhoan = _sqlTaiKhoan.GetByTenDangNhap(ds[0].TenDangNhap);
                if (taiKhoan == null || !taiKhoan.HieuLuc)
                    return TrangSso("Tài khoản KiemTraPA đã bị khóa. Vui lòng liên hệ quản trị viên.", 403);

                DangNhapThanhCong(taiKhoan, false);
                Cls_Log.WriteAudit(taiKhoan.Id, "DangNhapSso", "TaiKhoan", taiKhoan.Id, "Dang nhap tu cong chung: " + taiKhoan.TenDangNhap);
                if (taiKhoan.PhaiDoiMatKhau) return RedirectToAction("DoiMatKhau");
                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("AccountController.SsoPortal loi: " + ex.ToString());
                return TrangSso("Có lỗi xảy ra khi đăng nhập từ cổng chung. Thử lại sau.", 500);
            }
        }

        private ActionResult TrangSso(string thongBao, int ma)
        {
            Response.StatusCode = ma;
            string html = "<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"><title>KiemTraPA</title></head>" +
                "<body style=\"font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:15vh auto;padding:0 16px\">" +
                "<h3>KiemTraPA</h3><p>" + HttpUtility.HtmlEncode(thongBao) + "</p>" +
                "<p><a href=\"" + Url.Action("Login", "Account") + "\">Đăng nhập bằng tài khoản KiemTraPA</a></p></body></html>";
            return Content(html, "text/html", Encoding.UTF8);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            long? userId = ClaimsHelper.UserId;
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();

            Cls_Log.WriteAudit(userId, "DangXuat", "TaiKhoan", userId, null);

            return RedirectToAction("Login");
        }

        // GET: /Account/DoiMatKhau
        [Authorize]
        [HttpGet]
        public ActionResult DoiMatKhau()
        {
            return View(new DoiMatKhauViewModel { BatBuoc = ClaimsHelper.PhaiDoiMatKhau });
        }

        // POST: /Account/DoiMatKhau - nguoi dung tu doi mat khau cua chinh minh (C2).
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(DoiMatKhauViewModel model)
        {
            model = model ?? new DoiMatKhauViewModel();
            model.BatBuoc = ClaimsHelper.PhaiDoiMatKhau;
            if (!ModelState.IsValid) return View(model);

            try
            {
                var taiKhoan = _sqlTaiKhoan.GetByTenDangNhap(User.Identity.Name);
                if (taiKhoan == null || !taiKhoan.HieuLuc || taiKhoan.Id != ClaimsHelper.UserId)
                {
                    ModelState.AddModelError("", "Không xác định được tài khoản đang đăng nhập. Vui lòng đăng nhập lại.");
                    return View(model);
                }

                string khoaDem = KhoaDem(taiKhoan.TenDangNhap);
                int soPhut;
                if (DangBiKhoaTam(khoaDem, out soPhut))
                {
                    ModelState.AddModelError("", "Nhập sai mật khẩu quá nhiều lần. Vui lòng thử lại sau khoảng " + soPhut + " phút.");
                    return View(model);
                }

                if (!ClaimsHelper.VerifyPassword(model.MatKhauCu, taiKhoan.MatKhauSalt, taiKhoan.MatKhauHash))
                {
                    GhiNhanSai(khoaDem);
                    Cls_Log.WriteAudit(taiKhoan.Id, "DoiMatKhauThatBai", "TaiKhoan", taiKhoan.Id, "Sai mat khau hien tai");
                    ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng.");
                    return View(model);
                }

                if (string.Equals(model.MatKhauCu, model.MatKhauMoi, StringComparison.Ordinal))
                {
                    ModelState.AddModelError("MatKhauMoi", "Mật khẩu mới phải khác mật khẩu hiện tại.");
                    return View(model);
                }

                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash(model.MatKhauMoi, salt);
                _sqlTaiKhoan.UpdatePassword(taiKhoan.Id, hash, salt);
                _sqlTaiKhoan.SetPhaiDoiMatKhau(taiKhoan.Id, false);
                MvcApplication.XoaCacheTrangThaiTaiKhoan(taiKhoan.TenDangNhap);
                // #12: tang phien ban cache -> phien cu (cookie da cap truoc khi doi) phai doc lai CSDL ngay.
                MvcApplication.XoaToanBoCacheTrangThai();
                Cls_ConnData.XoaTepMatKhauAdminLanDau();

                Cls_Log.WriteAudit(taiKhoan.Id, "DoiMatKhau", "TaiKhoan", taiKhoan.Id, null);
                TempData["ThongBao"] = "Đổi mật khẩu thành công.";
                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("AccountController.DoiMatKhau loi: " + ex.ToString());
                ModelState.AddModelError("", "Có lỗi xảy ra khi đổi mật khẩu. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        /// <summary>
        /// Tao FormsAuthenticationTicket chua UserId/DonViId/VaiTro/HoTen (xem
        /// ClaimsHelper.BuildUserData) va set cookie xac thuc.
        /// </summary>
        private void DangNhapThanhCong(TaiKhoanEntity taiKhoan, bool ghiNho)
        {
            string userData = ClaimsHelper.BuildUserData(taiKhoan.Id, taiKhoan.DonViId, taiKhoan.VaiTro, taiKhoan.HoTen);

            var ticket = new FormsAuthenticationTicket(
                version: 1,
                name: taiKhoan.TenDangNhap,
                issueDate: DateTime.Now,
                expiration: DateTime.Now.AddMinutes(FormsAuthentication.Timeout.TotalMinutes),
                isPersistent: ghiNho,
                userData: userData,
                cookiePath: FormsAuthentication.FormsCookiePath);

            string encryptedTicket = FormsAuthentication.Encrypt(ticket);

            var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, encryptedTicket)
            {
                HttpOnly = true,
                // T4: cookie Secure theo <forms requireSSL> trong Web.config (bat khi chay HTTPS).
                Secure = FormsAuthentication.RequireSSL,
                Path = FormsAuthentication.FormsCookiePath
            };

            if (ghiNho)
            {
                authCookie.Expires = ticket.Expiration;
            }

            Response.Cookies.Add(authCookie);
        }
    }
}
