using System;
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
                    string text = para.InnerText;
                    sb.AppendLine(text); // giu dong rong de giu dang doan van, de doc hon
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
    }
}
