using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;

namespace KiemTraPA.Web.DataAccess
{
    /// <summary>
    /// Truy cap DB module Danh gia. Chi goi stored procedure trong database\15_sp_danhgia.sql.
    /// Cac thao tac nhieu buoc (tao danh gia + chi tiet + tong; luu chi tiet + tong) chay trong
    /// 1 SqlTransaction. Cls_ConnData khong ho tro transaction nen lop nay tu mo ket noi
    /// (cung connection string "KiemTraPAConnection").
    /// </summary>
    public class Cls_sqlDanhGia
    {
        private const string ConnectionStringName = "KiemTraPAConnection";
        private const string DateFormat = "dd/MM/yyyy HH:mm";

        private static string ConnectionString
        {
            get
            {
                var css = ConfigurationManager.ConnectionStrings[ConnectionStringName];
                if (css == null)
                    throw new ConfigurationErrorsException("Khong tim thay connection string '" + ConnectionStringName + "'.");
                return css.ConnectionString;
            }
        }

        // ------------------------------------------------------------------ helpers

        private static string S(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return null;
            return Convert.ToString(r[col]);
        }

        private static string Id(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return null;
            return Convert.ToInt64(r[col]).ToString();
        }

        private static long? L(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return null;
            return Convert.ToInt64(r[col]);
        }

        private static int I(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            return Convert.ToInt32(r[col]);
        }

        private static bool B(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return false;
            return Convert.ToBoolean(r[col]);
        }

        private static DateTime? D(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return null;
            return Convert.ToDateTime(r[col]);
        }

        private static string DS(DataRow r, string col)
        {
            var d = D(r, col);
            return d.HasValue ? d.Value.ToString(DateFormat) : "";
        }

        private static object Db(object v) => v ?? DBNull.Value;

        private static DataTable BuildChiTietTable(IEnumerable<ChiTietInputModel> chiTiet)
        {
            var dt = new DataTable();
            dt.Columns.Add("TieuChiId", typeof(long));
            dt.Columns.Add("KetQua", typeof(string));
            dt.Columns.Add("MucDo", typeof(string));
            dt.Columns.Add("BangChung", typeof(string));
            dt.Columns.Add("KhuyenNghi", typeof(string));
            foreach (var c in chiTiet ?? Enumerable.Empty<ChiTietInputModel>())
            {
                long tcId;
                if (!long.TryParse(c.TieuChiId, out tcId)) continue;
                dt.Rows.Add(tcId,
                    c.KetQua,
                    string.IsNullOrWhiteSpace(c.MucDo) ? (object)DBNull.Value : c.MucDo,
                    string.IsNullOrWhiteSpace(c.BangChung) ? (object)DBNull.Value : c.BangChung,
                    string.IsNullOrWhiteSpace(c.KhuyenNghi) ? (object)DBNull.Value : c.KhuyenNghi);
            }
            return dt;
        }

        private static SqlCommand Sp(SqlConnection conn, SqlTransaction tran, string name)
        {
            return new SqlCommand(name, conn, tran) { CommandType = CommandType.StoredProcedure };
        }

        private static void ExecReplaceAll(SqlConnection conn, SqlTransaction tran, long danhGiaId, IEnumerable<ChiTietInputModel> chiTiet)
        {
            using (var cmd = Sp(conn, tran, "sp_DanhGia_ChiTiet_ReplaceAll"))
            {
                cmd.Parameters.Add("@DanhGiaId", SqlDbType.BigInt).Value = danhGiaId;
                var p = cmd.Parameters.Add("@ChiTiet", SqlDbType.Structured);
                p.TypeName = "dbo.tt_DanhGia_ChiTiet";
                p.Value = BuildChiTietTable(chiTiet);
                cmd.ExecuteNonQuery();
            }
        }

        private static void ExecUpdateKetLuan(SqlConnection conn, SqlTransaction tran, long danhGiaId,
            string ketLuan, int soNghiemTrong, int soNang, int soNhe, string trangThai)
        {
            using (var cmd = Sp(conn, tran, "sp_DanhGia_UpdateKetLuan"))
            {
                cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = danhGiaId;
                cmd.Parameters.Add("@KetLuan", SqlDbType.NVarChar, 30).Value = Db(ketLuan);
                cmd.Parameters.Add("@SoNghiemTrong", SqlDbType.Int).Value = soNghiemTrong;
                cmd.Parameters.Add("@SoNang", SqlDbType.Int).Value = soNang;
                cmd.Parameters.Add("@SoNhe", SqlDbType.Int).Value = soNhe;
                cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = trangThai;
                cmd.ExecuteNonQuery();
            }
        }

