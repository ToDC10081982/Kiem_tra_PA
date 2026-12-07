using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using PdfiumViewer;

namespace KiemTraPA.Web.Services
{
    /// <summary>
    /// Render trang PDF ra anh PNG (rasterize) - buoc chuan bi truoc khi goi OCR cho nhanh (3)
    /// (PDF khong co lop text, xem PdfTextExtractor.CoLopTextTrucTiep) - KHONG doc/parse noi
    /// dung PDF (viec do la cua PdfTextExtractor/PdfPig), chi "chup anh" trang de gui cho model
    /// OCR dang vision (DeepSeekOcrClient).
    ///
    /// Dung UglyToad.PdfPig cho viec nay KHONG duoc - PdfPig chi doc lop text, khong co ham
    /// rasterize trang ra anh. Can mot thu vien khac: PdfiumViewer (goi native PDFium qua
    /// C/C++ interop) - xem LUU Y chuoi cung ung trong packages.config/KiemTraPA.Web.csproj
    /// truoc khi dung cho production.
    /// </summary>
    public static class PdfPageImageRenderer
    {
        /// <summary>
        /// DPI render - can bang giua do net (du de OCR doc duoc chu nho) va kich thuoc anh/thoi
        /// gian xu ly. Da thu nghiem thuc te 2026-12-07 voi DPI=200 tren nhieu trang mau that
        /// (PTC1, chu Unicode/font cu lan lon) qua model deepseek-ocr:3b - doc duoc tot tren
        /// bang bieu va doan van ban thuong; KHONG doc duoc so do/ban ve ky thuat (gioi han cua
        /// chinh model OCR, khong phai do DPI thap - xem ghi chu trong DeepSeekOcrClient.cs).
        /// </summary>
        private const float DpiRender = 200f;

        /// <summary>
        /// Mo 1 file PDF de render NHIEU trang (dung 1 lan Load duy nhat cho ca file, tranh mo
        /// lai tu dau cho moi trang - file scan OT/TBA thuc te co the toi 30-40 trang, xem
        /// PdfScanOcrService). Nem exception ra ngoai (khong tu bat o day) - de noi goi (vd
        /// Controller/Service) tu bat va bao loi ro rang, giong quy uoc cua PdfTextExtractor.
        /// </summary>
        public static PdfRenderSession Mo(string duongDanFile)
        {
            return new PdfRenderSession(PdfDocument.Load(duongDanFile));
        }

        public static PdfRenderSession Mo(Stream pdfStream)
        {
            return new PdfRenderSession(PdfDocument.Load(pdfStream));
        }

        /// <summary>1 phien render - giu PdfDocument mo cho toi khi Dispose, de render nhieu
        /// trang ma khong phai Load/parse lai tu dau moi lan.</summary>
        public sealed class PdfRenderSession : IDisposable
        {
            private readonly PdfDocument _doc;

            internal PdfRenderSession(PdfDocument doc) { _doc = doc; }

            public int SoTrang => _doc.PageCount;

            /// <summary>Render 1 trang (chiSoTrang tinh tu 0) ra anh PNG, tra ve dang byte[] (de
            /// encode base64 gui cho Ollama vision model - xem DeepSeekOcrClient.GoiOcrAsync).</summary>
            public byte[] RenderTrangRaPng(int chiSoTrang)
            {
                using (Image image = _doc.Render(chiSoTrang, DpiRender, DpiRender, PdfRenderFlags.Annotations))
                using (var ms = new MemoryStream())
                {
                    image.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }

            public void Dispose() => _doc.Dispose();
        }
    }
}
