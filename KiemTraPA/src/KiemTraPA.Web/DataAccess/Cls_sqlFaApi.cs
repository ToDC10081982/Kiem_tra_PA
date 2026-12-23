using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Truy cap du lieu cho API /api/fa/* - chi goi cac SP rieng trong
    /// database\24_sp_fa_api.sql (khong dung lai SP cu coi DonViId NULL = tat ca).
    /// </summary>
    public class Cls_sqlFaApi
    {
        private static object V(object o) => o ?? DBNull.Value;
        private static object VS(string s) => string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();
        private static object VD(DateTime? d) => d.HasValue ? (object)d.Value : DBNull.Value;

        private static SqlParameter PLaAdmin(FaTaiKhoan tk) =>
            new SqlParameter("@LaAdmin", SqlDbType.Bit) { Value = tk.LaAdmin };

        private static SqlParameter PDonVi(long? donViId) =>
            new SqlParameter("@DonViId", SqlDbType.BigInt) { Value = donViId.HasValue ? (object)donViId.Value : DBNull.Value };

        /// <summary>Tra ve danh sach (toi da 2) tai khoan anh xa voi ten cong FA.</summary>
        public List<FaTaiKhoan> TaiKhoanTheoTenFa(string faTenDangNhap)
        {
            var dt = Cls_ConnData.ExecuteDataTable("sp_FaApi_TaiKhoan_GetByFa",
                new SqlParameter("@FaTenDangNhap", SqlDbType.NVarChar, 100) { Value = faTenDangNhap });
            var kq = new List<FaTaiKhoan>();
            foreach (DataRow r in dt.Rows)
            {
                kq.Add(new FaTaiKhoan
                {
                    Id = Convert.ToInt64(r["Id"]),
                    HoTen = r["HoTen"] as string,
                    TenDangNhap = r["TenDangNhap"] as string,
                    VaiTro = r["VaiTro"] as string,
                    DonViId = r["DonViId"] == DBNull.Value ? (long?)null : Convert.ToInt64(r["DonViId"]),
                    TenDonVi = r["TenDonVi"] as string,
                    HieuLuc = r["HieuLuc"] != DBNull.Value && Convert.ToBoolean(r["HieuLuc"])
                });
            }
            return kq;
        }

        /// <summary>Tim don vi theo Id/Ma/Ten. Tra 0, 1 hoac 2 dong (2 = mo ho).</summary>
        public DataTable DonViResolve(string giaTri)
        {
            return Cls_ConnData.ExecuteDataTable("sp_FaApi_DonVi_Resolve",
                new SqlParameter("@GiaTri", SqlDbType.NVarChar, 255) { Value = V(giaTri) });
        }

        public DataSet HoSoDanhSach(FaTaiKhoan tk, long? donViId, string tuKhoaDaEscape, string doiDaEscape,
            string trangThai, string ketLuan, DateTime? tuNgay, DateTime? denNgay, int gioiHan)
        {
            return Cls_ConnData.ExecuteDataSet("sp_FaApi_HoSo_GetList",
                PLaAdmin(tk), PDonVi(donViId),
                new SqlParameter("@TuKhoa", SqlDbType.NVarChar, 200) { Value = VS(tuKhoaDaEscape) },
                new SqlParameter("@Doi", SqlDbType.NVarChar, 255) { Value = VS(doiDaEscape) },
                new SqlParameter("@TrangThai", SqlDbType.NVarChar, 30) { Value = VS(trangThai) },
                new SqlParameter("@KetLuan", SqlDbType.NVarChar, 30) { Value = VS(ketLuan) },
                new SqlParameter("@TuNgay", SqlDbType.DateTime) { Value = VD(tuNgay) },
                new SqlParameter("@DenNgay", SqlDbType.DateTime) { Value = VD(denNgay) },
                new SqlParameter("@GioiHan", SqlDbType.Int) { Value = gioiHan });
        }

        public DataSet HoSoChiTiet(FaTaiKhoan tk, long? donViId, string maHoSo)
        {
            return Cls_ConnData.ExecuteDataSet("sp_FaApi_HoSo_GetByMa",
                PLaAdmin(tk), PDonVi(donViId),
                new SqlParameter("@MaHoSo", SqlDbType.NVarChar, 50) { Value = V(maHoSo) });
        }

        public DataSet TieuChiDanhSach(string ma, string tuKhoaDaEscape, string nhom, string muc, string nguonDaEscape, int gioiHan)
        {
            return Cls_ConnData.ExecuteDataSet("sp_FaApi_TieuChi_GetList",
                new SqlParameter("@Ma", SqlDbType.NVarChar, 30) { Value = VS(ma) },
                new SqlParameter("@TuKhoa", SqlDbType.NVarChar, 200) { Value = VS(tuKhoaDaEscape) },
                new SqlParameter("@Nhom", SqlDbType.NVarChar, 10) { Value = VS(nhom) },
                new SqlParameter("@Muc", SqlDbType.NVarChar, 20) { Value = VS(muc) },
                new SqlParameter("@Nguon", SqlDbType.NVarChar, 50) { Value = VS(nguonDaEscape) },
                new SqlParameter("@GioiHan", SqlDbType.Int) { Value = gioiHan });
        }

        public DataSet ThongKe(FaTaiKhoan tk, long? donViId, string theo, DateTime? tuNgay, DateTime? denNgay)
        {
            return Cls_ConnData.ExecuteDataSet("sp_FaApi_ThongKe",
                PLaAdmin(tk), PDonVi(donViId),
                new SqlParameter("@Theo", SqlDbType.NVarChar, 20) { Value = V(theo) },
                new SqlParameter("@TuNgay", SqlDbType.DateTime) { Value = VD(tuNgay) },
                new SqlParameter("@DenNgay", SqlDbType.DateTime) { Value = VD(denNgay) });
        }

        public DataSet NapTheoPlan(string planId)
        {
            return Cls_ConnData.ExecuteDataSet("sp_FaApi_Nap_GetByPlan",
                new SqlParameter("@PlanId", SqlDbType.NVarChar, 100) { Value = planId });
        }

        /// <summary>Goi sp_FaApi_Nap_TaoHoSo (1 transaction). Tra RS1..RS3 (xem SP). Co dieu kien (truy cap tu xa,
        /// USB, nha thau) da duoc caller chon gia tri than trong khi nguoi gui khong khai.</summary>
        public DataSet NapTaoHoSo(string planId, long taiKhoanId, long donViId, string nguon, string tenDoi, string loaiDoi,
            string tenCongViec, string diaDiem, DateTime tuLuc, DateTime denLuc, string loaiHeThong, string keHoachTomTat,
            bool truyCapTuXa, bool suDungUsb, string nhaThauDoiTac, string payloadSha256, List<FaTepNap> tep)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("ThuTu", typeof(int));
            tvp.Columns.Add("TenFile", typeof(string));
            tvp.Columns.Add("TenLuu", typeof(string));
            tvp.Columns.Add("LoaiFile", typeof(string));
            tvp.Columns.Add("Sha256", typeof(string));
            tvp.Columns.Add("KichThuoc", typeof(long));
            for (int i = 0; i < tep.Count; i++)
            {
                var t = tep[i];
                tvp.Rows.Add(i + 1, t.TenGoc, t.TenLuu, t.LoaiFile, t.Sha256, t.KichThuoc);
            }

            return Cls_ConnData.ExecuteDataSet("sp_FaApi_Nap_TaoHoSo",
                new SqlParameter("@PlanId", SqlDbType.NVarChar, 100) { Value = planId },
                new SqlParameter("@TaiKhoanId", SqlDbType.BigInt) { Value = taiKhoanId },
                new SqlParameter("@DonViId", SqlDbType.BigInt) { Value = donViId },
                new SqlParameter("@Nguon", SqlDbType.NVarChar, 20) { Value = V(nguon) },
                new SqlParameter("@TenDoi", SqlDbType.NVarChar, 255) { Value = V(tenDoi) },
                new SqlParameter("@LoaiDoi", SqlDbType.NVarChar, 20) { Value = V(loaiDoi) },
                new SqlParameter("@TenCongViec", SqlDbType.NVarChar, 500) { Value = V(tenCongViec) },
                new SqlParameter("@DiaDiem", SqlDbType.NVarChar, 500) { Value = VS(diaDiem) },
                new SqlParameter("@TuLuc", SqlDbType.DateTime) { Value = tuLuc },
                new SqlParameter("@DenLuc", SqlDbType.DateTime) { Value = denLuc },
                new SqlParameter("@LoaiHeThong", SqlDbType.NVarChar, 10) { Value = V(loaiHeThong) },
                new SqlParameter("@KeHoachTomTat", SqlDbType.NVarChar, -1) { Value = VS(keHoachTomTat) },
                new SqlParameter("@TruyCapTuXa", SqlDbType.Bit) { Value = truyCapTuXa },
                new SqlParameter("@SuDungUSB", SqlDbType.Bit) { Value = suDungUsb },
                new SqlParameter("@NhaThauDoiTac", SqlDbType.NVarChar, 500) { Value = VS(nhaThauDoiTac) },
                new SqlParameter("@PayloadSha256", SqlDbType.Char, 64) { Value = V(payloadSha256) },
                new SqlParameter("@Tep", SqlDbType.Structured) { TypeName = "dbo.tt_FaApi_Tep", Value = tvp });
        }
    }
}