        // ------------------------------------------------------------------ queries

        /// <summary>Sinh checklist. Co = null -> SP tu suy tu PhuongAn/DoiCongTac.</summary>
        public List<TieuChiApDung> GetTieuChiApDung(long phuongAnId, bool? coOT = null, bool? coNhaThau = null,
            bool? coTruyCapTuXa = null, bool? coUSB = null)
        {
            var dt = Cls_ConnData.ExecuteDataTable("sp_DanhGia_TieuChiApDung_GetByPhuongAnId",
                new SqlParameter("@PhuongAnId", SqlDbType.BigInt) { Value = phuongAnId },
                new SqlParameter("@CoOT", SqlDbType.Bit) { Value = Db(coOT) },
                new SqlParameter("@CoNhaThau", SqlDbType.Bit) { Value = Db(coNhaThau) },
                new SqlParameter("@CoTruyCapTuXa", SqlDbType.Bit) { Value = Db(coTruyCapTuXa) },
                new SqlParameter("@CoUSB", SqlDbType.Bit) { Value = Db(coUSB) });

            return dt.Rows.Cast<DataRow>().Select(r => new TieuChiApDung
            {
                Id = Id(r, "Id"),
                Ma = S(r, "Ma"),
                Nhom = S(r, "Nhom"),
                TenNhom = S(r, "TenNhom"),
                NoiDung = S(r, "NoiDung"),
                DieuKhoanCanCu = S(r, "DieuKhoanCanCu"),
                NguonApDung = S(r, "NguonApDung"),
                MucDoMacDinh = S(r, "MucDoMacDinh"),
                DeXuat = B(r, "DeXuat"),
                DieuKienApDung = S(r, "DieuKienApDung"),
                ThuTu = I(r, "ThuTu"),
                PhienBan = I(r, "PhienBan")
            }).ToList();
        }

        /// <summary>TieuChiId da KhongDat o danh gia truoc cua phuong an khac cung doi (modifier b).</summary>
        public HashSet<string> GetViPhamLapLai(long danhGiaId)
        {
            var dt = Cls_ConnData.ExecuteDataTable("sp_DanhGia_ViPhamLapLai_GetByDanhGiaId",
                new SqlParameter("@DanhGiaId", SqlDbType.BigInt) { Value = danhGiaId });
            return new HashSet<string>(dt.Rows.Cast<DataRow>().Select(r => Id(r, "TieuChiId")).Where(x => x != null));
        }

