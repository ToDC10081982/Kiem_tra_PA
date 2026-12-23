using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace KiemTraPA.Web.Services
{
    // =====================================================================
    // MucDoViPhamCalculator — lõi tính mức vi phạm + kết luận đánh giá.
    //
    // CĂN CỨ: CLAUDE.md mục 7 "Phân loại mức vi phạm". TOÀN BỘ bảng mức vi phạm,
    // quy tắc nâng bậc (modifier) và quy tắc kết luận là ĐỀ XUẤT, CHƯA được
    // Ban KHCN/ATTT xác nhận. Mọi màn hình dùng kết quả này phải hiển thị
    // partial _CanhBaoDeXuat.
    //
    // Class thuần C#, KHÔNG truy cập DB. Caller (DanhGiaController) nạp dữ liệu
    // qua Cls_sqlDanhGia rồi truyền vào dưới dạng DTO.
    //
    // ASSUMPTIONS (cần Ban KHCN/ATTT xác nhận):
    //  A1. Modifier KHÔNG cộng dồn: dù thỏa 1, 2 hay cả 3 điều kiện (a)(b)(c),
    //      một chi tiết chỉ được nâng TỐI ĐA 1 bậc. CLAUDE.md không nói rõ.
    //  A2. Điều kiện (c) "nhà thầu thực hiện mà không có giám sát": từ khi có cột thật
    //      PhuongAn.CoGiamSat (BIT NULL, database\06_schema_snapshot_giamsat.sql), áp dụng
    //      CHỈ KHI đội là NhaThau (có khai NhaThauDoiTac) VÀ CoGiamSat == false. CoGiamSat
    //      == true → có giám sát, KHÔNG áp dụng (c). CoGiamSat == null → CHƯA KHAI BÁO:
    //      KHÔNG tự nâng bậc (không suy đoán xấu nhất một cách im lặng khi thiếu dữ liệu —
    //      yêu cầu CLAUDE.md), nhưng ghi cảnh báo vào KetQuaTinhToan.LyDoModifierHoSo để
    //      người đánh giá biết cần bổ sung (xem CanhBaoCoGiamSatChuaKhaiBao).
    //  A3. Điều kiện (a) "cấp độ 3 trở lên": CapDoHTTT parse được thành số (vd "3", "3.0",
    //      "Cấp độ 3", "Cấp độ III", "CD4") và >= 3. Không parse được thì bỏ qua phần cấp độ
    //      (vẫn xét LoaiHeThong) NHƯNG có cảnh báo trong LyDoModifierHoSo (CanhBaoCapDo). Chuỗi có "ANQG" (HTTT quan trọng về ANQG) được coi
    //      là thỏa (a) theo đúng câu chữ CLAUDE.md mục 7.
    //  A4. Điều kiện (b) "vi phạm lặp lại": caller truyền vào tập TieuChiId đã bị
    //      KhongDat ở các DanhGia TRƯỚC ĐÓ (NgayDanhGia sớm hơn) của PhuongAn KHÁC
    //      cùng DoiCongTacId, chỉ tính DanhGia đã hoàn tất (ChoDuyet/DaDuyet) — xem
    //      sp_DanhGia_ViPhamLapLai_GetByDanhGiaId. So khớp theo TieuChiId (không theo
    //      Ma), nên khi tiêu chí được tạo bản ghi mới ở phiên bản sau thì không khớp.
    //  A5. KetQua=KhongDat với MucDo=KhuyenNghi: KHÔNG phải vi phạm (mục 7: "Không vi
    //      phạm nhưng nên cải thiện"), không nâng bậc, không tính vào SoNghiemTrong/
    //      SoNang/SoNhe; chỉ đếm SoKhuyenNghi.
    //  A6. Có >=1 ChuaDuThongTin và không có NghiemTrong/Nang: KetLuanDeXuat = null
    //      (trả hồ sơ bổ sung), KHÔNG bao giờ tự ra Dat/DatCoDieuKien. Nếu có
    //      NghiemTrong/Nang thì vẫn đề xuất KhongDat (kết luận đã bất lợi, không
    //      phụ thuộc thông tin thiếu) nhưng VẪN chặn hoàn tất.
    //  A7. KetQua rỗng/không hợp lệ được coi như ChuaDuThongTin (không bao giờ coi là Đạt).
    //
    // ---------------------------------------------------------------------
    // VÍ DỤ KIỂM TRA (unit-test-style, tính tay):
    //
    //  VD1. PhuongAn IT, CapDoHTTT="2", đội NoiBo, không có vi phạm trước.
    //       Chi tiết: [Dat, Dat, KhongDat/Nhe, KhongApDung]
    //       → không modifier; Nhe=1 → SoNhe=1, KetLuan = DatCoDieuKien, ChoPhepHoanTat=true.
    //
    //  VD2. Như VD1 nhưng LoaiHeThong="OT".
    //       → (a) thỏa: Nhe→Nang; SoNang=1 → KetLuan = KhongDat,
    //         ChoPhepDuyetDatCoDieuKien = true (lãnh đạo có thể đổi kèm ghi chú).
    //
    //  VD3. PhuongAn OT, đội NhaThau, NhaThauDoiTac="Cty ABC", CoGiamSat=false, tiêu chí X
    //       từng KhongDat ở hồ sơ trước của đội. Chi tiết: [KhongDat/Nhe (tiêu chí X)]
    //       → thỏa (a),(b),(c) nhưng chỉ nâng 1 bậc (A1): Nhe→Nang (KHÔNG lên NghiemTrong).
    //       SoNang=1 → KhongDat. Nếu CoGiamSat=true thì (c) không áp dụng (chỉ còn (a),(b)
    //       — vẫn nâng 1 bậc do A1 không cộng dồn). Nếu CoGiamSat=null (chưa khai báo) thì
    //       (c) cũng không áp dụng nhưng LyDoModifierHoSo có thêm cảnh báo yêu cầu bổ sung.
    //
    //  VD4. PhuongAn IT, CapDoHTTT="Cấp độ 3". Chi tiết: [KhongDat/Nang, KhongDat/NghiemTrong]
    //       → (a) thỏa: Nang→NghiemTrong; NghiemTrong giữ nguyên.
    //       SoNghiemTrong=2 → KhongDat, ChoPhepDuyetDatCoDieuKien = false.
    //
    //  VD5. PhuongAn IT, cấp độ 1. Chi tiết: [Dat, ChuaDuThongTin, KhongDat/Nhe]
    //       → SoNhe=1, CoThieuThongTin=true → KetLuanDeXuat = null, ChoPhepHoanTat=false,
    //         CanhBao = "Thiếu thông tin — cần trả hồ sơ yêu cầu bổ sung".
    //
    //  VD6. PhuongAn IT, cấp độ 1. Chi tiết: [Dat, Dat, KhongApDung]
    //       → không vi phạm → KetLuan = Dat.
    //
    //  VD7. PhuongAn IT, cấp độ 2, đội NhaThau nhưng NhaThauDoiTac rỗng.
    //       Chi tiết: [KhongDat/KhuyenNghi] → A5: không nâng, SoKhuyenNghi=1 → KetLuan = Dat.
    //
    //  VD8. Duyệt: kết quả VD2 (SoNang=1, KhongDat). Lãnh đạo chọn DatCoDieuKien
    //       với GhiChuDuyet rỗng → bị từ chối; có ghi chú biện pháp thay thế → hợp lệ.
    //       Kết quả VD4 (có NghiemTrong) → không được đổi khỏi KhongDat.
    // =====================================================================

    /// <summary>Mã mức vi phạm (khớp DanhGia_ChiTiet.MucDo / TieuChi.MucDoMacDinh).</summary>
    public static class MucDoViPham
    {
        public const string NghiemTrong = "NghiemTrong";
        public const string Nang = "Nang";
        public const string Nhe = "Nhe";
        public const string KhuyenNghi = "KhuyenNghi";

        public static readonly string[] TatCa = { NghiemTrong, Nang, Nhe, KhuyenNghi };

        public static bool HopLe(string m) => !string.IsNullOrWhiteSpace(m) && TatCa.Contains(m.Trim());

        public static string TenHienThi(string m)
        {
            switch (m)
            {
                case NghiemTrong: return "Nghiêm trọng";
                case Nang: return "Nặng";
                case Nhe: return "Nhẹ";
                case KhuyenNghi: return "Khuyến nghị";
                default: return "";
            }
        }

        public static string CssBadge(string m)
        {
            switch (m)
            {
                case NghiemTrong: return "badge-nghiem-trong";
                case Nang: return "badge-nang";
                case Nhe: return "badge-nhe";
                case KhuyenNghi: return "badge-khuyen-nghi";
                default: return "";
            }
        }
    }

    /// <summary>Mã kết quả từng tiêu chí (khớp DanhGia_ChiTiet.KetQua).</summary>
    public static class KetQuaTieuChi
    {
        public const string Dat = "Dat";
        public const string KhongDat = "KhongDat";
        public const string ChuaDuThongTin = "ChuaDuThongTin";
        public const string KhongApDung = "KhongApDung";

        public static readonly string[] TatCa = { Dat, KhongDat, ChuaDuThongTin, KhongApDung };

        public static bool HopLe(string k) => !string.IsNullOrWhiteSpace(k) && TatCa.Contains(k.Trim());

        public static string TenHienThi(string k)
        {
            switch (k)
            {
                case Dat: return "Đạt";
                case KhongDat: return "Không đạt";
                case ChuaDuThongTin: return "Chưa đủ thông tin";
                case KhongApDung: return "Không áp dụng";
                default: return "";
            }
        }
    }

    /// <summary>Mã kết luận (khớp DanhGia.KetLuan).</summary>
    public static class KetLuanDanhGia
    {
        public const string Dat = "Dat";
        public const string DatCoDieuKien = "DatCoDieuKien";
        public const string KhongDat = "KhongDat";

        public static readonly string[] TatCa = { Dat, DatCoDieuKien, KhongDat };

        public static string TenHienThi(string k)
        {
            switch (k)
            {
                case Dat: return "Đạt";
                case DatCoDieuKien: return "Đạt có điều kiện";
                case KhongDat: return "Không đạt";
                default: return "Chưa kết luận (trả hồ sơ bổ sung)";
            }
        }

        public static string CssBadge(string k)
        {
            switch (k)
            {
                case Dat: return "badge-dat";
                case DatCoDieuKien: return "badge-dat-dieu-kien";
                case KhongDat: return "badge-khong-dat";
                default: return "badge-secondary";
            }
        }
    }

    /// <summary>Đầu vào cho 1 dòng chấm.</summary>
    public class ChiTietDanhGiaInput
    {
        public string TieuChiId { get; set; }
        public string KetQua { get; set; }
        /// <summary>Mức người đánh giá xác nhận/sửa (mức GỐC, trước modifier).</summary>
        public string MucDoNguoiDanhGia { get; set; }
        /// <summary>TieuChi.MucDoMacDinh — chỉ dùng làm gợi ý/fallback khi người đánh giá chưa chọn mức.</summary>
        public string MucDoMacDinh { get; set; }
    }

    /// <summary>Bối cảnh hồ sơ để xét modifier (a)(b)(c).</summary>
    public class BoiCanhModifier
    {
        public string LoaiHeThong { get; set; }   // IT / OT / IT_OT
        public string CapDoHTTT { get; set; }
        public string LoaiDoi { get; set; }       // NoiBo / NhaThau
        public string NhaThauDoiTac { get; set; }
        /// <summary>
        /// PhuongAn.CoGiamSat (BIT NULL — database\06_schema_snapshot_giamsat.sql). true = có giám
        /// sát; false = không có giám sát; null = chưa khai báo (xem A2, ThoaDieuKienC).
        /// </summary>
        public bool? CoGiamSat { get; set; }
        /// <summary>TieuChiId từng KhongDat ở DanhGia trước của PhuongAn khác cùng đội (A4).</summary>
        public ICollection<string> TieuChiIdViPhamTruocDo { get; set; } = new List<string>();
    }

    public class ChiTietKetQuaTinh
    {
        public string TieuChiId { get; set; }
        public string KetQua { get; set; }
        /// <summary>Mức gốc người đánh giá chọn (null nếu không phải KhongDat).</summary>
        public string MucDoGoc { get; set; }
        /// <summary>Mức cuối sau modifier — giá trị lưu vào DanhGia_ChiTiet.MucDo.</summary>
        public string MucDoSauDieuChinh { get; set; }
        public bool DaNangBac { get; set; }
        public string LyDoNangBac { get; set; }
    }

    public class KetQuaTinhToan
    {
        public List<ChiTietKetQuaTinh> ChiTiet { get; set; } = new List<ChiTietKetQuaTinh>();
        public int SoNghiemTrong { get; set; }
        public int SoNang { get; set; }
        public int SoNhe { get; set; }
        public int SoKhuyenNghi { get; set; }
        public int SoChuaDuThongTin { get; set; }
        public bool CoThieuThongTin { get; set; }
        /// <summary>Dat / DatCoDieuKien / KhongDat; null = chưa kết luận được (trả hồ sơ bổ sung).</summary>
        public string KetLuanDeXuat { get; set; }
        public bool ChoPhepHoanTat { get; set; }
        /// <summary>True khi không có NghiemTrong và có >=1 Nang: lãnh đạo được đổi sang DatCoDieuKien kèm ghi chú.</summary>
        public bool ChoPhepDuyetDatCoDieuKien { get; set; }
        public string CanhBao { get; set; }
        public List<string> DanhSachLoi { get; set; } = new List<string>();
        /// <summary>Lý do modifier áp dụng ở cấp hồ sơ (a)/(c) — để hiển thị.</summary>
        public List<string> LyDoModifierHoSo { get; set; } = new List<string>();
    }

    public static class MucDoViPhamCalculator
    {
        public const string CanhBaoThieuThongTin = "Thiếu thông tin — cần trả hồ sơ yêu cầu bổ sung";

        /// <summary>Nâng 1 bậc: Nhe→Nang, Nang→NghiemTrong, NghiemTrong giữ nguyên. KhuyenNghi không nâng (A5).</summary>
        public static string NangMotBac(string mucDo)
        {
            switch (mucDo)
            {
                case MucDoViPham.Nhe: return MucDoViPham.Nang;
                case MucDoViPham.Nang: return MucDoViPham.NghiemTrong;
                default: return mucDo;
            }
        }

        /// <summary>
        /// Parse cấp độ HTTT; null nếu không parse được (A3).
        /// Lỗi nghiệp vụ (2), rà soát 2026-12-23: dữ liệu thật (TCVN 11930) ghi dạng thập phân
        /// "3.0"/"4.0" và chữ số La Mã ("Cấp độ III") — trước đây "3.0" KHÔNG parse được nên bỏ
        /// qua modifier (a) một cách im lặng. Nay nhận:
        ///   "3", "3.0", "3,0", "Cấp 3", "Cấp độ 3", "cap do 3", "CD3", "CĐ 3", "Cấp độ III", "III" (I–V),
        ///   có/không dấu, hoa/thường. Phần thập phân khác 0 (vd "3.5") → null (không có trong thang).
        /// Không parse được → null; Tinh() thêm cảnh báo vào LyDoModifierHoSo (xem CanhBaoCapDo).
        /// </summary>
        public static int? ParseCapDo(string capDo)
        {
            if (string.IsNullOrWhiteSpace(capDo)) return null;
            string t = BoDau(capDo.Trim()).ToLowerInvariant();
            t = Regex.Replace(t, @"\s+", " ").Trim();
            // Bỏ tiền tố "cap do" / "cap" / "cd" / "level" (đã bỏ dấu: "cấp độ"→"cap do", "CĐ"→"cd").
            t = Regex.Replace(t, @"^(cap\s*do|cap|cd|level)\s*[:\-]?\s*", "");
            t = t.TrimEnd('.', ' ');

            var mSo = Regex.Match(t, @"^(\d+)(?:[.,](\d+))?$");
            if (mSo.Success)
            {
                int n;
                if (!int.TryParse(mSo.Groups[1].Value, out n)) return null;
                if (mSo.Groups[2].Success && mSo.Groups[2].Value.Trim('0').Length > 0) return null; // "3.5"
                if (n < 1 || n > 5) return null; // thang cấp độ HTTT chỉ 1–5 (NĐ 85/2016)
                return n;
            }

            switch (t)
            {
                case "i": return 1;
                case "ii": return 2;
                case "iii": return 3;
                case "iv": return 4;
                case "v": return 5;
            }
            return null;
        }

        /// <summary>
        /// Cảnh báo (lỗi nghiệp vụ (2)) khi hồ sơ có ghi CapDoHTTT nhưng hệ thống không hiểu được
        /// (không phải số 1–5, La Mã I–V, hay "ANQG") — khi đó modifier (a) theo cấp độ KHÔNG được
        /// xét, người đánh giá phải tự kiểm tra. Trả null nếu không cần cảnh báo.
        /// </summary>
        public static string CanhBaoCapDo(BoiCanhModifier bc)
        {
            var capDo = (bc?.CapDoHTTT ?? "").Trim();
            if (capDo.Length == 0) return null;
            if (capDo.IndexOf("ANQG", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (ParseCapDo(capDo).HasValue) return null;
            return "Không đọc được cấp độ HTTT \"" + capDo + "\" (cần dạng 1–5, 3.0, \"Cấp độ III\" hoặc ANQG) — hệ thống KHÔNG xét nâng bậc theo cấp độ, người đánh giá cần tự kiểm tra.";
        }

        /// <summary>Bỏ dấu tiếng Việt (đ→d) để so khớp tiền tố cấp độ.</summary>
        private static string BoDau(string s)
        {
            var chuan = s.Replace('đ', 'd').Replace('Đ', 'D').Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(chuan.Length);
            foreach (var ch in chuan)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        /// <summary>Điều kiện (a): OT/IT_OT hoặc cấp độ >= 3 hoặc HTTT quan trọng về ANQG.</summary>
        public static bool ThoaDieuKienA(BoiCanhModifier bc, out string lyDo)
        {
            lyDo = null;
            var loai = (bc?.LoaiHeThong ?? "").Trim().ToUpperInvariant();
            if (loai == "OT" || loai == "IT_OT")
            {
                lyDo = "(a) Hệ thống tác động là " + loai;
                return true;
            }
            var capDo = ParseCapDo(bc?.CapDoHTTT);
            if (capDo.HasValue && capDo.Value >= 3)
            {
                lyDo = "(a) HTTT cấp độ " + capDo.Value;
                return true;
            }
            if ((bc?.CapDoHTTT ?? "").IndexOf("ANQG", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                lyDo = "(a) HTTT quan trọng về ANQG";
                return true;
            }
            return false;
        }

        /// <summary>Đội là nhà thầu VÀ có khai báo nhà thầu/đối tác (tiền điều kiện của (c) và của cảnh báo thiếu CoGiamSat).</summary>
        private static bool LaDoiNhaThau(BoiCanhModifier bc)
        {
            return bc != null
                && string.Equals((bc.LoaiDoi ?? "").Trim(), "NhaThau", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(bc.NhaThauDoiTac);
        }

        /// <summary>
        /// Điều kiện (c) — đội nhà thầu/bên thứ ba thực hiện MÀ KHÔNG CÓ GIÁM SÁT (A2).
        /// Đọc PhuongAn.CoGiamSat thật: false → áp dụng (c); true → không áp dụng; null (chưa khai
        /// báo) → KHÔNG áp dụng (không suy đoán xấu nhất khi thiếu dữ liệu — xem
        /// CanhBaoCoGiamSatChuaKhaiBao để hiển thị cảnh báo riêng cho trường hợp null).
        /// </summary>
        public static bool ThoaDieuKienC(BoiCanhModifier bc, out string lyDo)
        {
            lyDo = null;
            if (!LaDoiNhaThau(bc)) return false;
            if (bc.CoGiamSat == false)
            {
                lyDo = "(c) Nhà thầu/bên thứ ba thực hiện, không có giám sát (CoGiamSat = false)";
                return true;
            }
            return false;
        }

        /// <summary>
        /// Cảnh báo riêng (A2) khi đội là nhà thầu nhưng CoGiamSat chưa được khai báo (null): không
        /// tự nâng bậc, nhưng vẫn cần báo cho người đánh giá biết để bổ sung thông tin. Dùng cơ chế
        /// hiển thị sẵn có KetQuaTinhToan.LyDoModifierHoSo (không thêm cơ chế cảnh báo mới).
        /// </summary>
        public static string CanhBaoCoGiamSatChuaKhaiBao(BoiCanhModifier bc)
        {
            if (LaDoiNhaThau(bc) && bc.CoGiamSat == null)
                return "(c) Chưa khai báo \"Có giám sát\" cho đội nhà thầu — hệ thống KHÔNG tự nâng bậc khi thiếu dữ liệu này; cần bổ sung để xác định đúng.";
            return null;
        }

        public static KetQuaTinhToan Tinh(IEnumerable<ChiTietDanhGiaInput> chiTiet, BoiCanhModifier boiCanh)
        {
            var kq = new KetQuaTinhToan();
            boiCanh = boiCanh ?? new BoiCanhModifier();
            var viPhamTruoc = new HashSet<string>(boiCanh.TieuChiIdViPhamTruocDo ?? new List<string>());

            string lyDoA, lyDoC;
            bool thoaA = ThoaDieuKienA(boiCanh, out lyDoA);
            bool thoaC = ThoaDieuKienC(boiCanh, out lyDoC);
            if (thoaA) kq.LyDoModifierHoSo.Add(lyDoA);
            if (thoaC) kq.LyDoModifierHoSo.Add(lyDoC);
            var canhBaoGiamSat = CanhBaoCoGiamSatChuaKhaiBao(boiCanh);
            if (!string.IsNullOrEmpty(canhBaoGiamSat)) kq.LyDoModifierHoSo.Add(canhBaoGiamSat);
            var canhBaoCapDo = CanhBaoCapDo(boiCanh);
            if (!string.IsNullOrEmpty(canhBaoCapDo)) kq.LyDoModifierHoSo.Add(canhBaoCapDo);

            foreach (var ct in chiTiet ?? Enumerable.Empty<ChiTietDanhGiaInput>())
            {
                var dong = new ChiTietKetQuaTinh { TieuChiId = ct.TieuChiId };
                var ketQua = (ct.KetQua ?? "").Trim();

                if (!KetQuaTieuChi.HopLe(ketQua))
                {
                    // A7: chưa chọn / giá trị lạ → coi như ChuaDuThongTin, không bao giờ là Đạt.
                    if (!string.IsNullOrEmpty(ketQua))
                        kq.DanhSachLoi.Add("Tiêu chí " + ct.TieuChiId + ": kết quả không hợp lệ '" + ketQua + "'.");
                    ketQua = KetQuaTieuChi.ChuaDuThongTin;
                }
                dong.KetQua = ketQua;

                if (ketQua == KetQuaTieuChi.Dat || ketQua == KetQuaTieuChi.KhongApDung)
                {
                    dong.MucDoGoc = null;
                    dong.MucDoSauDieuChinh = null;
                }
                else if (ketQua == KetQuaTieuChi.ChuaDuThongTin)
                {
                    dong.MucDoGoc = null;
                    dong.MucDoSauDieuChinh = null;
                    kq.SoChuaDuThongTin++;
                }
                else // KhongDat
                {
                    var goc = (ct.MucDoNguoiDanhGia ?? "").Trim();
                    if (!MucDoViPham.HopLe(goc))
                    {
                        // Người đánh giá chưa chọn mức: dùng gợi ý MucDoMacDinh.
                        goc = (ct.MucDoMacDinh ?? "").Trim();
                    }
                    if (!MucDoViPham.HopLe(goc))
                    {
                        kq.DanhSachLoi.Add("Tiêu chí " + ct.TieuChiId + ": 'Không đạt' nhưng chưa xác định mức vi phạm.");
                        dong.MucDoGoc = null;
                        dong.MucDoSauDieuChinh = null;
                        kq.ChiTiet.Add(dong);
                        continue;
                    }
                    dong.MucDoGoc = goc;

                    if (goc == MucDoViPham.KhuyenNghi)
                    {
                        // A5: không phải vi phạm, không nâng bậc.
                        dong.MucDoSauDieuChinh = goc;
                        kq.SoKhuyenNghi++;
                        kq.ChiTiet.Add(dong);
                        continue;
                    }

                    var lyDo = new List<string>();
                    if (thoaA) lyDo.Add(lyDoA);
                    if (!string.IsNullOrEmpty(ct.TieuChiId) && viPhamTruoc.Contains(ct.TieuChiId))
                        lyDo.Add("(b) Vi phạm lặp lại ở hồ sơ trước của cùng đội");
                    if (thoaC) lyDo.Add(lyDoC);

                    // A1: thỏa bao nhiêu điều kiện cũng chỉ nâng TỐI ĐA 1 bậc.
                    var sau = lyDo.Count > 0 ? NangMotBac(goc) : goc;
                    dong.MucDoSauDieuChinh = sau;
                    dong.DaNangBac = sau != goc;
                    dong.LyDoNangBac = lyDo.Count > 0
                        ? (dong.DaNangBac ? "Nâng 1 bậc: " : "Đã ở mức cao nhất, giữ nguyên: ") + string.Join("; ", lyDo)
                        : null;

                    switch (sau)
                    {
                        case MucDoViPham.NghiemTrong: kq.SoNghiemTrong++; break;
                        case MucDoViPham.Nang: kq.SoNang++; break;
                        case MucDoViPham.Nhe: kq.SoNhe++; break;
                    }
                }
                kq.ChiTiet.Add(dong);
            }

            kq.CoThieuThongTin = kq.SoChuaDuThongTin > 0;

            // Quy tắc kết luận (CLAUDE.md mục 7, đề xuất).
            if (kq.SoNghiemTrong > 0)
            {
                kq.KetLuanDeXuat = KetLuanDanhGia.KhongDat;
                kq.ChoPhepDuyetDatCoDieuKien = false;
            }
            else if (kq.SoNang > 0)
            {
                kq.KetLuanDeXuat = KetLuanDanhGia.KhongDat;
                kq.ChoPhepDuyetDatCoDieuKien = true;
            }
            else if (kq.CoThieuThongTin)
            {
                kq.KetLuanDeXuat = null; // A6
            }
            else if (kq.SoNhe > 0)
            {
                kq.KetLuanDeXuat = KetLuanDanhGia.DatCoDieuKien;
            }
            else
            {
                kq.KetLuanDeXuat = KetLuanDanhGia.Dat;
            }

            if (kq.CoThieuThongTin) kq.CanhBao = CanhBaoThieuThongTin;
            kq.ChoPhepHoanTat = !kq.CoThieuThongTin && kq.DanhSachLoi.Count == 0 && kq.KetLuanDeXuat != null;
            return kq;
        }

        /// <summary>
        /// Kiểm tra kết luận lãnh đạo chọn khi duyệt (dựa trên kết quả tính lại phía server).
        /// - Giữ đúng kết luận đề xuất: luôn hợp lệ.
        /// - Đổi KhongDat → DatCoDieuKien: CHỈ khi không có NghiemTrong, có Nang, và có GhiChuDuyet
        ///   (biện pháp thay thế được chấp nhận). Không bao giờ tự động.
        /// - Đổi sang kết luận NGHIÊM HƠN (vd DatCoDieuKien → KhongDat, Dat → DatCoDieuKien/KhongDat):
        ///   cho phép nhưng bắt buộc ghi chú lý do (assumption, cần xác nhận).
        /// - Mọi trường hợp khác (nới lỏng, đổi sang Dat khi có vi phạm): từ chối.
        /// </summary>
        public static bool KiemTraKetLuanDuyet(KetQuaTinhToan kq, string ketLuanMoi, string ghiChuDuyet, out string loi)
        {
            loi = null;
            if (kq == null) { loi = "Không có dữ liệu đánh giá."; return false; }
            if (!kq.ChoPhepHoanTat)
            {
                loi = kq.CoThieuThongTin ? CanhBaoThieuThongTin : "Đánh giá chưa hoàn chỉnh, chưa thể duyệt.";
                return false;
            }
            if (!KetLuanDanhGia.TatCa.Contains(ketLuanMoi ?? ""))
            {
                loi = "Kết luận không hợp lệ.";
                return false;
            }
            if (ketLuanMoi == kq.KetLuanDeXuat) return true;

            bool coGhiChu = !string.IsNullOrWhiteSpace(ghiChuDuyet) && ghiChuDuyet.Trim().Length >= 10;

            if (kq.KetLuanDeXuat == KetLuanDanhGia.KhongDat && ketLuanMoi == KetLuanDanhGia.DatCoDieuKien)
            {
                if (!kq.ChoPhepDuyetDatCoDieuKien)
                {
                    loi = "Có vi phạm Nghiêm trọng: bắt buộc Không đạt, không được đổi kết luận.";
                    return false;
                }
                if (!coGhiChu)
                {
                    loi = "Đổi sang 'Đạt có điều kiện' phải ghi rõ biện pháp thay thế được chấp nhận (tối thiểu 10 ký tự).";
                    return false;
                }
                return true;
            }

            if (MucNghiem(ketLuanMoi) > MucNghiem(kq.KetLuanDeXuat))
            {
                if (!coGhiChu)
                {
                    loi = "Đổi sang kết luận nghiêm hơn phải ghi rõ lý do (tối thiểu 10 ký tự).";
                    return false;
                }
                return true;
            }

            loi = "Không được nới lỏng kết luận '" + KetLuanDanhGia.TenHienThi(kq.KetLuanDeXuat)
                + "' thành '" + KetLuanDanhGia.TenHienThi(ketLuanMoi) + "'.";
            return false;
        }

        private static int MucNghiem(string ketLuan)
        {
            switch (ketLuan)
            {
                case KetLuanDanhGia.Dat: return 0;
                case KetLuanDanhGia.DatCoDieuKien: return 1;
                case KetLuanDanhGia.KhongDat: return 2;
                default: return -1;
            }
        }
    }
}
