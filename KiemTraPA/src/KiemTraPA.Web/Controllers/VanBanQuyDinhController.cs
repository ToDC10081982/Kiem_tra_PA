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

            // C3: DuongDanFile chi duoc la duong dan TUONG DOI toi file .pdf/.docx/.pptx nam ben
            // trong thu muc quy dinh da cau hinh (khong "..", khong o dia/UNC). File chua co tren
            // dia van cho luu (co the copy sau) - chi chan duong dan nguy hiem.
            if (!string.IsNullOrWhiteSpace(model.DuongDanFile))
            {
                string loiDuongDan;
                if (GiaiDuongDanQuyDinh(model.DuongDanFile, out loiDuongDan) == null)
                    return Json(new { success = false, message = loiDuongDan });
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
        /// Mo file van ban quy dinh (duong dan tuong doi luu trong DB, dang "quy_dinh_ATTT\...").
        /// Chi phuc vu file tu dia cuc bo tren server, KHONG dua noi dung/duong dan qua dich vu
        /// AI/dam may cong cong (CLAUDE.md muc 3, 12).
        ///
        /// C3 (ra soat 2026-12-23): truoc day ham tim file thu Server.MapPath roi DI NGUOC 5 cap
        /// thu muc va Path.Combine voi chuoi trong DB (co the chua ".." hoac duong dan tuyet doi)
        /// -> Admin (hoac ai sua duoc DB) mo duoc bat ky file nao tren may chu (Web.config...).
        /// Nay khoa vao DUY NHAT 1 thu muc goc (appSettings QuyDinhRootPath, xem GiaiDuongDanQuyDinh).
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

                string loi;
                string duongDanVatLy = GiaiDuongDanQuyDinh(vb.DuongDanFile, out loi);
                if (duongDanVatLy == null)
                {
                    Cls_Log.LogWrite("VanBanQuyDinhController.MoFile: tu choi duong dan cua Ma=" + ma + " (" + loi + ").");
                    return HttpNotFound();
                }

                if (!IOFile.Exists(duongDanVatLy))
                {
                    Cls_Log.LogWrite("VanBanQuyDinhController.MoFile: khong tim thay file vat ly cho Ma=" + ma +
                        ", DuongDanFile=" + vb.DuongDanFile + ". Kiem tra appSettings QuyDinhRootPath.");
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

        private static readonly string[] DuoiFileQuyDinhHopLe = { ".pdf", ".docx", ".pptx" };
        private const string TienToThuMucQuyDinh = "quy_dinh_ATTT\\";

        /// <summary>
        /// Thu muc goc DUY NHAT chua file quy dinh: appSettings "QuyDinhRootPath" (tuyet doi, hoac
        /// tuong doi tinh tu goc web app); de trong -> ..\..\..\quy_dinh_ATTT tu goc web app (goc
        /// repo khi chay DEV tai cho). Luon tra ve duong dan da chuan hoa, co dau "\" o cuoi.
        /// </summary>
        private static string ThuMucGocQuyDinh()
        {
            string goc = System.Web.Hosting.HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string cauHinh = (System.Configuration.ConfigurationManager.AppSettings["QuyDinhRootPath"] ?? "").Trim();
            string thuMuc = string.IsNullOrEmpty(cauHinh)
                ? Path.Combine(goc, "..", "..", "..", "quy_dinh_ATTT")
                : (Path.IsPathRooted(cauHinh) ? cauHinh : Path.Combine(goc, cauHinh));
            thuMuc = Path.GetFullPath(thuMuc);
            if (!thuMuc.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
                thuMuc += Path.DirectorySeparatorChar;
            return thuMuc;
        }

        /// <summary>
        /// Ghep duong dan tuong doi trong DB vao thu muc goc quy dinh va KIEM TRA: khong rong, khong
        /// tuyet doi/UNC/ky tu ':' , duoi file thuoc danh sach cho phep, va sau Path.GetFullPath
        /// van nam BEN TRONG thu muc goc (chan "..\"). Tra null + ly do neu khong hop le.
        /// Khong kiem tra file co ton tai hay khong (caller tu kiem).
        /// </summary>
        public static string GiaiDuongDanQuyDinh(string duongDanTrongDb, out string loi)
        {
            loi = null;
            string tuongDoi = (duongDanTrongDb ?? "").Trim().Replace('/', '\\');
            if (tuongDoi.Length == 0) { loi = "Đường dẫn file trống."; return null; }
            if (tuongDoi.Length > 1000) { loi = "Đường dẫn file quá dài."; return null; }
            if (tuongDoi.StartsWith("\\", StringComparison.Ordinal) || tuongDoi.IndexOf(':') >= 0 || Path.IsPathRooted(tuongDoi))
            {
                loi = "Chỉ nhận đường dẫn tương đối trong thư mục quy định (vd quy_dinh_ATTT\\ten_file.pdf), không nhận ổ đĩa/đường dẫn tuyệt đối.";
                return null;
            }
            if (tuongDoi.IndexOfAny(Path.GetInvalidPathChars()) >= 0) { loi = "Đường dẫn chứa ký tự không hợp lệ."; return null; }

            string duoi = Path.GetExtension(tuongDoi).ToLowerInvariant();
            if (!DuoiFileQuyDinhHopLe.Contains(duoi))
            {
                loi = "Chỉ cho phép file " + string.Join(", ", DuoiFileQuyDinhHopLe) + ".";
                return null;
            }

            if (tuongDoi.StartsWith(TienToThuMucQuyDinh, StringComparison.OrdinalIgnoreCase))
                tuongDoi = tuongDoi.Substring(TienToThuMucQuyDinh.Length);

            string goc = ThuMucGocQuyDinh();
            string day;
            try { day = Path.GetFullPath(Path.Combine(goc, tuongDoi)); }
            catch (Exception) { loi = "Đường dẫn file không hợp lệ."; return null; }

            if (!day.StartsWith(goc, StringComparison.OrdinalIgnoreCase))
            {
                loi = "Đường dẫn nằm ngoài thư mục văn bản quy định.";
                return null;
            }
            return day;
        }
    }
}
