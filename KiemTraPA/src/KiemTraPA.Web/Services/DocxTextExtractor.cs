using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.Services
{
    /// <summary>
    /// Trich xuat van ban thuan (plain text) tu file .docx de hien thi cho nguoi
    /// danh gia doc truc tiep tren man hinh Checklist, khong can mo Word rieng.
    ///
    /// LUU Y PHAM VI: day la trich xuat text co hoc tu XML cua file .docx (khong
    /// dung AI/cloud nao, 100% chay cuc bo bang thu vien DocumentFormat.OpenXml).
    /// Day la BUOC 1 cua lo trinh - chi doc duoc file .docx co text thuc (khong
    /// phai anh scan). Giai doan 2 (OCR cho phuong an da ky/scan dang PDF/anh) se
    /// them 1 service rieng, khong thay doi ham nay.
    ///
    /// Khong tu suy dien/tom tat noi dung - chi tra ve nguyen van text da trich
    /// xuat, de nguoi danh gia tu doc va tu ra quyet dinh (dung quy tac mục 3
    /// CLAUDE.md: khong de AI tu ket luan thay nguoi danh gia).
    /// </summary>
    public static class DocxTextExtractor
    {
        /// <summary>Danh sach phan mo rong duoc ho tro boi ham nay (chi .docx - khong doc duoc .doc cu dinh dang binary).</summary>
        public static bool DuocHoTro(string tenFile)
        {
            if (string.IsNullOrEmpty(tenFile)) return false;
            string ext = Path.GetExtension(tenFile).ToLowerInvariant();
            return ext == ".docx";
        }

        /// <summary>
        /// Doc toan bo text (doan van + bang) tu file .docx tai duong dan vat ly.
        /// Tra ve chuoi rong neu loi (khong throw ra ngoai), Cls_Log ghi chi tiet loi.
        /// </summary>
        public static string ExtractText(string physicalFilePath)
        {
            if (string.IsNullOrEmpty(physicalFilePath) || !File.Exists(physicalFilePath))
                return string.Empty;

            try
            {
                using (var stream = File.OpenRead(physicalFilePath))
                {
                    return ExtractTextFromStream(stream);
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DocxTextExtractor.ExtractText loi [" + physicalFilePath + "]: " + ex);
                return string.Empty;
            }
        }

        /// <summary>
        /// Giong ExtractText nhung doc truc tiep tu stream - dung khi file .docx chua
        /// duoc luu ra dia (vi du nguoi dung vua chon file de "Nhap nhanh" luc tao ho so,
        /// PhuongAnId chua ton tai nen chua co duong dan vat ly trong PhuongAn_File).
        /// </summary>
        public static string ExtractTextFromStream(Stream stream)
        {
            if (stream == null) return string.Empty;

            try
            {
                var sb = new StringBuilder();

                using (var doc = WordprocessingDocument.Open(stream, false))
                {
                    var body = doc.MainDocumentPart?.Document?.Body;
                    if (body == null) return string.Empty;

                    foreach (var element in body.ChildElements)
                    {
                        AppendElementText(element, sb);
                    }
                }

                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DocxTextExtractor.ExtractTextFromStream loi: " + ex);
                return string.Empty;
            }
        }

        private static void AppendElementText(DocumentFormat.OpenXml.OpenXmlElement element, StringBuilder sb)
        {
            switch (element)
            {
                case Paragraph para:
                    sb.AppendLine(GhepDongDoanVan(para)); // giu dong rong de giu dang doan van, de doc hon
                    break;

                case Table table:
                    foreach (var row in table.Elements<TableRow>())
                    {
                        string dongBang = string.Join(" | ", row.Elements<TableCell>().Select(c => c.InnerText.Trim()));
                        sb.AppendLine(dongBang);
                    }
                    sb.AppendLine();
                    break;
            }
        }

        /// <summary>
        /// Ghep 1 doan van (<w:p>) thanh text, CO TACH DONG cho noi dung long
        /// nhau ben trong (vd mot text box/Drawing noi tren trang bia - w:txbxContent
        /// chua cac <w:p> RIENG nam long trong CHINH 1 <w:p> ngoai cung).
        ///
        /// Truoc day dung thang para.InnerText: OpenXml GOM CHUNG toan bo text long
        /// nhau thanh 1 CHUOI DUY NHAT, KHONG chen xuong dong giua cac doan <w:p> long
        /// nhau trong textbox. Phat hien bug thuc te 2026-12-07 (ho so that "PATC&BPAT
        /// TBA 220kV BacNinh_3 - final.docx"): trang bia dang textbox/khung ve noi
        /// (rat pho bien trong van ban hanh chinh VN) voi cac nhan "Dự án:", "Đơn vị
        /// thi công:"... bi InnerText gom thanh MOT DONG DUY NHAT hang nghin ky tu,
        /// nhan va gia tri dinh lien nhau khong co dau cach/xuong dong - lam hong HOAN
        /// TOAN logic tim "nhan: gia tri" theo dong cua PhuongAnGoiYExtractor (ca
        /// nhanh "cung dong" lan nhanh "tieu de rieng 1 dong" deu khong khop vi
        /// khong con dong nao tach rieng nhan/gia tri nua).
        ///
        /// Ham nay thay the InnerText bang 1 vong duyet cay de quy: gap mot <w:p>
        /// LONG NHAU (o bat ky do sau nao) thi KET THUC dong truoc do, xu ly doan
        /// con nhu 1 "dong" rieng, roi tiep tuc dong moi cho phan con lai - giu
        /// NGUYEN hanh vi cu (1 dong/doan) cho moi doan van BINH THUONG (khong co
        /// gi long nhau ben trong), chi thay doi cho truong hop textbox/Drawing noi.
        /// </summary>
        private static string GhepDongDoanVan(DocumentFormat.OpenXml.OpenXmlElement para)
        {
            var dongs = new List<string>();
            var dongHienTai = new StringBuilder();

            void KetThucDong()
            {
                dongs.Add(dongHienTai.ToString());
                dongHienTai.Clear();
            }

            void Duyet(DocumentFormat.OpenXml.OpenXmlElement node)
            {
                foreach (var child in node.ChildElements)
                {
                    switch (child)
                    {
                        case Text t:
                            dongHienTai.Append(t.Text);
                            break;
                        case TabChar _:
                            dongHienTai.Append('\t');
                            break;
                        case Break _:
                            KetThucDong();
                            break;
                        case Paragraph nestedPara:
                            KetThucDong();
                            Duyet(nestedPara);
                            KetThucDong();
                            break;
                        default:
                            Duyet(child);
                            break;
                    }
                }
            }

            Duyet(para);
            KetThucDong();

            // Bo dong rong o DAU/CUOI do qua trinh tach sinh ra (giu nguyen dong
            // rong o GIUA, neu co, vi co the la chu dich cua nguoi soan van ban).
            while (dongs.Count > 0 && dongs[0].Length == 0) dongs.RemoveAt(0);
            while (dongs.Count > 0 && dongs[dongs.Count - 1].Length == 0) dongs.RemoveAt(dongs.Count - 1);

            return string.Join(Environment.NewLine, dongs);
        }
    }
}
