using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Lop truy cap du lieu cho module Ho so phuong an. Goi stored procedure trong
    /// database\14_sp_phuongan.sql, khong noi chuoi SQL.
    /// </summary>
    public class Cls_sqlPhuongAn
    {
        private const string DateFormat = "dd/MM/yyyy HH:mm";

        // ------------------------------------------------------------------ helpers
        private static string S(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) : null;
        private static string IdS(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt64(r[col]).ToString() : null;
        private static long? L(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt64(r[col]) : (long?)null;
        private static int I(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt32(r[col]) : 0;
        private static int? IN(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt32(r[col]) : (int?)null;
        private static bool B(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value && Convert.ToBoolean(r[col]);
        private static DateTime D(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]) : default(DateTime);
        private static string DS(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]).ToString(DateFormat) : "";
        private static DateTime? DN(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]) : (DateTime?)null;
        private static bool? BN(DataRow r, string col) => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToBoolean(r[col]) : (bool?)null;

        // ================================================================ GetList / GetById

        public List<PhuongAnListItem> GetList(long? doiCongTacId, DateTime? tuNgay, DateTime? denNgay, long? donViId,
            string trangThai, string ketLuan, string mucViPham)
        {
            var ps = new[]
            {
                new SqlParameter("@DoiCongTacId", doiCongTacId.HasValue ? (object)doiCongTacId.Value : DBNull.Value),
                new SqlParameter("@TuNgay", tuNgay.HasValue ? (object)tuNgay.Value : DBNull.Value),
                new SqlParameter("@DenNgay", denNgay.HasValue ? (object)denNgay.Value : DBNull.Value),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                // string.IsNullOrEmpty (khong chi ?? DBNull.Value): dropdown "-- Tat ca --"
                // gui chuoi RONG "" (khong phai null) - neu khong coi rong = khong loc, SP
                // se loc dung literal '' va tra ve 0 dong (da gap loi nay thuc te o TieuChi).
                new SqlParameter("@TrangThai", string.IsNullOrEmpty(trangThai) ? (object)DBNull.Value : trangThai),
                new SqlParameter("@KetLuan", string.IsNullOrEmpty(ketLuan) ? (object)DBNull.Value : ketLuan),
                new SqlParameter("@MucViPham", string.IsNullOrEmpty(mucViPham) ? (object)DBNull.Value : mucViPham)
            };
            var dt = Cls_ConnData.ExecuteDataTable("sp_PhuongAn_GetList", ps);

            var result = new List<PhuongAnListItem>();
            foreach (DataRow r in dt.Rows)
            {
                result.Add(new PhuongAnListItem
                {
                    Id = IdS(r, "Id"),
                    MaHoSo = S(r, "MaHoSo"),
                    DoiCongTacId = IdS(r, "DoiCongTacId"),
                    TenDoiCongTac = S(r, "TenDoiCongTac"),
                    DonViId = L(r, "DonViId"),
                    TenDonVi = S(r, "TenDonVi"),
                    TenCongViec = S(r, "TenCongViec"),
                    DiaDiem = S(r, "DiaDiem"),
                    ThoiGianBatDau = DS(r, "ThoiGianBatDau"),
                    ThoiGianKetThuc = DS(r, "ThoiGianKetThuc"),
                    KeHoachTomTat = S(r, "KeHoachTomTat"),
                    LoaiHeThong = S(r, "LoaiHeThong"),
                    TrangThai = S(r, "TrangThai"),
                    KetLuan = S(r, "KetLuan"),
                    SoNghiemTrong = I(r, "SoNghiemTrong"),
                    SoNang = I(r, "SoNang"),
                    SoNhe = I(r, "SoNhe")
                });
            }
            return result;
        }

        public PhuongAnDetailEntity GetById(long id)
        {
            var ps = new[] { new SqlParameter("@Id", id) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_PhuongAn_GetById", ps);
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            return new PhuongAnDetailEntity
            {
                Id = Convert.ToInt64(r["Id"]),
                MaHoSo = S(r, "MaHoSo"),
                DoiCongTacId = Convert.ToInt64(r["DoiCongTacId"]),
                TenDoiCongTac = S(r, "TenDoiCongTac"),
                TruongDoi = S(r, "TruongDoi"),
                SoNguoiDoi = IN(r, "SoNguoiDoi"),
                LoaiDoi = S(r, "LoaiDoi"),
                DienThoaiDoi = S(r, "DienThoaiDoi"),
                TenCongViec = S(r, "TenCongViec"),
                DiaDiem = S(r, "DiaDiem"),
                ThoiGianBatDau = D(r, "ThoiGianBatDau"),
                ThoiGianKetThuc = D(r, "ThoiGianKetThuc"),
                LoaiHeThong = S(r, "LoaiHeThong"),
                CapDoHTTT = S(r, "CapDoHTTT"),
                KeHoachTomTat = S(r, "KeHoachTomTat"),
                TruyCapTuXa = B(r, "TruyCapTuXa"),
                TaiKhoanSuDung = S(r, "TaiKhoanSuDung"),
                SuDungUSB = B(r, "SuDungUSB"),
                NhaThauDoiTac = S(r, "NhaThauDoiTac"),
                SaoLuuTruocKhi = B(r, "SaoLuuTruocKhi"),
                PhuongAnKhoiPhuc = S(r, "PhuongAnKhoiPhuc"),
                DauMoiBaoCaoSuCo = S(r, "DauMoiBaoCaoSuCo"),
                TrangThai = S(r, "TrangThai"),
                DonViId = L(r, "DonViId"),
                TenDonVi = S(r, "TenDonVi"),
                NguoiTaoId = L(r, "NguoiTaoId"),
                NgayTao = D(r, "NgayTao"),
                SoCongVanDonVi = S(r, "SoCongVanDonVi"),
                NgayCongVanDonVi = DN(r, "NgayCongVanDonVi"),
                SoCongVanPheDuyet = S(r, "SoCongVanPheDuyet"),
                NgayPheDuyet = DN(r, "NgayPheDuyet"),
                NguoiKyPheDuyet = S(r, "NguoiKyPheDuyet"),
                ChucVuKy = S(r, "ChucVuKy"),
                PhongBanXuLy = S(r, "PhongBanXuLy"),
                CoGiamSat = BN(r, "CoGiamSat")
            };
        }

        // ================================================================ Insert / Update / SetTrangThai

        public long Insert(long doiCongTacId, string tenCongViec, string diaDiem, DateTime batDau, DateTime ketThuc,
            string loaiHeThong, string capDoHTTT, string keHoachTomTat, bool truyCapTuXa, string taiKhoanSuDung,
            bool suDungUSB, string nhaThauDoiTac, bool saoLuuTruocKhi, string phuongAnKhoiPhuc, string dauMoiBaoCaoSuCo,
            string soCongVanDonVi, DateTime? ngayCongVanDonVi, string soCongVanPheDuyet, DateTime? ngayPheDuyet,
            string nguoiKyPheDuyet, string chucVuKy, string phongBanXuLy, bool? coGiamSat,
            long? donViId, long? nguoiTaoId, out string maHoSo)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };
            var pMaHoSo = new SqlParameter("@MaHoSo", SqlDbType.NVarChar, 50) { Direction = ParameterDirection.Output };

            var ps = new[]
            {
                new SqlParameter("@DoiCongTacId", doiCongTacId),
                new SqlParameter("@TenCongViec", tenCongViec ?? string.Empty),
                new SqlParameter("@DiaDiem", (object)diaDiem ?? DBNull.Value),
                new SqlParameter("@ThoiGianBatDau", batDau),
                new SqlParameter("@ThoiGianKetThuc", ketThuc),
                new SqlParameter("@LoaiHeThong", loaiHeThong ?? string.Empty),
                new SqlParameter("@CapDoHTTT", (object)capDoHTTT ?? DBNull.Value),
                new SqlParameter("@KeHoachTomTat", (object)keHoachTomTat ?? DBNull.Value),
                new SqlParameter("@TruyCapTuXa", truyCapTuXa),
                new SqlParameter("@TaiKhoanSuDung", (object)taiKhoanSuDung ?? DBNull.Value),
                new SqlParameter("@SuDungUSB", suDungUSB),
                new SqlParameter("@NhaThauDoiTac", (object)nhaThauDoiTac ?? DBNull.Value),
                new SqlParameter("@SaoLuuTruocKhi", saoLuuTruocKhi),
                new SqlParameter("@PhuongAnKhoiPhuc", (object)phuongAnKhoiPhuc ?? DBNull.Value),
                new SqlParameter("@DauMoiBaoCaoSuCo", (object)dauMoiBaoCaoSuCo ?? DBNull.Value),
                new SqlParameter("@SoCongVanDonVi", (object)soCongVanDonVi ?? DBNull.Value),
                new SqlParameter("@NgayCongVanDonVi", ngayCongVanDonVi.HasValue ? (object)ngayCongVanDonVi.Value : DBNull.Value),
                new SqlParameter("@SoCongVanPheDuyet", (object)soCongVanPheDuyet ?? DBNull.Value),
                new SqlParameter("@NgayPheDuyet", ngayPheDuyet.HasValue ? (object)ngayPheDuyet.Value : DBNull.Value),
                new SqlParameter("@NguoiKyPheDuyet", (object)nguoiKyPheDuyet ?? DBNull.Value),
                new SqlParameter("@ChucVuKy", (object)chucVuKy ?? DBNull.Value),
                new SqlParameter("@PhongBanXuLy", (object)phongBanXuLy ?? DBNull.Value),
                new SqlParameter("@CoGiamSat", coGiamSat.HasValue ? (object)coGiamSat.Value : DBNull.Value),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value),
                new SqlParameter("@NguoiTaoId", nguoiTaoId.HasValue ? (object)nguoiTaoId.Value : DBNull.Value),
                pNewId,
                pMaHoSo
            };

            Cls_ConnData.ExecuteNonQueryWithOutput("sp_PhuongAn_Insert", ps, null);

            maHoSo = pMaHoSo.Value == DBNull.Value ? null : Convert.ToString(pMaHoSo.Value);
            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }

        public void Update(long id, long doiCongTacId, string tenCongViec, string diaDiem, DateTime batDau, DateTime ketThuc,
            string loaiHeThong, string capDoHTTT, string keHoachTomTat, bool truyCapTuXa, string taiKhoanSuDung,
            bool suDungUSB, string nhaThauDoiTac, bool saoLuuTruocKhi, string phuongAnKhoiPhuc, string dauMoiBaoCaoSuCo,
            string soCongVanDonVi, DateTime? ngayCongVanDonVi, string soCongVanPheDuyet, DateTime? ngayPheDuyet,
            string nguoiKyPheDuyet, string chucVuKy, string phongBanXuLy, bool? coGiamSat,
            long? donViId)
        {
            var ps = new[]
            {
                new SqlParameter("@Id", id),
                new SqlParameter("@DoiCongTacId", doiCongTacId),
                new SqlParameter("@TenCongViec", tenCongViec ?? string.Empty),
                new SqlParameter("@DiaDiem", (object)diaDiem ?? DBNull.Value),
                new SqlParameter("@ThoiGianBatDau", batDau),
                new SqlParameter("@ThoiGianKetThuc", ketThuc),
                new SqlParameter("@LoaiHeThong", loaiHeThong ?? string.Empty),
                new SqlParameter("@CapDoHTTT", (object)capDoHTTT ?? DBNull.Value),
                new SqlParameter("@KeHoachTomTat", (object)keHoachTomTat ?? DBNull.Value),
                new SqlParameter("@TruyCapTuXa", truyCapTuXa),
                new SqlParameter("@TaiKhoanSuDung", (object)taiKhoanSuDung ?? DBNull.Value),
                new SqlParameter("@SuDungUSB", suDungUSB),
                new SqlParameter("@NhaThauDoiTac", (object)nhaThauDoiTac ?? DBNull.Value),
                new SqlParameter("@SaoLuuTruocKhi", saoLuuTruocKhi),
                new SqlParameter("@PhuongAnKhoiPhuc", (object)phuongAnKhoiPhuc ?? DBNull.Value),
                new SqlParameter("@DauMoiBaoCaoSuCo", (object)dauMoiBaoCaoSuCo ?? DBNull.Value),
                new SqlParameter("@SoCongVanDonVi", (object)soCongVanDonVi ?? DBNull.Value),
                new SqlParameter("@NgayCongVanDonVi", ngayCongVanDonVi.HasValue ? (object)ngayCongVanDonVi.Value : DBNull.Value),
                new SqlParameter("@SoCongVanPheDuyet", (object)soCongVanPheDuyet ?? DBNull.Value),
                new SqlParameter("@NgayPheDuyet", ngayPheDuyet.HasValue ? (object)ngayPheDuyet.Value : DBNull.Value),
                new SqlParameter("@NguoiKyPheDuyet", (object)nguoiKyPheDuyet ?? DBNull.Value),
                new SqlParameter("@ChucVuKy", (object)chucVuKy ?? DBNull.Value),
                new SqlParameter("@PhongBanXuLy", (object)phongBanXuLy ?? DBNull.Value),
                new SqlParameter("@CoGiamSat", coGiamSat.HasValue ? (object)coGiamSat.Value : DBNull.Value),
                new SqlParameter("@DonViId", donViId.HasValue ? (object)donViId.Value : DBNull.Value)
            };
            Cls_ConnData.ExecuteNonQuery("sp_PhuongAn_Update", ps);
        }

        public void SetTrangThai(long id, string trangThai)
        {
            var ps = new[] { new SqlParameter("@Id", id), new SqlParameter("@TrangThai", trangThai ?? string.Empty) };
            Cls_ConnData.ExecuteNonQuery("sp_PhuongAn_SetTrangThai", ps);
        }

        // ================================================================ Buoc (ke hoach)

        public List<PhuongAnBuocItem> GetBuoc(long phuongAnId)
        {
            var ps = new[] { new SqlParameter("@PhuongAnId", phuongAnId) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_PhuongAn_Buoc_GetByPhuongAnId", ps);

            var result = new List<PhuongAnBuocItem>();
            foreach (DataRow r in dt.Rows)
            {
                result.Add(new PhuongAnBuocItem
                {
                    STT = I(r, "STT"),
                    NoiDung = S(r, "NoiDung"),
                    ThoiGian = S(r, "ThoiGian"),
                    NguoiPhuTrach = S(r, "NguoiPhuTrach"),
                    HeThongTacDong = S(r, "HeThongTacDong"),
                    ThietBiSuDung = S(r, "ThietBiSuDung"),
                    KieuKetNoi = S(r, "KieuKetNoi")
                });
            }
            return result;
        }

        public void ReplaceBuoc(long phuongAnId, IEnumerable<PhuongAnBuocItem> buoc)
        {
            var dt = new DataTable();
            dt.Columns.Add("STT", typeof(int));
            dt.Columns.Add("NoiDung", typeof(string));
            dt.Columns.Add("ThoiGian", typeof(string));
            dt.Columns.Add("NguoiPhuTrach", typeof(string));
            dt.Columns.Add("HeThongTacDong", typeof(string));
            dt.Columns.Add("ThietBiSuDung", typeof(string));
            dt.Columns.Add("KieuKetNoi", typeof(string));

            int stt = 0;
            foreach (var b in buoc ?? new List<PhuongAnBuocItem>())
            {
                if (b == null || string.IsNullOrWhiteSpace(b.NoiDung)) continue;
                stt++;
                dt.Rows.Add(
                    b.STT > 0 ? b.STT : stt,
                    b.NoiDung,
                    (object)b.ThoiGian ?? DBNull.Value,
                    (object)b.NguoiPhuTrach ?? DBNull.Value,
                    (object)b.HeThongTacDong ?? DBNull.Value,
                    (object)b.ThietBiSuDung ?? DBNull.Value,
                    (object)b.KieuKetNoi ?? DBNull.Value);
            }

            var ps = new[]
            {
                new SqlParameter("@PhuongAnId", phuongAnId),
                new SqlParameter("@Buoc", SqlDbType.Structured) { TypeName = "dbo.tt_PhuongAn_Buoc", Value = dt }
            };
            Cls_ConnData.ExecuteNonQuery("sp_PhuongAn_Buoc_ReplaceAll", ps);
        }

        // ================================================================ File dinh kem

        public List<PhuongAnFileItem> GetFiles(long phuongAnId)
        {
            var ps = new[] { new SqlParameter("@PhuongAnId", phuongAnId) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_PhuongAn_File_GetByPhuongAnId", ps);

            var result = new List<PhuongAnFileItem>();
            foreach (DataRow r in dt.Rows)
            {
                result.Add(new PhuongAnFileItem
                {
                    Id = IdS(r, "Id"),
                    TenFile = S(r, "TenFile"),
                    DuongDan = S(r, "DuongDan"),
                    LoaiFile = S(r, "LoaiFile"),
                    NgayUpload = DS(r, "NgayUpload")
                });
            }
            return result;
        }

        /// <summary>
        /// Lay 1 file dinh kem theo Id (dung cho tinh nang "Xem noi dung file" tren Checklist
        /// va de PhuongAnController kiem tra IDOR theo don vi truoc khi doc/tra noi dung -
        /// sp_PhuongAn_File_GetById (19_sp_phuongan_file_bosung.sql) da tra san PhuongAnId/DonViId).
        /// </summary>
        public PhuongAnFileItem GetFileById(long id)
        {
            var ps = new[] { new SqlParameter("@Id", id) };
            var dt = Cls_ConnData.ExecuteDataTable("sp_PhuongAn_File_GetById", ps);
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            return new PhuongAnFileItem
            {
                Id = IdS(r, "Id"),
                TenFile = S(r, "TenFile"),
                DuongDan = S(r, "DuongDan"),
                LoaiFile = S(r, "LoaiFile"),
                NgayUpload = DS(r, "NgayUpload"),
                PhuongAnId = IdS(r, "PhuongAnId"),
                DonViId = L(r, "DonViId")
            };
        }

        public long InsertFile(long phuongAnId, string tenFile, string duongDan, string loaiFile)
        {
            var pNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };
            var ps = new[]
            {
                new SqlParameter("@PhuongAnId", phuongAnId),
                new SqlParameter("@TenFile", tenFile ?? string.Empty),
                new SqlParameter("@DuongDan", duongDan ?? string.Empty),
                new SqlParameter("@LoaiFile", (object)loaiFile ?? DBNull.Value),
                pNewId
            };
            Cls_ConnData.ExecuteNonQueryWithOutput("sp_PhuongAn_File_Insert", ps, null);
            return pNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(pNewId.Value);
        }

        /// <summary>
        /// Xoa 1 file dinh kem - SP kiem tra file co thuc thuoc @PhuongAnId truyen vao khong
        /// va chan xoa neu ho so khong con o trang thai Nhap/TraLai (Viec 2 + Viec 5 CLAUDE.md).
        /// Tra ve DuongDan (de controller xoa file vat ly tren dia).
        /// </summary>
        public string DeleteFile(long id, long phuongAnId)
        {
            var pDuongDan = new SqlParameter("@DuongDan", SqlDbType.NVarChar, 1000) { Direction = ParameterDirection.Output };
            var ps = new[] { new SqlParameter("@Id", id), new SqlParameter("@PhuongAnId", phuongAnId), pDuongDan };
            Cls_ConnData.ExecuteNonQueryWithOutput("sp_PhuongAn_File_Delete", ps, null);
            return pDuongDan.Value == DBNull.Value ? null : Convert.ToString(pDuongDan.Value);
        }
    }
}
