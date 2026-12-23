using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using IOFile = System.IO.File; // "File" tram ten voi phuong thuc Controller.File(...)
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;
using KiemTraPA.Web.Services;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Module Quan ly ho so phuong an (CLAUDE.md muc 4.1, 5.1, 5.2, 9). Man danh sach
    /// (5.1) hien thi dung ten query string ma DashboardController da dung khi lien ket
    /// sang (xem Views/Dashboard/Index.cshtml): tuNgay/denNgay/donViId/trangThai/ketLuan.
    /// </summary>
    [Authorize]
    public class PhuongAnController : Controller
    {
        private const string RoleQuanLy = "Admin,NguoiDanhGia";
        private const string DateOnlyFormat = "dd/MM/yyyy";
        private static readonly string[] AllowExt = { ".pdf", ".doc", ".docx", ".xlsx" };

        private readonly Cls_sqlPhuongAn _sql = new Cls_sqlPhuongAn();
        private readonly Cls_sqlDoiCongTac _sqlDoi = new Cls_sqlDoiCongTac();

        // Loi nghiep vu (5): gioi han TOI DA 2 tac vu OCR/AI chay dong thoi tren ca ung dung (may
        // chu GPU 10.6.0.42 dung chung; moi lan goi AI co the mat toi 12 phut, OCR 10 trang/lan).
        // Cho toi da 30 giay de lay luot, het thoi gian -> bao ban, KHONG xep hang vo han.
        // E (phan bien 23/12): DUNG CHUNG 1 semaphore voi kiem tra so bo (Services\SoBoKiemTraService.cs,
        // GioiHanAiNoiBo) -> toan ung dung toi da 2 tac vu OCR/AI dong thoi.
        private static System.Threading.SemaphoreSlim GioiHanOcrAi => KiemTraPA.Web.Services.GioiHanAiNoiBo.Slot;
        private static readonly TimeSpan ThoiGianChoLuotOcrAi = TimeSpan.FromSeconds(30);
        private const string ThongBaoHeThongBan = "Máy chủ OCR/AI nội bộ đang bận (đã có 2 yêu cầu OCR/AI hoặc kiểm tra sơ bộ đang xử lý). Vui lòng thử lại sau ít phút.";

        private sealed class HeThongBanException : Exception
        {
            public HeThongBanException() : base(ThongBaoHeThongBan) { }
        }

        /// <summary>Chay 1 tac vu OCR/AI trong gioi han GioiHanOcrAi; het luot -> HeThongBanException.</summary>
        private static async System.Threading.Tasks.Task<T> ChayCoGioiHanAsync<T>(Func<System.Threading.Tasks.Task<T>> viec)
        {
            if (!await GioiHanOcrAi.WaitAsync(ThoiGianChoLuotOcrAi))
                throw new HeThongBanException();
            try
            {
                return await viec();
            }
            finally
            {
                GioiHanOcrAi.Release();
            }
        }

        // ================================================================ Index (muc 5.1)

        // GET: /PhuongAn
        public ActionResult Index(string doiCongTacId, string tuNgay, string denNgay, string donViId, string trangThai, string ketLuan, string mucViPham)
        {
            // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len"): nguoi
            // dung khong phai Admin chi duoc xem ho so cua don vi minh, bo qua gia tri
            // donViId tren query string du co bi sua tay.
            if (!CoVaiTro("Admin")) donViId = ClaimsHelper.DonViId?.ToString();

            var filter = new PhuongAnFilterModel
            {
                DoiCongTacId = doiCongTacId,
                TuNgay = tuNgay,
                DenNgay = denNgay,
                DonViId = donViId,
                TrangThai = trangThai,
                KetLuan = ketLuan,
                MucViPham = mucViPham
            };

            ViewBag.Filter = filter;
            ViewBag.DoiCongTacOptions = BuildDoiCongTacOptions(doiCongTacId);
            ViewBag.DonViOptions = BuildDonViOptions(donViId);
            ViewBag.TrangThaiOptions = BuildTrangThaiOptions(trangThai);
            ViewBag.KetLuanOptions = BuildKetLuanOptions(ketLuan);
            ViewBag.MucViPhamOptions = BuildMucViPhamOptions(mucViPham);

            return View();
        }

        // GET: /PhuongAn/GetList
        [HttpGet]
        public JsonResult GetList(string doiCongTacId, string tuNgay, string denNgay, string donViId, string trangThai, string ketLuan, string mucViPham)
        {
            try
            {
                // Chong IDOR: Admin xem theo bo loc donViId tren man hinh; nguoi dung khac
                // LUON bi ep xem theo don vi cua chinh minh, bo qua tham so client gui len.
                bool isAdmin = CoVaiTro("Admin");
                long? doiId = ParseNullableLong(doiCongTacId);
                long? dvId = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;
                DateTime? tu = TryParseDateOnly(tuNgay);
                DateTime? den = TryParseDateOnly(denNgay);
                string tt = TrangThaiPhuongAn.HopLe(trangThai) ? trangThai : null;
                string kl = (KetLuanDanhGia.TatCa.Contains(ketLuan ?? "")) ? ketLuan : null;
                string mvp = (mucViPham == MucDoViPham.NghiemTrong || mucViPham == MucDoViPham.Nang || mucViPham == MucDoViPham.Nhe) ? mucViPham : null;

                // Loc lan 2 o tang ung dung (phong truong hop SP tra ve du lieu ngoai pham vi
                // don vi vi mot ly do nao khac) - cung quy uoc CoQuyenDonVi voi cac module khac.
                var list = _sql.GetList(doiId, tu, den, dvId, tt, kl, mvp)
                    .Where(p => isAdmin || ClaimsHelper.CoQuyenDonVi(p.DonViId))
                    .Select(p => new
                    {
                        p.Id,
                        p.MaHoSo,
                        p.DoiCongTacId,
                        p.TenDoiCongTac,
                        DonViId = p.DonViId?.ToString(),
                        p.TenDonVi,
                        p.TenCongViec,
                        p.DiaDiem,
                        p.ThoiGianBatDau,
                        p.ThoiGianKetThuc,
                        p.KeHoachTomTat,
                        p.LoaiHeThong,
                        p.LoaiHeThongHienThi,
                        p.TrangThai,
                        p.TrangThaiHienThi,
                        p.TrangThaiCss,
                        p.KetLuan,
                        p.KetLuanHienThi,
                        p.KetLuanCss,
                        p.SoNghiemTrong,
                        p.SoNang,
                        p.SoNhe
                    });

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.GetList loi: " + ex);
                return Json(new { success = false, message = "Không tải được danh sách hồ sơ phương án." }, JsonRequestBehavior.AllowGet);
            }
        }

        // ================================================================ Form (muc 5.2)

        // GET: /PhuongAn/Form?id=...  (id rong/0 = tao moi)
        [HttpGet]
        public ActionResult Form(string id)
        {
            var vm = new PhuongAnFormViewModel
            {
                DoiCongTacOptions = BuildDoiCongTacOptions(null, true),
                DonViOptions = BuildDonViOptions(null, true)
            };

            long paId;
            if (long.TryParse(id, out paId) && paId > 0)
            {
                var entity = _sql.GetById(paId);
                if (entity == null) return HttpNotFound();
                // Chong IDOR: khong cho xem/sua ho so cua don vi khac qua doi tham so id.
                if (!ClaimsHelper.CoQuyenDonVi(entity.DonViId))
                    return new HttpStatusCodeResult(403, "Không có quyền xem hồ sơ của đơn vị khác.");

                vm.Model = new PhuongAnViewModel
                {
                    Id = entity.IdStr,
                    MaHoSo = entity.MaHoSo,
                    DoiCongTacId = entity.DoiCongTacId.ToString(),
                    TenCongViec = entity.TenCongViec,
                    DiaDiem = entity.DiaDiem,
                    // "yyyy-MM-ddTHH:mm": dung dinh dang ISO cua <input type="datetime-local">
                    // (xem PhuongAnViewModel.DateFormats), KHONG PHAI dinh dang hien thi
                    // "dd/MM/yyyy HH:mm" dung o cac man hinh danh sach/bao cao khac.
                    ThoiGianBatDau = entity.ThoiGianBatDau.ToString("yyyy-MM-ddTHH:mm"),
                    ThoiGianKetThuc = entity.ThoiGianKetThuc.ToString("yyyy-MM-ddTHH:mm"),
                    LoaiHeThong = entity.LoaiHeThong,
                    CapDoHTTT = entity.CapDoHTTT,
                    KeHoachTomTat = entity.KeHoachTomTat,
                    TruyCapTuXa = entity.TruyCapTuXa,
                    TaiKhoanSuDung = entity.TaiKhoanSuDung,
                    SuDungUSB = entity.SuDungUSB,
                    NhaThauDoiTac = entity.NhaThauDoiTac,
                    SaoLuuTruocKhi = entity.SaoLuuTruocKhi,
                    PhuongAnKhoiPhuc = entity.PhuongAnKhoiPhuc,
                    DauMoiBaoCaoSuCo = entity.DauMoiBaoCaoSuCo,
                    DonViId = entity.DonViId?.ToString(),
                    TrangThai = entity.TrangThai,
                    SoCongVanDonVi = entity.SoCongVanDonVi,
                    NgayCongVanDonVi = entity.NgayCongVanDonVi?.ToString("dd/MM/yyyy"),
                    SoCongVanPheDuyet = entity.SoCongVanPheDuyet,
                    NgayPheDuyet = entity.NgayPheDuyet?.ToString("dd/MM/yyyy"),
                    NguoiKyPheDuyet = entity.NguoiKyPheDuyet,
                    ChucVuKy = entity.ChucVuKy,
                    PhongBanXuLy = entity.PhongBanXuLy,
                    CoGiamSat = entity.CoGiamSat
                };
                vm.CacBuoc = _sql.GetBuoc(paId);
                vm.Files = _sql.GetFiles(paId);
                // Viec 5 CLAUDE.md: dong bo voi sp_PhuongAn_Update/File_Delete - chi cho sua
                // khi Nhap/TraLai (khong chi DaDuyet nhu truoc), de UI khop voi phia server.
                vm.CoTheSua = (entity.TrangThai == TrangThaiPhuongAn.Nhap || entity.TrangThai == TrangThaiPhuongAn.TraLai)
                    && CoVaiTro(RoleQuanLy);
            }
            else
            {
                vm.CoTheSua = CoVaiTro(RoleQuanLy);
            }

            ViewBag.Loi = TempData["Loi"];
            ViewBag.ThongBao = TempData["ThongBao"];
            return View(vm);
        }

        // POST: /PhuongAn/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public ActionResult Save(PhuongAnViewModel model)
        {
            model = model ?? new PhuongAnViewModel();
            string redirectId = model.Id;

            if (!LoaiHeThongPhuongAn.HopLe(model.LoaiHeThong))
                ModelState.AddModelError("LoaiHeThong", "Loại hệ thống tác động không hợp lệ.");

            long doiCongTacId = model.GetDoiCongTacIdAsLong();
            if (doiCongTacId <= 0)
                ModelState.AddModelError("DoiCongTacId", "Vui lòng chọn đội công tác.");

            DateTime batDau, ketThuc;
            bool batDauOk = model.TryParseBatDau(out batDau);
            bool ketThucOk = model.TryParseKetThuc(out ketThuc);
            if (!batDauOk) ModelState.AddModelError("ThoiGianBatDau", "Vui lòng chọn Thời gian bắt đầu hợp lệ.");
            if (!ketThucOk) ModelState.AddModelError("ThoiGianKetThuc", "Vui lòng chọn Thời gian kết thúc hợp lệ.");
            if (batDauOk && ketThucOk && ketThuc <= batDau)
                ModelState.AddModelError("ThoiGianKetThuc", "Thời gian kết thúc phải sau thời gian bắt đầu.");

            DateTime? ngayCongVanDonVi, ngayPheDuyet;
            if (!model.TryParseNgayCongVanDonVi(out ngayCongVanDonVi))
                ModelState.AddModelError("NgayCongVanDonVi", "Ngày công văn đơn vị gửi không hợp lệ (dd/MM/yyyy).");
            if (!model.TryParseNgayPheDuyet(out ngayPheDuyet))
                ModelState.AddModelError("NgayPheDuyet", "Ngày phê duyệt không hợp lệ (dd/MM/yyyy).");

            if (!ModelState.IsValid)
            {
                string loi = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Loi"] = string.IsNullOrEmpty(loi) ? "Dữ liệu không hợp lệ." : loi;
                return RedirectToAction("Form", new { id = redirectId });
            }

            List<PhuongAnBuocItem> buoc;
            try { buoc = model.ParseBuoc(); }
            catch
            {
                TempData["Loi"] = "Dữ liệu các bước kế hoạch thực hiện không hợp lệ.";
                return RedirectToAction("Form", new { id = redirectId });
            }

            try
            {
                long? id = model.GetIdAsLong();
                bool isAdmin = CoVaiTro("Admin");
                // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len khi
                // ghi du lieu"): nguoi dung khong phai Admin LUON bi ep gan ho so vao don
                // vi cua chinh minh, bo qua gia tri DonViId tren form du bi sua tay.
                long? donViId = isAdmin ? model.GetDonViIdAsLong() : ClaimsHelper.DonViId;

                // T2/T3 (ra soat 2026-12-23): nguoi khong phai Admin ma chua gan don vi khong duoc
                // luu ho so (truoc day roi vao nhanh fallback ben duoi, lay don vi cua doi -> ghi
                // duoc ho so vao bat ky don vi nao). Doi cong tac phai THUOC don vi cua ho so.
                if (!isAdmin && !donViId.HasValue)
                {
                    TempData["Loi"] = "Tài khoản của bạn chưa được gán đơn vị, không thể lưu hồ sơ. Vui lòng liên hệ quản trị.";
                    return RedirectToAction("Form", new { id = redirectId });
                }
                var doiDaChon = _sqlDoi.GetById(doiCongTacId);
                if (doiDaChon == null)
                {
                    TempData["Loi"] = "Không tìm thấy đội công tác đã chọn.";
                    return RedirectToAction("Form", new { id = redirectId });
                }
                if (!isAdmin && doiDaChon.DonViId != donViId)
                {
                    TempData["Loi"] = "Đội công tác đã chọn không thuộc đơn vị của bạn.";
                    return RedirectToAction("Form", new { id = redirectId });
                }
                if (isAdmin && donViId.HasValue && doiDaChon.DonViId.HasValue && doiDaChon.DonViId.Value != donViId.Value)
                {
                    TempData["Loi"] = "Đội công tác đã chọn thuộc đơn vị khác với đơn vị của hồ sơ.";
                    return RedirectToAction("Form", new { id = redirectId });
                }

                // Admin bo trong "Don vi" tren form (de sot, khong co gi bat buoc chon) ->
                // ho so bi luu voi DonViId = NULL, ma ClaimsHelper.CoQuyenDonVi coi NULL la
                // "khong gan don vi nao" va cho PHEP MOI nguoi dung da dang nhap xem/sua (xem
                // ghi chu trong ClaimsHelper.cs) - tuc la vo tinh mo ho so cho ca nhung don vi
                // khac. Doi cong tac da gan san 1 don vi co dinh nen dung lam fallback, khong
                // de ho so roi vao trang thai "khong thuoc don vi nao" chi vi Admin quen chon.
                if (!donViId.HasValue)
                {
                    donViId = doiDaChon.DonViId;
                }
                long paId;
                string maHoSo;

                if (!id.HasValue)
                {
                    paId = _sql.Insert(doiCongTacId, model.TenCongViec, model.DiaDiem, batDau, ketThuc, model.LoaiHeThong,
                        model.CapDoHTTT, model.KeHoachTomTat, model.TruyCapTuXa, model.TaiKhoanSuDung, model.SuDungUSB,
                        model.NhaThauDoiTac, model.SaoLuuTruocKhi, model.PhuongAnKhoiPhuc, model.DauMoiBaoCaoSuCo,
                        model.SoCongVanDonVi, ngayCongVanDonVi, model.SoCongVanPheDuyet, ngayPheDuyet,
                        model.NguoiKyPheDuyet, model.ChucVuKy, model.PhongBanXuLy, model.CoGiamSat,
                        donViId, ClaimsHelper.UserId, out maHoSo);
                }
                else
                {
                    paId = id.Value;
                    // Chong IDOR: phai dang sua dung ho so cua don vi minh (kiem tra TRUOC
                    // khi goi SP Update, khong chi dua vao SP tu chan theo trang thai).
                    var existing = _sql.GetById(paId);
                    if (existing == null) return HttpNotFound();
                    if (!ClaimsHelper.CoQuyenDonVi(existing.DonViId))
                        return new HttpStatusCodeResult(403, "Không có quyền sửa hồ sơ của đơn vị khác.");

                    _sql.Update(paId, doiCongTacId, model.TenCongViec, model.DiaDiem, batDau, ketThuc, model.LoaiHeThong,
                        model.CapDoHTTT, model.KeHoachTomTat, model.TruyCapTuXa, model.TaiKhoanSuDung, model.SuDungUSB,
                        model.NhaThauDoiTac, model.SaoLuuTruocKhi, model.PhuongAnKhoiPhuc, model.DauMoiBaoCaoSuCo,
                        model.SoCongVanDonVi, ngayCongVanDonVi, model.SoCongVanPheDuyet, ngayPheDuyet,
                        model.NguoiKyPheDuyet, model.ChucVuKy, model.PhongBanXuLy, model.CoGiamSat, donViId);
                    maHoSo = model.MaHoSo;
                }

                _sql.ReplaceBuoc(paId, buoc);

                int soFileMoi = LuuFileDinhKem(paId);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, id.HasValue ? "SuaPhuongAn" : "ThemPhuongAn", "PhuongAn", paId,
                    "MaHoSo=" + maHoSo + "; SoBuoc=" + buoc.Count + "; SoFileMoi=" + soFileMoi);

                TempData["ThongBao"] = "Lưu hồ sơ phương án " + maHoSo + " thành công.";
                return RedirectToAction("Form", new { id = paId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.Save loi: " + ex);
                TempData["Loi"] = LoiChoNguoiDung(ex);
                return RedirectToAction("Form", new { id = redirectId });
            }
        }

        // POST: /PhuongAn/SubmitChoDanhGia
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public ActionResult SubmitChoDanhGia(string id)
        {
            long paId;
            if (!long.TryParse(id, out paId) || paId <= 0) return HttpNotFound();

            try
            {
                var entity = _sql.GetById(paId);
                if (entity == null) return HttpNotFound();
                if (!ClaimsHelper.CoQuyenDonVi(entity.DonViId))
                    return new HttpStatusCodeResult(403, "Không có quyền nộp hồ sơ của đơn vị khác.");

                if (entity.TrangThai != TrangThaiPhuongAn.Nhap && entity.TrangThai != TrangThaiPhuongAn.TraLai)
                {
                    TempData["Loi"] = "Chỉ nộp để đánh giá được hồ sơ ở trạng thái Nháp hoặc Trả lại.";
                    return RedirectToAction("Form", new { id });
                }

                _sql.SetTrangThai(paId, TrangThaiPhuongAn.ChoDanhGia);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "NopHoSoChoDanhGia", "PhuongAn", paId, "MaHoSo=" + entity.MaHoSo);

                TempData["ThongBao"] = "Đã nộp hồ sơ chờ đánh giá.";
                return RedirectToAction("Form", new { id });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.SubmitChoDanhGia loi: " + ex);
                TempData["Loi"] = LoiChoNguoiDung(ex);
                return RedirectToAction("Form", new { id });
            }
        }

        // POST: /PhuongAn/DeleteFile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public ActionResult DeleteFile(string id, string phuongAnId)
        {
            long fileId, paId;
            if (!long.TryParse(id, out fileId) || fileId <= 0) return HttpNotFound();
            if (!long.TryParse(phuongAnId, out paId) || paId <= 0) return HttpNotFound();

            // Chong IDOR: phai dang xoa file cua ho so thuoc don vi minh.
            var entity = _sql.GetById(paId);
            if (entity == null) return HttpNotFound();
            if (!ClaimsHelper.CoQuyenDonVi(entity.DonViId))
                return new HttpStatusCodeResult(403, "Không có quyền xóa file của hồ sơ đơn vị khác.");

            try
            {
                // sp_PhuongAn_File_Delete tu kiem tra file @id co THUC SU thuoc @paId
                // khong (khong chi dua vao fileId) va chan xoa neu ho so khong con o
                // trang thai Nhap/TraLai (Viec 2 + Viec 5 CLAUDE.md).
                string duongDan = _sql.DeleteFile(fileId, paId);
                if (!string.IsNullOrEmpty(duongDan))
                {
                    try
                    {
                        string full = Server.MapPath(duongDan);
                        if (IOFile.Exists(full)) IOFile.Delete(full);
                    }
                    catch (Exception exFile)
                    {
                        // Khong de loi xoa file vat ly chan luong chinh - da xoa ban ghi DB.
                        Cls_Log.LogWrite("PhuongAnController.DeleteFile - xoa file vat ly loi: " + exFile);
                    }
                }

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "XoaFileDinhKem", "PhuongAn_File", fileId, "DuongDan=" + duongDan);
                TempData["ThongBao"] = "Đã xóa file đính kèm.";
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.DeleteFile loi: " + ex);
                TempData["Loi"] = LoiChoNguoiDung(ex);
            }
            return RedirectToAction("Form", new { id = phuongAnId });
        }

        // GET: /PhuongAn/DownloadFile?id=...&phuongAnId=...
        [HttpGet]
        public ActionResult DownloadFile(string id, string phuongAnId)
        {
            long fileId, paId;
            if (!long.TryParse(id, out fileId) || !long.TryParse(phuongAnId, out paId)) return HttpNotFound();

            try
            {
                // Chong IDOR: phai dang tai file cua ho so thuoc don vi minh.
                var entity = _sql.GetById(paId);
                if (entity == null) return HttpNotFound();
                if (!ClaimsHelper.CoQuyenDonVi(entity.DonViId))
                    return new HttpStatusCodeResult(403, "Không có quyền tải file của hồ sơ đơn vị khác.");

                var file = _sql.GetFiles(paId).FirstOrDefault(f => f.Id == fileId.ToString());
                if (file == null) return HttpNotFound();

                string full = Server.MapPath(file.DuongDan);
                if (!IOFile.Exists(full)) return HttpNotFound();

                return File(full, "application/octet-stream", file.TenFile);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.DownloadFile loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi tải file đính kèm.");
            }
        }

        // GET: /PhuongAn/XemNoiDungFile?id=... — trich xuat text file .docx/.pdf de nguoi
        // danh gia doc truc tiep tren man hinh Checklist (KiemTraPA.Web.Services.DocxTextExtractor,
        // KiemTraPA.Web.Services.PdfTextExtractor). Hop dong JSON day du xem
        // specs\001-pdf-extraction-ocr\contracts\xem-noi-dung-file.md.
        // - .docx: trich bang DocumentFormat.OpenXml (da co tu truoc).
        // - .pdf co lop text (Unicode sach hoac font cu): trich bang UglyToad.PdfPig
        //   (User Story 1 + 2 cua specs\001-pdf-extraction-ocr\).
        // - .pdf KHONG co lop text nao (anh scan that): goi OCR cuc bo qua PdfScanOcrService
        //   (render tung trang ra anh roi goi model deepseek-ocr:3b qua Ollama noi bo, xem
        //   DeepSeekOcrClient.cs) - gioi han toi da 10 trang DAU trong 1 request dong bo nay
        //   (xem PdfScanOcrService.SoTrangToiDaXuLy), cac trang bi coi la "chu rac"/that bai
        //   (vd trang so do/ban ve ky thuat - model OCR khong doc duoc, xem ghi chu trong
        //   DeepSeekOcrClient.cs) deu duoc bao ro cho nguoi dung, KHONG am tham bo qua.
        [HttpGet]
        public async System.Threading.Tasks.Task<JsonResult> XemNoiDungFile(string id)
        {
            if (!long.TryParse(id, out long fileId))
                return Json(new { success = false, message = "Id file không hợp lệ." }, JsonRequestBehavior.AllowGet);

            try
            {
                var file = _sql.GetFileById(fileId);
                if (file == null)
                    return Json(new { success = false, message = "Không tìm thấy file đính kèm." }, JsonRequestBehavior.AllowGet);
                // Chong IDOR: file nay phai thuoc ho so cua don vi minh.
                if (!ClaimsHelper.CoQuyenDonVi(file.DonViId))
                    return Json(new { success = false, message = "Không có quyền xem file của hồ sơ đơn vị khác." }, JsonRequestBehavior.AllowGet);

                bool laDocx = DocxTextExtractor.DuocHoTro(file.TenFile);
                bool laPdf = !laDocx && PdfTextExtractor.DuocHoTro(file.TenFile);

                if (!laDocx && !laPdf)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Chưa hỗ trợ xem nội dung trực tiếp cho loại file này (.doc...). " +
                                   "Vui lòng mở file đính kèm để đọc."
                    }, JsonRequestBehavior.AllowGet);
                }

                string full = Server.MapPath(file.DuongDan);
                if (!IOFile.Exists(full))
                    return Json(new { success = false, message = "Không tìm thấy file vật lý trên server." }, JsonRequestBehavior.AllowGet);

                if (laDocx)
                {
                    string noiDungDocx = DocxTextExtractor.ExtractText(full);
                    if (string.IsNullOrWhiteSpace(noiDungDocx))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Không trích xuất được nội dung (file rỗng hoặc lỗi định dạng, có thể là ảnh scan - chưa hỗ trợ)."
                        }, JsonRequestBehavior.AllowGet);
                    }

                    // Viec 3 CLAUDE.md: trich duoc nhieu ky tu nhung ty le ky tu KHONG thuoc dai
                    // Unicode ASCII/tieng Viet hop le qua cao -> rat co the van ban dung font cu
                    // (TCVN3/VNI) bi doc nham sang bang ma khac, hien thi se ra "chu rac". Bao
                    // rieng truong hop nay thay vi tra ve chu rac cho nguoi dung.
                    if (PdfTextExtractor.CoDauHieuFontCu(noiDungDocx))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Văn bản có thể đang dùng font cũ (TCVN3/VNI...), chưa hỗ trợ hiển thị tự động nội dung này. " +
                                       "Vui lòng mở file đính kèm bằng Word để đọc."
                        }, JsonRequestBehavior.AllowGet);
                    }

                    // Chu rac: tat ca ky tu hop le Unicode nhung noi dung van khong doc
                    // duoc (vd ToUnicode CMap hong trong font nhung) - CoDauHieuFontCu
                    // khong bat duoc truong hop nay, can them kiem tra rieng.
                    if (PdfTextExtractor.CoDauHieuChuRac(noiDungDocx))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Văn bản trích xuất được có thể bị lỗi mã hoá (chữ rác, dù không phải font cũ TCVN3/VNI), chưa hỗ trợ hiển thị tự động nội dung này. " +
                                       "Vui lòng mở file đính kèm bằng Word để đọc."
                        }, JsonRequestBehavior.AllowGet);
                    }

                    return Json(new { success = true, tenFile = file.TenFile, noiDung = noiDungDocx, nguon = "TrichXuatTrucTiep" }, JsonRequestBehavior.AllowGet);
                }

                // laPdf == true tu day xuong.
                bool coLopText;
                try
                {
                    coLopText = PdfTextExtractor.CoLopTextTrucTiep(full);
                }
                catch (Exception exPdf) when (PdfTextExtractor.LaLoiFileMaHoa(exPdf))
                {
                    Cls_Log.LogWrite("PhuongAnController.XemNoiDungFile - file PDF ma hoa [" + full + "]: " + exPdf);
                    return Json(new
                    {
                        success = false,
                        message = "Không mở được file PDF (có thể đã đặt mật khẩu). Vui lòng mở file đính kèm để đọc."
                    }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception exPdf)
                {
                    Cls_Log.LogWrite("PhuongAnController.XemNoiDungFile - loi doc file PDF [" + full + "]: " + exPdf);
                    return Json(new
                    {
                        success = false,
                        message = "Không mở được file PDF (file có thể bị lỗi hoặc đặt mật khẩu). Vui lòng mở file đính kèm để đọc."
                    }, JsonRequestBehavior.AllowGet);
                }

                if (!coLopText)
                {
                    // Nhom (3) - anh scan that, khong co lop text nao. Goi OCR cuc bo (xem
                    // comment dau action) thay vi bao "chua ho tro" nhu truoc.
                    KetQuaOcrFile ketQuaOcr;
                    try
                    {
                        ketQuaOcr = await ChayCoGioiHanAsync(() => PdfScanOcrService.OcrFileAsync(full));
                    }
                    catch (HeThongBanException)
                    {
                        return Json(new { success = false, message = ThongBaoHeThongBan }, JsonRequestBehavior.AllowGet);
                    }
                    catch (Exception exOcr)
                    {
                        Cls_Log.LogWrite("PhuongAnController.XemNoiDungFile - loi OCR file scan [" + full + "]: " + exOcr);
                        return Json(new
                        {
                            success = false,
                            message = "Có lỗi khi nhận dạng OCR (ảnh scan). Vui lòng mở file đính kèm để đọc."
                        }, JsonRequestBehavior.AllowGet);
                    }

                    if (!ketQuaOcr.ThanhCong)
                    {
                        return Json(new { success = false, message = ketQuaOcr.ThongBaoLoi }, JsonRequestBehavior.AllowGet);
                    }

                    string canhBaoOcr = null;
                    if (ketQuaOcr.TrangKhongDocDuoc.Count > 0)
                    {
                        canhBaoOcr = "OCR không đọc được đủ tin cậy " + ketQuaOcr.TrangKhongDocDuoc.Count +
                            " trang (có thể là sơ đồ/bản vẽ kỹ thuật hoặc ảnh mờ): trang " +
                            string.Join(", ", ketQuaOcr.TrangKhongDocDuoc) + " — vui lòng tự xem ảnh gốc các trang này.";
                    }
                    if (ketQuaOcr.BiCatBotViQuaNhieuTrang)
                    {
                        string ghiChuCat = "File có " + ketQuaOcr.SoTrangTongCong + " trang, OCR mới xử lý " +
                            ketQuaOcr.SoTrangDaXuLy + " trang đầu — các trang còn lại chưa được đọc, vui lòng tự xem file gốc.";
                        canhBaoOcr = canhBaoOcr == null ? ghiChuCat : canhBaoOcr + " " + ghiChuCat;
                    }

                    return Json(new
                    {
                        success = true,
                        tenFile = file.TenFile,
                        noiDung = ketQuaOcr.NoiDung,
                        nguon = "OCR",
                        canhBao = canhBaoOcr
                    }, JsonRequestBehavior.AllowGet);
                }

                string noiDungPdf = PdfTextExtractor.ExtractText(full);
                if (string.IsNullOrWhiteSpace(noiDungPdf))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không trích xuất được nội dung (file rỗng hoặc lỗi định dạng)."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Giong nhanh .docx: phat hien dau hieu font cu (TCVN3/VNI) tren lop text da
                // trich tu PDF - bao "chua ho tro" thay vi hien chu rac (User Story 2).
                if (PdfTextExtractor.CoDauHieuFontCu(noiDungPdf))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Văn bản có thể đang dùng font cũ (TCVN3/VNI...), chưa hỗ trợ hiển thị tự động nội dung này. " +
                                   "Vui lòng mở file đính kèm để đọc."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Chu rac: tat ca ky tu hop le Unicode (CoDauHieuFontCu tra false) nhung noi
                // dung van khong doc duoc - phat hien thuc te tren mau GL_PA (CLAUDE.md muc
                // 13), likely do ToUnicode CMap hong trong font nhung cua PDF.
                if (PdfTextExtractor.CoDauHieuChuRac(noiDungPdf))
                {
                    // Du phong bang OCR (nguoi dung xac nhan muon co 2026-12-07): lop text co
                    // nhung khong doc duoc, thu render lai trang thanh anh roi OCR nhu nhanh (3)
                    // (PDF khong co lop text) thay vi tu choi thang. PdfScanOcrService tu loc lai
                    // tung trang bang chinh 2 heuristic nay nen khong can kiem tra lai ket qua.
                    KetQuaOcrFile ketQuaOcrDuPhong = null;
                    try
                    {
                        ketQuaOcrDuPhong = await ChayCoGioiHanAsync(() => PdfScanOcrService.OcrFileAsync(full));
                    }
                    catch (HeThongBanException)
                    {
                        return Json(new { success = false, message = ThongBaoHeThongBan }, JsonRequestBehavior.AllowGet);
                    }
                    catch (Exception exOcrDuPhong)
                    {
                        Cls_Log.LogWrite("PhuongAnController.XemNoiDungFile - loi OCR du phong (chu rac) [" + full + "]: " + exOcrDuPhong);
                    }

                    if (ketQuaOcrDuPhong != null && ketQuaOcrDuPhong.ThanhCong && !string.IsNullOrWhiteSpace(ketQuaOcrDuPhong.NoiDung))
                    {
                        string canhBaoOcrDuPhong = "Lớp text gốc của file bị lỗi mã hoá (chữ rác) nên hệ thống đã thử đọc lại bằng OCR — " +
                            "kết quả OCR có thể sai sót, vui lòng kiểm tra kỹ.";
                        if (ketQuaOcrDuPhong.TrangKhongDocDuoc.Count > 0)
                            canhBaoOcrDuPhong += " OCR không đọc được đủ tin cậy trang: " + string.Join(", ", ketQuaOcrDuPhong.TrangKhongDocDuoc) + ".";
                        if (ketQuaOcrDuPhong.BiCatBotViQuaNhieuTrang)
                            canhBaoOcrDuPhong += " File có " + ketQuaOcrDuPhong.SoTrangTongCong + " trang, OCR mới xử lý " + ketQuaOcrDuPhong.SoTrangDaXuLy + " trang đầu.";

                        return Json(new
                        {
                            success = true,
                            tenFile = file.TenFile,
                            noiDung = ketQuaOcrDuPhong.NoiDung,
                            nguon = "OCR",
                            canhBao = canhBaoOcrDuPhong
                        }, JsonRequestBehavior.AllowGet);
                    }

                    return Json(new
                    {
                        success = false,
                        message = "Văn bản trích xuất được có thể bị lỗi mã hoá (chữ rác, dù không phải font cũ TCVN3/VNI), đã thử đọc lại bằng OCR nhưng cũng không đủ tin cậy. " +
                                   "Vui lòng mở file đính kèm để đọc."
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new { success = true, tenFile = file.TenFile, noiDung = noiDungPdf, nguon = "TrichXuatTrucTiep" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.XemNoiDungFile loi: " + ex);
                return Json(new { success = false, message = "Có lỗi xảy ra khi đọc nội dung file." }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /PhuongAn/TrichXuatGoiY - nguoi dung chon file .docx o man Tao ho so (khi
        // PhuongAnId CHUA TON TAI), tra ve goi y Ten cong viec/Dia diem/Ngay lap/Nha thau
        // (Don vi thi cong) de dien san. Chi goi y - nguoi dung PHAI tu kiem tra lai va tu
        // nhap het cac truong con lai (gio bat dau/ket thuc, cac buoc ke hoach, thong tin
        // ANM) - xem ly do trong comment cua Services\PhuongAnGoiYExtractor.cs.
        // Loi nghiep vu (5): truoc day chi co [Authorize] o muc class (moi vai tro, ke ca
        // LanhDaoDuyet, deu goi duoc OCR) - nay rang buoc giong PhanTichAiGoiY (RoleQuanLy).
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        public async System.Threading.Tasks.Task<JsonResult> TrichXuatGoiY(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
                return Json(new { success = false, message = "Chưa chọn file." });

            bool laDocx = DocxTextExtractor.DuocHoTro(file.FileName);
            bool laPdf = !laDocx && PdfTextExtractor.DuocHoTro(file.FileName);

            if (!laDocx && !laPdf)
            {
                return Json(new
                {
                    success = false,
                    message = "Chỉ hỗ trợ gợi ý tự động cho file .docx/.pdf (chưa hỗ trợ .doc/scan). " +
                               "Bạn vẫn có thể đính kèm file này và tự nhập thông tin."
                });
            }

            try
            {
                string toanVan;

                if (laDocx)
                {
                    toanVan = DocxTextExtractor.ExtractTextFromStream(file.InputStream);
                }
                else
                {
                    // laPdf == true. Cung 3 nhanh nhu XemNoiDungFile (ma hoa / anh scan / font
                    // cu) - giu dung van phong thong bao da dung o do de nguoi dung khong thay
                    // 2 cau khac nhau cho cung 1 tinh trang.
                    bool coLopText;
                    try
                    {
                        toanVan = PdfTextExtractor.ExtractTextFromStream(file.InputStream, out coLopText);
                    }
                    catch (Exception exPdf) when (PdfTextExtractor.LaLoiFileMaHoa(exPdf))
                    {
                        Cls_Log.LogWrite("PhuongAnController.TrichXuatGoiY - file PDF ma hoa: " + exPdf);
                        return Json(new { success = false, message = "Không mở được file PDF (có thể đã đặt mật khẩu). Vui lòng tự nhập thông tin." });
                    }
                    catch (Exception exPdf)
                    {
                        Cls_Log.LogWrite("PhuongAnController.TrichXuatGoiY - loi doc file PDF: " + exPdf);
                        return Json(new { success = false, message = "Không mở được file PDF (file có thể bị lỗi hoặc đặt mật khẩu). Vui lòng tự nhập thông tin." });
                    }

                    if (!coLopText)
                    {
                        // Nhom (3) - anh scan that. ExtractTextFromStream da doc het stream de
                        // kiem tra lop text (tra ve coLopText=false) - phai dua stream ve dau
                        // truoc khi doc lai de render anh (PdfPageImageRenderer.Mo lai tu dau).
                        KetQuaOcrFile ketQuaOcr;
                        try
                        {
                            file.InputStream.Seek(0, SeekOrigin.Begin);
                            ketQuaOcr = await ChayCoGioiHanAsync(() => PdfScanOcrService.OcrFileAsync(file.InputStream));
                        }
                        catch (HeThongBanException)
                        {
                            return Json(new { success = false, message = ThongBaoHeThongBan });
                        }
                        catch (Exception exOcr)
                        {
                            Cls_Log.LogWrite("PhuongAnController.TrichXuatGoiY - loi OCR file scan: " + exOcr);
                            return Json(new { success = false, message = "Có lỗi khi nhận dạng OCR (ảnh scan). Vui lòng tự nhập thông tin." });
                        }

                        if (!ketQuaOcr.ThanhCong)
                        {
                            return Json(new { success = false, message = ketQuaOcr.ThongBaoLoi + " Vui lòng tự nhập thông tin." });
                        }

                        toanVan = ketQuaOcr.NoiDung;
                    }
                }

                if (string.IsNullOrWhiteSpace(toanVan))
                    return Json(new { success = false, message = "Không trích xuất được nội dung (file rỗng hoặc lỗi định dạng)." });

                // Dung chung cho ca .docx/.pdf (Viec 3 CLAUDE.md) - van ban dung font cu
                // (TCVN3/VNI) se ra chu rac, PhuongAnGoiYExtractor se doan sai theo chu rac do
                // nen phai chan tu day, giong XemNoiDungFile.
                if (PdfTextExtractor.CoDauHieuFontCu(toanVan))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Văn bản có thể đang dùng font cũ (TCVN3/VNI...), chưa hỗ trợ gợi ý tự động cho nội dung này. " +
                                   "Vui lòng tự nhập thông tin."
                    });
                }

                // Chu rac: tat ca ky tu hop le Unicode nhung noi dung van khong doc duoc
                // (vd ToUnicode CMap hong trong font nhung cua PDF) - day chinh la truong
                // hop thuc te file "GL_PA Ung cuu xu ly su co ATTT.pdf" (xem comment o
                // PhanTichAiGoiY phia duoi): CoDauHieuFontCu khong bat duoc vi khong co ky
                // tu la nao, nhung noi dung trich ra khong co nghia. Chan o day de ca
                // TrichXuatGoiY (goi y don gian) va PhanTichAiGoiY (AI, nhan toanVan tu
                // ket qua cua buoc nay) deu khong nhan/phan tich nham van ban rac.
                if (PdfTextExtractor.CoDauHieuChuRac(toanVan))
                {
                    // Du phong bang OCR cho rieng PDF (nguoi dung xac nhan muon co 2026-12-07,
                    // sau khi phat hien file "GL_PA Ung cuu xu ly su co ATTT.pdf"): lop text co
                    // nhung khong doc duoc, thu render lai trang thanh anh roi OCR nhu nhanh (3),
                    // giong XemNoiDungFile. Khong ap dung cho .docx - khong co "anh trang" de OCR,
                    // chu rac o .docx la loi file thuc su, OCR khong giup duoc gi.
                    if (laPdf)
                    {
                        KetQuaOcrFile ketQuaOcrDuPhong = null;
                        try
                        {
                            file.InputStream.Seek(0, SeekOrigin.Begin);
                            ketQuaOcrDuPhong = await ChayCoGioiHanAsync(() => PdfScanOcrService.OcrFileAsync(file.InputStream));
                        }
                        catch (HeThongBanException)
                        {
                            return Json(new { success = false, message = ThongBaoHeThongBan });
                        }
                        catch (Exception exOcrDuPhong)
                        {
                            Cls_Log.LogWrite("PhuongAnController.TrichXuatGoiY - loi OCR du phong (chu rac): " + exOcrDuPhong);
                        }

                        if (ketQuaOcrDuPhong != null && ketQuaOcrDuPhong.ThanhCong && !string.IsNullOrWhiteSpace(ketQuaOcrDuPhong.NoiDung))
                        {
                            string canhBaoOcrDuPhong = "Lớp text gốc của file bị lỗi mã hoá (chữ rác) nên hệ thống đã thử đọc lại bằng OCR — " +
                                "kết quả OCR có thể sai sót, vui lòng kiểm tra kỹ.";
                            if (ketQuaOcrDuPhong.TrangKhongDocDuoc.Count > 0)
                                canhBaoOcrDuPhong += " OCR không đọc được đủ tin cậy trang: " + string.Join(", ", ketQuaOcrDuPhong.TrangKhongDocDuoc) + ".";
                            if (ketQuaOcrDuPhong.BiCatBotViQuaNhieuTrang)
                                canhBaoOcrDuPhong += " File có " + ketQuaOcrDuPhong.SoTrangTongCong + " trang, OCR mới xử lý " + ketQuaOcrDuPhong.SoTrangDaXuLy + " trang đầu.";

                            var goiYOcr = PhuongAnGoiYExtractor.TrichXuat(ketQuaOcrDuPhong.NoiDung);
                            return Json(new
                            {
                                success = true,
                                tenCongViec = goiYOcr.TenCongViec,
                                diaDiem = goiYOcr.DiaDiem,
                                ngayLapGoiY = goiYOcr.NgayLapGoiY,
                                nhaThauDoiTac = goiYOcr.NhaThauDoiTac,
                                toanVan = goiYOcr.ToanVanNoiDung,
                                nguon = "OCR",
                                canhBao = canhBaoOcrDuPhong
                            });
                        }
                    }

                    return Json(new
                    {
                        success = false,
                        message = "Văn bản trích xuất được có thể bị lỗi mã hoá (chữ rác, dù không phải font cũ TCVN3/VNI)" +
                                   (laPdf ? ", đã thử đọc lại bằng OCR nhưng cũng không đủ tin cậy." : ", chưa hỗ trợ gợi ý tự động cho nội dung này.") +
                                   " Vui lòng tự nhập thông tin."
                    });
                }

                var goiY = PhuongAnGoiYExtractor.TrichXuat(toanVan);

                return Json(new
                {
                    success = true,
                    tenCongViec = goiY.TenCongViec,
                    diaDiem = goiY.DiaDiem,
                    ngayLapGoiY = goiY.NgayLapGoiY,
                    nhaThauDoiTac = goiY.NhaThauDoiTac,
                    toanVan = goiY.ToanVanNoiDung,
                    nguon = "TrichXuatTrucTiep"
                });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("PhuongAnController.TrichXuatGoiY loi: " + ex);
                return Json(new { success = false, message = "Có lỗi xảy ra khi đọc file." });
            }
        }

        // POST: /PhuongAn/PhanTichAiGoiY - nang cao hon TrichXuatGoiY: dung AI cuc bo
        // (may chu noi bo PTC1, KHONG phai cloud cong cong) de goi y them cac truong kho
        // (truy cap tu xa/USB/sao luu/nha thau), MOI truong deu kem bang chung trich dan
        // va chi la GOI Y - khong tu dong dien, nguoi dung tu bam "Ap dung" tung muc o
        // client. Nhan lai toan van da trich xuat tu lan goi TrichXuatGoiY truoc do (client
        // gui len), KHONG doc lai file de tranh upload 2 lan.
        // Viec 4 CLAUDE.md: action nay goi AI (Ollama) - truoc day thieu [Authorize(Roles=...)]
        // rieng (chi co [Authorize] khong rang buoc vai tro o muc class) va chi ghi log khi
        // THANH CONG. Them rang buoc vai tro giong cac action nhay cam khac trong controller
        // nay (RoleQuanLy) va ghi log NGAY KHI CO YEU CAU GOI AI (ai, luc nao), khong chi khi
        // thanh cong - PhuongAnId = null vi buoc nay chay TRUOC khi ho so duoc tao (xem comment
        // o dau action TrichXuatGoiY).
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleQuanLy)]
        // ValidateInput(false): "toanVan" la van ban trich xuat tho tu file PDF/docx cua chinh
        // nguoi dung dang dang nhap (khong phai noi dung nguoi khac nhap), KHONG duoc luu lai
        // vao DB/hien thi lai thanh HTML o day - chi dua qua Ollama roi tra ve cac truong da
        // phan tich. Can tat request validation vi PDF scan/font loi co the trich ra van ban
        // rac chua ky tu nhu '<' (phat hien thuc te 2026-12-07 voi file "GL_PA Ung cuu xu ly
        // su co ATTT.pdf" - van ban trich ra lan tap ky tu OCR/font khong chuan, khong phai
        // font cu TCVN3/VNI kinh dien nen khong bi CoDauHieuFontCu chan truoc), lam ASP.NET
        // nem HttpRequestValidationException ("A potentially dangerous Request.Form value...")
        // truoc khi vao duoc action - nguoi dung thay trang loi trang thay vi thong bao JSON
        // than thien nhu cac nhanh loi khac trong controller nay.
        [ValidateInput(false)]
        public async System.Threading.Tasks.Task<JsonResult> PhanTichAiGoiY(string toanVan)
        {
            if (string.IsNullOrWhiteSpace(toanVan))
                return Json(new { success = false, message = "Chưa có nội dung để phân tích (hãy chọn file ở mục Nhập nhanh trước)." });

            // Chan truoc khi goi AI (khong chi dua vao TrichXuatGoiY da chan tu truoc -
            // client co the gui toanVan cu/da luu tu truoc khi co kiem tra nay, hoac goi
            // action nay truc tiep). Day chinh la truong hop thuc te phat hien 2026-12-07:
            // file "GL_PA Ung cuu xu ly su co ATTT.pdf" trich ra toan ky tu hop le Unicode
            // (khong bi CoDauHieuFontCu chan) nhung noi dung vo nghia - neu khong chan o day
            // AI se "phan tich" tren chu rac va tra ve ket qua nghe hop ly nhung sai hoan
            // toan, nguy hiem hon la tra ve KhongRo (xem CLAUDE.md muc 16: khong du tin tuong
            // ket qua AI tren du lieu khong doc duoc).
            if (PdfTextExtractor.CoDauHieuFontCu(toanVan) || PdfTextExtractor.CoDauHieuChuRac(toanVan))
            {
                return Json(new
                {
                    success = false,
                    message = "Văn bản trích xuất có thể bị lỗi mã hoá hoặc chữ rác, không đủ tin cậy để AI phân tích. " +
                               "Vui lòng tự nhập thông tin."
                });
            }

            Cls_Log.WriteAudit(ClaimsHelper.UserId, "GoiAiPhanTichPhuongAn", "PhuongAn", null,
                "Do dai noi dung gui AI=" + toanVan.Length + " ky tu");

            KetQuaGoiYAi ketQua;
            try
            {
                ketQua = await ChayCoGioiHanAsync(() => OllamaAnmExtractor.PhanTichAsync(toanVan));
            }
            catch (HeThongBanException)
            {
                return Json(new { success = false, message = ThongBaoHeThongBan });
            }

            if (!ketQua.ThanhCong)
                return Json(new { success = false, message = ketQua.ThongBaoLoi });

            Cls_Log.WriteAudit(ClaimsHelper.UserId, "PhanTichAiGoiYPhuongAn", "PhuongAn", null, "LoaiHeThong=" + ketQua.LoaiHeThong);

            return Json(new
            {
                success = true,
                loaiHeThong = ketQua.LoaiHeThong,
                loaiHeThongBangChung = ketQua.LoaiHeThongBangChung,
                truyCapTuXa = ketQua.TruyCapTuXa,
                suDungUSB = ketQua.SuDungUSB,
                saoLuuTruocKhi = ketQua.SaoLuuTruocKhi,
                coNhaThauDoiTac = ketQua.CoNhaThauDoiTac,
                nhaThauDoiTacMoTa = ketQua.NhaThauDoiTacMoTa,
                doDaiVanBanGoc = ketQua.DoDaiVanBanGoc,
                soKyTuDaCat = ketQua.SoKyTuDaCat
            });
        }

        // ================================================================ helpers

        private bool CoVaiTro(string csvRoles)
        {
            var roles = csvRoles.Split(',').Select(r => r.Trim());
            var vaiTro = ClaimsHelper.VaiTro;
            return roles.Any(r => User.IsInRole(r) || string.Equals(vaiTro, r, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Luu cac file dinh kem gui len (Request.Files) vao ~/App_Data/Uploads/{PhuongAnId}/. Tra ve so file da luu.</summary>
        private int LuuFileDinhKem(long phuongAnId)
        {
            if (Request.Files == null || Request.Files.Count == 0) return 0;

            string folder = Server.MapPath("~/App_Data/Uploads/" + phuongAnId);
            int soLuong = 0;

            for (int i = 0; i < Request.Files.Count; i++)
            {
                var f = Request.Files[i];
                if (f == null || f.ContentLength <= 0 || string.IsNullOrEmpty(f.FileName)) continue;

                string ext = Path.GetExtension(f.FileName);
                if (!AllowExt.Contains(ext.ToLowerInvariant()))
                    throw new InvalidOperationException("Chỉ cho phép đính kèm file .pdf, .doc, .docx, .xlsx (file '" + f.FileName + "' không hợp lệ).");

                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string safeFileName = Guid.NewGuid().ToString("N") + ext;
                string fullPath = Path.Combine(folder, safeFileName);
                f.SaveAs(fullPath);

                string duongDanLuu = "~/App_Data/Uploads/" + phuongAnId + "/" + safeFileName;
                _sql.InsertFile(phuongAnId, Path.GetFileName(f.FileName), duongDanLuu, ext.Trim('.').ToUpperInvariant());
                soLuong++;
            }
            return soLuong;
        }

        private List<SelectListItem> BuildDoiCongTacOptions(string selectedId, bool khongCoTatCa = false)
        {
            var list = new List<SelectListItem>();
            if (!khongCoTatCa) list.Add(new SelectListItem { Text = "-- Tất cả đội công tác --", Value = "" });
            // T2: nguoi khong phai Admin chi thay doi cong tac thuoc don vi minh (truoc day thay ca
            // ten doi cua moi don vi tren dropdown).
            bool laAdmin = CoVaiTro("Admin");
            foreach (var d in _sqlDoi.GetList(true).Where(x => laAdmin || ClaimsHelper.CoQuyenDonVi(x.DonViId)))
            {
                list.Add(new SelectListItem { Text = d.Ten, Value = d.IdStr, Selected = d.IdStr == selectedId });
            }
            return list;
        }

        private static List<SelectListItem> BuildDonViOptions(string selectedId, bool khongCoTatCa = false)
        {
            var list = new List<SelectListItem>();
            if (!khongCoTatCa) list.Add(new SelectListItem { Text = "-- Tất cả đơn vị --", Value = "" });
            foreach (var item in Cls_DanhMuc.GetDonViList(false))
            {
                item.Selected = item.Value == selectedId;
                list.Add(item);
            }
            return list;
        }

        private static List<SelectListItem> BuildTrangThaiOptions(string selected)
        {
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tất cả trạng thái --", Value = "" } };
            foreach (var t in TrangThaiPhuongAn.TatCa)
                list.Add(new SelectListItem { Text = TrangThaiPhuongAn.TenHienThi(t), Value = t, Selected = t == selected });
            return list;
        }

        private static List<SelectListItem> BuildKetLuanOptions(string selected)
        {
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tất cả kết luận --", Value = "" } };
            foreach (var k in KetLuanDanhGia.TatCa)
                list.Add(new SelectListItem { Text = KetLuanDanhGia.TenHienThi(k), Value = k, Selected = k == selected });
            return list;
        }

        private static List<SelectListItem> BuildMucViPhamOptions(string selected)
        {
            var muc = new[] { MucDoViPham.NghiemTrong, MucDoViPham.Nang, MucDoViPham.Nhe };
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tất cả mức vi phạm --", Value = "" } };
            foreach (var m in muc)
                list.Add(new SelectListItem { Text = MucDoViPham.TenHienThi(m), Value = m, Selected = m == selected });
            return list;
        }

        private static long? ParseNullableLong(string s)
        {
            return long.TryParse(s, out long v) && v > 0 ? v : (long?)null;
        }

        private static DateTime? TryParseDateOnly(string s)
        {
            DateTime d;
            return DateTime.TryParseExact((s ?? "").Trim(), DateOnlyFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
        }

        /// <summary>Thong bao an toan cho client: chi lo message cua THROW 5xxxx trong SP.</summary>
        private static string LoiChoNguoiDung(Exception ex)
        {
            var sqlEx = ex as SqlException ?? ex.InnerException as SqlException;
            if (sqlEx != null && sqlEx.Number >= 50000) return sqlEx.Message;
            if (ex is InvalidOperationException) return ex.Message;
            return "Có lỗi xảy ra, vui lòng thử lại hoặc liên hệ quản trị.";
        }

    }
}