        public DanhGiaDayDu GetById(long danhGiaId)
        {
            var ds = Cls_ConnData.ExecuteDataSet("sp_DanhGia_GetById_WithChiTiet",
                new SqlParameter("@Id", SqlDbType.BigInt) { Value = danhGiaId });

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return null;

            var r = ds.Tables[0].Rows[0];
            var kq = new DanhGiaDayDu
            {
                Header = new DanhGiaHeader
                {
                    Id = Id(r, "Id"),
                    PhuongAnId = Id(r, "PhuongAnId"),
                    LanDanhGia = I(r, "LanDanhGia"),
                    NguoiDanhGiaId = Id(r, "NguoiDanhGiaId"),
                    TenNguoiDanhGia = S(r, "TenNguoiDanhGia"),
                    KetLuan = S(r, "KetLuan"),
                    SoNghiemTrong = I(r, "SoNghiemTrong"),
                    SoNang = I(r, "SoNang"),
                    SoNhe = I(r, "SoNhe"),
                    TrangThai = S(r, "TrangThai"),
                    NgayDanhGia = DS(r, "NgayDanhGia"),
                    NgayDanhGiaRaw = D(r, "NgayDanhGia"),
                    PhienBanTieuChi = I(r, "PhienBanTieuChi"),
                    NguoiDuyetId = Id(r, "NguoiDuyetId"),
                    TenNguoiDuyet = S(r, "TenNguoiDuyet"),
                    NgayDuyet = DS(r, "NgayDuyet"),
                    GhiChuDuyet = S(r, "GhiChuDuyet"),
                    LastModifiedAt = D(r, "LastModifiedAt"),
                    MaHoSo = S(r, "MaHoSo"),
                    TenCongViec = S(r, "TenCongViec"),
                    DiaDiem = S(r, "DiaDiem"),
                    ThoiGianBatDau = DS(r, "ThoiGianBatDau"),
                    ThoiGianKetThuc = DS(r, "ThoiGianKetThuc"),
                    LoaiHeThong = S(r, "LoaiHeThong"),
                    CapDoHTTT = S(r, "CapDoHTTT"),
                    KeHoachTomTat = S(r, "KeHoachTomTat"),
                    TruyCapTuXa = B(r, "TruyCapTuXa"),
                    SuDungUSB = B(r, "SuDungUSB"),
                    NhaThauDoiTac = S(r, "NhaThauDoiTac"),
                    TrangThaiPhuongAn = S(r, "TrangThaiPhuongAn"),
                    DonViId = L(r, "DonViId"),
                    TenDonVi = S(r, "TenDonVi"),
                    DoiCongTacId = Id(r, "DoiCongTacId"),
                    TenDoiCongTac = S(r, "TenDoiCongTac"),
                    LoaiDoi = S(r, "LoaiDoi"),
                    TruongDoi = S(r, "TruongDoi")
                }
            };

            if (ds.Tables.Count > 1)
            {
                kq.ChiTiet = ds.Tables[1].Rows.Cast<DataRow>().Select(x => new DanhGiaChiTietEntity
                {
                    Id = Id(x, "Id"),
                    DanhGiaId = Id(x, "DanhGiaId"),
                    TieuChiId = Id(x, "TieuChiId"),
                    Ma = S(x, "Ma"),
                    Nhom = S(x, "Nhom"),
                    TenNhom = S(x, "TenNhom"),
                    NoiDung = S(x, "NoiDung"),
                    DieuKhoanCanCu = S(x, "DieuKhoanCanCu"),
                    NguonApDung = S(x, "NguonApDung"),
                    MucDoMacDinh = S(x, "MucDoMacDinh"),
                    DeXuat = B(x, "DeXuat"),
                    ThuTu = I(x, "ThuTu"),
                    KetQua = S(x, "KetQua"),
                    MucDo = S(x, "MucDo"),
                    BangChung = S(x, "BangChung"),
                    KhuyenNghi = S(x, "KhuyenNghi")
                }).ToList();
            }

            if (ds.Tables.Count > 2)
            {
                kq.CacBuoc = ds.Tables[2].Rows.Cast<DataRow>().Select(x => new PhuongAnBuocItem
                {
                    STT = I(x, "STT"),
                    NoiDung = S(x, "NoiDung"),
                    ThoiGian = S(x, "ThoiGian"),
                    NguoiPhuTrach = S(x, "NguoiPhuTrach"),
                    HeThongTacDong = S(x, "HeThongTacDong"),
                    ThietBiSuDung = S(x, "ThietBiSuDung"),
                    KieuKetNoi = S(x, "KieuKetNoi")
                }).ToList();
            }
            return kq;
        }

        /// <summary>Thong tin co ban phuong an + lich su danh gia. Tra null neu khong co phuong an.</summary>
        public LichSuViewModel GetLichSu(long phuongAnId, out long? donViId, out string trangThaiPhuongAn)
        {
            donViId = null;
            trangThaiPhuongAn = null;
            var ds = Cls_ConnData.ExecuteDataSet("sp_DanhGia_GetLichSuByPhuongAnId",
                new SqlParameter("@PhuongAnId", SqlDbType.BigInt) { Value = phuongAnId });

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return null;
            var p = ds.Tables[0].Rows[0];
            donViId = L(p, "DonViId");
            trangThaiPhuongAn = S(p, "TrangThaiPhuongAn");

            var vm = new LichSuViewModel
            {
                PhuongAnId = Id(p, "Id"),
                MaHoSo = S(p, "MaHoSo"),
                TenCongViec = S(p, "TenCongViec"),
                TenDoiCongTac = S(p, "TenDoiCongTac")
            };

            if (ds.Tables.Count > 1)
            {
                vm.CacLan = ds.Tables[1].Rows.Cast<DataRow>().Select(r => new LichSuDanhGiaItem
                {
                    Id = Id(r, "Id"),
                    LanDanhGia = I(r, "LanDanhGia"),
                    TenNguoiDanhGia = S(r, "TenNguoiDanhGia"),
                    KetLuan = S(r, "KetLuan"),
                    SoNghiemTrong = I(r, "SoNghiemTrong"),
                    SoNang = I(r, "SoNang"),
                    SoNhe = I(r, "SoNhe"),
                    TrangThai = S(r, "TrangThai"),
                    NgayDanhGia = DS(r, "NgayDanhGia"),
                    PhienBanTieuChi = I(r, "PhienBanTieuChi"),
                    TenNguoiDuyet = S(r, "TenNguoiDuyet"),
                    NgayDuyet = DS(r, "NgayDuyet"),
                    GhiChuDuyet = S(r, "GhiChuDuyet")
                }).ToList();
            }

            if (ds.Tables.Count > 2)
            {
                var items = ds.Tables[2].Rows.Cast<DataRow>().Select(r => new LichSuChiTietItem
                {
                    DanhGiaId = Id(r, "DanhGiaId"),
                    TieuChiId = Id(r, "TieuChiId"),
                    Ma = S(r, "Ma"),
                    Nhom = S(r, "Nhom"),
                    NoiDung = S(r, "NoiDung"),
                    ThuTu = I(r, "ThuTu"),
                    KetQua = S(r, "KetQua"),
                    MucDo = S(r, "MucDo")
                }).ToList();

                vm.SoSanh = items
                    .GroupBy(i => new { i.Ma, i.Nhom, i.NoiDung, i.ThuTu })
                    .OrderBy(g => g.Key.Nhom).ThenBy(g => g.Key.ThuTu).ThenBy(g => g.Key.Ma)
                    .Select(g =>
                    {
                        var dong = new LichSuDongSoSanh { Ma = g.Key.Ma, Nhom = g.Key.Nhom, NoiDung = g.Key.NoiDung };
                        foreach (var it in g) dong.TheoLan[it.DanhGiaId] = it;
                        dong.CoThayDoi = g.Select(x => (x.KetQua ?? "") + "|" + (x.MucDo ?? "")).Distinct().Count() > 1
                                         || g.Count() != vm.CacLan.Count;
                        return dong;
                    }).ToList();
            }
            return vm;
        }

