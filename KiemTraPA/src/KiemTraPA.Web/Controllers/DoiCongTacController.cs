using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Quan ly danh muc Doi cong tac (CLAUDE.md muc 4, 5.2 - "Thong tin doi: ten doi,
    /// doi truong, so nguoi, noi bo hay nha thau, danh sach nhan su tham gia").
    /// Xem duoc voi moi nguoi dang nhap; chi Admin/NguoiDanhGia duoc them/sua/khoa.
    /// </summary>
    [Authorize]
    public class DoiCongTacController : Controller
    {
        private const string RoleQuanLy = "Admin,NguoiDanhGia";

        private readonly Cls_sqlDoiCongTac _sql = new Cls_sqlDoiCongTac();

        // GET: /DoiCongTac
        public ActionResult Index()
        {
            ViewBag.DonViOptions = Cls_DanhMuc.GetDonViList(false);
            ViewBag.LoaiDoiOptions = Cls_DanhMuc.GetLoaiDoiList();
            return View();
        }

        // GET: /DoiCongTac/GetList
        [HttpGet]
        public JsonResult GetList(string donViId, string loaiDoi, string tuKhoa)
        {
            try
            {
                // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len"):
                // nguoi dung khong phai Admin LUON bi ep xem doi cong tac cua don vi minh.
                bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
                long? dvId = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;
                // T2: khong phai Admin + chua gan don vi -> rong (NULL o SP = tat ca don vi).
                if (ClaimsHelper.KhongCoPhamViDonVi)
                    return Json(new { success = true, data = new object[0], message = "Tài khoản chưa được gán đơn vị." }, JsonRequestBehavior.AllowGet);
                string loai = string.IsNullOrWhiteSpace(loaiDoi) ? null : loaiDoi.Trim();
                string tk = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();

                var list = _sql.GetList(null, dvId, loai, tk)
                    .Select(d => new
                    {
                        Id = d.IdStr,
                        d.Ten,
                        DonViId = d.DonViId?.ToString(),
                        d.TenDonVi,
                        d.TruongDoi,
                        d.SoNguoi,
                        d.LoaiDoi,
                        d.LoaiDoiHienThi,
                        d.DienThoai,
                        d.HieuLuc,
                        d.NgayTao
                    });

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DoiCongTacController.GetList loi: " + ex);
                return Json(new { success = false, message = "Không tải được danh sách đội công tác." }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: /DoiCongTac/GetNhanSu?id=...
        [HttpGet]
        public JsonResult GetNhanSu(string id)
        {
            try
            {
                if (!long.TryParse(id, out long doiId) || doiId <= 0)
                    return Json(new { success = false, message = "Id đội công tác không hợp lệ." }, JsonRequestBehavior.AllowGet);

                // Chong IDOR: doi cong tac nay phai thuoc don vi cua nguoi dung.
                var doi = _sql.GetById(doiId);
                if (doi == null)
                    return Json(new { success = false, message = "Không tìm thấy đội công tác." }, JsonRequestBehavior.AllowGet);
                if (!ClaimsHelper.CoQuyenDonVi(doi.DonViId))
                    return Json(new { success = false, message = "Không có quyền xem nhân sự đội công tác của đơn vị khác." }, JsonRequestBehavior.AllowGet);

                var list = _sql.GetNhanSu(doiId);
                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DoiCongTacController.GetNhanSu loi: " + ex);
                return Json(new { success = false, message = "Không tải được danh sách nhân sự." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /DoiCongTac/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public JsonResult Save(DoiCongTacViewModel model)
        {
            if (model == null) return Json(new { success = false, message = "Dữ liệu không hợp lệ." });

            if (!LoaiDoiCongTac.HopLe(model.LoaiDoi))
                ModelState.AddModelError("LoaiDoi", "Loại đội không hợp lệ.");

            if (!ModelState.IsValid)
            {
                string loi = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = string.IsNullOrEmpty(loi) ? "Dữ liệu không hợp lệ." : loi });
            }

            System.Collections.Generic.List<NhanSuDoiCongTacItem> nhanSu;
            try
            {
                nhanSu = string.IsNullOrWhiteSpace(model.NhanSuJson)
                    ? new System.Collections.Generic.List<NhanSuDoiCongTacItem>()
                    : new JavaScriptSerializer().Deserialize<System.Collections.Generic.List<NhanSuDoiCongTacItem>>(model.NhanSuJson)
                      ?? new System.Collections.Generic.List<NhanSuDoiCongTacItem>();
            }
            catch
            {
                return Json(new { success = false, message = "Dữ liệu danh sách nhân sự không hợp lệ." });
            }

            try
            {
                long? id = model.GetIdAsLong();
                bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
                // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len khi ghi
                // du lieu"): nguoi dung khong phai Admin LUON bi ep gan doi cong tac vao don
                // vi cua chinh minh.
                long? donViId = isAdmin ? model.GetDonViIdAsLong() : ClaimsHelper.DonViId;
                // T2/T3: nguoi khong phai Admin ma chua gan don vi khong duoc tao/sua doi (truoc day
                // tao ra doi "mo coi" DonViId NULL ma moi don vi deu thay).
                if (!isAdmin && !donViId.HasValue)
                    return Json(new { success = false, message = "Tài khoản của bạn chưa được gán đơn vị, không thể lưu đội công tác." });
                long doiId;

                if (!id.HasValue)
                {
                    doiId = _sql.Insert(model.Ten, donViId, model.TruongDoi, model.SoNguoi, model.LoaiDoi, model.DienThoai);
                }
                else
                {
                    doiId = id.Value;
                    // Chong IDOR: phai dang sua dung doi cong tac cua don vi minh.
                    var existing = _sql.GetById(doiId);
                    if (existing == null) return Json(new { success = false, message = "Không tìm thấy đội công tác." });
                    if (!ClaimsHelper.CoQuyenDonVi(existing.DonViId))
                        return Json(new { success = false, message = "Không có quyền sửa đội công tác của đơn vị khác." });

                    _sql.Update(doiId, model.Ten, donViId, model.TruongDoi, model.SoNguoi, model.LoaiDoi, model.DienThoai);
                }

                _sql.ReplaceNhanSu(doiId, nhanSu);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, id.HasValue ? "SuaDoiCongTac" : "ThemDoiCongTac", "DoiCongTac", doiId,
                    "Ten=" + model.Ten + "; SoNhanSu=" + nhanSu.Count);

                return Json(new { success = true, message = "Lưu đội công tác thành công.", id = doiId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DoiCongTacController.Save loi: " + ex);
                return Json(new { success = false, message = LoiChoNguoiDung(ex) });
            }
        }

        // POST: /DoiCongTac/ToggleHieuLuc
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public JsonResult ToggleHieuLuc(string id, bool hieuLuc)
        {
            if (!long.TryParse(id, out long idLong) || idLong <= 0)
                return Json(new { success = false, message = "Id đội công tác không hợp lệ." });

            try
            {
                // Chong IDOR: phai dang khoa/mo khoa doi cong tac cua don vi minh.
                var existing = _sql.GetById(idLong);
                if (existing == null) return Json(new { success = false, message = "Không tìm thấy đội công tác." });
                if (!ClaimsHelper.CoQuyenDonVi(existing.DonViId))
                    return Json(new { success = false, message = "Không có quyền thay đổi đội công tác của đơn vị khác." });

                _sql.SetHieuLuc(idLong, hieuLuc);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hieuLuc ? "MoKhoaDoiCongTac" : "KhoaDoiCongTac", "DoiCongTac", idLong, null);

                return Json(new { success = true, message = "Cập nhật trạng thái thành công." });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DoiCongTacController.ToggleHieuLuc loi: " + ex);
                return Json(new { success = false, message = LoiChoNguoiDung(ex) });
            }
        }

        // ================================================================ helpers

        private static long? ParseNullableLong(string s)
        {
            return long.TryParse(s, out long v) && v > 0 ? v : (long?)null;
        }

        /// <summary>Thong bao an toan cho client: chi lo message cua THROW 5xxxx trong SP.</summary>
        private static string LoiChoNguoiDung(Exception ex)
        {
            var sqlEx = ex as System.Data.SqlClient.SqlException ?? ex.InnerException as System.Data.SqlClient.SqlException;
            if (sqlEx != null && sqlEx.Number >= 50000) return sqlEx.Message;
            return "Có lỗi xảy ra, vui lòng thử lại hoặc liên hệ quản trị.";
        }
    }
}
