using System;
using System.Text.RegularExpressions;

namespace KiemTraPA.Web.Services
{
    /// <summary>Ket qua goi y bóc duoc tu noi dung file phuong an (chi la DE XUAT, nguoi dung phai tu kiem tra lai).</summary>
    public class GoiYPhuongAn
    {
        public string TenCongViec { get; set; }
        public string DiaDiem { get; set; }
        /// <summary>Ngay lap/ky phuong an doc duoc trong van ban (dd/MM/yyyy), KHONG PHAI gio bat dau/ket thuc thi cong -
        /// van ban thuong chi ghi ngay lap, khong ghi gio bat dau/ket thuc cu the nen KHONG the goi y 2 truong nay.</summary>
        public string NgayLapGoiY { get; set; }
        /// <summary>Ten cong ty/nha thau ghi o nhan "Đơn vị thi công" tren trang bia (anh xa sang
        /// truong NhaThauDoiTac cua form - xem PhuongAnGoiYExtractor.TrichXuat).</summary>
        public string NhaThauDoiTac { get; set; }
        public string ToanVanNoiDung { get; set; }
    }

    /// <summary>
    /// Bóc mot vai truong CO THE xac dinh TIN CAY CAO tu van ban phuong an dang van xuoi
    /// (khong phai form co san cac o "Nhan:Gia tri") bang pattern/regex co dinh - KHONG
    /// dung AI/suy dien ngu nghia. Day la ly do chi bóc duoc rat it truong:
    ///
    /// - Da doi chieu voi file mau thuc te (T500TT-...docx): van ban viet dang van xuoi
    ///   voi cac muc I/II/III/IV (Hien trang/Phuong an xu ly/Pham vi/Dieu kien), KHONG co
    ///   bang "Ngay gio bat dau - Ket thuc" hay bang "Cac buoc thuc hien" theo dung cot
    ///   STT/NoiDung/ThoiGian/NguoiPhuTrach ma he thong can. Cac thong tin ANM quan trong
    ///   (co dung USB, co truy cap tu xa, da sao luu chua...) chi nam RAI RAC trong cau van
    ///   xuoi (vi du "Backup Database... truoc khi thuc hien") - MUON bóc dung CAN hieu
    ///   ngu nghia cau van (vi du phan biet "co dùng USB" voi "khong dùng USB"), tuc la
    ///   CAN AI/NLP, khong the lam bang regex don gian ma khong co rui ro bóc SAI mot o
    ///   checkbox an toan quan trong (vi du tu danh dau "Da sao luu" trong khi van ban
    ///   thuc ra dang noi "chua sao luu").
    ///
    /// => Theo dung nguyen tac CLAUDE.md (khong de phan mem tu ket luan thay nguoi danh gia,
    ///    dac biet voi cac tieu chi an toan), CHI bóc 2 truong it rui ro nhat (Ten cong viec,
    ///    Dia diem/ngay lap) va BAT BUOC nguoi dung tu kiem tra/sua lai. Moi truong khac
    ///    (gio bat dau/ket thuc, cac buoc ke hoach, thong tin ANM khai bao...) NGUOI DUNG
    ///    TU NHAP - day la lua chon co chu dich, khong phai thieu sot.
    /// </summary>
    public static class PhuongAnGoiYExtractor
    {
        // "Về việc <...>" hoac "V/v: <...>" O DAU DONG - KHONG duoc nam giua cau. Truoc day
        // khong neo dau dong (^) nen bat nham cac dong trich dan phap ly dang "Căn cứ Quyết
        // định ... về việc ban hành Quy chế..." (van co chu "về việc" giua cau), ra "Ten cong
        // viec" la noi dung cua Quyet dinh duoc trich dan chu khong phai cong viec thuc te.
        // Phat hien tu ho so Gia Loc thuc (3 file .docx that tai PA ATTT da duyet), 2026-12-07.
        private static readonly Regex RegexVeViecCungDong = new Regex(
            @"^\s*(?:Về\s+việc|V/v)\s*[:\.]?\s*(?<v>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // "Địa điểm[ thực hiện]: <gia tri>" tren CUNG 1 dong - uu tien hon pattern "<dia
        // diem>, ngay..." o duoi, vi pattern do de nham voi dia chi tru so/letterhead cong
        // ty o DAU van ban hanh chinh (vi du PTC1 dong tru so tai Hai Phong nhung TBA thi
        // cong thuc te o tinh khac - cung phat hien tu ho so Gia Loc thuc, letterhead ghi
        // "Hai Phong, ngay... thang... nam..." trong khi "Dia diem thuc hien" that su ghi
        // ro la ten TBA).
        private static readonly Regex RegexDiaDiemCungDong = new Regex(
            @"^\s*(?:\d+\s*[\.\)]\s*)?Địa\s*điểm(?:\s+thực\s+hiện)?\s*[:\-]\s*(?<v>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Tieu de dung rieng 1 dong (khong co dau ":" tren cung dong) - lay dong KE TIEP
        // khong rong lam gia tri. Vi du thuc te: dong "Công tác" rieng 1 dong, dong sau la
        // noi dung; hoac "Địa điểm thực hiện" rieng 1 dong, dong sau la ten TBA.
        //
        // "dự án" them vao 2026-12-07 sau khi phat hien bug thuc te voi ho so "PATC&BPAT
        // TBA 220kV BacNinh_3 - final.docx": trang bia van ban dung mau "Dự án: <ten du
        // an>" / "Gói thầu số X:" / "Hạng mục:" (KHONG dung nhan "Công tác"/"Tên công
        // việc" nhu cac mau khac) - truoc khi sua, TenCongViec khong khop nhan nao trong
        // mang nay nen vong lap doc het ca van ban (3043 doan) roi bat nham dong "V/v: Cam
        // kết thực hiện đối với thông tin mang tính chất bảo mật." o MOT VAN BAN CAM KET
        // BAO MAT dinh kem o cuoi file (khac hoan toan noi dung PATC chinh) lam Ten cong
        // viec. "Dự án" la nhan dung voi du lieu that va nam o DAU van ban (truoc cac nhan
        // khac trong duyet tu tren xuong) nen them vao se duoc uu tien tim thay truoc.
        private static readonly string[] TieuDeCongTac = { "dự án", "công tác", "tên công việc", "nội dung công việc" };
        private static readonly string[] TieuDeDiaDiem = { "địa điểm", "địa điểm thực hiện" };

        // "Đơn vị thi công" - nhan rieng 1 dong tren trang bia (gia tri o dong KE TIEP,
        // thuong cach 1 dong trong - TimTheoNhan da tu bo qua dong rong khi tim dong ke
        // tiep). Phat hien cung tu ho so BacNinh_3 final.docx that, 2026-12-07: dong "Đơn
        // vị thi công: " chi co nhan (co dau ":" nhung KHONG co gia tri tren cung dong),
        // gia tri "Công ty Cổ phần Công nghệ ITEKO" nam o dong thu 2 phia duoi. Anh xa ket
        // qua nay sang truong NhaThauDoiTac cua form (CLAUDE.md muc 5.2 "nhà thầu/đối
        // tác") - day la ten cong ty/nha thau, RUI RO THAP (khac voi cac phan doan an
        // toan nhu "co dung USB/da sao luu..." van de cho AI cuc bo PhanTichAiGoiY).
        private static readonly string[] TieuDeDonViThiCong = { "đơn vị thi công" };
        private static readonly Regex RegexDonViThiCongCungDong = new Regex(
            @"^\s*Đơn\s*vị\s*thi\s*công\s*[:\-]\s*(?<v>.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex RegexBoSoThuTuDau = new Regex(
            @"^(?:[ivxlcdm]+|\d+)\s*[\.\)]\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // "<Dia diem>, ngày DD tháng MM năm YYYY" - mau cau pho bien o chu ky/letterhead van
        // ban hanh chinh VN. CHI dung lam du phong cho Dia diem khi khong tim thay nhan "Dia
        // diem:" ro rang (xem ly do o RegexDiaDiemCungDong); phan ngay thang van luon dung de
        // goi y NgayLapGoiY du Dia diem lay tu nguon nao.
        private static readonly Regex RegexDiaDiemNgay = new Regex(
            @"(?<diadiem>[\p{L}][\p{L}\s]{1,40}?)\s*,\s*ngày\s*(?<d>\d{1,2})\s*tháng\s*(?<m>\d{1,2})\s*năm\s*(?<y>\d{4})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static GoiYPhuongAn TrichXuat(string toanVan)
        {
            var ketQua = new GoiYPhuongAn { ToanVanNoiDung = toanVan ?? string.Empty };
            if (string.IsNullOrWhiteSpace(toanVan)) return ketQua;

            var dongs = toanVan.Replace("\r\n", "\n").Split('\n');

            ketQua.TenCongViec = TimTheoNhan(dongs, RegexVeViecCungDong, TieuDeCongTac);
            ketQua.DiaDiem = TimTheoNhan(dongs, RegexDiaDiemCungDong, TieuDeDiaDiem);
            ketQua.NhaThauDoiTac = TimTheoNhan(dongs, RegexDonViThiCongCungDong, TieuDeDonViThiCong);

            // Ngay lap/ky + dia diem du phong (CHI dung dia diem du phong neu chua tim
            // duoc nhan "Dia diem:" ro rang o tren).
            var mDiaDiem = RegexDiaDiemNgay.Match(toanVan);
            if (mDiaDiem.Success)
            {
                if (string.IsNullOrEmpty(ketQua.DiaDiem))
                    ketQua.DiaDiem = mDiaDiem.Groups["diadiem"].Value.Trim();

                string d = mDiaDiem.Groups["d"].Value.PadLeft(2, '0');
                string mo = mDiaDiem.Groups["m"].Value.PadLeft(2, '0');
                string y = mDiaDiem.Groups["y"].Value;
                ketQua.NgayLapGoiY = $"{d}/{mo}/{y}";
            }

            return ketQua;
        }

        // Tim gia tri theo 2 cach: (1) nhan va gia tri tren CUNG 1 dong (vd "Địa điểm: X"),
        // hoac (2) dong la TIEU DE DUNG RIENG (vd "Công tác") thi lay dong KE TIEP khong
        // rong lam gia tri. Luon bo qua dong bat dau bang "Căn cứ" (cau trich dan phap ly
        // hay chua cac tu khoa nhan dien nhung khong phai noi dung that).
        private static string TimTheoNhan(string[] dongs, Regex nhanCungDong, string[] tieuDeRieng)
        {
            for (int i = 0; i < dongs.Length; i++)
            {
                var trimmed = dongs[i].Trim();
                if (trimmed.Length == 0) continue;
                if (trimmed.StartsWith("Căn cứ", StringComparison.OrdinalIgnoreCase)) continue;

                var m = nhanCungDong.Match(trimmed);
                if (m.Success)
                {
                    var v = m.Groups["v"].Value.Trim().TrimEnd('.', ';');
                    if (v.Length > 0) return v.Length > 500 ? v.Substring(0, 500) : v;
                    continue;
                }

                var chuan = RegexBoSoThuTuDau.Replace(trimmed, "").TrimEnd(':').Trim().ToLowerInvariant();
                if (Array.IndexOf(tieuDeRieng, chuan) >= 0)
                {
                    for (int j = i + 1; j < dongs.Length; j++)
                    {
                        var noi = dongs[j].Trim();
                        if (noi.Length == 0) continue;
                        if (noi.StartsWith("Căn cứ", StringComparison.OrdinalIgnoreCase)) continue;
                        return noi.Length > 500 ? noi.Substring(0, 500) : noi.TrimEnd('.');
                    }
                }
            }
            return null;
        }
    }
}
