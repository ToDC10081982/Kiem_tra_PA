using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;
using KiemTraPA.Web.Services;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Bao cao thong ke theo don vi / doi cong tac / nhom-muc vi pham. Du lieu dua
    /// tren "danh gia hien hanh" (LanDanhGia lon nhat) cua tung PhuongAn - xem ghi
    /// chu trong database\17_sp_baocao.sql.
    /// </summary>
    [Authorize]
    public class BaoCaoController : Controller
    {
        private const string DateFormat = "dd/MM/yyyy";

        // GET: BaoCao/Index
        public ActionResult Index(string tuNgay, string denNgay, string donViId, string doiCongTacId, string mucDo, string nhom)
        {
            DateTime tu, den;
            ResolveDateRange(tuNgay, denNgay, out tu, out den);
            // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len"): nguoi
            // dung khong phai Admin LUON bi ep xem bao cao cua don vi minh.
            bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
            long? donVi = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;
            long? doiCongTac = ParseNullableLong(doiCongTacId);

            var model = new BaoCaoIndexViewModel
            {
                Filter = new BaoCaoFilterModel
                {
                    TuNgay = tu.ToString(DateFormat, CultureInfo.InvariantCulture),
                    DenNgay = den.ToString(DateFormat, CultureInfo.InvariantCulture),
                    DonViId = donVi.HasValue ? donVi.Value.ToString(CultureInfo.InvariantCulture) : "",
                    DoiCongTacId = doiCongTac.HasValue ? doiCongTac.Value.ToString(CultureInfo.InvariantCulture) : "",
                    MucDo = mucDo ?? "",
                    Nhom = nhom ?? ""
                },
                MucDoOptions = MucDoOptions(mucDo),
                NhomOptions = NhomOptions(nhom)
            };

            // T2 (ra soat 2026-12-23): khong phai Admin + chua gan don vi -> donVi = NULL = "tat ca
            // don vi" o SP -> truoc day lo bao cao toan he thong. Nay tra rong.
            if (ClaimsHelper.KhongCoPhamViDonVi)
            {
                ViewBag.LoiTaiDuLieu = "Tài khoản của bạn chưa được gán đơn vị nên không xem được báo cáo. Vui lòng liên hệ quản trị.";
                return View(model);
            }

            try
            {
                model.DonViOptions = BuildDonViOptions(donVi);
                var dsDoi = Cls_sqlBaoCao.GetDoiCongTacList(donVi);
                model.DoiCongTacOptions = MapDoiCongTacOptions(dsDoi, doiCongTac);
                // Doi cong tac chon tren bo loc phai thuoc pham vi don vi dang xem (chong IDOR).
                if (doiCongTac.HasValue && !DoiThuocDanhSach(dsDoi, doiCongTac.Value)) doiCongTac = null;

                // T2: loc theo @DonViId (Id) ngay tai SP (23_fix_baocao_donvi.sql) thay vi loc theo
                // TEN don vi o tang ung dung (2 don vi trung ten / doi ten la lech). Van giu loc bu
                // theo Id o tang ung dung lam lop phong thu kep khi khong phai Admin.
                var thongKeDonVi = MapThongKeDonVi(Cls_sqlBaoCao.GetThongKeTheoDonVi(tu, den, donVi));
                var dtChiTiet = Cls_sqlBaoCao.GetChiTietViPham(tu, den, mucDo, nhom, donVi, doiCongTac);
                if (!isAdmin) dtChiTiet = CloneLocTheoDonViId(dtChiTiet, donVi);
                model.ThongKeTheoDonVi = isAdmin ? thongKeDonVi : LocTheoDonViId(thongKeDonVi, x => x.DonViId, donVi);
                model.ThongKeTheoDoiCongTac = MapThongKeDoiCongTac(Cls_sqlBaoCao.GetThongKeTheoDoiCongTac(tu, den, donVi));
                model.ChiTietViPham = MapChiTietViPham(dtChiTiet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("BaoCaoController.Index loi: " + ex);
                ViewBag.LoiTaiDuLieu = "Khong tai duoc mot phan du lieu bao cao. Vui long thu lai hoac lien he quan tri.";
            }

            return View(model);
        }

        /// <summary>
        /// Xuat Excel bang chi tiet vi pham (sp_BaoCao_ChiTietViPham) theo dung bo
        /// loc dang xem tren man hinh. Form goi action nay la POST + AntiForgeryToken
        /// (quy uoc chung: moi POST phai co token, ke ca action tai file).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XuatExcel(string tuNgay, string denNgay, string donViId, string doiCongTacId, string mucDo, string nhom)
        {
            DateTime tu, den;
            ResolveDateRange(tuNgay, denNgay, out tu, out den);
            // Chong IDOR: nguoi dung khong phai Admin chi xuat duoc du lieu don vi minh,
            // du co sua tham so donViId tren request xuat Excel.
            bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
            long? donVi = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;
            long? doiCongTac = ParseNullableLong(doiCongTacId);

            if (ClaimsHelper.KhongCoPhamViDonVi)
                return Content("Tài khoản của bạn chưa được gán đơn vị nên không xuất được báo cáo.");

            try
            {
                if (doiCongTac.HasValue && !DoiThuocDanhSach(Cls_sqlBaoCao.GetDoiCongTacList(donVi), doiCongTac.Value)) doiCongTac = null;

                DataTable dt = Cls_sqlBaoCao.GetChiTietViPham(tu, den, mucDo, nhom, donVi, doiCongTac);
                if (!isAdmin) dt = CloneLocTheoDonViId(dt, donVi);
                // Bo 2 cot Id ky thuat truoc khi xuat Excel.
                if (dt.Columns.Contains("DonViId")) dt.Columns.Remove("DonViId");
                if (dt.Columns.Contains("DoiCongTacId")) dt.Columns.Remove("DoiCongTacId");

                // Doi ten cot sang tieng Viet co dau truoc khi xuat, de file Excel de doc.
                DataTable dtXuat = ChuyenDoiTenCotXuatExcel(dt);

                var stream = ClsExcel.ExportDataTable(dtXuat, "ChiTietViPham", "BAO CAO CHI TIET VI PHAM ANM/ATTT");

                Cls_Log.WriteAudit(
                    ClaimsHelper.UserId,
                    "XuatBaoCaoChiTietViPham",
                    "BaoCao",
                    null,
                    "Tu " + tu.ToString(DateFormat) + " den " + den.ToString(DateFormat) +
                        " DonViId=" + (donVi.HasValue ? donVi.Value.ToString(CultureInfo.InvariantCulture) : "(tat ca)") +
                        " MucDo=" + (mucDo ?? "(tat ca)") + " Nhom=" + (nhom ?? "(tat ca)") +
                        " SoDong=" + dt.Rows.Count);

                // File() voi tham so thu 3 (fileDownloadName) tu dong set header
                // Content-Disposition: attachment; filename=... - khong can tu tay them header.
                string tenFile = "BaoCao_ChiTietViPham_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("BaoCaoController.XuatExcel loi: " + ex);
                // Loi file download: tra Content thay vi JSON, KHONG dua ex.Message/stack trace
                // cho nguoi dung (co the lo ten SP/cau truc CSDL) - chi tiet da ghi log.
                return Content("Lỗi khi xuất Excel. Vui lòng thử lại hoặc liên hệ quản trị.");
            }
        }

        // ===================== Mapping DataTable -> ViewModel =====================

        /// <summary>Dung lai Cls_DanhMuc.GetDonViList() (danh muc chung toan he thong) thay vi tu truy van rieng.</summary>
        private static List<SelectListItem> BuildDonViOptions(long? selectedId)
        {
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tat ca don vi --", Value = "" } };
            foreach (var item in Cls_DanhMuc.GetDonViList())
            {
                item.Selected = selectedId.HasValue && item.Value == selectedId.Value.ToString(CultureInfo.InvariantCulture);
                list.Add(item);
            }
            return list;
        }

        private static List<SelectListItem> MapDoiCongTacOptions(DataTable dt, long? selectedId)
        {
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tat ca doi cong tac --", Value = "" } };
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                string id = Convert.ToString(r["Id"]);
                list.Add(new SelectListItem
                {
                    Text = Convert.ToString(r["Ten"]),
                    Value = id,
                    Selected = selectedId.HasValue && id == selectedId.Value.ToString(CultureInfo.InvariantCulture)
                });
            }
            return list;
        }

        private static List<SelectListItem> MucDoOptions(string selected)
        {
            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tat ca muc --", Value = "" } };
            foreach (var m in MucDoViPham.TatCa)
            {
                list.Add(new SelectListItem { Text = MucDoViPham.TenHienThi(m), Value = m, Selected = selected == m });
            }
            return list;
        }

        private static List<SelectListItem> NhomOptions(string selected)
        {
            // Nhom A..K theo CLAUDE.md muc 8 (tru cung voi du lieu thuc te trong bang TieuChi).
            var nhoms = new[]
            {
                new { Ma = "A", Ten = "A. Ket noi mang va OT" },
                new { Ma = "B", Ten = "B. Thiet bi, USB, may tinh" },
                new { Ma = "C", Ten = "C. Tai khoan va truy cap" },
                new { Ma = "D", Ten = "D. Nha thau, doi tac" },
                new { Ma = "E", Ten = "E. Ma doc, file, firmware" },
                new { Ma = "F", Ten = "F. Bao tri, thay doi" },
                new { Ma = "G", Ten = "G. Du lieu" },
                new { Ma = "H", Ten = "H. Sao luu va khoi phuc" },
                new { Ma = "I", Ten = "I. Giam sat va nhat ky" },
                new { Ma = "J", Ten = "J. Ung pho su co" },
                new { Ma = "K", Ten = "K. Nhan su" }
            };

            var list = new List<SelectListItem> { new SelectListItem { Text = "-- Tat ca nhom --", Value = "" } };
            foreach (var n in nhoms)
            {
                list.Add(new SelectListItem { Text = n.Ten, Value = n.Ma, Selected = selected == n.Ma });
            }
            return list;
        }

        private static List<ThongKeDonViRowModel> MapThongKeDonVi(DataTable dt)
        {
            var list = new List<ThongKeDonViRowModel>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ThongKeDonViRowModel
                {
                    DonViId = Convert.ToString(r["DonViId"]),
                    TenDonVi = Convert.ToString(r["TenDonVi"]),
                    TongHoSo = ToInt(r["TongHoSo"]),
                    SoDat = ToInt(r["SoDat"]),
                    SoDatCoDieuKien = ToInt(r["SoDatCoDieuKien"]),
                    SoKhongDat = ToInt(r["SoKhongDat"]),
                    SoNghiemTrong = ToInt(r["SoNghiemTrong"]),
                    SoNang = ToInt(r["SoNang"]),
                    SoNhe = ToInt(r["SoNhe"])
                });
            }
            return list;
        }

        private static List<ThongKeDoiCongTacRowModel> MapThongKeDoiCongTac(DataTable dt)
        {
            var list = new List<ThongKeDoiCongTacRowModel>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ThongKeDoiCongTacRowModel
                {
                    DoiCongTacId = Convert.ToString(r["DoiCongTacId"]),
                    TenDoiCongTac = Convert.ToString(r["TenDoiCongTac"]),
                    LoaiDoi = Convert.ToString(r["LoaiDoi"]),
                    TenDonVi = r["TenDonVi"] == DBNull.Value ? "" : Convert.ToString(r["TenDonVi"]),
                    TongHoSo = ToInt(r["TongHoSo"]),
                    SoDat = ToInt(r["SoDat"]),
                    SoDatCoDieuKien = ToInt(r["SoDatCoDieuKien"]),
                    SoKhongDat = ToInt(r["SoKhongDat"]),
                    SoNghiemTrong = ToInt(r["SoNghiemTrong"]),
                    SoNang = ToInt(r["SoNang"]),
                    SoNhe = ToInt(r["SoNhe"])
                });
            }
            return list;
        }

        private static List<ChiTietViPhamRowModel> MapChiTietViPham(DataTable dt)
        {
            var list = new List<ChiTietViPhamRowModel>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                string mucDo = r["MucDo"] == DBNull.Value ? "" : Convert.ToString(r["MucDo"]);
                string ketLuan = r["KetLuanHoSo"] == DBNull.Value ? "" : Convert.ToString(r["KetLuanHoSo"]);
                list.Add(new ChiTietViPhamRowModel
                {
                    MaHoSo = Convert.ToString(r["MaHoSo"]),
                    TenCongViec = Convert.ToString(r["TenCongViec"]),
                    TenDoiCongTac = Convert.ToString(r["TenDoiCongTac"]),
                    TenDonVi = r["TenDonVi"] == DBNull.Value ? "" : Convert.ToString(r["TenDonVi"]),
                    ThoiGianBatDau = Convert.ToDateTime(r["ThoiGianBatDau"]).ToString("dd/MM/yyyy HH:mm"),
                    MaTieuChi = Convert.ToString(r["MaTieuChi"]),
                    Nhom = Convert.ToString(r["Nhom"]),
                    TenNhom = r["TenNhom"] == DBNull.Value ? "" : Convert.ToString(r["TenNhom"]),
                    NoiDungTieuChi = Convert.ToString(r["NoiDungTieuChi"]),
                    DieuKhoanCanCu = r["DieuKhoanCanCu"] == DBNull.Value ? "" : Convert.ToString(r["DieuKhoanCanCu"]),
                    MucDo = mucDo,
                    MucDoHienThi = MucDoViPham.TenHienThi(mucDo),
                    BangChung = r["BangChung"] == DBNull.Value ? "" : Convert.ToString(r["BangChung"]),
                    KhuyenNghi = r["KhuyenNghi"] == DBNull.Value ? "" : Convert.ToString(r["KhuyenNghi"]),
                    NgayDanhGia = Convert.ToDateTime(r["NgayDanhGia"]).ToString("dd/MM/yyyy"),
                    KetLuanHoSo = ketLuan,
                    KetLuanHoSoHienThi = KetLuanDanhGia.TenHienThi(ketLuan)
                });
            }
            return list;
        }

        /// <summary>Dat lai ten cot bang DataTable tieng Viet co dau truoc khi dua vao ClsExcel.</summary>
        private static DataTable ChuyenDoiTenCotXuatExcel(DataTable dt)
        {
            var dtXuat = dt.Copy();
            var tenCot = new Dictionary<string, string>
            {
                { "MaHoSo", "Mã hồ sơ" },
                { "TenCongViec", "Tên công việc" },
                { "TenDoiCongTac", "Đội công tác" },
                { "TenDonVi", "Đơn vị" },
                { "ThoiGianBatDau", "Thời gian thực hiện" },
                { "MaTieuChi", "Mã tiêu chí" },
                { "Nhom", "Nhóm" },
                { "TenNhom", "Tên nhóm" },
                { "NoiDungTieuChi", "Nội dung tiêu chí" },
                { "DieuKhoanCanCu", "Điều khoản căn cứ" },
                { "MucDo", "Mức vi phạm" },
                { "BangChung", "Bằng chứng" },
                { "KhuyenNghi", "Khuyến nghị" },
                { "NgayDanhGia", "Ngày đánh giá" },
                { "KetLuanHoSo", "Kết luận hồ sơ" }
            };

            foreach (var kv in tenCot)
            {
                if (dtXuat.Columns.Contains(kv.Key))
                    dtXuat.Columns[kv.Key].ColumnName = kv.Value;
            }
            return dtXuat;
        }

        // ===================== Tien ich dung chung =====================

        /// <summary>True neu doiCongTacId nam trong danh sach doi (ket qua sp_BaoCao_GetDoiCongTacList theo pham vi don vi).</summary>
        private static bool DoiThuocDanhSach(DataTable dsDoi, long doiCongTacId)
        {
            if (dsDoi == null) return false;
            string idStr = doiCongTacId.ToString(CultureInfo.InvariantCulture);
            foreach (DataRow r in dsDoi.Rows)
                if (Convert.ToString(r["Id"]) == idStr) return true;
            return false;
        }

        /// <summary>Lop phong thu kep: loc ket qua sp_BaoCao_ThongKeTheoDonVi theo DonViId cua nguoi dung.</summary>
        private static List<T> LocTheoDonViId<T>(List<T> list, Func<T, string> layDonViId, long? donViUser)
        {
            if (!donViUser.HasValue) return new List<T>();
            string dvStr = donViUser.Value.ToString(CultureInfo.InvariantCulture);
            return list.Where(x => layDonViId(x) == dvStr).ToList();
        }

        /// <summary>
        /// Lop phong thu kep cho sp_BaoCao_ChiTietViPham: giu cac dong co DonViId dung bang don vi
        /// nguoi dung (theo Id, KHONG theo ten nhu truoc). SP cu (chua chay script 23) khong tra cot
        /// DonViId -> tra bang rong (an toan: khong lo du lieu don vi khac).
        /// </summary>
        private static DataTable CloneLocTheoDonViId(DataTable dt, long? donViUser)
        {
            var ketQua = dt.Clone();
            if (!donViUser.HasValue || !dt.Columns.Contains("DonViId")) return ketQua;
            foreach (DataRow r in dt.Rows)
            {
                if (r["DonViId"] != DBNull.Value && Convert.ToInt64(r["DonViId"]) == donViUser.Value)
                    ketQua.ImportRow(r);
            }
            return ketQua;
        }

        private static int ToInt(object o) => o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);

        private static long? ParseNullableLong(string s)
        {
            long v;
            return !string.IsNullOrWhiteSpace(s) && long.TryParse(s.Trim(), out v) ? v : (long?)null;
        }

        private static void ResolveDateRange(string tuNgay, string denNgay, out DateTime tu, out DateTime den)
        {
            var homNay = DateTime.Today;
            var dauThang = new DateTime(homNay.Year, homNay.Month, 1);

            if (!TryParseDate(tuNgay, out tu)) tu = dauThang;
            if (!TryParseDate(denNgay, out den)) den = homNay;

            if (den < tu)
            {
                var tam = tu;
                tu = den;
                den = tam;
            }
        }

        private static bool TryParseDate(string s, out DateTime result)
        {
            return DateTime.TryParseExact(s, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
        }
    }
}
