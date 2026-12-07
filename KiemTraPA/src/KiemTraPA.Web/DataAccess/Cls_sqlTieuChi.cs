using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho bang dbo.TieuChi. Goi stored procedure sp_TieuChi_*
    /// (database\11_sp_tieuchi.sql) qua Cls_ConnData, khong noi chuoi SQL.
    /// </summary>
    public class Cls_sqlTieuChi
    {
        public List<TieuChiEntity> GetList(string nhom, string nguonApDung, bool? hieuLuc)
        {
            var ps = new[]
            {
                // string.IsNullOrEmpty (khong chi ?? DBNull.Value): dropdown "-- Tat ca --"
                // gui chuoi RONG "" (khong phai null) - neu khong coi rong = khong loc, SP
                // se loc dung literal '' va tra ve 0 dong (loi da xac nhan thuc te o day).
                new SqlParameter("@Nhom", string.IsNullOrEmpty(nhom) ? (object)DBNull.Value : nhom),
                new SqlParameter("@NguonApDung", string.IsNullOrEmpty(nguonApDung) ? (object)DBNull.Value : nguonApDung),
                new SqlParameter("@HieuLuc", hieuLuc.HasValue ? (object)hieuLuc.Value : DBNull.Value)
            };

            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_TieuChi_GetList", ps);
            return Map(dt);
        }

        public List<TieuChiEntity> GetActive()
        {
            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_TieuChi_GetActive");
            return Map(dt);
        }

        public TieuChiEntity GetById(long id)
        {
            var ps = new[] { new SqlParameter("@Id", id) };
            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_TieuChi_GetById", ps);
            var list = Map(dt);
            return list.Count > 0 ? list[0] : null;
        }

        /// <summary>Them moi Tieu chi. Tra ve Id ban ghi moi.</summary>
        public long Insert(TieuChiViewModel m)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

            var ps = new[]
            {
                new SqlParameter("@Ma", m.Ma),
                new SqlParameter("@Nhom", m.Nhom),
                new SqlParameter("@TenNhom", (object)m.TenNhom ?? DBNull.Value),
                new SqlParameter("@NoiDung", m.NoiDung),
                new SqlParameter("@DieuKhoanCanCu", (object)m.DieuKhoanCanCu ?? DBNull.Value),
                new SqlParameter("@NguonApDung", m.NguonApDung),
                new SqlParameter("@MucDoMacDinh", m.MucDoMacDinh),
                new SqlParameter("@DeXuat", m.DeXuat),
                new SqlParameter("@DieuKienApDung", (object)m.DieuKienApDung ?? DBNull.Value),
                new SqlParameter("@ThuTu", m.ThuTu),
                pNewId
            };

            Cls_ConnData.ExecuteNonQueryWithOutput("sp_TieuChi_Insert", ps, null);
            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }

        /// <summary>Cap nhat Tieu chi (khong doi Ma/Nhom - coi la dinh danh co dinh).</summary>
        public void Update(long id, TieuChiViewModel m)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@TenNhom", (object)m.TenNhom ?? DBNull.Value),
                new SqlParameter("@NoiDung", m.NoiDung),
                new SqlParameter("@DieuKhoanCanCu", (object)m.DieuKhoanCanCu ?? DBNull.Value),
                new SqlParameter("@NguonApDung", m.NguonApDung),
                new SqlParameter("@MucDoMacDinh", m.MucDoMacDinh),
                new SqlParameter("@DeXuat", m.DeXuat),
                new SqlParameter("@DieuKienApDung", (object)m.DieuKienApDung ?? DBNull.Value),
                new SqlParameter("@ThuTu", m.ThuTu)
            };

            Cls_ConnData.ExecuteNonQuery("sp_TieuChi_Update", ps);
        }

        public void SetHieuLuc(long id, bool hieuLuc)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@HieuLuc", hieuLuc)
            };

            Cls_ConnData.ExecuteNonQuery("sp_TieuChi_SetHieuLuc", ps);
        }

        private static List<TieuChiEntity> Map(DataTable dt)
        {
            var result = new List<TieuChiEntity>();
            foreach (DataRow row in dt.Rows)
            {
                result.Add(new TieuChiEntity
                {
                    Id = Convert.ToInt64(row["Id"]),
                    Ma = row["Ma"] == DBNull.Value ? null : row["Ma"].ToString(),
                    Nhom = row["Nhom"] == DBNull.Value ? null : row["Nhom"].ToString(),
                    TenNhom = row["TenNhom"] == DBNull.Value ? null : row["TenNhom"].ToString(),
                    NoiDung = row["NoiDung"] == DBNull.Value ? null : row["NoiDung"].ToString(),
                    DieuKhoanCanCu = row["DieuKhoanCanCu"] == DBNull.Value ? null : row["DieuKhoanCanCu"].ToString(),
                    NguonApDung = row["NguonApDung"] == DBNull.Value ? null : row["NguonApDung"].ToString(),
                    MucDoMacDinh = row["MucDoMacDinh"] == DBNull.Value ? null : row["MucDoMacDinh"].ToString(),
                    DeXuat = row["DeXuat"] != DBNull.Value && Convert.ToBoolean(row["DeXuat"]),
                    DieuKienApDung = row["DieuKienApDung"] == DBNull.Value ? null : row["DieuKienApDung"].ToString(),
                    ThuTu = row["ThuTu"] == DBNull.Value ? 0 : Convert.ToInt32(row["ThuTu"]),
                    PhienBan = row["PhienBan"] == DBNull.Value ? 1 : Convert.ToInt32(row["PhienBan"]),
                    HieuLuc = row["HieuLuc"] != DBNull.Value && Convert.ToBoolean(row["HieuLuc"])
                });
            }
            return result;
        }
    }
}
