using System;
using System.Linq;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Quan tri Tai khoan nguoi dung (tao moi, doi vai tro/don vi, khoa/mo khoa,
    /// dat lai mat khau). Chi Admin duoc truy cap.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class TaiKhoanController : Controller
    {
        private readonly Cls_sqlTaiKhoan _sqlTaiKhoan = new Cls_sqlTaiKhoan();

        // GET: /TaiKhoan
        public ActionResult Index()
        {
            ViewBag.DanhSachDonVi = Cls_DanhMuc.GetDonViList(false);
            ViewBag.DanhSachVaiTro = Cls_DanhMuc.GetVaiTroList();
            return View();
        }

        // GET: /TaiKhoan/GetList
        [HttpGet]
        public JsonResult GetList()
        {
            try
            {
                var list = _sqlTaiKhoan.GetList(null, null)
                    .Select(tk => new
                    {
                        Id = tk.IdStr, // BIGINT -> string de tranh mat chinh xac so trong JS
                        tk.HoTen,
                        tk.Email,
                        tk.TenDangNhap,
                        tk.VaiTro,
                        DonViId = tk.DonViIdStr,
                        tk.TenDonVi,
                        tk.HieuLuc,
                        tk.NgayTaoStr
                    });

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TaiKhoanController.GetList loi: " + ex.ToString());
                return Json(new { success = false, message = "Không tải được danh sách tài khoản." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /TaiKhoan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(TaoTaiKhoanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                string loi = string.Join("; ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return Json(new { success = false, message = string.IsNullOrEmpty(loi) ? "Dữ liệu không hợp lệ." : loi });
            }

            try
            {
                long? donViId = null;
                if (long.TryParse(model.DonViId, out long parsedDonViId) && parsedDonViId > 0)
                    donViId = parsedDonViId;

                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash(model.MatKhau, salt);

                long newId = _sqlTaiKhoan.Insert(model.HoTen, model.Email, model.TenDangNhap, hash, salt, model.VaiTro, donViId);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "TaoTaiKhoan", "TaiKhoan", newId, "TenDangNhap: " + model.TenDangNhap);

                return Json(new { success = true, message = "Tạo tài khoản thành công.", id = newId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TaiKhoanController.Create loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra khi tạo tài khoản (có thể tên đăng nhập/email đã tồn tại)." });
            }
        }

        // POST: /TaiKhoan/UpdateVaiTro
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateVaiTro(string id, string vaiTro, string donViId)
        {
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
                return Json(new { success = false, message = "Id tài khoản không hợp lệ." });

            if (string.IsNullOrWhiteSpace(vaiTro))
                return Json(new { success = false, message = "Vui lòng chọn vai trò." });

            try
            {
                long? donViIdParsed = null;
                if (long.TryParse(donViId, out long parsedDonViId) && parsedDonViId > 0)
                    donViIdParsed = parsedDonViId;

                _sqlTaiKhoan.UpdateVaiTro(idLong, vaiTro, donViIdParsed);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "DoiVaiTroTaiKhoan", "TaiKhoan", idLong, "VaiTro moi: " + vaiTro);

                return Json(new { success = true, message = "Cập nhật vai trò thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TaiKhoanController.UpdateVaiTro loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        // POST: /TaiKhoan/ToggleHieuLuc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ToggleHieuLuc(string id, bool hieuLuc)
        {
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
                return Json(new { success = false, message = "Id tài khoản không hợp lệ." });

            if (!hieuLuc && ClaimsHelper.UserId.HasValue && ClaimsHelper.UserId.Value == idLong)
                return Json(new { success = false, message = "Không thể tự khóa tài khoản đang đăng nhập." });

            try
            {
                var ps = new[]
                {
                    new System.Data.SqlClient.SqlParameter("@Id", idLong),
                    new System.Data.SqlClient.SqlParameter("@HieuLuc", hieuLuc)
                };
                Cls_ConnData.ExecuteNonQuery("sp_TaiKhoan_UpdateHieuLuc", ps);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hieuLuc ? "MoKhoaTaiKhoan" : "KhoaTaiKhoan", "TaiKhoan", idLong, null);

                return Json(new { success = true, message = "Cập nhật trạng thái thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TaiKhoanController.ToggleHieuLuc loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        // POST: /TaiKhoan/DatLaiMatKhau
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DatLaiMatKhau(string id, string matKhauMoi)
        {
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
                return Json(new { success = false, message = "Id tài khoản không hợp lệ." });

            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8)
                return Json(new { success = false, message = "Mật khẩu mới phải có ít nhất 8 ký tự." });

            try
            {
                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash(matKhauMoi, salt);

                _sqlTaiKhoan.UpdatePassword(idLong, hash, salt);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "DatLaiMatKhau", "TaiKhoan", idLong, null);

                return Json(new { success = true, message = "Đặt lại mật khẩu thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TaiKhoanController.DatLaiMatKhau loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

    }
}
