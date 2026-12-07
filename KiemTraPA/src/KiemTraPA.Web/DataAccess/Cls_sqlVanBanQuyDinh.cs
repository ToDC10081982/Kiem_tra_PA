using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho bang dbo.VanBanQuyDinh. Goi stored procedure
    /// sp_VanBanQuyDinh_* (database\12_sp_vanban.sql) qua Cls_ConnData.
    /// </summary>
    public class Cls_sqlVanBanQuyDinh
    {
        public List<VanBanQuyDinhEntity> GetList()
        {
            DataTable dt = Cls_ConnData.ExecuteDataTable("sp_VanBanQuyDinh_GetList");

            var result = new List<VanBanQuyDinhEntity>();
            foreach (DataRow row in dt.Rows)
            {
                result.Add(new VanBanQuyDinhEntity
                {
                    Id = Convert.ToInt64(row["Id"]),
                    Ma = row["Ma"] == DBNull.Value ? null : row["Ma"].ToString(),
                    TenVanBan = row["TenVanBan"] == DBNull.Value ? null : row["TenVanBan"].ToString(),
                    SoHieu = row["SoHieu"] == DBNull.Value ? null : row["SoHieu"].ToString(),
                    NgayHieuLuc = row["NgayHieuLuc"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["NgayHieuLuc"]),
                    DuongDanFile = row["DuongDanFile"] == DBNull.Value ? null : row["DuongDanFile"].ToString()
                });
            }
            return result;
        }

        /// <summary>Them moi hoac cap nhat theo Ma (UNIQUE). Tra ve Id ban ghi sau khi luu.</summary>
        public long Upsert(VanBanQuyDinhViewModel m)
        {
            var pId = new SqlParameter("@Id", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

            var ps = new[]
            {
                new SqlParameter("@Ma", m.Ma),
                new SqlParameter("@TenVanBan", m.TenVanBan),
                new SqlParameter("@SoHieu", (object)m.SoHieu ?? DBNull.Value),
                new SqlParameter("@NgayHieuLuc", m.GetNgayHieuLuc().HasValue ? (object)m.GetNgayHieuLuc().Value : DBNull.Value),
                new SqlParameter("@DuongDanFile", (object)m.DuongDanFile ?? DBNull.Value),
                pId
            };

            Cls_ConnData.ExecuteNonQueryWithOutput("sp_VanBanQuyDinh_Upsert", ps, null);
            return pId.Value == DBNull.Value ? 0 : Convert.ToInt64(pId.Value);
        }
    }
}
