using System;
using System.Collections.Generic;

namespace KiemTraPA.Web.Models
{
    /// <summary>
    /// Mo hinh cho tinh nang "kiem tra so bo ATTT mot tep phuong an" (POST/GET api/fa/kiem-tra-so-bo).
    /// KHONG luu ho so, KHONG ghi danh gia: chi la ket qua SANG LOC bang may, giu trong bo nho tien trinh.
    /// Chi co 4 ket qua: co_bang_chung | khong_thay_bang_chung | chua_du_thong_tin | khong_ap_dung.
    /// KHONG BAO GIO co Dat / Khong dat.
    /// </summary>
    public static class SoBoKetQua
    {
        public const string CoBangChung = "co_bang_chung";
        public const string KhongThayBangChung = "khong_thay_bang_chung";
        public const string ChuaDuThongTin = "chua_du_thong_tin";
        public const string KhongApDung = "khong_ap_dung";
    }

    public static class SoBoTrangThai
    {
        public const string DangChay = "dang_chay";
        public const string Xong = "xong";
        public const string Loi = "loi";
        public const string QuaHan = "qua_han";
    }

    /// <summary>1 tieu chi hien hanh (doc tu sp_TieuChi_GetActive).</summary>
    public class SoBoTieuChi
    {
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string NoiDung { get; set; }
        public string DieuKhoan { get; set; }
        public string MucMacDinh { get; set; }
        /// <summary>CSV tag: OT,NhaThau,TruyCapTuXa,USB. Rong = luon ap dung.</summary>
        public string DieuKienApDung { get; set; }
        public int ThuTu { get; set; }
    }

    /// <summary>Co dieu kien ap dung. null = chua ro (tieu chi dieu kien van duoc ap dung, kem canh bao).</summary>
    public class SoBoCoDieuKien
    {
        /// <summary>IT | OT | IT_OT | null.</summary>
        public string LoaiHeThong { get; set; }
        public bool? CoNhaThau { get; set; }
        public bool? TruyCapTuXa { get; set; }
        public bool? DungUsb { get; set; }

        /// <summary>Nguon cua tung co: "nguoi_gui" | "ai_goi_y" | "chua_ro".</summary>
        public Dictionary<string, string> NguonCo { get; } = new Dictionary<string, string>();

        public bool? CoOT
        {
            get
            {
                if (LoaiHeThong == null) return null;
                return LoaiHeThong == "OT" || LoaiHeThong == "IT_OT";
            }
        }

        public SoBoCoDieuKien SaoChep()
        {
            var c = new SoBoCoDieuKien { LoaiHeThong = LoaiHeThong, CoNhaThau = CoNhaThau, TruyCapTuXa = TruyCapTuXa, DungUsb = DungUsb };
            foreach (var kv in NguonCo) c.NguonCo[kv.Key] = kv.Value;
            return c;
        }
    }

    /// <summary>Ket qua sang loc 1 tieu chi.</summary>
    public class SoBoKetQuaTieuChi
    {
        public string Ma { get; set; }
        public string Nhom { get; set; }
        public string NoiDung { get; set; }
        public string DieuKhoan { get; set; }
        public string MucMacDinh { get; set; }
        public string KetQua { get; set; }
        /// <summary>Nguyen van lay tu VAN BAN GOC cua tep (&lt;=300 ky tu), da kiem co trong tep; hoac null.</summary>
        public string TrichDan { get; set; }
        public string GhiChu { get; set; }
        public int ThuTuNhom { get; set; }
        public int ThuTu { get; set; }
        /// <summary>Noi bo (khong ra JSON): khoa cau goc cua trich dan da kiem, de phat hien 1 cau dung cho &gt; 2 tieu chi.</summary>
        public string KhoaTrich { get; set; }

        public SoBoKetQuaTieuChi SaoChep() => (SoBoKetQuaTieuChi)MemberwiseClone();
    }

    /// <summary>1 job kiem tra so bo (trong bo nho tien trinh, het han 2 gio).</summary>
    public class SoBoJob
    {
        private readonly object _khoa = new object();

