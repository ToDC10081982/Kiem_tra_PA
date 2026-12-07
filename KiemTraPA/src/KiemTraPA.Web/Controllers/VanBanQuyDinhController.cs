using System;
using System.IO;
using System.Linq;
using IOFile = System.IO.File; // "File" tram ten voi phuong thuc Controller.File(...)
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Quan tri Danh muc Van ban quy dinh (can cu phap ly - CLAUDE.md muc 2).
    /// Xem danh sach: moi nguoi dung dang nhap. Them/sua: chi Admin.
    /// </summary>
    [Authorize]
    public class VanBanQuyDinhController : Controller
    {
        private readonly Cls_sqlVanBanQuyDinh _sql = new Cls_sqlVanBanQuyDinh();

        private bool CoVaiTro(string csvRoles)
        {
            var roles = csvRoles.Split(',').Select(r => r.Trim());
            var vaiTro = ClaimsHelper.VaiTro;
            return roles.Any(r => User.IsInRole(r) || string.Equals(vaiTro, r, StringComparison.OrdinalIgnoreCase));
        }

        // GET: /VanBanQuyDinh
        public ActionResult Index()
        {
            ViewBag.LaAdmin = CoVaiTro("Admin");
            return View();
        }

        // GET: /VanBanQuyDinh/GetList
        [HttpGet]
        public JsonResult GetList()
        {
            try
            {
                var list = _sql.GetList()
                    .Select(vb => new
                    {
                        Id = vb.IdStr,
                        vb.Ma,
                        vb.TenVanBan,
                        vb.SoHieu,
                        vb.NgayHieuLucStr,
                        vb.DuongDanFile,
                        vb.TenFileHienThi
                    });

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("VanBanQuyDinhController.GetList loi: " + ex.ToString());
                return Json(new { success = false, message = "Không tải được danh sách văn bản quy định." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /VanBanQuyDinh/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Save(VanBanQuyDinhViewModel model)
        {
            if (!CoVaiTro("Admin"))
            {
                return Json(new { success = false, message = "Chỉ Admin được sửa danh mục văn bản quy định." });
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
                long id = _sql.Upsert(model);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "LuuVanBanQuyDinh", "VanBanQuyDinh", id, "Mã: " + model.Ma);

                return Json(new { success = true, message = "Lưu văn bản quy định thành công.", id = id.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("VanBanQuyDinhController.Save loi: " + ex.ToString());
                return Json(new { success = false, message = "Có lỗi xảy ra khi lưu văn bản quy định. Vui lòng thử lại." });
            }
        }

        /// <summary>
        /// Mo file van ban trong thu muc noi bo quy_dinh_ATTT (duong dan tuong doi luu
        /// trong DB, dang "quy_dinh_ATTT\...") - chi phuc vu file tu dia cuc bo tren
        /// server, KHONG dua noi dung hoac duong dan nay qua dich vu AI/dam may cong
        /// cong (CLAUDE.md muc 3, 12).
        ///
        /// GHI CHU DEPLOY: thu muc quy_dinh_ATTT hien nam o GOC repo (ngang hang voi
        /// thu muc KiemTraPA/), khong nam trong thu muc goc cua web app
        /// (KiemTraPA/src/KiemTraPA.Web/). Vi vay Server.MapPath("~/...") se khong tim
        /// thay file khi publish binh thuong. Ham nay thu lan luot: (1) ~/quy_dinh_ATTT
        /// trong web app (truong hop sau nay co agent/DevOps copy thu muc do vao App_Data
        /// hoac vao goc web app luc deploy), (2) di nguoc len tu thu muc goc web app de
        /// tim thu muc quy_dinh_ATTT cung cap repo (truong hop dev chay tai cho, chua
        /// deploy rieng). Neu van khong thay, tra 404 va ghi log de kiem tra lai duong
        /// dan vat ly thuc te tren server khi deploy.
        /// </summary>
        public ActionResult MoFile(string ma)
        {
            try
            {
                var vb = _sql.GetList().FirstOrDefault(x => x.Ma == ma);
                if (vb == null || string.IsNullOrEmpty(vb.DuongDanFile))
                {
                    return HttpNotFound();
                }

                string duongDanTuongDoi = vb.DuongDanFile.Replace('/', '\\');
                string duongDanVatLy = TimFileVatLy(duongDanTuongDoi);

                if (duongDanVatLy == null)
                {
                    Cls_Log.LogWrite("VanBanQuyDinhController.MoFile: khong tim thay file vat ly cho Ma=" + ma +
                        ", DuongDanFile=" + vb.DuongDanFile + ". Kiem tra lai vi tri thu muc quy_dinh_ATTT luc deploy.");
                    return HttpNotFound();
                }

                return File(duongDanVatLy, "application/octet-stream", vb.TenFileHienThi);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("VanBanQuyDinhController.MoFile loi: " + ex.ToString());
                return new HttpStatusCodeResult(500, "Có lỗi khi mở file.");
            }
        }

        private string TimFileVatLy(string duongDanTuongDoi)
        {
            // (1) Trong goc web app (truong hop deploy co copy quy_dinh_ATTT vao day).
            string ungVien1 = Server.MapPath("~/" + duongDanTuongDoi.Replace('\\', '/'));
            if (IOFile.Exists(ungVien1)) return ungVien1;

            // (2) Di nguoc len tu goc web app de tim thu muc quy_dinh_ATTT o cap repo
            // (…/KiemTraPA/src/KiemTraPA.Web -> …/KiemTraPA/src -> …/KiemTraPA -> goc repo).
            string thuMucHienTai = Server.MapPath("~/");
            for (int i = 0; i < 5; i++)
            {
                string ungVien2 = Path.Combine(thuMucHienTai, duongDanTuongDoi);
                if (IOFile.Exists(ungVien2)) return ungVien2;

                var cha = Directory.GetParent(thuMucHienTai);
                if (cha == null) break;
                thuMucHienTai = cha.FullName;
            }

            return null;
        }
    }
}