        // ------------------------------------------------------------------ commands

        /// <summary>
        /// Tao lan danh gia moi + checklist ban dau + tong, trong 1 transaction.
        /// Neu phuong an dang co danh gia chua duyet thi tra ve Id do (daTonTai = true), khong ghi gi them.
        /// </summary>
        public long TaoDanhGia(long phuongAnId, long nguoiDanhGiaId, int phienBanTieuChi,
            List<ChiTietInputModel> chiTietBanDau, out bool daTonTai)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        long id;
                        using (var cmd = Sp(conn, tran, "sp_DanhGia_Insert"))
                        {
                            cmd.Parameters.Add("@PhuongAnId", SqlDbType.BigInt).Value = phuongAnId;
                            cmd.Parameters.Add("@NguoiDanhGiaId", SqlDbType.BigInt).Value = nguoiDanhGiaId;
                            cmd.Parameters.Add("@PhienBanTieuChi", SqlDbType.Int).Value = phienBanTieuChi;
                            var pId = cmd.Parameters.Add("@Id", SqlDbType.BigInt);
                            pId.Direction = ParameterDirection.Output;
                            var pTon = cmd.Parameters.Add("@DaTonTai", SqlDbType.Bit);
                            pTon.Direction = ParameterDirection.Output;
                            cmd.ExecuteNonQuery();
                            id = Convert.ToInt64(pId.Value);
                            daTonTai = pTon.Value != DBNull.Value && Convert.ToBoolean(pTon.Value);
                        }

                        if (!daTonTai)
                        {
                            ExecReplaceAll(conn, tran, id, chiTietBanDau);
                            // Checklist moi: moi dong ChuaDuThongTin -> chua co ket luan.
                            ExecUpdateKetLuan(conn, tran, id, null, 0, 0, 0, TrangThaiDanhGia.DangDanhGia);
                        }

                        tran.Commit();
                        return id;
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { /* da rollback boi XACT_ABORT */ }
                        Cls_Log.LogWrite("Cls_sqlDanhGia.TaoDanhGia loi: " + ex.ToString());
                        throw;
                    }
                }
            }
        }

        /// <summary>Cap nhat lai tong + ket luan (khong doi chi tiet).</summary>
        public void UpdateKetLuan(long danhGiaId, string ketLuan, int soNghiemTrong, int soNang, int soNhe, string trangThai)
        {
            Cls_ConnData.ExecuteNonQuery("sp_DanhGia_UpdateKetLuan",
                new SqlParameter("@Id", SqlDbType.BigInt) { Value = danhGiaId },
                new SqlParameter("@KetLuan", SqlDbType.NVarChar, 30) { Value = Db(ketLuan) },
                new SqlParameter("@SoNghiemTrong", SqlDbType.Int) { Value = soNghiemTrong },
                new SqlParameter("@SoNang", SqlDbType.Int) { Value = soNang },
                new SqlParameter("@SoNhe", SqlDbType.Int) { Value = soNhe },
                new SqlParameter("@TrangThai", SqlDbType.NVarChar, 30) { Value = trangThai });
        }
    }
}
