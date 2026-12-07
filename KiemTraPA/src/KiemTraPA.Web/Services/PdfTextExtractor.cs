using System;
using System.IO;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.Services
{
    /// <summary>
    /// Trich xuat van ban thuan (plain text) tu LOP TEXT cua file .pdf (KHONG phai OCR) de
    /// nguoi danh gia doc truc tiep tren man hinh Checklist, dung mau da co cua
    /// DocxTextExtractor cho .docx. Dung thu vien UglyToad.PdfPig de doc tung trang va biet
    /// trang do co lop text hay khong - day la "Buoc 1/2" cua lo trinh 3 nhanh PDF
    /// (specs\001-pdf-extraction-ocr\spec.md):
    ///   (1) PDF co lop text Unicode sach            -> CoLopTextTrucTiep=true, ExtractText,
    ///       khong CoDauHieuFontCu                   (User Story 1 - DA LAM)
    ///   (2) PDF co lop text nhung font cu (TCVN3/VNI)-> CoLopTextTrucTiep=true, ExtractText,
    ///       CoDauHieuFontCu=true -> bao "chua ho tro", KHONG hien chu rac
    ///                                                 (User Story 2 - DA LAM)
    ///   (3) PDF khong co lop text nao (anh scan)     -> CoLopTextTrucTiep=false -> can OCR
    ///                                                 (User Story 3 - DA LAM, 2026-12-07.
    ///       Doi huong so voi ke hoach ban dau: KHONG dung PaddleOCR (khong xin duoc khoa
    ///       thuc tu quan tri ha tang PTC1), ma dung DeepSeek-OCR qua Ollama noi bo
    ///       (10.6.0.42:11435) - xem Services/PdfScanOcrService.cs,
    ///       Services/DeepSeekOcrClient.cs, Services/PdfPageImageRenderer.cs va
    ///       specs/001-pdf-extraction-ocr/research.md Quyet dinh 2.
    ///
    /// LUU Y AN TOAN CHUOI CUNG (QUAN TRONG - doc truoc khi dua vao production):
    /// Tai thoi diem viet code nay (thang 12/2025), NuGet.org CHI con dung DUY NHAT 2 ban
    /// cua package "UglyToad.PdfPig": "0.1.9-alpha001-patch1" va "1.7.0-custom-5" (dang
    /// dung trong du an, xem packages.config). Ca hai deu KHONG phai ban phat hanh chinh
    /// thuc cua tac gia goc cua PdfPig (repo goc: https://github.com/UglyToad/PdfPig):
    ///   - nuspec rong (khong co description/license/projectUrl thuc, chi co
    ///     "Package Description" mac dinh).
    ///   - "Owners" tren trang NuGet.org la "grinay", KHONG phai tac gia/to chuc goc.
    ///   - Toan bo lich su cac ban 0.1.0-0.1.8 (ban chinh thuc, co license/readme day du) DA
    ///     BI XOA khoi NuGet.org - da kiem tra truc tiep qua flat container
    ///     (api.nuget.org/v3-flatcontainer/uglytoad.pdfpig/{version}/...), tat ca deu tra ve
    ///     404, chi 2 ban noi tren con ton tai.
    /// DA kiem tra thu cong truoc khi quyet dinh dung ban "1.7.0-custom-5" nay: giai nen
    /// .dll ben trong co debug path
    /// "/Users/grinay/RiderProjects/PdfPig2/src/UglyToad.PdfPig/obj/Release/netstandard2.0/
    /// UglyToad.PdfPig.pdb" va day du cac namespace/class dung cua PdfPig thuc (PdfDocument,
    /// Content.Page, Content.Letter, Content.Word, AcroForms, Outline.Bookmarks,
    /// Writer.PdfDocumentBuilder...) - kha nang cao day la ban build lai/tiep quan khong
    /// chinh thuc (community republish) sau mot su co ve quyen publish NuGet cua tac gia
    /// goc, KHONG phai goi gian lap/doc hai ro rang. Nhung VAN la nguon KHONG chinh thuc,
    /// chua duoc tac gia goc xac nhan. KHUYEN NGHI nguoi phu trach PTC1 tu xac nhan lai
    /// truoc khi dua vao moi truong production - mot trong cac huong:
    ///   (a) Doi chieu/tu build lai UglyToad.PdfPig tu source code chinh thuc tren GitHub
    ///       (https://github.com/UglyToad/PdfPig) roi thay the file .dll trong
    ///       packages\UglyToad.PdfPig*.1.7.0-custom-5\lib\net46\.
    ///   (b) Doi sang thu vien thay the da neu trong research.md Quyet dinh 1
    ///       (BitMiracle.Docotic.Pdf - can xac nhan license noi bo PTC1 truoc).
    ///   (c) Lay ban PdfPig da duoc to chuc PTC1 kiem duyet qua kenh noi bo (vi du artifact
    ///       repository rieng) thay vi nuget.org cong khai.
    /// Day la ly do Viec 1 (cai NuGet) duoc ghi nhan la "chua xac nhan an toan hoan toan" -
    /// xem bao cao cuoi cung cua tac vu nay.
    /// </summary>
    public static class PdfTextExtractor
    {
        /// <summary>Danh sach phan mo rong duoc ho tro boi ham nay (chi .pdf).</summary>
        public static bool DuocHoTro(string tenFile)
        {
            if (string.IsNullOrEmpty(tenFile)) return false;
            string ext = Path.GetExtension(tenFile).ToLowerInvariant();
            return ext == ".pdf";
        }

        /// <summary>
        /// True neu it nhat 1 trang cua file PDF co lop text (Letters khac rong) - tuc
        /// thuoc nhom (1)/(2) o tren (co the trich truc tiep, can kiem tra them font cu).
        /// False neu KHONG trang nao co lop text (toan bo la anh scan - nhom (3), can OCR).
        /// Nem exception ra ngoai (khong tu bat o day) neu file loi/ma hoa khong mo duoc -
        /// de Controller (PhuongAnController.XemNoiDungFile) tu bat va bao thong bao loi ro
        /// rang cho nguoi dung, dung nguyen tac "khong duoc im lang tra ve false khi that ra
        /// la loi mo file" (spec.md FR-006, FR-007 - phan biet ro loi vs khong co lop text).
        /// </summary>
        public static bool CoLopTextTrucTiep(string duongDanFile)
        {
            using (PdfDocument document = PdfDocument.Open(duongDanFile))
            {
                foreach (Page page in document.GetPages())
                {
                    if (page.Letters != null && page.Letters.Count > 0)
                        return true;
                }

                return false;
            }
        }

        /// <summary>
        /// Noi toan van cac trang CO lop text (dung thuoc tinh Page.Text - PdfPig da tu ghep
        /// cac Letter theo thu tu doc hop ly trong 1 trang). Trang nao khong co lop text thi
        /// bo qua - phong thu cho truong hop PDF hon hop nhieu loai trang (spec.md Edge
        /// Cases: "mot so trang la text sach, mot so trang la anh scan" - xu ly o muc "lay
        /// duoc gi thi lay", KHONG doan noi dung cho trang khong co text).
        ///
        /// Goi ham nay CHI khi CoLopTextTrucTiep da tra true (tranh goi PdfDocument.Open 2
        /// lan cho 1 request - Controller tu quyet dinh trinh tu goi).
        /// Nem exception ra ngoai nhu CoLopTextTrucTiep, cung ly do.
        /// </summary>
        public static string ExtractText(string duongDanFile)
        {
            var sb = new StringBuilder();

            using (PdfDocument document = PdfDocument.Open(duongDanFile))
            {
                foreach (Page page in document.GetPages())
                {
                    if (page.Letters == null || page.Letters.Count == 0) continue;

                    sb.AppendLine(page.Text);
                    sb.AppendLine();
                }
            }

            return sb.ToString().Trim();
        }

        /// <summary>
        /// Dung cho truong hop file CHUA duoc luu ra dia (vd nguoi dung vua chon file de
        /// "Nhap nhanh" luc tao ho so, PhuongAnId chua ton tai - giong ly do
        /// DocxTextExtractor.ExtractTextFromStream ton tai). Mo PdfDocument DUY NHAT 1 lan
        /// tu stream (khac voi cap CoLopTextTrucTiep/ExtractText theo duong dan o tren, von
        /// can goi 2 lan rieng biet tren 1 duong dan file - voi stream thi lam vay se phai tu
        /// reset Position giua 2 lan, nen gop lam 1 lan doc cho don gian/chac chan hon), tra
        /// ve ca co-lop-text (qua tham so out) va noi dung trich duoc cung luc.
        /// Nem exception ra ngoai nhu CoLopTextTrucTiep/ExtractText (duong dan), cung ly do.
        /// </summary>
        public static string ExtractTextFromStream(Stream stream, out bool coLopText)
        {
            var sb = new StringBuilder();
            coLopText = false;

            using (PdfDocument document = PdfDocument.Open(stream))
            {
                foreach (Page page in document.GetPages())
                {
                    if (page.Letters == null || page.Letters.Count == 0) continue;

                    coLopText = true;
                    sb.AppendLine(page.Text);
                    sb.AppendLine();
                }
            }

            return sb.ToString().Trim();
        }

        /// <summary>
        /// True neu loi do file PDF bi ma hoa/dat mat khau mo (khong phai loi "font cu" hay
        /// "anh scan") - dung de Controller phan biet dung loai thong bao theo
        /// contracts\xem-noi-dung-file.md. Goi trong catch cua CoLopTextTrucTiep/ExtractText.
        /// </summary>
        public static bool LaLoiFileMaHoa(Exception ex)
        {
            return ex is PdfDocumentEncryptedException;
        }

        /// <summary>
        /// Tach tu PhuongAnController (truoc la "private static bool CoDauHieuFontCu", chi
        /// dung cho nhanh .docx, dong ~690) sang day de DUNG CHUNG duoc cho ca nhanh .pdf moi
        /// (CLAUDE.md Viec 3) - KHONG doi logic heuristic ben trong, chi doi pham vi truy
        /// cap (private -> public) va vi tri (Controller -> Service, vi ham nay lien quan
        /// toi hien thi van ban noi chung, khong rieng gi .docx).
        ///
        /// Nhan dien heuristic don gian (khong chuyen doi font) van ban dung font cu
        /// (TCVN3/VNI...) sau khi trich xuat - cac font nay ma hoa dau tieng Viet bang vung
        /// ky tu khac Unicode nen khi doc ra se la mot day ky tu la (khong lien quan gi toi
        /// tieng Viet/ASCII). Ty le ky tu khong hop le > 15% (tren tong ky tu khong phai
        /// khoang trang) -> coi la co dau hieu font cu.
        /// </summary>
        public static bool CoDauHieuFontCu(string noiDung)
        {
            if (string.IsNullOrEmpty(noiDung)) return false;

            int tongKyTuKhongTrang = 0;
            int soKyTuKhongHopLe = 0;
            foreach (char c in noiDung)
            {
                if (char.IsWhiteSpace(c)) continue;
                tongKyTuKhongTrang++;
                if (!LaKyTuHopLe(c)) soKyTuKhongHopLe++;
            }

            if (tongKyTuKhongTrang == 0) return false;
            return (double)soKyTuKhongHopLe / tongKyTuKhongTrang > 0.15;
        }

        /// <summary>
        /// Tach cung voi CoDauHieuFontCu (truoc la "private static bool LaKyTuHopLe" trong
        /// PhuongAnController, dong ~672) - KHONG doi logic.
        ///
        /// Ky tu duoc coi la "hop le" cho van ban tieng Viet/ASCII thong thuong, xet theo ma
        /// Unicode (dung so hex thay vi chuoi ky tu truc tiep, de tranh loi chuyen doi khi
        /// chuoi di qua cac lop encode/decode trung gian): ASCII; Latin-1 Supplement +
        /// Latin Extended-A/B (cho O moc, U moc, D gach...); Latin Extended Additional
        /// (nguyen am co dau tieng Viet nhu a nang, a mu nang...); mot so dau cau kieu chu
        /// pho bien; ky hieu Dong VN.
        /// </summary>
        private static bool LaKyTuHopLe(char c)
        {
            int ma = c;
            if (ma <= 0x007F) return true;
            if (ma >= 0x00A0 && ma <= 0x024F) return true;
            if (ma >= 0x1E00 && ma <= 0x1EFF) return true;
            if (ma >= 0x2010 && ma <= 0x2027) return true;
            if (ma == 0x20AB) return true;
            return false;
        }

        /// <summary>
        /// 16 tu tieng Viet rat pho bien trong van ban hanh chinh/ky thuat (phuong an thi
        /// cong, bien ban...) - dung lam "mo neo" de do mat do tu co nghia trong noi dung da
        /// trich. Dung substring (khong tach tu) vi noi dung trich tu PDF co the mat dau
        /// cach giua cac tu do PdfPig ghep nham toa do - substring van bat duoc trong truong
        /// hop do, con dem theo tu (split) se bi lech.
        /// </summary>
        private static readonly string[] TuPhoBien = new[]
        {
            "của", "và", "là", "trong", "theo", "được", "công", "việc",
            "thực", "hiện", "đơn", "vị", "biện", "pháp", "điện", "lực"
        };

        /// <summary>
        /// Nhan dien "chu rac" - truong hop PDF co lop text, TOAN BO ky tu nam trong vung
        /// Unicode hop le (CoDauHieuFontCu tra false vi khong co ky tu la nao) nhung noi dung
        /// van KHONG doc duoc - phat hien thuc te tren mau GL_PA (CLAUDE.md muc 13, phat hien
        /// qua 2 lan dieu tra fork): nguyen nhan likely la ToUnicode CMap bi hong/thieu trong
        /// font nhung cua PDF, PdfPig tra ve dung ky tu ASCII nhung sai hoan toan nghia goc.
        /// CoDauHieuFontCu KHONG bat duoc truong hop nay vi no chi do ty le ky tu NGOAI vung
        /// Unicode hop le - o day tat ca ky tu DEU hop le, chi la sai nghia.
        ///
        /// Heuristic: dem so lan xuat hien (khong phan biet hoa/thuong, theo substring) cua
        /// 16 tu tieng Viet rat pho bien (TuPhoBien) trong noi dung, chia cho (do dai van
        /// ban / 1000) de ra mat do "tu co nghia / 1000 ky tu". Van ban tieng Viet binh
        /// thuong (hanh chinh/ky thuat) luon co mat do rat cao do cac tu nay xuat hien day
        /// dac; van ban rac thi gan nhu khong co tu nao trong so 16 tu tren xuat hien dung.
        ///
        /// Nguong da kiem chung thuc te tren 21 file mau thuc cua PTC1 (xem CLAUDE.md muc
        /// 13 - ket qua dieu tra qua 2 fork doc toan bo Du_lieu_PA_mau): 11 file RAC co ty le
        /// 1.58-3.82; 9 file SACH co ty le 10.84-23.90 - co khoang trong tu nhien ro ret giua
        /// 3.82 va 10.84. Chon nguong 7.0 (giua khoang trong, lech ve phia an toan hon cho
        /// "rac" - tuc uu tien bat du chu rac, chiu rui ro tu choi nham mot so file sach co
        /// mat do tu thap bat thuong, hon la de lot mot file rac nao qua) theo yeu cau nguoi
        /// dung ("nguong 6-7").
        ///
        /// Chi ap dung khi van ban du dai (>= 500 ky tu) - van ban qua ngan (vd 1 dong tieu
        /// de) khong du du lieu de tinh mat do co y nghia, de tranh bao nham.
        /// </summary>
        public static bool CoDauHieuChuRac(string noiDung)
        {
            if (string.IsNullOrEmpty(noiDung) || noiDung.Length < 500) return false;

            string haLower = noiDung.ToLowerInvariant();
            int soLanXuatHien = 0;
            foreach (string tu in TuPhoBien)
            {
                int idx = 0;
                while ((idx = haLower.IndexOf(tu, idx, StringComparison.Ordinal)) >= 0)
                {
                    soLanXuatHien++;
                    idx += tu.Length;
                }
            }

            double tyLe = soLanXuatHien / (noiDung.Length / 1000.0);
            return tyLe < 7.0;
        }
    }
}
