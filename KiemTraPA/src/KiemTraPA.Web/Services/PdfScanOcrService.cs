using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.Services
{
    /// <summary>Ket qua OCR toan bo file (nhieu trang) - xem PdfScanOcrService.OcrFileAsync.</summary>
    public class KetQuaOcrFile
    {
        public bool ThanhCong { get; set; }
        public string ThongBaoLoi { get; set; }

        /// <summary>Toan van cac trang DOC DUOC (da qua kiem tra chat luong), noi lien tiep,
        /// moi trang co tieu de "--- Trang N ---" de nguoi dung biet dang xem trang nao.</summary>
        public string NoiDung { get; set; }

        public int SoTrangTongCong { get; set; }
        public int SoTrangDaXuLy { get; set; }

        /// <summary>Cac trang (1-based) OCR tra ve nhung bi chan vi khong du tin cay (chu rac/
        /// font cu/hallucination - thuong la trang so do/ban ve ky thuat, xem DeepSeekOcrClient)
        /// hoac goi OCR bi loi (timeout/mat ket noi) - PHAI bao cho nguoi dung tu xem anh goc
        /// cac trang nay, KHONG duoc im lang bo qua.</summary>
        public List<int> TrangKhongDocDuoc { get; set; } = new List<int>();

        /// <summary>True neu file co nhieu trang hon SoTrangToiDaXuLy - cac trang con lai CHUA
        /// duoc xu ly (khac voi TrangKhongDocDuoc - trang o day chua he duoc thu, khong phai
        /// OCR roi nhung bi tu choi).</summary>
        public bool BiCatBotViQuaNhieuTrang { get; set; }
    }

    /// <summary>
    /// Dieu phoi toan bo luong OCR cho 1 file PDF dang anh scan (nhanh 3 - khong co lop text,
    /// xem PdfTextExtractor.CoLopTextTrucTiep): render tung trang ra anh (PdfPageImageRenderer)
    /// -> goi OCR tung trang (DeepSeekOcrClient) -> kiem tra chat luong tung trang bang DUNG
    /// heuristic da dung cho nhanh (1)/(2) (PdfTextExtractor.CoDauHieuFontCu/CoDauHieuChuRac) -
    /// khong them logic kiem tra moi, tai dung nguyen vi 2 ham nay da duoc kiem chung bat duoc
    /// ca loi font CMap hong LAN loi hallucination cua model OCR tren trang so do/ban ve (xem
    /// ghi chu trong DeepSeekOcrClient.cs).
    ///
    /// GOI TUAN TU TUNG TRANG (khong goi dong thoi) - giong ly do OllamaAnmExtractor goi tuan
    /// tu tung doan: tranh qua tai may chu GPU noi bo dung chung cho nhieu nguoi/tinh nang.
    ///
    /// GIOI HAN SoTrangToiDaXuLy (quan trong, CHUA giai quyet trong v1 nay - xem bao cao cuoi
    /// phien lam viec 2026-12-07): 1 trang OCR qua Ollama ton ~18-85 giay thuc te. File scan OT
    /// that (vd PATC Nghe An) co toi 37 trang - OCR het co the ton hang chuc phut, KHONG phu
    /// hop goi dong bo trong 1 request HTTP (du da tang executionTimeout len 900s o Web.config).
    /// Gioi han tam thoi o day: chi xu ly toi da SoTrangToiDaXuLy trang DAU, bao ro cho nguoi
    /// dung cac trang con lai CHUA duoc xu ly (BiCatBotViQuaNhieuTrang=true) thay vi lam treo
    /// request hoac am tham bo qua. Xu ly nen (background job + thong bao xong) la buoc cai
    /// tien tiep theo, CHUA lam trong v1 nay.
    /// </summary>
    public static class PdfScanOcrService
    {
        private const int SoTrangToiDaXuLy = 10;

        public static async Task<KetQuaOcrFile> OcrFileAsync(string duongDanFile)
        {
            using (var session = PdfPageImageRenderer.Mo(duongDanFile))
                return await OcrTuPhienAsync(session);
        }

        public static async Task<KetQuaOcrFile> OcrFileAsync(Stream pdfStream)
        {
            using (var session = PdfPageImageRenderer.Mo(pdfStream))
                return await OcrTuPhienAsync(session);
        }

        private static async Task<KetQuaOcrFile> OcrTuPhienAsync(PdfPageImageRenderer.PdfRenderSession session)
        {
            int soTrangTong = session.SoTrang;
            int soTrangXuLy = soTrangTong < SoTrangToiDaXuLy ? soTrangTong : SoTrangToiDaXuLy;

            var ketQua = new KetQuaOcrFile
            {
                SoTrangTongCong = soTrangTong,
                SoTrangDaXuLy = soTrangXuLy,
                BiCatBotViQuaNhieuTrang = soTrangTong > SoTrangToiDaXuLy
            };

            var sb = new StringBuilder();

            for (int i = 0; i < soTrangXuLy; i++)
            {
                int soThuTuTrang = i + 1;
                byte[] anhPng;
                try
                {
                    anhPng = session.RenderTrangRaPng(i);
                }
                catch (System.Exception ex)
                {
                    Cls_Log.LogWrite("PdfScanOcrService: loi render trang " + soThuTuTrang + " ra anh: " + ex);
                    ketQua.TrangKhongDocDuoc.Add(soThuTuTrang);
                    continue;
                }

                var ocr = await DeepSeekOcrClient.GoiOcrAsync(anhPng);
                if (!ocr.ThanhCong)
                {
                    Cls_Log.LogWrite("PdfScanOcrService: OCR trang " + soThuTuTrang + " loi: " + ocr.ThongBaoLoi);
                    ketQua.TrangKhongDocDuoc.Add(soThuTuTrang);
                    continue;
                }

                // Dung LAI 2 heuristic da co, khong viet logic kiem tra moi - xem XML doc dau
                // class. CoDauHieuChuRac da kiem chung thuc te bat duoc ca truong hop model OCR
                // "hallucinate" tren trang so do/ban ve ky thuat.
                if (PdfTextExtractor.CoDauHieuFontCu(ocr.VanBan) || PdfTextExtractor.CoDauHieuChuRac(ocr.VanBan))
                {
                    Cls_Log.LogWrite("PdfScanOcrService: ket qua OCR trang " + soThuTuTrang + " khong du tin cay (chu rac/font cu/co the la so do), da loai bo.");
                    ketQua.TrangKhongDocDuoc.Add(soThuTuTrang);
                    continue;
                }

                sb.AppendLine("--- Trang " + soThuTuTrang + " ---");
                sb.AppendLine(ocr.VanBan);
                sb.AppendLine();
            }

            ketQua.NoiDung = sb.ToString().Trim();

            // Tat ca trang da thu deu bi loai (chu rac/loi OCR) - khong phai "thanh cong voi noi
            // dung rong", ma la that bai that su, phai bao ro cho nguoi dung thay vi tra ve
            // NoiDung="" trong im lang.
            if (soTrangXuLy > 0 && ketQua.TrangKhongDocDuoc.Count == soTrangXuLy)
            {
                ketQua.ThanhCong = false;
                ketQua.ThongBaoLoi = "Không trang nào trong file đọc được đủ tin cậy bằng OCR (có thể là ảnh mờ, hoặc toàn bộ là sơ đồ/bản vẽ kỹ thuật). Vui lòng tự xem file gốc.";
                return ketQua;
            }

            ketQua.ThanhCong = true;
            return ketQua;
        }
    }
}
