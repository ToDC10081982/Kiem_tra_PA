using System;
using System.Linq;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Quan tri Danh muc Tieu chi ANM/ATTT (CLAUDE.md muc 4.2, 10 - Giai doan 1).
    /// Xem danh sach: moi nguoi dung dang nhap. Them/sua noi dung, muc do, hieu luc:
    /// chi Admin (tieu chi la "nguon su that duy nhat" dung chung cho toan bo module
    /// Danh gia - xem CLAUDE.md muc 2, 12).
    ///
    /// Ghi chu ve phan quyen: [Authorize(Roles = "Admin")] dua vao
    /// HttpContext.User.IsInRole, nhung he thong dang dung FormsAuthentication voi
    /// vai tro luu trong ticket UserData (xem ClaimsHelper), KHONG co
    /// Application_PostAuthenticateRequest gan GenericPrincipal co role. Vi vay cac
    /// action sua/them/doi hieu luc o day tu kiem tra CoVaiTro("Admin") giong cach
    /// DanhGiaController da lam, khong chi dua vao attribute Roles.
    /// </summary>
    [Authorize]
    public class TieuChiController : Controller
    {
        private readonly Cls_sqlTieuChi _sql = new Cls_sqlTieuChi();

        private bool CoVaiTro(string csvRoles)
        {
            var roles = csvRoles.Split(',').Select(r => r.Trim());
            var vaiTro = ClaimsHelper.VaiTro;
            return roles.Any(r => User.IsInRole(r) || string.Equals(vaiTro, r, StringComparison.OrdinalIgnoreCase));
        }

        // GET: /TieuChi
        public ActionResult Index()
        {
            ViewBag.LaAdmin = CoVaiTro("Admin");
            return View();
        }

        // GET: /TieuChi/GetList
        [HttpGet]
        public JsonResult GetList(string nhom, string nguonApDung, bool? hieuLuc)
        {
            try
            {
                var list = _sql.GetList(nhom, nguonApDung, hieuLuc)
                    .Select(tc => new
                    {
                        Id = tc.IdStr,
                        tc.Ma,
                        tc.Nhom,
                        tc.TenNhom,
                        tc.NoiDung,
                        tc.DieuKhoanCanCu,
                        tc.NguonApDung,
                        tc.MucDoMacDinh,
                        tc.MucDoHienThi,
                        tc.MucDoBadgeCss,
                        tc.DeXuat,
                        tc.DieuKienApDung,
                        tc.ThuTu,
                        tc.HieuLuc
                    });

                return Json(new { success = true, data = list, coDeXuat = list.Any(x => x.DeXuat) }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TieuChiController.GetList loi: " + ex.ToString());
                return Json(new { success = false, message = "Không tải được danh sách tiêu chí." }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: /TieuChi/GetById?id=5  (do du lieu vao modal sua)
        [HttpGet]
        public JsonResult GetById(string id)
        {
            if (!CoVaiTro("Admin"))
            {
                return Json(new { success = false, message = "Chỉ Admin được sửa tiêu chí." }, JsonRequestBehavior.AllowGet);
            }
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
            {
                return Json(new { success = false, message = "Id tiêu chí không hợp lệ." }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                var tc = _sql.GetById(idLong);
                if (tc == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tiêu chí." }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        Id = tc.IdStr,
                        tc.Ma,
                        tc.Nhom,
                        tc.TenNhom,
                        tc.NoiDung,
                        tc.DieuKhoanCanCu,
                        tc.NguonApDung,
                        tc.MucDoMacDinh,
                        tc.DeXuat,
                        tc.DieuKienApDung,
                        tc.ThuTu,
                        tc.HieuLuc
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TieuChiController.GetById loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi khi tải tiêu chí." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /TieuChi/Save  (them moi hoac cap nhat tuy co Id hay khong)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Save(TieuChiViewModel model)
        {
            if (!CoVaiTro("Admin"))
            {
                return Json(new { success = false, message = "Chỉ Admin được sửa danh mục tiêu chí." });
            }

            if (!ModelState.IsValid)
            {
                string loi = string.Join("; ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return Json(new { success = false, message = string.IsNullOrEmpty(loi) ? "Dữ liệu không hợp lệ." : loi });
            }

            try
            {
                long? id = model.GetIdAsLong();
                long newId;
                string hanhDong;

                if (id.HasValue)
                {
                    _sql.Update(id.Value, model);
                    newId = id.Value;
                    hanhDong = "SuaTieuChi";
                }
                else
                {
                    newId = _sql.Insert(model);
                    hanhDong = "ThemTieuChi";
                }

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hanhDong, "TieuChi", newId,
                    "Mã: " + model.Ma + "; Mức độ: " + model.MucDoMacDinh + "; Nguồn áp dụng: " + model.NguonApDung);

                return Json(new { success = true, message = "Lưu tiêu chí thành công.", id = newId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TieuChiController.Save loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra khi lưu tiêu chí. Vui lòng thử lại." });
            }
        }

        // POST: /TieuChi/SetHieuLuc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SetHieuLuc(string id, bool hieuLuc)
        {
            if (!CoVaiTro("Admin"))
            {
                return Json(new { success = false, message = "Chỉ Admin được đổi hiệu lực tiêu chí." });
            }
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
            {
                return Json(new { success = false, message = "Id tiêu chí không hợp lệ." });
            }

            try
            {
                _sql.SetHieuLuc(idLong, hieuLuc);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hieuLuc ? "KichHoatTieuChi" : "NgungApDungTieuChi", "TieuChi", idLong, null);

                return Json(new { success = true, message = "Cập nhật hiệu lực thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("TieuChiController.SetHieuLuc loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }
    }
}
