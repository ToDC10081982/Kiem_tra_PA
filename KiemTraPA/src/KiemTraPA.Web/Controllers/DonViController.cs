using System;
using System.Linq;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Quan tri danh muc Don vi. Chi Admin duoc truy cap.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class DonViController : Controller
    {
        private readonly Cls_sqlDonVi _sqlDonVi = new Cls_sqlDonVi();

        // GET: /DonVi
        public ActionResult Index()
        {
            return View();
        }

        // GET: /DonVi/GetList
        [HttpGet]
        public JsonResult GetList()
        {
            try
            {
                var list = _sqlDonVi.GetList(null)
                    .Select(dv => new
                    {
                        Id = dv.IdStr, // Id BIGINT -> tra ve string de tranh mat chinh xac so trong JS
                        dv.Ma,
                        dv.Ten,
                        dv.CapDonVi,
                        dv.HieuLuc
                    });

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DonViController.GetList loi: " + ex.ToString());
                return Json(new { success = false, message = "Không tải được danh sách đơn vị." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /DonVi/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Save(DonViViewModel model)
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
                long? id = model.GetIdAsLong();
                long newId = _sqlDonVi.Upsert(id, model.Ma, model.Ten, model.CapDonVi, model.HieuLuc);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, id.HasValue ? "SuaDonVi" : "ThemDonVi", "DonVi", newId,
                    "Ten: " + model.Ten);

                return Json(new { success = true, message = "Lưu đơn vị thành công.", id = newId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DonViController.Save loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra khi lưu đơn vị. Vui lòng thử lại." });
            }
        }

        // POST: /DonVi/ToggleHieuLuc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ToggleHieuLuc(string id, bool hieuLuc)
        {
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
            {
                return Json(new { success = false, message = "Id đơn vị không hợp lệ." });
            }

            try
            {
                var donVi = _sqlDonVi.GetList(null).FirstOrDefault(d => d.Id == idLong);
                if (donVi == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn vị." });
                }

                _sqlDonVi.Upsert(idLong, donVi.Ma, donVi.Ten, donVi.CapDonVi, hieuLuc);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hieuLuc ? "MoKhoaDonVi" : "KhoaDonVi", "DonVi", idLong, null);

                return Json(new { success = true, message = "Cập nhật trạng thái thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DonViController.ToggleHieuLuc loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }
    }
}
