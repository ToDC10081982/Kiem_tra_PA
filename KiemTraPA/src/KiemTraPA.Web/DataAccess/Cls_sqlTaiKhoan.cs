using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho bang TaiKhoan. Goi stored procedure, khong noi chuoi SQL.
    /// </summary>
    public class Cls_sqlTaiKhoan
    {
        /// <summary>Danh sach tai khoan cho man hinh quan tri (Controller khong tra MatKhauHash/Salt ra JSON).</summary>
        public List<TaiKhoanEntity> GetList(long? donViId, bool? chiLayHieuLuc)
        {
            var ps = new[]
            {
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                new SqlParameter("@ChiLayHieuLuc", chiLayHieuLuc.HasValue ? (object)chiLayHieuLuc.Value : DBNull.Value)
            };
            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_TaiKhoan_GetList", ps);

            return dt.AsEnumerable().Select(MapRow).ToList();
        }

        /// <summary>Doi vai tro / don vi cua 1 tai khoan. Chi Admin duoc goi (kiem tra o Controller).</summary>
        public void UpdateVaiTro(long id, string vaiTro, long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@VaiTro", vaiTro ?? string.Empty),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            Cls_ConnData.ExecuteNonQuery("sp_TaiKhoan_UpdateVaiTro", ps);
        }

        /// <summary>Dat lai mat khau cho 1 tai khoan (hash/salt da tinh san o Controller bang ClaimsHelper).</summary>
        public void UpdatePassword(long id, string matKhauHash, string matKhauSalt)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@MatKhauHash", matKhauHash ?? string.Empty),
                new SqlParameter("@MatKhauSalt", matKhauSalt ?? string.Empty)
            };
            Cls_ConnData.ExecuteNonQuery("sp_TaiKhoan_UpdatePassword", ps);
        }

        /// <summary>Lay tai khoan theo ten dang nhap, dung cho man hinh dang nhap. Tra null neu khong tim thay.</summary>
        public TaiKhoanEntity GetByTenDangNhap(string tenDangNhap)
        {
            var ps = new[] { new SqlParameter("@TenDangNhap", tenDangNhap ?? string.Empty) };
            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_TaiKhoan_GetByTenDangNhap", ps);

            if (dt.Rows.Count == 0) return null;

            return MapRow(dt.Rows[0]);
        }

        /// <summary>Tao tai khoan moi. Tra ve Id vua tao (BIGINT).</summary>
        public long Insert(string hoTen, string email, string tenDangNhap, string matKhauHash, string matKhauSalt, string vaiTro, long? donViId)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

            var ps = new[]
            {
                new SqlParameter("@HoTen", hoTen ?? string.Empty),
                new SqlParameter("@Email", email ?? string.Empty),
                new SqlParameter("@TenDangNhap", tenDangNhap ?? string.Empty),
                new SqlParameter("@MatKhauHash", matKhauHash ?? string.Empty),
                new SqlParameter("@MatKhauSalt", matKhauSalt ?? string.Empty),
                new SqlParameter("@VaiTro", vaiTro ?? string.Empty),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                pNewId
            };

            Cls_ConnData.ExecuteNonQueryWithOutput("sp_TaiKhoan_Insert", ps, null);

            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }

        /// <summary>Khoa (HieuLuc = 0) hoac mo khoa (HieuLuc = 1) tai khoan.</summary>
        public void UpdateHieuLuc(long id, bool hieuLuc)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@HieuLuc", hieuLuc)
            };

            Cls_ConnData.ExecuteNonQuery("sp_TaiKhoan_UpdateHieuLuc", ps);
        }

        private static TaiKhoanEntity MapRow(DataRow row)
        {
            return new TaiKhoanEntity
            {
                Id = Convert.ToInt64(row["Id"]),
                HoTen = row["HoTen"] == DBNull.Value ? null : row["HoTen"].ToString(),
                Email = row["Email"] == DBNull.Value ? null : row["Email"].ToString(),
                TenDangNhap = row["TenDangNhap"] == DBNull.Value ? null : row["TenDangNhap"].ToString(),
                MatKhauHash = row["MatKhauHash"] == DBNull.Value ? null : row["MatKhauHash"].ToString(),
                MatKhauSalt = row["MatKhauSalt"] == DBNull.Value ? null : row["MatKhauSalt"].ToString(),
                VaiTro = row["VaiTro"] == DBNull.Value ? null : row["VaiTro"].ToString(),
                DonViId = row["DonViId"] == DBNull.Value ? (long?)null : Convert.ToInt64(row["DonViId"]),
                TenDonVi = row.Table.Columns.Contains("TenDonVi") && row["TenDonVi"] != DBNull.Value ? row["TenDonVi"].ToString() : null,
                HieuLuc = row["HieuLuc"] != DBNull.Value && Convert.ToBoolean(row["HieuLuc"]),
                NgayTao = row["NgayTao"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(row["NgayTao"])
            };
        }
    }
}
