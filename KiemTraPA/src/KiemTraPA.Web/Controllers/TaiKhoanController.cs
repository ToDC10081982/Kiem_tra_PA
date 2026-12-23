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

            // T2/T3 (ra soat 2026-12-23): whitelist vai tro + vai tro khac Admin bat buoc co don vi
            // (tai khoan khong don vi truoc day bi SP hieu @DonViId NULL = "tat ca don vi").
            string vaiTroTao = (model.VaiTro ?? "").Trim();
            if (!ClaimsHelper.LaVaiTroHopLe(vaiTroTao))
                return Json(new { success = false, message = "Vai trò không hợp lệ." });

            long? donViId = null;
            if (long.TryParse(model.DonViId, out long parsedDonViId) && parsedDonViId > 0)
                donViId = parsedDonViId;
            if (vaiTroTao != "Admin" && !donViId.HasValue)
                return Json(new { success = false, message = "Vai trò khác Quản trị bắt buộc chọn đơn vị." });

            if (string.IsNullOrEmpty(model.MatKhau) || model.MatKhau.Length < 8)
                return Json(new { success = false, message = "Mật khẩu phải có ít nhất 8 ký tự." });

            try
            {
                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash(model.MatKhau, salt);

                long newId = _sqlTaiKhoan.Insert(model.HoTen, model.Email, model.TenDangNhap, hash, salt, vaiTroTao, donViId);
                // Mat khau do Admin dat -> nguoi dung phai doi o lan dang nhap dau (C2).
                _sqlTaiKhoan.SetPhaiDoiMatKhau(newId, true);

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

            vaiTro = vaiTro.Trim();
            if (!ClaimsHelper.LaVaiTroHopLe(vaiTro))
                return Json(new { success = false, message = "Vai trò không hợp lệ." });

            long? donViIdParsed = null;
            if (long.TryParse(donViId, out long parsedDonViId) && parsedDonViId > 0)
                donViIdParsed = parsedDonViId;
            if (vaiTro != "Admin" && !donViIdParsed.HasValue)
                return Json(new { success = false, message = "Vai trò khác Quản trị bắt buộc chọn đơn vị." });

            if (vaiTro != "Admin" && ClaimsHelper.UserId.HasValue && ClaimsHelper.UserId.Value == idLong)
                return Json(new { success = false, message = "Không thể tự hạ vai trò Quản trị của tài khoản đang đăng nhập." });

            try
            {
                _sqlTaiKhoan.UpdateVaiTro(idLong, vaiTro, donViIdParsed);
                MvcApplication.XoaToanBoCacheTrangThai(); // T4: co hieu luc ngay, khong cho 2 phut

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

                MvcApplication.XoaToanBoCacheTrangThai(); // T4: khoa tai khoan co hieu luc ngay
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
                // C2: mat khau do Admin dat lai -> nguoi dung phai tu doi o lan dang nhap ke tiep
                // (tru khi Admin tu dat lai cho chinh minh).
                bool laChinhMinh = ClaimsHelper.UserId.HasValue && ClaimsHelper.UserId.Value == idLong;
                _sqlTaiKhoan.SetPhaiDoiMatKhau(idLong, !laChinhMinh);
                MvcApplication.XoaToanBoCacheTrangThai();
                // #18: mat khau admin lan dau khong con dung -> xoa tep App_Data\admin_mat_khau_lan_dau.txt.
                Cls_ConnData.XoaTepMatKhauAdminLanDau();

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
