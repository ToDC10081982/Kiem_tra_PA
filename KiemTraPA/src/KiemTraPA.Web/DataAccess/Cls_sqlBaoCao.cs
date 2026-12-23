using System;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho module Bao cao thong ke. Tat ca thao tac qua
    /// stored procedure (database\17_sp_baocao.sql). Tra ve DataTable - viec
    /// anh xa sang ViewModel/DTO thuc hien o BaoCaoController.
    /// </summary>
    public static class Cls_sqlBaoCao
    {
        /// <summary>
        /// sp_BaoCao_ThongKeTheoDonVi. T2 (23_fix_baocao_donvi.sql): them @DonViId - NULL = tat ca
        /// don vi (CHI Admin duoc truyen NULL, caller BaoCaoController tu ep don vi cua nguoi dung).
        /// </summary>
        public static DataTable GetThongKeTheoDonVi(DateTime tuNgay, DateTime denNgay, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_BaoCao_ThongKeTheoDonVi", ps);
        }

        /// <summary>sp_BaoCao_ThongKeTheoDoiCongTac.</summary>
        public static DataTable GetThongKeTheoDoiCongTac(DateTime tuNgay, DateTime denNgay, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_BaoCao_ThongKeTheoDoiCongTac", ps);
        }

        /// <summary>
        /// sp_BaoCao_ChiTietViPham - dung cho bang chi tiet tren man hinh va xuat Excel. T2
        /// (23_fix_baocao_donvi.sql): them @DonViId/@DoiCongTacId (loc theo Id thay vi theo TEN don
        /// vi o tang ung dung nhu truoc), ket qua co them cot DonViId, DoiCongTacId.
        /// </summary>
        public static DataTable GetChiTietViPham(DateTime tuNgay, DateTime denNgay, string mucDo, string nhom, long? donViId, long? doiCongTacId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@MucDo", string.IsNullOrWhiteSpace(mucDo) ? (object)DBNull.Value : mucDo.Trim()),
                new SqlParameter("@Nhom", string.IsNullOrWhiteSpace(nhom) ? (object)DBNull.Value : nhom.Trim()),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                new SqlParameter("@DoiCongTacId", doiCongTacId.HasValue ? (object)doiCongTacId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_BaoCao_ChiTietViPham", ps);
        }

        // Danh muc DonVi cho dropdown loc: dung Cls_DanhMuc.GetDonViList() (Helpers/Cls_DanhMuc.cs),
        // KHONG tu truy van rieng o day - xem BaoCaoController.BuildDonViOptions().

        /// <summary>sp_BaoCao_GetDoiCongTacList - danh muc Doi cong tac cho dropdown loc (tuy chon theo DonViId).</summary>
        public static DataTable GetDoiCongTacList(long? donViId)
        {
            var ps = new[] { new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value) };
            return Cls_ConnData.ExecuteDataTable("sp_BaoCao_GetDoiCongTacList", ps);
        }
    }
}
