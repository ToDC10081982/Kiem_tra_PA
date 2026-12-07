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
        /// <summary>sp_BaoCao_ThongKeTheoDonVi.</summary>
        public static DataTable GetThongKeTheoDonVi(DateTime tuNgay, DateTime denNgay)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay)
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

        /// <summary>sp_BaoCao_ChiTietViPham - dung cho bang chi tiet tren man hinh va xuat Excel.</summary>
        public static DataTable GetChiTietViPham(DateTime tuNgay, DateTime denNgay, string mucDo, string nhom)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@MucDo", string.IsNullOrWhiteSpace(mucDo) ? (object)DBNull.Value : mucDo.Trim()),
                new SqlParameter("@Nhom", string.IsNullOrWhiteSpace(nhom) ? (object)DBNull.Value : nhom.Trim())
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
