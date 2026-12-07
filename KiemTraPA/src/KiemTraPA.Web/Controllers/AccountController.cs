using System;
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
                TaiKhoanEntity taiKhoan = _sqlTaiKhoan.GetByTenDangNhap(model.TenDangNhap?.Trim());

                if (taiKhoan == null || !ClaimsHelper.VerifyPassword(model.MatKhau, taiKhoan.MatKhauSalt, taiKhoan.MatKhauHash))
                {
                    Cls_Log.WriteAudit(null, "DangNhapThatBai", "TaiKhoan", null, "Ten dang nhap: " + model.TenDangNhap);
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                    return View(model);
                }

                if (!taiKhoan.HieuLuc)
                {
                    ModelState.AddModelError("", "Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên.");
                    return View(model);
                }

                DangNhapThanhCong(taiKhoan, model.GhiNho);

                Cls_Log.WriteAudit(taiKhoan.Id, "DangNhap", "TaiKhoan", taiKhoan.Id, "Dang nhap thanh cong: " + taiKhoan.TenDangNhap);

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
