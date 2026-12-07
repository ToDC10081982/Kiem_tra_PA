using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Cac ham lay danh muc dung chung cho dropdown/select2 trong toan he thong.
    /// Cac agent khac goi lai cac ham nay thay vi tu viet query danh muc rieng.
    /// </summary>
    public static class Cls_DanhMuc
    {
        /// <summary>
        /// Danh sach Don vi (chi lay don vi con hieu luc) dung cho dropdown.
        /// </summary>
        public static List<SelectListItem> GetDonViList(bool chiLayHieuLuc = true)
        {
            var result = new List<SelectListItem>();

            var ps = new[] { new SqlParameter("@ChiLayHieuLuc", chiLayHieuLuc) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_DonVi_GetList", ps);

            foreach (System.Data.DataRow row in dt.Rows)
            {
                result.Add(new SelectListItem
                {
                    Value = row["Id"].ToString(),
                    Text = row["Ten"].ToString()
                });
            }

            return result;
        }

        /// <summary>
        /// Danh sach Vai tro tai khoan dung cho dropdown quan tri nguoi dung.
        /// Danh sach co dinh theo quy uoc he thong (TaiKhoan.VaiTro):
        /// 'Admin','NguoiDanhGia','LanhDaoDuyet'.
        /// </summary>
        public static List<SelectListItem> GetVaiTroList()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = "Admin", Text = "Quan tri he thong" },
                new SelectListItem { Value = "NguoiDanhGia", Text = "Nguoi danh gia" },
                new SelectListItem { Value = "LanhDaoDuyet", Text = "Lanh dao duyet" }
            };
        }

        /// <summary>
        /// Danh sach Loai doi cong tac dung cho dropdown (du phong cho module DoiCongTac
        /// cua agent khac tai su dung lai, theo quy uoc DoiCongTac.LoaiDoi).
        /// </summary>
        public static List<SelectListItem> GetLoaiDoiList()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = "NoiBo", Text = "Noi bo" },
                new SelectListItem { Value = "NhaThau", Text = "Nha thau" }
            };
        }
    }
}
