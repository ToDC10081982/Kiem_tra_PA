using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using KiemTraPA.Web.DataAccess;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;
using KiemTraPA.Web.Services;

namespace KiemTraPA.Web.Controllers
{
    /// <summary>
    /// Module Danh gia phuong an (CLAUDE.md muc 4.3, 4.4, 4.6, 5.3, 7, 9).
    /// Moi tinh toan muc vi pham / ket luan di qua MucDoViPhamCalculator (server la nguon su that;
    /// JS tren Checklist chi xem truoc). Bang muc vi pham la DE XUAT -> moi view co _CanhBaoDeXuat.
    /// </summary>
    [Authorize]
    public class DanhGiaController : Controller
    {
        private const string RoleDanhGia = "Admin,NguoiDanhGia";
        private const string RoleDuyet = "Admin,LanhDaoDuyet";

        private readonly Cls_sqlDanhGia _sql = new Cls_sqlDanhGia();
        private readonly Cls_sqlPhuongAn _sqlPhuongAn = new Cls_sqlPhuongAn();

        // ================================================================ helpers

        private bool CoVaiTro(string csvRoles)
        {
            var roles = csvRoles.Split(',').Select(r => r.Trim());
            var vaiTro = ClaimsHelper.VaiTro;
            return roles.Any(r => User.IsInRole(r) || string.Equals(vaiTro, r, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Phan quyen theo don vi: Admin xem tat ca; nguoi khac chi xem ho so cung DonViId.
        /// T3 (ra soat 2026-12-23): ho so KHONG gan don vi (DonViId NULL) chi Admin (dung chung
        /// ClaimsHelper.CoQuyenDonVi, truoc day cho phep moi nguoi).
        /// </summary>
        private bool CoQuyenDonVi(long? donViIdHoSo)
        {
            return ClaimsHelper.CoQuyenDonVi(donViIdHoSo);
        }

        /// <summary>
        /// T5: parse LastModifiedAt client gui len (chuoi round-trip "o"). Tra null neu rong/khong
        /// parse duoc - caller TU CHOI luu/duyet (truoc day null = bo qua kiem tra tranh chap).
        /// </summary>
        private static DateTime? ParseLastModifiedAt(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            DateTime parsed;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
                return parsed;
            return null;
        }

        private const string LoiThieuLastModifiedAt =
            "Thiếu mốc thời gian phiên bản dữ liệu (trang đã cũ). Vui lòng tải lại trang rồi thao tác lại.";

        private static bool TryId(string s, out long id) => long.TryParse(s, out id) && id > 0;

        /// <summary>Thong bao an toan cho client: chi lo message cua THROW 5xxxx trong SP.</summary>
        private static string LoiChoNguoiDung(Exception ex)
        {
            var sqlEx = ex as SqlException ?? ex.InnerException as SqlException;
            if (sqlEx != null && sqlEx.Number >= 50000) return sqlEx.Message;
            return "Có lỗi xảy ra, vui lòng thử lại hoặc liên hệ quản trị.";
        }

        private BoiCanhModifier TaoBoiCanh(DanhGiaHeader h, HashSet<string> viPhamTruoc)
        {
            long paId;
            bool? coGiamSat = long.TryParse(h.PhuongAnId, out paId) ? LayCoGiamSatPhuongAn(paId) : null;
            return new BoiCanhModifier
            {
                LoaiHeThong = h.LoaiHeThong,
                CapDoHTTT = h.CapDoHTTT,
                LoaiDoi = h.LoaiDoi,
                NhaThauDoiTac = h.NhaThauDoiTac,
                CoGiamSat = coGiamSat,
                TieuChiIdViPhamTruocDo = viPhamTruoc
            };
        }

        /// <summary>
        /// Viec 4 (CLAUDE.md): doc PhuongAn.CoGiamSat (database\06_schema_snapshot_giamsat.sql) cho
        /// modifier (c) cua MucDoViPhamCalculator. Goi truc tiep Cls_ConnData (ha tang dung chung,
        /// khong phai DataAccess\Cls_sqlDanhGia.cs) vi DanhGiaHeader (Models\DanhGiaModels.cs) chua
        /// co truong nay va 2 file do ngoai pham vi sua doi cua agent nay.
        /// </summary>
        private static bool? LayCoGiamSatPhuongAn(long phuongAnId)
        {
            var v = Cls_ConnData.ExecuteScalar("sp_DanhGia_PhuongAn_GetCoGiamSat",
                new SqlParameter("@PhuongAnId", SqlDbType.BigInt) { Value = phuongAnId });
            if (v == null || v == DBNull.Value) return null;
            return Convert.ToBoolean(v);
        }

        /// <summary>Snapshot 1 dong DanhGia_ChiTiet dong bang luc duyet (Viec 1 — xem sp_DanhGia_Duyet).</summary>
        private class SnapshotChiTiet
        {
            public string NoiDungSnapshot { get; set; }
            public string DieuKhoanSnapshot { get; set; }
            public string MucDoGoc { get; set; }
            public string MucDoSauDieuChinh { get; set; }
        }

        /// <summary>
        /// Viec 1: doc snapshot da dong bang luc duyet (chi co voi ho so TrangThai = DaDuyet, duoc
        /// ghi boi sp_DanhGia_Duyet tai thoi diem duyet). Goi truc tiep Cls_ConnData vi
        /// DanhGiaChiTietEntity (Models\DanhGiaModels.cs) chua co 4 cot snapshot va file do ngoai
        /// pham vi sua doi cua agent nay.
        /// </summary>
        private static Dictionary<string, SnapshotChiTiet> LoadSnapshotChiTiet(long danhGiaId)
        {
            var map = new Dictionary<string, SnapshotChiTiet>();
            var dt = Cls_ConnData.ExecuteDataTable("sp_DanhGia_ChiTiet_GetSnapshot",
                new SqlParameter("@DanhGiaId", SqlDbType.BigInt) { Value = danhGiaId });
            foreach (System.Data.DataRow r in dt.Rows)
            {
                var tieuChiId = Convert.ToInt64(r["TieuChiId"]).ToString();
                map[tieuChiId] = new SnapshotChiTiet
                {
                    NoiDungSnapshot = r["NoiDungSnapshot"] == DBNull.Value ? null : Convert.ToString(r["NoiDungSnapshot"]),
                    DieuKhoanSnapshot = r["DieuKhoanSnapshot"] == DBNull.Value ? null : Convert.ToString(r["DieuKhoanSnapshot"]),
                    MucDoGoc = r["MucDoGoc"] == DBNull.Value ? null : Convert.ToString(r["MucDoGoc"]),
                    MucDoSauDieuChinh = r["MucDoSauDieuChinh"] == DBNull.Value ? null : Convert.ToString(r["MucDoSauDieuChinh"])
                };
            }
            return map;
        }

        /// <summary>TVP dbo.tt_DanhGia_ChiTiet — trung lap toi thieu voi Cls_sqlDanhGia (private, ngoai pham vi sua).</summary>
        private static DataTable BuildChiTietTable(IEnumerable<ChiTietInputModel> chiTiet)
        {
            var dt = new DataTable();
            dt.Columns.Add("TieuChiId", typeof(long));
            dt.Columns.Add("KetQua", typeof(string));
            dt.Columns.Add("MucDo", typeof(string));
            dt.Columns.Add("BangChung", typeof(string));
            dt.Columns.Add("KhuyenNghi", typeof(string));
            foreach (var c in chiTiet ?? Enumerable.Empty<ChiTietInputModel>())
            {
                long tcId;
                if (!long.TryParse(c.TieuChiId, out tcId)) continue;
                dt.Rows.Add(tcId, c.KetQua,
                    string.IsNullOrWhiteSpace(c.MucDo) ? (object)DBNull.Value : c.MucDo,
                    string.IsNullOrWhiteSpace(c.BangChung) ? (object)DBNull.Value : c.BangChung,
                    string.IsNullOrWhiteSpace(c.KhuyenNghi) ? (object)DBNull.Value : c.KhuyenNghi);
            }
            return dt;
        }

        /// <summary>TVP dbo.tt_DanhGia_ChiTiet_Snapshot — xem ChiTietViewModel (Models\DanhGiaModels.cs).</summary>
        private static DataTable BuildSnapshotTable(IEnumerable<ChiTietViewModel> chiTiet)
        {
            var dt = new DataTable();
            dt.Columns.Add("TieuChiId", typeof(long));
            dt.Columns.Add("NoiDungSnapshot", typeof(string));
            dt.Columns.Add("DieuKhoanSnapshot", typeof(string));
            dt.Columns.Add("MucDoGoc", typeof(string));
            dt.Columns.Add("MucDoSauDieuChinh", typeof(string));
            foreach (var c in chiTiet ?? Enumerable.Empty<ChiTietViewModel>())
            {
                long tcId;
                if (!long.TryParse(c.TieuChiId, out tcId)) continue;
                dt.Rows.Add(tcId,
                    string.IsNullOrEmpty(c.TenTieuChi) ? (object)DBNull.Value : c.TenTieuChi,
                    string.IsNullOrWhiteSpace(c.DieuKhoanCanCu) ? (object)DBNull.Value : c.DieuKhoanCanCu,
                    string.IsNullOrWhiteSpace(c.MucDoGoc) ? (object)DBNull.Value : c.MucDoGoc,
                    string.IsNullOrWhiteSpace(c.MucDo) ? (object)DBNull.Value : c.MucDo);
            }
            return dt;
        }

        /// <summary>
        /// Goi sp_DanhGia_LuuChiTietVaKetLuan (15_sp_danhgia.sql, 1 transaction, co kiem tra
        /// tranh chap qua LastModifiedAt — da thuc su co hieu luc tu 2026-12-07, xem
        /// 21_sp_danhgia_fix_lastmodifiedat.sql va Views\DanhGia\Checklist.cshtml) truc tiep
        /// qua Cls_ConnData, vi Cls_sqlDanhGia.cs (chu ky co dinh, khong co tham so tranh chap)
        /// khong du dung cho truong hop nay.
        /// Tra ve LastModifiedAt moi sau khi luu.
        /// </summary>
        private static DateTime LuuChiTietVaKetLuan(long danhGiaId, List<ChiTietInputModel> chiTiet, string ketLuan,
            int soNghiemTrong, int soNang, int soNhe, string trangThai, DateTime? kyVongLastModifiedAt)
        {
            var pMoi = new SqlParameter("@LastModifiedAtMoi", SqlDbType.DateTime) { Direction = ParameterDirection.Output };
            var ps = new[]
            {
                new SqlParameter("@DanhGiaId", SqlDbType.BigInt) { Value = danhGiaId },
                new SqlParameter("@ChiTiet", SqlDbType.Structured) { TypeName = "dbo.tt_DanhGia_ChiTiet", Value = BuildChiTietTable(chiTiet) },
                new SqlParameter("@KetLuan", SqlDbType.NVarChar, 30) { Value = (object)ketLuan ?? DBNull.Value },
                new SqlParameter("@SoNghiemTrong", SqlDbType.Int) { Value = soNghiemTrong },
                new SqlParameter("@SoNang", SqlDbType.Int) { Value = soNang },
                new SqlParameter("@SoNhe", SqlDbType.Int) { Value = soNhe },
                new SqlParameter("@TrangThai", SqlDbType.NVarChar, 30) { Value = trangThai },
                new SqlParameter("@KyVongLastModifiedAt", SqlDbType.DateTime) { Value = (object)kyVongLastModifiedAt ?? DBNull.Value },
                pMoi
            };
            Cls_ConnData.ExecuteNonQueryWithOutput("sp_DanhGia_LuuChiTietVaKetLuan", ps, null);
            return pMoi.Value == null || pMoi.Value == DBNull.Value ? DateTime.Now : Convert.ToDateTime(pMoi.Value);
        }

        /// <summary>
        /// Viec 1: thay the Cls_sqlDanhGia.Duyet cho hanh dong duyet — goi sp_DanhGia_Duyet truc tiep
        /// qua Cls_ConnData kem tham so TVP @ChiTietSnapshot de dong bang noi dung/muc vi pham tai
        /// thoi diem duyet (xem sp_DanhGia_Duyet, 15_sp_danhgia.sql). Cls_sqlDanhGia.Duyet (chu ky
        /// cu, khong co tham so snapshot) ngoai pham vi sua doi cua agent nay nen khong con duoc goi
        /// o day (van con trong Cls_sqlDanhGia.cs, khong dung toi).
        /// </summary>
        /// T5: them @KyVongLastModifiedAt (tham so moi co DEFAULT NULL cua sp_DanhGia_Duyet o
        /// 23_fix_baocao_donvi.sql) - SP tu chan khi lech/thieu va khi nguoi duyet = nguoi danh gia.
        private static void DuyetVaLuuSnapshot(long danhGiaId, long nguoiDuyetId, string ketLuan, string ghiChu,
            List<ChiTietViewModel> chiTiet, DateTime? kyVongLastModifiedAt)
        {
            Cls_ConnData.ExecuteNonQuery("sp_DanhGia_Duyet",
                new SqlParameter("@Id", SqlDbType.BigInt) { Value = danhGiaId },
                new SqlParameter("@NguoiDuyetId", SqlDbType.BigInt) { Value = nguoiDuyetId },
                new SqlParameter("@KetLuan", SqlDbType.NVarChar, 30) { Value = ketLuan },
                new SqlParameter("@GhiChuDuyet", SqlDbType.NVarChar, 1000) { Value = (object)ghiChu ?? DBNull.Value },
                new SqlParameter("@ChiTietSnapshot", SqlDbType.Structured) { TypeName = "dbo.tt_DanhGia_ChiTiet_Snapshot", Value = BuildSnapshotTable(chiTiet) },
                new SqlParameter("@KyVongLastModifiedAt", SqlDbType.DateTime) { Value = (object)kyVongLastModifiedAt ?? DBNull.Value });
        }

        /// <summary>Chuan hoa dong nhap: KetQua la -> ChuaDuThongTin; MucDo chi giu khi KhongDat.</summary>
        private static ChiTietInputModel ChuanHoa(ChiTietInputModel c, DanhGiaChiTietEntity goc)
        {
            var kq = (c.KetQua ?? "").Trim();
            if (!KetQuaTieuChi.HopLe(kq)) kq = KetQuaTieuChi.ChuaDuThongTin;
            string mucDo = null;
            if (kq == KetQuaTieuChi.KhongDat)
            {
                mucDo = (c.MucDo ?? "").Trim();
                if (!MucDoViPham.HopLe(mucDo)) mucDo = MucDoViPham.HopLe(goc.MucDoMacDinh) ? goc.MucDoMacDinh : null;
            }
            return new ChiTietInputModel
            {
                TieuChiId = goc.TieuChiId,
                KetQua = kq,
                MucDo = mucDo,
                BangChung = c.BangChung != null && c.BangChung.Length > 20000 ? c.BangChung.Substring(0, 20000) : c.BangChung,
                KhuyenNghi = c.KhuyenNghi != null && c.KhuyenNghi.Length > 20000 ? c.KhuyenNghi.Substring(0, 20000) : c.KhuyenNghi
            };
        }

        private static KetQuaTinhToan TinhToan(IEnumerable<ChiTietInputModel> chiTiet, IEnumerable<DanhGiaChiTietEntity> goc, BoiCanhModifier bc)
        {
            var macDinh = goc.ToDictionary(g => g.TieuChiId, g => g.MucDoMacDinh);
            var input = chiTiet.Select(c => new ChiTietDanhGiaInput
            {
                TieuChiId = c.TieuChiId,
                KetQua = c.KetQua,
                MucDoNguoiDanhGia = c.MucDo,
                MucDoMacDinh = macDinh.ContainsKey(c.TieuChiId) ? macDinh[c.TieuChiId] : null
            });
            return MucDoViPhamCalculator.Tinh(input, bc);
        }

        private DanhGiaViewModel TaoViewModel(DanhGiaDayDu dd)
        {
            var h = dd.Header;
            bool daDuyet = h.TrangThai == TrangThaiDanhGia.DaDuyet;
            var viPhamTruoc = _sql.GetViPhamLapLai(Convert.ToInt64(h.Id));
            var bc = TaoBoiCanh(h, viPhamTruoc);
            var input = dd.ChiTiet.Select(c => new ChiTietInputModel
            {
                TieuChiId = c.TieuChiId, KetQua = c.KetQua, MucDo = c.MucDo, BangChung = c.BangChung, KhuyenNghi = c.KhuyenNghi
            }).ToList();
            var kq = TinhToan(input, dd.ChiTiet, bc);
            var map = kq.ChiTiet.ToDictionary(x => x.TieuChiId);

            // Viec 1 (CLAUDE.md muc 7, 9): ho so DA DUYET phai doc snapshot dong bang luc duyet
            // (sp_DanhGia_Duyet), khong tinh/doc lai tu PhuongAn/DoiCongTac/TieuChi hien tai. Ho so
            // DaDuyet TRUOC khi co tinh nang nay (snap = null cho dong do) van fallback ve gia tri
            // song (khong co du lieu khac de hien thi).
            Dictionary<string, SnapshotChiTiet> snapshotMap = daDuyet ? LoadSnapshotChiTiet(Convert.ToInt64(h.Id)) : null;

            var vm = new DanhGiaViewModel
            {
                Header = h,
                CacBuoc = dd.CacBuoc,
                Files = long.TryParse(h.PhuongAnId, out long paId) ? _sqlPhuongAn.GetFiles(paId) : new List<PhuongAnFileItem>(),
                TinhToan = kq,
                KetLuanHienThi = daDuyet ? h.KetLuan : kq.KetLuanDeXuat,
                CoQuyenDuyet = h.TrangThai == TrangThaiDanhGia.ChoDuyet && CoVaiTro(RoleDuyet),
                CoTheSua = h.TrangThai != TrangThaiDanhGia.DaDuyet && h.TrangThai != TrangThaiDanhGia.TraBoSung && CoVaiTro(RoleDanhGia),
                ChiTiet = dd.ChiTiet.Select(c =>
                {
                    ChiTietKetQuaTinh t;
                    map.TryGetValue(c.TieuChiId, out t);

                    SnapshotChiTiet snap = null;
                    if (snapshotMap != null) snapshotMap.TryGetValue(c.TieuChiId, out snap);

                    if (daDuyet && snap != null)
                    {
                        return new ChiTietViewModel
                        {
                            TieuChiId = c.TieuChiId,
                            Ma = c.Ma,
                            Nhom = c.Nhom,
                            TenNhom = c.TenNhom,
                            TenTieuChi = snap.NoiDungSnapshot ?? c.NoiDung,
                            DieuKhoanCanCu = snap.DieuKhoanSnapshot ?? c.DieuKhoanCanCu,
                            NguonApDung = c.NguonApDung,
                            DeXuat = c.DeXuat,
                            MucDoMacDinh = c.MucDoMacDinh,
                            KetQua = c.KetQua,
                            MucDoGoc = snap.MucDoGoc,
                            MucDo = snap.MucDoSauDieuChinh,
                            DaNangBac = snap.MucDoGoc != null && snap.MucDoSauDieuChinh != null && snap.MucDoGoc != snap.MucDoSauDieuChinh,
                            LyDoNangBac = t?.LyDoNangBac,
                            BangChung = c.BangChung,
                            KhuyenNghi = c.KhuyenNghi
                        };
                    }

                    return new ChiTietViewModel
                    {
                        TieuChiId = c.TieuChiId,
                        Ma = c.Ma,
                        Nhom = c.Nhom,
                        TenNhom = c.TenNhom,
                        TenTieuChi = c.NoiDung,
                        DieuKhoanCanCu = c.DieuKhoanCanCu,
                        NguonApDung = c.NguonApDung,
                        DeXuat = c.DeXuat,
                        MucDoMacDinh = c.MucDoMacDinh,
                        KetQua = c.KetQua,
                        MucDoGoc = t?.MucDoGoc ?? c.MucDo,
                        MucDo = t?.MucDoSauDieuChinh,
                        DaNangBac = t != null && t.DaNangBac,
                        LyDoNangBac = t?.LyDoNangBac,
                        BangChung = c.BangChung,
                        KhuyenNghi = c.KhuyenNghi
                    };
                }).ToList()
            };
            return vm;
        }

        private object TomTatJson(KetQuaTinhToan kq)
        {
            return new
            {
                soNghiemTrong = kq.SoNghiemTrong,
                soNang = kq.SoNang,
                soNhe = kq.SoNhe,
                soKhuyenNghi = kq.SoKhuyenNghi,
                soChuaDuThongTin = kq.SoChuaDuThongTin,
                coThieuThongTin = kq.CoThieuThongTin,
                ketLuanDeXuat = kq.KetLuanDeXuat,
                ketLuanHienThi = KetLuanDanhGia.TenHienThi(kq.KetLuanDeXuat),
                ketLuanCss = KetLuanDanhGia.CssBadge(kq.KetLuanDeXuat),
                choPhepHoanTat = kq.ChoPhepHoanTat,
                canhBao = kq.CanhBao,
                loi = kq.DanhSachLoi,
                lyDoModifierHoSo = kq.LyDoModifierHoSo,
                chiTiet = kq.ChiTiet.Select(c => new
                {
                    tieuChiId = c.TieuChiId,
                    ketQua = c.KetQua,
                    mucDoGoc = c.MucDoGoc,
                    mucDo = c.MucDoSauDieuChinh,
                    mucDoHienThi = MucDoViPham.TenHienThi(c.MucDoSauDieuChinh),
                    mucDoCss = MucDoViPham.CssBadge(c.MucDoSauDieuChinh),
                    daNangBac = c.DaNangBac,
                    lyDoNangBac = c.LyDoNangBac
                })
            };
        }

        private DanhGiaDayDu LoadCoQuyen(string danhGiaId, out ActionResult loi)
        {
            loi = null;
            long id;
            if (!TryId(danhGiaId, out id)) { loi = HttpNotFound(); return null; }
            var dd = _sql.GetById(id);
            if (dd == null) { loi = HttpNotFound(); return null; }
            if (!CoQuyenDonVi(dd.Header.DonViId)) { loi = new HttpStatusCodeResult(403, "Không có quyền với hồ sơ của đơn vị khác."); return null; }
            return dd;
        }

        // ================================================================ Index

        /// <summary>
        /// GET: /DanhGia — khong co man hinh rieng, "Đánh giá" trong sidebar dua nguoi
        /// dung ve danh sach Ho so phuong an da loc san theo trang thai "Cho danh gia"
        /// (nguoi dung chon 1 ho so roi bam "Đánh giá ngay" de vao BatDauDanhGia).
        /// </summary>
        [HttpGet]
        public ActionResult Index()
        {
            return RedirectToAction("Index", "PhuongAn", new { trangThai = "ChoDanhGia" });
        }

        // ================================================================ BatDauDanhGia

        /// <summary>GET: khong tao du lieu qua GET — chuyen sang trang lich su co nut "Bắt đầu đánh giá" (POST).</summary>
        [HttpGet]
        public ActionResult BatDauDanhGia(string phuongAnId)
        {
            return RedirectToAction("LichSu", new { phuongAnId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleDanhGia)]
        [ActionName("BatDauDanhGia")]
        public ActionResult BatDauDanhGiaPost(string phuongAnId)
        {
            long paId;
            if (!TryId(phuongAnId, out paId)) return HttpNotFound();
            var userId = ClaimsHelper.UserId;
            if (!userId.HasValue) return new HttpStatusCodeResult(401);

            try
            {
                long? donViId;
                string trangThaiPA;
                var ls = _sql.GetLichSu(paId, out donViId, out trangThaiPA);
                if (ls == null) return HttpNotFound();
                if (!CoQuyenDonVi(donViId)) return new HttpStatusCodeResult(403);

                if (string.Equals(trangThaiPA, "Nhap", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Loi"] = "Hồ sơ đang ở trạng thái Nháp, chưa nộp để đánh giá.";
                    return RedirectToAction("LichSu", new { phuongAnId });
                }

                var tieuChi = _sql.GetTieuChiApDung(paId);
                if (tieuChi.Count == 0)
                {
                    TempData["Loi"] = "Không có tiêu chí nào đang hiệu lực áp dụng cho hồ sơ này. Kiểm tra danh mục tiêu chí.";
                    return RedirectToAction("LichSu", new { phuongAnId });
                }
                int phienBan = tieuChi.Max(t => t.PhienBan);

                // Checklist ban dau: moi tieu chi = ChuaDuThongTin (khong bao gio mac dinh Dat — CLAUDE.md muc 12).
                var banDau = tieuChi.Select(t => new ChiTietInputModel
                {
                    TieuChiId = t.Id,
                    KetQua = KetQuaTieuChi.ChuaDuThongTin
                }).ToList();

                bool daTonTai;
                long dgId = _sql.TaoDanhGia(paId, userId.Value, phienBan, banDau, out daTonTai);

                Cls_Log.WriteAudit(userId, daTonTai ? "MoLaiDanhGiaDangDo" : "BatDauDanhGia", "DanhGia", dgId,
                    "PhuongAnId=" + paId + "; PhienBanTieuChi=" + phienBan + "; SoTieuChi=" + tieuChi.Count);

                if (daTonTai) TempData["ThongBao"] = "Hồ sơ đang có lần đánh giá chưa duyệt — mở lại lần đánh giá đó.";
                return RedirectToAction("Checklist", new { danhGiaId = dgId.ToString() });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.BatDauDanhGia loi: " + ex);
                TempData["Loi"] = LoiChoNguoiDung(ex);
                return RedirectToAction("LichSu", new { phuongAnId });
            }
        }

        // ================================================================ Checklist

        [HttpGet]
        public ActionResult Checklist(string danhGiaId)
        {
            try
            {
                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return loi;
                if (dd.Header.TrangThai == TrangThaiDanhGia.DaDuyet || dd.Header.TrangThai == TrangThaiDanhGia.TraBoSung)
                    return RedirectToAction("KetQua", new { danhGiaId });
                return View(TaoViewModel(dd));
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.Checklist loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi tải checklist.");
            }
        }

        // ================================================================ LuuChiTiet (AJAX)

        /// <summary>
        /// AJAX form-urlencoded: __RequestVerificationToken + payload (JSON LuuChiTietRequest).
        /// Luon tinh lai bang Calculator phia server. HoanTat bi chan neu con ChuaDuThongTin.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleDanhGia)]
        public ActionResult LuuChiTiet(string payload)
        {
            try
            {
                LuuChiTietRequest req;
                try
                {
                    var js = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
                    req = js.Deserialize<LuuChiTietRequest>(payload ?? "");
                }
                catch
                {
                    return Json(new { success = false, message = "Dữ liệu gửi lên không hợp lệ." });
                }
                if (req == null) return Json(new { success = false, message = "Dữ liệu gửi lên không hợp lệ." });

                // Kiem soat tranh chap (optimistic lock, xem sp_DanhGia_LuuChiTietVaKetLuan):
                // client gui lai gia tri LastModifiedAt da nhan duoc (dang chuoi round-trip "o" —
                // ISO 8601 — ca luc nap trang Checklist lan dau LAN sau moi lan luu, xem
                // Views\DanhGia\Checklist.cshtml va DanhGiaHeader.LastModifiedAt). PHAI dung
                // DateTimeStyles.RoundtripKind + InvariantCulture khop dung voi ToString("o")
                // o phia tra ket qua duoi day — DateTime.TryParse(string) mac dinh theo
                // CultureInfo hien tai co the khong khop, lam kiem tra bi bo qua am tham.
                // Null/rong (hoi so cu truoc khi co cot LastModifiedAt, hoac lan luu dau tien
                // ma vi ly do nao con thieu) -> bo qua kiem tra, giu dung hanh vi cu, khong chan luu.
                // T5 (ra soat 2026-12-23): BAT BUOC co LastModifiedAt khi LUU (khong con "null = bo qua
                // kiem tra"). Ngoai le duy nhat: ban ghi cu trong CSDL chua co LastModifiedAt (NULL) -
                // khi do client cung khong co gia tri de gui; SP 23 tu xu ly truong hop nay.
                DateTime? kyVongLastModifiedAt = ParseLastModifiedAt(req.LastModifiedAt);

                ActionResult loi;
                var dd = LoadCoQuyen(req.DanhGiaId, out loi);
                if (dd == null) return Json(new { success = false, message = "Không tìm thấy đánh giá hoặc không có quyền." });
                if (dd.Header.TrangThai == TrangThaiDanhGia.DaDuyet)
                    return Json(new { success = false, message = "Đánh giá đã được duyệt, không được sửa." });
                if (dd.Header.TrangThai == TrangThaiDanhGia.TraBoSung)
                    return Json(new { success = false, message = "Lần đánh giá này đã trả hồ sơ yêu cầu bổ sung, không sửa tiếp. Khi đơn vị nộp lại sẽ đánh giá lần mới." });

                // Chi nhan dung tap tieu chi cua checklist; dong nao khong gui len thi giu gia tri cu.
                var guiLen = (req.ChiTiet ?? new List<ChiTietInputModel>())
                    .Where(c => c != null && c.TieuChiId != null)
                    .GroupBy(c => c.TieuChiId).ToDictionary(g => g.Key, g => g.Last());
                var chiTiet = dd.ChiTiet.Select(g =>
                {
                    ChiTietInputModel c;
                    if (!guiLen.TryGetValue(g.TieuChiId, out c))
                        c = new ChiTietInputModel { TieuChiId = g.TieuChiId, KetQua = g.KetQua, MucDo = g.MucDo, BangChung = g.BangChung, KhuyenNghi = g.KhuyenNghi };
                    return ChuanHoa(c, g);
                }).ToList();

                long dgId = Convert.ToInt64(dd.Header.Id);
                var bc = TaoBoiCanh(dd.Header, _sql.GetViPhamLapLai(dgId));
                var kq = TinhToan(chiTiet, dd.ChiTiet, bc);

                if (req.ChiTinhThu)
                    return Json(new { success = true, daLuu = false, tomTat = TomTatJson(kq) });

                if (!kyVongLastModifiedAt.HasValue && dd.Header.LastModifiedAt.HasValue)
                    return Json(new { success = false, message = LoiThieuLastModifiedAt });

                bool hoanTat = req.HoanTat && kq.ChoPhepHoanTat;
                string trangThai = hoanTat ? TrangThaiDanhGia.ChoDuyet : TrangThaiDanhGia.DangDanhGia;

                DateTime lastModifiedAtMoi = LuuChiTietVaKetLuan(dgId, chiTiet, kq.KetLuanDeXuat,
                    kq.SoNghiemTrong, kq.SoNang, kq.SoNhe, trangThai, kyVongLastModifiedAt);

                Cls_Log.WriteAudit(ClaimsHelper.UserId, hoanTat ? "HoanTatDanhGia" : "LuuDanhGia", "DanhGia", dgId,
                    "PhienBanTieuChi=" + dd.Header.PhienBanTieuChi
                    + "; KetLuanDeXuat=" + (kq.KetLuanDeXuat ?? "null")
                    + "; NT=" + kq.SoNghiemTrong + "; Nang=" + kq.SoNang + "; Nhe=" + kq.SoNhe
                    + "; ChuaDuTT=" + kq.SoChuaDuThongTin);

                if (req.HoanTat && !hoanTat)
                {
                    string msg = kq.CoThieuThongTin
                        ? MucDoViPhamCalculator.CanhBaoThieuThongTin + " (" + kq.SoChuaDuThongTin + " tiêu chí). Đã lưu nháp, chưa hoàn tất."
                        : "Chưa thể hoàn tất: " + string.Join(" ", kq.DanhSachLoi) + " Đã lưu nháp.";
                    return Json(new { success = false, daLuu = true, blocked = true, message = msg, lastModifiedAt = lastModifiedAtMoi.ToString("o"), tomTat = TomTatJson(kq) });
                }

                return Json(new
                {
                    success = true,
                    daLuu = true,
                    hoanTat,
                    message = hoanTat ? "Đã hoàn tất đánh giá, chuyển lãnh đạo duyệt." : "Đã lưu.",
                    redirectUrl = hoanTat ? Url.Action("KetQua", new { danhGiaId = dgId.ToString() }) : null,
                    // Tra ve dang chuoi round-trip "o" (ISO 8601), KHONG de JsonResult tu serialize
                    // DateTime theo mac dinh cua JavaScriptSerializer (dang "\/Date(ticks)\/" cua
                    // ASP.NET AJAX) — dang do khong parse lai duoc bang DateTime.TryParse o lan luu
                    // tiep theo, lam kiem soat tranh chap bi bo qua am tham. Xem doan parse
                    // req.LastModifiedAt o dau action nay va Checklist.cshtml (capNhatLastModifiedAt).
                    lastModifiedAt = lastModifiedAtMoi.ToString("o"),
                    tomTat = TomTatJson(kq)
                });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.LuuChiTiet loi: " + ex);
                return Json(new { success = false, message = LoiChoNguoiDung(ex) });
            }
        }

        // ================================================================ TraHoSoBoSung

        /// <summary>
        /// Loi nghiep vu (1) - CLAUDE.md muc 7 "Tieu chi 'Chua du thong tin' khong duoc tinh la Dat:
        /// tra ho so yeu cau bo sung". Truoc day chi co canh bao, khong co thao tac nao. Nay:
        /// - Chi khi lan danh gia dang o DangDanhGia/ChoDuyet VA (sau khi luu) con >= 1 tieu chi
        ///   "Chua du thong tin" (tinh lai phia server, khong tin client).
        /// - Bat buoc ly do (>= 10 ky tu) va LastModifiedAt (chong ghi de).
        /// - sp_DanhGia_TraBoSung (23_fix_baocao_donvi.sql): DanhGia.TrangThai = 'TraBoSung' (dong
        ///   lan danh gia nay, lan nop lai se tao LanDanhGia moi de so sanh), ghi GhiChuDuyet = ly do,
        ///   PhuongAn.TrangThai = 'TraLai'. Ghi nhat ky thao tac.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleDanhGia)]
        public ActionResult TraHoSoBoSung(string danhGiaId, string lyDo, string lastModifiedAt)
        {
            try
            {
                var userId = ClaimsHelper.UserId;
                if (!userId.HasValue) return Json(new { success = false, message = "Phiên đăng nhập không hợp lệ." });

                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return Json(new { success = false, message = "Không tìm thấy đánh giá hoặc không có quyền." });

                if (dd.Header.TrangThai != TrangThaiDanhGia.DangDanhGia && dd.Header.TrangThai != TrangThaiDanhGia.ChoDuyet)
                    return Json(new { success = false, message = "Chỉ trả hồ sơ bổ sung khi đánh giá đang làm hoặc chờ duyệt." });

                lyDo = (lyDo ?? "").Trim();
                if (lyDo.Length < 10)
                    return Json(new { success = false, message = "Phải ghi rõ lý do / nội dung cần bổ sung (tối thiểu 10 ký tự)." });
                if (lyDo.Length > 1000) lyDo = lyDo.Substring(0, 1000);

                DateTime? kyVong = ParseLastModifiedAt(lastModifiedAt);
                if (dd.Header.LastModifiedAt.HasValue && !kyVong.HasValue)
                    return Json(new { success = false, message = LoiThieuLastModifiedAt });

                // Tinh lai tu du lieu DA LUU trong CSDL (nguoi dung phai Luu nhap truoc).
                long dgId = Convert.ToInt64(dd.Header.Id);
                var input = dd.ChiTiet.Select(c => new ChiTietInputModel
                {
                    TieuChiId = c.TieuChiId, KetQua = c.KetQua, MucDo = c.MucDo, BangChung = c.BangChung, KhuyenNghi = c.KhuyenNghi
                }).ToList();
                var kq = TinhToan(input, dd.ChiTiet, TaoBoiCanh(dd.Header, _sql.GetViPhamLapLai(dgId)));
                if (!kq.CoThieuThongTin)
                    return Json(new { success = false, message = "Không còn tiêu chí \"Chưa đủ thông tin\" (theo dữ liệu đã lưu) nên không trả hồ sơ bổ sung. Hãy lưu nháp trước nếu vừa sửa." });

                Cls_ConnData.ExecuteNonQuery("sp_DanhGia_TraBoSung",
                    new SqlParameter("@Id", SqlDbType.BigInt) { Value = dgId },
                    new SqlParameter("@LyDo", SqlDbType.NVarChar, 1000) { Value = lyDo },
                    new SqlParameter("@KyVongLastModifiedAt", SqlDbType.DateTime) { Value = (object)kyVong ?? DBNull.Value });

                var maChuaDu = dd.ChiTiet.Where(c => c.KetQua == KetQuaTieuChi.ChuaDuThongTin).Select(c => c.Ma).ToList();
                Cls_Log.WriteAudit(userId, "TraHoSoBoSung", "DanhGia", dgId,
                    "PhuongAnId=" + dd.Header.PhuongAnId + "; SoChuaDuTT=" + kq.SoChuaDuThongTin
                    + "; TieuChi=" + string.Join(",", maChuaDu) + "; LyDo=" + lyDo);

                return Json(new
                {
                    success = true,
                    message = "Đã trả hồ sơ yêu cầu bổ sung (" + kq.SoChuaDuThongTin + " tiêu chí chưa đủ thông tin).",
                    redirectUrl = Url.Action("LichSu", new { phuongAnId = dd.Header.PhuongAnId })
                });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.TraHoSoBoSung loi: " + ex);
                return Json(new { success = false, message = LoiChoNguoiDung(ex) });
            }
        }

        // ================================================================ KetQua (man 5.3)

        [HttpGet]
        public ActionResult KetQua(string danhGiaId)
        {
            try
            {
                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return loi;
                return View(TaoViewModel(dd));
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.KetQua loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi tải kết quả đánh giá.");
            }
        }

        // ================================================================ Duyet

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleDuyet)]
        public ActionResult Duyet(DuyetRequest req)
        {
            var danhGiaId = req?.DanhGiaId;
            try
            {
                var userId = ClaimsHelper.UserId;
                if (!userId.HasValue) return new HttpStatusCodeResult(401);

                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return loi;
                if (dd.Header.TrangThai != TrangThaiDanhGia.ChoDuyet)
                {
                    TempData["Loi"] = "Chỉ duyệt được đánh giá ở trạng thái Chờ duyệt.";
                    return RedirectToAction("KetQua", new { danhGiaId });
                }

                // T5: tach biet nhiem vu - nguoi lap danh gia KHONG tu duyet danh gia cua minh (ke ca
                // Admin; neu he thong chi co 1 Admin thi phai tao them tai khoan LanhDaoDuyet).
                long nguoiDanhGiaId;
                if (long.TryParse(dd.Header.NguoiDanhGiaId, out nguoiDanhGiaId) && nguoiDanhGiaId == userId.Value)
                {
                    TempData["Loi"] = "Người lập đánh giá không được tự duyệt kết luận của chính mình. Cần một lãnh đạo/tài khoản khác duyệt.";
                    return RedirectToAction("KetQua", new { danhGiaId });
                }

                // T5: bat buoc LastModifiedAt (trang KetQua gui kem) - chan duyet tren du lieu cu khi
                // nguoi danh gia vua sua/hoan tat lai sau khi lanh dao mo trang.
                DateTime? kyVongDuyet = ParseLastModifiedAt(req.LastModifiedAt);
                if (dd.Header.LastModifiedAt.HasValue && !kyVongDuyet.HasValue)
                {
                    TempData["Loi"] = LoiThieuLastModifiedAt;
                    return RedirectToAction("KetQua", new { danhGiaId });
                }

                // Tinh lai tu DB (khong tin ket luan client gui len).
                var vm = TaoViewModel(dd);
                var kq = vm.TinhToan;

                if (kq.SoNghiemTrong != dd.Header.SoNghiemTrong || kq.SoNang != dd.Header.SoNang
                    || kq.SoNhe != dd.Header.SoNhe || kq.KetLuanDeXuat != dd.Header.KetLuan)
                {
                    TempData["Loi"] = "Thông tin hồ sơ hoặc lịch sử vi phạm đã thay đổi sau khi hoàn tất đánh giá (kết quả tính lại khác kết quả đã lưu). "
                                      + "Người đánh giá cần mở checklist và hoàn tất lại trước khi duyệt.";
                    return RedirectToAction("KetQua", new { danhGiaId });
                }

                var ketLuan = (req.KetLuan ?? "").Trim();
                var ghiChu = (req.GhiChuDuyet ?? "").Trim();
                if (ghiChu.Length > 1000) ghiChu = ghiChu.Substring(0, 1000);

                string loiDuyet;
                if (!MucDoViPhamCalculator.KiemTraKetLuanDuyet(kq, ketLuan, ghiChu, out loiDuyet))
                {
                    TempData["Loi"] = loiDuyet;
                    return RedirectToAction("KetQua", new { danhGiaId });
                }

                // vm.ChiTiet duoc tinh TRUOC khi duyet (dd.Header.TrangThai van la ChoDuyet luc nay)
                // nen dung chinh gia tri "tai thoi diem duyet" can dong bang (Viec 1).
                DuyetVaLuuSnapshot(Convert.ToInt64(dd.Header.Id), userId.Value, ketLuan,
                    string.IsNullOrEmpty(ghiChu) ? null : ghiChu, vm.ChiTiet, kyVongDuyet);

                Cls_Log.WriteAudit(userId, "DuyetDanhGia", "DanhGia", Convert.ToInt64(dd.Header.Id),
                    "KetLuanDeXuat=" + kq.KetLuanDeXuat + "; KetLuanDuyet=" + ketLuan
                    + "; Override=" + (ketLuan != kq.KetLuanDeXuat) + "; PhienBanTieuChi=" + dd.Header.PhienBanTieuChi
                    + "; GhiChu=" + ghiChu);

                TempData["ThongBao"] = "Đã duyệt kết luận: " + KetLuanDanhGia.TenHienThi(ketLuan) + ".";
                return RedirectToAction("KetQua", new { danhGiaId });
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.Duyet loi: " + ex);
                TempData["Loi"] = LoiChoNguoiDung(ex);
                return RedirectToAction("KetQua", new { danhGiaId });
            }
        }

        // ================================================================ BienBan / XuatWord

        [HttpGet]
        public ActionResult BienBan(string danhGiaId)
        {
            try
            {
                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return loi;
                ViewBag.XuatWord = false;
                return View(TaoViewModel(dd));
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.BienBan loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi tạo biên bản.");
            }
        }

        /// <summary>HTML-as-.doc: render view BienBan thanh chuoi HTML, tra ve application/msword.</summary>
        [HttpGet]
        public ActionResult XuatWord(string danhGiaId)
        {
            try
            {
                ActionResult loi;
                var dd = LoadCoQuyen(danhGiaId, out loi);
                if (dd == null) return loi;

                var vm = TaoViewModel(dd);
                ViewBag.XuatWord = true;
                string html = RenderViewToString("BienBan", vm);

                var tenFile = "BienBan_" + Regex.Replace(dd.Header.MaHoSo ?? dd.Header.Id, @"[^A-Za-z0-9_\-]", "_") + ".doc";
                var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(html)).ToArray();

                Cls_Log.WriteAudit(ClaimsHelper.UserId, "XuatBienBanWord", "DanhGia", Convert.ToInt64(dd.Header.Id), tenFile);
                // File(...) voi fileDownloadName -> Content-Disposition: attachment; filename=...
                return File(bytes, "application/msword", tenFile);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.XuatWord loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi xuất biên bản Word.");
            }
        }

        private string RenderViewToString(string viewName, object model)
        {
            ViewData.Model = model;
            using (var sw = new StringWriter())
            {
                var result = ViewEngines.Engines.FindView(ControllerContext, viewName, null);
                if (result.View == null) throw new InvalidOperationException("Không tìm thấy view " + viewName);
                var ctx = new ViewContext(ControllerContext, result.View, ViewData, TempData, sw);
                result.View.Render(ctx, sw);
                result.ViewEngine.ReleaseView(ControllerContext, result.View);
                return sw.ToString();
            }
        }

        // ================================================================ LichSu

        [HttpGet]
        public ActionResult LichSu(string phuongAnId)
        {
            try
            {
                long paId;
                if (!TryId(phuongAnId, out paId)) return HttpNotFound();
                long? donViId;
                string trangThaiPA;
                var vm = _sql.GetLichSu(paId, out donViId, out trangThaiPA);
                if (vm == null) return HttpNotFound();
                if (!CoQuyenDonVi(donViId)) return new HttpStatusCodeResult(403);

                ViewBag.TrangThaiPhuongAn = trangThaiPA;
                ViewBag.CoQuyenDanhGia = CoVaiTro(RoleDanhGia);
                ViewBag.CoDanhGiaDangMo = vm.CacLan.Any(l => l.TrangThai != TrangThaiDanhGia.DaDuyet && l.TrangThai != TrangThaiDanhGia.TraBoSung);
                return View(vm);
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DanhGia.LichSu loi: " + ex);
                return new HttpStatusCodeResult(500, "Lỗi tải lịch sử đánh giá.");
            }
        }
    }
}
