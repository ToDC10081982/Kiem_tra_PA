using System;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho module Dashboard. Tat ca thao tac qua stored
    /// procedure (database\16_sp_dashboard.sql). Tra ve DataTable - viec anh xa
    /// sang ViewModel/DTO thuc hien o DashboardController.
    /// </summary>
    public static class Cls_sqlDashboard
    {
        /// <summary>sp_Dashboard_GetKPI - tra ve 1 dong KPI.</summary>
        public static DataTable GetKPI(DateTime tuNgay, DateTime denNgay, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_GetKPI", ps);
        }

        /// <summary>sp_Dashboard_GetSapDenHan - top N ho so sap den han chua duyet.</summary>
        public static DataTable GetSapDenHan(int soLuong, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@SoLuong", soLuong),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_GetSapDenHan", ps);
        }

        /// <summary>sp_Dashboard_PhanBoMucViPham - 1 dong tong SoNghiemTrong/SoNang/SoNhe.</summary>
        public static DataTable GetPhanBoMucViPham(DateTime tuNgay, DateTime denNgay, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_PhanBoMucViPham", ps);
        }

        /// <summary>sp_Dashboard_XuHuongTheoThang - 1 dong / thang co danh gia.</summary>
        public static DataTable GetXuHuongTheoThang(int soThang, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@SoThang", soThang),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_XuHuongTheoThang", ps);
        }

        /// <summary>sp_Dashboard_TopDoiViPham - top N doi vi pham nhieu nhat.</summary>
        public static DataTable GetTopDoiViPham(DateTime tuNgay, DateTime denNgay, int soLuong, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@SoLuong", soLuong),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_TopDoiViPham", ps);
        }

        /// <summary>sp_Dashboard_PhanBoITOT - dem PhuongAn theo LoaiHeThong.</summary>
        public static DataTable GetPhanBoITOT(DateTime tuNgay, DateTime denNgay, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            return Cls_ConnData.ExecuteDataTable("sp_Dashboard_PhanBoITOT", ps);
        }

        // Danh muc DonVi cho dropdown loc: dung Cls_DanhMuc.GetDonViList() (Helpers/Cls_DanhMuc.cs),
        // KHONG tu truy van rieng o day - xem DashboardController.BuildDonViOptions().
    }
}