        public string Id { get; set; }
        public long TaiKhoanId { get; set; }
        public string Nguoi { get; set; }
        public string IdempotencyKey { get; set; }
        public string Sha256 { get; set; }
        public long KichThuoc { get; set; }
        public string PhanMoRong { get; set; }
        public DateTime TaoLucUtc { get; set; }
        public DateTime HetHanUtc { get; set; }
        public int SoTieuChi { get; set; }
        /// <summary>Dau van tay cac co dieu kien NGUOI GUI khai (Idempotency: cung key + tep, khac co -> 409).</summary>
        public string CoGuiKhoa { get; set; }
        /// <summary>Tep co mau tiem lenh (gan ghi chu tung co_bang_chung).</summary>
        public bool CoTiemLenh { get; set; }

        // Trang thai thay doi trong tac vu nen: moi truy cap qua _khoa.
        private string _trangThai = SoBoTrangThai.DangChay;
        private string _thongBaoLoi;
        private string _nguonVanBan;
        private int _daXuLy;
        private int _tong;
        private SoBoCoDieuKien _co = new SoBoCoDieuKien();
        private readonly List<string> _canhBao = new List<string>();
        private readonly List<SoBoKetQuaTieuChi> _ketQua = new List<SoBoKetQuaTieuChi>();
        private DateTime _capNhatUtc = DateTime.UtcNow;
        private DateTime? _ketThucLucUtc;

        public bool DaKetThuc { get { lock (_khoa) return _trangThai != SoBoTrangThai.DangChay; } }

        /// <summary>Thoi diem ket thuc (UTC); null khi dang chay.</summary>
        public DateTime? KetThucLucUtc { get { lock (_khoa) return _ketThucLucUtc; } }

        /// <summary>Sua ket qua da co (hau kiem) duoi khoa cua job.</summary>
        public void CapNhatKetQua(Action<List<SoBoKetQuaTieuChi>> sua)
        {
            lock (_khoa) { sua(_ketQua); _capNhatUtc = DateTime.UtcNow; }
        }

        public void DatTong(int tong) { lock (_khoa) { _tong = tong; _capNhatUtc = DateTime.UtcNow; } }
        public void DatNguon(string nguon) { lock (_khoa) { _nguonVanBan = nguon; _capNhatUtc = DateTime.UtcNow; } }
        public void DatCo(SoBoCoDieuKien co) { lock (_khoa) { _co = co.SaoChep(); _capNhatUtc = DateTime.UtcNow; } }

        public void ThemCanhBao(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return;
            lock (_khoa) { if (!_canhBao.Contains(s)) _canhBao.Add(s); }
        }

        public void ThemKetQua(IEnumerable<SoBoKetQuaTieuChi> ds)
        {
            lock (_khoa)
            {
                foreach (var k in ds)
                {
                    if (_ketQua.Exists(x => x.Ma == k.Ma)) continue;
                    _ketQua.Add(k);
                }
                _daXuLy = _ketQua.Count;
                _capNhatUtc = DateTime.UtcNow;
            }
        }

        /// <summary>Chuyen trang thai ket thuc (chi 1 lan; lan sau bi bo qua).</summary>
        public bool KetThuc(string trangThai, string thongBaoLoi)
        {
            lock (_khoa)
            {
                if (_trangThai != SoBoTrangThai.DangChay) return false;
                _trangThai = trangThai;
                _thongBaoLoi = thongBaoLoi;
                _capNhatUtc = DateTime.UtcNow;
                _ketThucLucUtc = _capNhatUtc;
                return true;
            }
        }

        /// <summary>Anh chup nhat quan cua job de dung JSON.</summary>
        public SoBoAnhChup Chup()
        {
            lock (_khoa)
            {
                return new SoBoAnhChup
                {
                    Id = Id,
                    TrangThai = _trangThai,
                    ThongBaoLoi = _thongBaoLoi,
                    NguonVanBan = _nguonVanBan,
                    DaXuLy = _daXuLy,
                    Tong = _tong,
                    Co = _co.SaoChep(),
                    CanhBao = new List<string>(_canhBao),
                    KetQua = _ketQua.ConvertAll(k => k.SaoChep()),
                    CapNhatUtc = _capNhatUtc
                };
            }
        }
    }

    public class SoBoAnhChup
    {
        public string Id { get; set; }
        public string TrangThai { get; set; }
        public string ThongBaoLoi { get; set; }
        public string NguonVanBan { get; set; }
        public int DaXuLy { get; set; }
        public int Tong { get; set; }
        public SoBoCoDieuKien Co { get; set; }
        public List<string> CanhBao { get; set; }
        public List<SoBoKetQuaTieuChi> KetQua { get; set; }
        public DateTime CapNhatUtc { get; set; }
    }
}
