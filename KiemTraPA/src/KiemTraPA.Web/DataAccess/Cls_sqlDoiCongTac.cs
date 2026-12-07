using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho module Doi cong tac. Goi stored procedure trong
    /// database\13_sp_doicongtac.sql, khong noi chuoi SQL.
    /// </summary>
    public class Cls_sqlDoiCongTac
    {
        /// <summary>Danh sach doi cong tac (man quan tri / dropdown man Phuong An).</summary>
        public List<DoiCongTacEntity> GetList(bool? chiLayHieuLuc = null, long? donViId = null, string loaiDoi = null, string tuKhoa = null)
        {
            var ps = new[]
            {
                new SqlParameter("@ChiLayHieuLuc", chiLayHieuLuc.HasValue ? (object)chiLayHieuLuc.Value : DBNull.Value),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                // string.IsNullOrEmpty (khong chi ?? DBNull.Value): tham so loc tu dropdown
                // "-- Tat ca --" gui len la chuoi RONG "" (khong phai null) - neu khong coi
                // chuoi rong = khong loc, SP se loc dung literal '' va tra ve 0 dong.
                new SqlParameter("@LoaiDoi", string.IsNullOrEmpty(loaiDoi) ? (object)DBNull.Value : loaiDoi),
                new SqlParameter("@TuKhoa", string.IsNullOrEmpty(tuKhoa) ? (object)DBNull.Value : tuKhoa)
            };
            var dt = Cls_ConnData.ExecuteDataTable("sp_DoiCongTac_GetList", ps);
            return MapList(dt);
        }

        /// <summary>1 doi cong tac theo Id (man sua). Null neu khong tim thay.</summary>
        public DoiCongTacEntity GetById(long id)
        {
            var ps = new[] { new SqlParameter("@Id", id) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_DoiCongTac_GetById", ps);
            var list = MapList(dt);
            return list.Count > 0 ? list[0] : null;
        }

        private static List<DoiCongTacEntity> MapList(DataTable dt)
        {
            var result = new List<DoiCongTacEntity>();
            foreach (DataRow row in dt.Rows)
            {
                result.Add(new DoiCongTacEntity
                {
                    Id = Convert.ToInt64(row["Id"]),
                    Ten = row["Ten"] == DBNull.Value ? null : row["Ten"].ToString(),
                    DonViId = row["DonViId"] == DBNull.Value ? (long?)null : Convert.ToInt64(row["DonViId"]),
                    TenDonVi = row["TenDonVi"] == DBNull.Value ? null : row["TenDonVi"].ToString(),
                    TruongDoi = row["TruongDoi"] == DBNull.Value ? null : row["TruongDoi"].ToString(),
                    SoNguoi = row["SoNguoi"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["SoNguoi"]),
                    LoaiDoi = row["LoaiDoi"] == DBNull.Value ? null : row["LoaiDoi"].ToString(),
                    DienThoai = row["DienThoai"] == DBNull.Value ? null : row["DienThoai"].ToString(),
                    HieuLuc = row["HieuLuc"] != DBNull.Value && Convert.ToBoolean(row["HieuLuc"]),
                    NgayTao = row["NgayTao"] == DBNull.Value ? "" : Convert.ToDateTime(row["NgayTao"]).ToString("dd/MM/yyyy HH:mm")
                });
            }
            return result;
        }

        /// <summary>Tao doi cong tac moi. Tra ve Id ban ghi moi.</summary>
        public long Insert(string ten, long? donViId, string truongDoi, int? soNguoi, string loaiDoi, string dienThoai)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };
            var ps = new[]
            {
                new SqlParameter("@Ten", ten ?? string.Empty),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                new SqlParameter("@TruongDoi", (object)truongDoi ?? DBNull.Value),
                new SqlParameter("@SoNguoi", soNguoi.HasValue ? (object)soNguoi.Value : DBNull.Value),
                new SqlParameter("@LoaiDoi", loaiDoi ?? string.Empty),
                new SqlParameter("@DienThoai", (object)dienThoai ?? DBNull.Value),
                pNewId
            };
            Cls_ConnData.ExecuteNonQueryWithOutput("sp_DoiCongTac_Insert", ps, null);
            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }

        /// <summary>Sua thong tin doi cong tac (khong doi HieuLuc o day - xem SetHieuLuc).</summary>
        public void Update(long id, string ten, long? donViId, string truongDoi, int? soNguoi, string loaiDoi, string dienThoai)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@Ten", ten ?? string.Empty),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                new SqlParameter("@TruongDoi", (object)truongDoi ?? DBNull.Value),
                new SqlParameter("@SoNguoi", soNguoi.HasValue ? (object)soNguoi.Value : DBNull.Value),
                new SqlParameter("@LoaiDoi", loaiDoi ?? string.Empty),
                new SqlParameter("@DienThoai", (object)dienThoai ?? DBNull.Value)
            };
            Cls_ConnData.ExecuteNonQuery("sp_DoiCongTac_Update", ps);
        }

        /// <summary>Khoa/mo khoa doi cong tac.</summary>
        public void SetHieuLuc(long id, bool hieuLuc)
        {
            var ps = new[] { new SqlParameter("@Id", id), new SqlParameter("@HieuLuc", hieuLuc) };
            Cls_ConnData.ExecuteNonQuery("sp_DoiCongTac_SetHieuLuc", ps);
        }

        /// <summary>Danh sach nhan su cua 1 doi cong tac.</summary>
        public List<NhanSuDoiCongTacItem> GetNhanSu(long doiCongTacId)
        {
            var ps = new[] { new SqlParameter("@DoiCongTacId", doiCongTacId) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_DoiCongTac_NhanSu_GetByDoiId", ps);

            var result = new List<NhanSuDoiCongTacItem>();
            foreach (DataRow row in dt.Rows)
            {
                result.Add(new NhanSuDoiCongTacItem
                {
                    HoTen = row["HoTen"] == DBNull.Value ? null : row["HoTen"].ToString(),
                    ChucVu = row["ChucVu"] == DBNull.Value ? null : row["ChucVu"].ToString(),
                    SoCCCD = row["SoCCCD"] == DBNull.Value ? null : row["SoCCCD"].ToString()
                });
            }
            return result;
        }

        /// <summary>Thay toan bo danh sach nhan su cua 1 doi (xoa het, insert lai) qua TVP tt_DoiCongTac_NhanSu.</summary>
        public void ReplaceNhanSu(long doiCongTacId, IEnumerable<NhanSuDoiCongTacItem> nhanSu)
        {
            var dt = new DataTable();
            dt.Columns.Add("HoTen", typeof(string));
            dt.Columns.Add("ChucVu", typeof(string));
            dt.Columns.Add("SoCCCD", typeof(string));

            foreach (var n in nhanSu ?? new List<NhanSuDoiCongTacItem>())
            {
                if (n == null || string.IsNullOrWhiteSpace(n.HoTen)) continue;
                dt.Rows.Add(n.HoTen, (object)n.ChucVu ?? DBNull.Value, (object)n.SoCCCD ?? DBNull.Value);
            }

            var ps = new[]
            {
                new SqlParameter("@DoiCongTacId", doiCongTacId),
                new SqlParameter("@NhanSu", SqlDbType.Structured) { TypeName = "dbo.tt_DoiCongTac_NhanSu", Value = dt }
            };
            Cls_ConnData.ExecuteNonQuery("sp_DoiCongTac_NhanSu_ReplaceAll", ps);
        }
    }
}
