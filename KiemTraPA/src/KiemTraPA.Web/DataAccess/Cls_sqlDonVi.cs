using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho bang DonVi. Goi stored procedure, khong noi chuoi SQL.
    /// </summary>
    public class Cls_sqlDonVi
    {
        /// <summary>Lay danh sach don vi (danh muc quan tri / dropdown).</summary>
        public List<DonViEntity> GetList(bool? chiLayHieuLuc = null)
        {
            var ps = new[]
            {
                new SqlParameter("@ChiLayHieuLuc", chiLayHieuLuc.HasValue ? (object)chiLayHieuLuc.Value : DBNull.Value)
            };

            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_DonVi_GetList", ps);

            var result = new List<DonViEntity>();
            foreach (DataRow row in dt.Rows)
            {
                result.Add(new DonViEntity
                {
                    Id = Convert.ToInt64(row["Id"]),
                    Ma = row["Ma"] == DBNull.Value ? null : row["Ma"].ToString(),
                    Ten = row["Ten"] == DBNull.Value ? null : row["Ten"].ToString(),
                    CapDonVi = row["CapDonVi"] == DBNull.Value ? null : row["CapDonVi"].ToString(),
                    HieuLuc = row["HieuLuc"] != DBNull.Value && Convert.ToBoolean(row["HieuLuc"])
                });
            }
            return result;
        }

        /// <summary>Them moi (id null/0) hoac cap nhat Don vi. Tra ve Id ban ghi.</summary>
        public long Upsert(long? id, string ma, string ten, string capDonVi, bool hieuLuc)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

            var ps = new[]
            {
                new SqlParameter("@Id", id.HasValue ? (object)id.Value : DBNull.Value),
                new SqlParameter("@Ma", (object)ma ?? DBNull.Value),
                new SqlParameter("@Ten", ten ?? string.Empty),
                new SqlParameter("@CapDonVi", (object)capDonVi ?? DBNull.Value),
                new SqlParameter("@HieuLuc", hieuLuc),
                pNewId
            };

            Cls_ConnData.ExecuteNonQueryWithOutput("sp_DonVi_Upsert", ps, null);

            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }
    }
}
