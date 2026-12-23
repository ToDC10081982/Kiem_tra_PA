using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Dashboard tong quan - trang chu he thong (route mac dinh tro Dashboard/Index,
    /// xem App_Start/RouteConfig). Moi so lieu hien thi deu dua tren "danh gia hien
    /// hanh" (LanDanhGia lon nhat) cua tung PhuongAn - xem ghi chu trong
    /// database\16_sp_dashboard.sql.
    ///
    /// Bang muc vi pham/ket luan dung trong man hinh nay la DE XUAT (CLAUDE.md muc 7,
    /// chua duoc Ban KHCN/ATTT xac nhan) - xem partial _CanhBaoDeXuat o cuoi trang.
    /// </summary>
    [Authorize]
    public class DashboardController : Controller
    {
        private const string DateFormat = "dd/MM/yyyy";

        // GET: Dashboard/Index
        // Filter mac dinh: thang hien tai + tat ca don vi.
        public ActionResult Index(string tuNgay, string denNgay, string donViId)
        {
            DateTime tu, den;
            ResolveDateRange(tuNgay, denNgay, out tu, out den);
            // Chong IDOR (CLAUDE.md "khong tin tham so DonViId do client gui len"): nguoi
            // dung khong phai Admin LUON bi ep xem du lieu don vi cua chinh minh.
            bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
            long? donVi = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;

            var model = new DashboardIndexViewModel
            {
                Filter = new DashboardFilterModel
                {
                    TuNgay = tu.ToString(DateFormat, CultureInfo.InvariantCulture),
                    DenNgay = den.ToString(DateFormat, CultureInfo.InvariantCulture),
                    DonViId = donVi.HasValue ? donVi.Value.ToString(CultureInfo.InvariantCulture) : ""
                }
            };

            // T2 (ra soat 2026-12-23): tai khoan khong phai Admin ma chua gan don vi -> donVi = NULL,
            // ma NULL o cac SP Dashboard nghia la "tat ca don vi" -> truoc day lo so lieu toan he
            // thong. Nay tra man hinh rong kem thong bao.
            if (ClaimsHelper.KhongCoPhamViDonVi)
            {
                ViewBag.LoiTaiDuLieu = "Tài khoản của bạn chưa được gán đơn vị nên không xem được số liệu. Vui lòng liên hệ quản trị.";
                model.Kpi = new DashboardKpiModel();
                model.DanhSachSapDenHan = new List<HoSoSapDenHanModel>();
                model.DonViOptions = new List<SelectListItem>();
                return View(model);
            }

            try
            {
                model.Kpi = MapKpi(Cls_sqlDashboard.GetKPI(tu, den, donVi));
                var sapDenHan = MapSapDenHan(Cls_sqlDashboard.GetSapDenHan(10, donVi));
                // sp_Dashboard_GetSapDenHan da loc theo @DonViId o tang DB (16_sp_dashboard.sql).
                // Giu LocTheoDonViUser lam lop phong thu kep (khong con la lop loc DUY NHAT).
                model.DanhSachSapDenHan = isAdmin ? sapDenHan : LocTheoDonViUser(sapDenHan, x => x.TenDonVi);
                model.DonViOptions = BuildDonViOptions(donVi);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DashboardController.Index loi: " + ex);
                ViewBag.LoiTaiDuLieu = "Khong tai duoc mot phan du lieu Dashboard. Vui long thu lai hoac lien he quan tri. Chi tiet da duoc ghi log.";
            }

            return View(model);
        }

        /// <summary>
        /// Tra JSON cho Chart.js + lam moi KPI/danh sach sap den han khi doi filter,
        /// de man hinh Dashboard khong phai reload lai ca trang.
        /// </summary>
        [HttpGet]
        public JsonResult GetChartData(string tuNgay, string denNgay, string donViId)
        {
            DateTime tu, den;
            ResolveDateRange(tuNgay, denNgay, out tu, out den);
            bool isAdmin = ClaimsHelper.CoVaiTro("Admin");
            long? donVi = isAdmin ? ParseNullableLong(donViId) : ClaimsHelper.DonViId;

            if (ClaimsHelper.KhongCoPhamViDonVi)
            {
                return Json(new
                {
                    success = false,
                    message = "Tài khoản của bạn chưa được gán đơn vị nên không xem được số liệu. Vui lòng liên hệ quản trị."
                }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                var sapDenHan = MapSapDenHan(Cls_sqlDashboard.GetSapDenHan(10, donVi));
                var topDoiViPham = MapTopDoiViPham(Cls_sqlDashboard.GetTopDoiViPham(tu, den, 5, donVi));

                var result = new DashboardChartDataResult
                {
                    Kpi = MapKpi(Cls_sqlDashboard.GetKPI(tu, den, donVi)),
                    // sp_Dashboard_GetSapDenHan, sp_Dashboard_TopDoiViPham da loc theo @DonViId o
                    // tang DB (16_sp_dashboard.sql). Giu LocTheoDonViUser lam lop phong thu kep
                    // (khong con la lop loc DUY NHAT) khi khong phai Admin.
                    SapDenHan = isAdmin ? sapDenHan : LocTheoDonViUser(sapDenHan, x => x.TenDonVi),
                    PhanBoMucViPham = MapPhanBoMucViPham(Cls_sqlDashboard.GetPhanBoMucViPham(tu, den, donVi)),
                    XuHuongThang = MapXuHuongThang(Cls_sqlDashboard.GetXuHuongTheoThang(6, donVi), 6),
                    TopDoiViPham = isAdmin ? topDoiViPham : LocTheoDonViUser(topDoiViPham, x => x.TenDonVi),
                    PhanBoITOT = MapPhanBoITOT(Cls_sqlDashboard.GetPhanBoITOT(tu, den, donVi))
                };

                return Json(new { success = true, data = result }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DashboardController.GetChartData loi: " + ex);
                return Json(new
                {
                    success = false,
                    message = "Khong tai duoc du lieu bieu do. Vui long thu lai."
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // ===================== Mapping DataTable -> ViewModel/DTO =====================

        private static DashboardKpiModel MapKpi(DataTable dt)
        {
            var kpi = new DashboardKpiModel();
            if (dt == null || dt.Rows.Count == 0) return kpi;

            var r = dt.Rows[0];
            kpi.TongHoSo = ToInt(r["TongHoSo"]);
            kpi.SoChoDanhGia = ToInt(r["SoChoDanhGia"]);
            kpi.SoDaDuyet = ToInt(r["SoDaDuyet"]);
            kpi.SoKhongDatThangNay = ToInt(r["SoKhongDatThangNay"]);
            kpi.SoNghiemTrongThangNay = ToInt(r["SoNghiemTrongThangNay"]);
            kpi.SoNangThangNay = ToInt(r["SoNangThangNay"]);
            kpi.SoNheThangNay = ToInt(r["SoNheThangNay"]);
            return kpi;
        }

        private static List<HoSoSapDenHanModel> MapSapDenHan(DataTable dt)
        {
            var list = new List<HoSoSapDenHanModel>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                string trangThai = Convert.ToString(r["TrangThai"]);
                list.Add(new HoSoSapDenHanModel
                {
                    Id = Convert.ToString(r["Id"]),
                    MaHoSo = Convert.ToString(r["MaHoSo"]),
                    TenCongViec = Convert.ToString(r["TenCongViec"]),
                    TenDoiCongTac = r["TenDoiCongTac"] == DBNull.Value ? "" : Convert.ToString(r["TenDoiCongTac"]),
                    TenDonVi = r["TenDonVi"] == DBNull.Value ? "" : Convert.ToString(r["TenDonVi"]),
                    ThoiGianBatDau = Convert.ToDateTime(r["ThoiGianBatDau"]).ToString("dd/MM/yyyy HH:mm"),
                    ThoiGianKetThuc = Convert.ToDateTime(r["ThoiGianKetThuc"]).ToString("dd/MM/yyyy HH:mm"),
                    TrangThai = trangThai,
                    TrangThaiHienThi = TrangThaiPhuongAnHienThi(trangThai),
                    LoaiHeThong = Convert.ToString(r["LoaiHeThong"]),
                    DaDanhGia = ToInt(r["DaDanhGia"]) == 1,
                    CanhBaoGap = ToInt(r["CanhBaoGap"]) == 1
                });
            }
            return list;
        }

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

        private static PhanBoMucViPhamDto MapPhanBoMucViPham(DataTable dt)
        {
            var dto = new PhanBoMucViPhamDto();
            if (dt == null || dt.Rows.Count == 0) return dto;

            var r = dt.Rows[0];
            dto.NghiemTrong = ToInt(r["SoNghiemTrong"]);
            dto.Nang = ToInt(r["SoNang"]);
            dto.Nhe = ToInt(r["SoNhe"]);
            return dto;
        }

        /// <summary>Dien du cac thang thieu (khong co danh gia nao) bang 0 de chart lien tuc.</summary>
        private static List<XuHuongThangDto> MapXuHuongThang(DataTable dt, int soThang)
        {
            var map = new Dictionary<string, DataRow>();
            if (dt != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    string key = ToInt(r["Nam"]) + "-" + ToInt(r["Thang"]);
                    map[key] = r;
                }
            }

            var list = new List<XuHuongThangDto>();
            var moc = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-(soThang - 1));
            for (int i = 0; i < soThang; i++)
            {
                var thoi = moc.AddMonths(i);
                string key = thoi.Year + "-" + thoi.Month;
                var dto = new XuHuongThangDto { Nhan = thoi.ToString("MM/yyyy") };

                DataRow r;
                if (map.TryGetValue(key, out r))
                {
                    dto.TongDanhGia = ToInt(r["TongDanhGia"]);
                    dto.SoDat = ToInt(r["SoDat"]);
                    dto.SoDatCoDieuKien = ToInt(r["SoDatCoDieuKien"]);
                    dto.SoKhongDat = ToInt(r["SoKhongDat"]);
                }
                list.Add(dto);
            }
            return list;
        }

        private static List<TopDoiViPhamDto> MapTopDoiViPham(DataTable dt)
        {
            var list = new List<TopDoiViPhamDto>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                list.Add(new TopDoiViPhamDto
                {
                    TenDoiCongTac = Convert.ToString(r["TenDoiCongTac"]),
                    TenDonVi = r["TenDonVi"] == DBNull.Value ? "" : Convert.ToString(r["TenDonVi"]),
                    SoNghiemTrong = ToInt(r["SoNghiemTrong"]),
                    SoNang = ToInt(r["SoNang"]),
                    TongViPhamNang = ToInt(r["TongViPhamNang"])
                });
            }
            return list;
        }

        private static List<PhanBoITOTDto> MapPhanBoITOT(DataTable dt)
        {
            var list = new List<PhanBoITOTDto>();
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PhanBoITOTDto
                {
                    LoaiHeThong = Convert.ToString(r["LoaiHeThong"]),
                    SoLuong = ToInt(r["SoLuong"])
                });
            }
            return list;
        }

        // ===================== Tien ich dung chung =====================

        /// <summary>
        /// Lop phong thu kep (defense-in-depth) cho IDOR: sp_Dashboard_GetSapDenHan va
        /// sp_Dashboard_TopDoiViPham (database\16_sp_dashboard.sql) da nhan va loc theo
        /// @DonViId o tang DB, nhung van loc bu lai o day theo Ten don vi cua nguoi dung
        /// dang nhap de khong phu thuoc DUY NHAT vao 1 lop loc.
        /// </summary>
        private static List<T> LocTheoDonViUser<T>(List<T> list, Func<T, string> layTenDonVi)
        {
            string tenDonViUser = TenDonViCuaUser();
            if (string.IsNullOrEmpty(tenDonViUser)) return new List<T>();
            return list.Where(x => string.Equals(layTenDonVi(x), tenDonViUser, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>Ten don vi cua nguoi dung dang nhap (tra ve null neu khong gan don vi).</summary>
        private static string TenDonViCuaUser()
        {
            var id = ClaimsHelper.DonViId;
            if (!id.HasValue) return null;
            var item = Cls_DanhMuc.GetDonViList(false)
                .FirstOrDefault(x => x.Value == id.Value.ToString(CultureInfo.InvariantCulture));
            return item?.Text;
        }

        private static int ToInt(object o) => o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);

        private static long? ParseNullableLong(string s)
        {
            long v;
            return !string.IsNullOrWhiteSpace(s) && long.TryParse(s.Trim(), out v) ? v : (long?)null;
        }

        /// <summary>Mac dinh: tu dau thang hien tai den ngay hien tai. Parse loi -> dung mac dinh.</summary>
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

        private static string TrangThaiPhuongAnHienThi(string trangThai)
        {
            switch (trangThai)
            {
                case "Nhap": return "Nháp";
                case "ChoDanhGia": return "Chờ đánh giá";
                case "DaDanhGia": return "Đã đánh giá";
                case "DaDuyet": return "Đã duyệt";
                case "TraLai": return "Trả lại";
                default: return trangThai;
            }
        }
    }
}
