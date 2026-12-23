using System;
using System.Configuration;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.Services
{
    /// <summary>Ket qua OCR cho 1 trang (1 anh). Chi la ket qua tho tu model - noi goi phai tu
    /// kiem tra chat luong truoc khi tin dung, xem ghi chu o DeepSeekOcrClient.GoiOcrAsync.</summary>
    public class KetQuaOcrTrang
    {
        public bool ThanhCong { get; set; }
        public string ThongBaoLoi { get; set; }
        public string VanBan { get; set; }
    }

    /// <summary>
    /// Goi model OCR dang vision cuc bo (deepseek-ocr:3b) qua chinh Ollama noi bo da dung cho
    /// OllamaAnmExtractor (CLAUDE.md muc 3 - khong dua du lieu ra ngoai mang noi bo) de doc
    /// noi dung 1 trang PDF da duoc rasterize thanh anh (xem PdfPageImageRenderer).
    ///
    /// QUYET DINH CHON ENGINE (2026-12-07, xem bao cao so sanh thuc te trong phien lam viec
    /// voi nguoi dung): da test that deepseek-ocr:3b vs glm-ocr:latest tren nhieu trang mau
    /// PTC1 that (van ban thuong, bang, trang co dau moc do de len chu ky) - deepseek-ocr:3b
    /// thang ro ve do chinh xac dau tieng Viet (glm-ocr lan ca ky tu Cyrillic sai, vd "Quyёт"
    /// thay vi "Quyết"). KHONG dung PaddleOCR gateway (10.6.0.42:8119, xem
    /// specs/001-pdf-extraction-ocr/contracts/paddleocr-gateway.md) trong v1 nay vi chua xin
    /// duoc API key that de kiem chung - co the bo sung sau nhu 1 lop doi chieu them, KHONG
    /// phai dieu kien bat buoc de dung duoc tinh nang nay.
    ///
    /// GIOI HAN DA XAC NHAN THUC TE (quan trong, PHAI bao cho nguoi dung - CLAUDE.md muc 16
    /// "khong suy doan"): model OCR dang "document OCR" nay doc TOT van ban thuong va bang
    /// bieu, nhung KHONG doc duoc so do/ban ve ky thuat (so do mang, so do dau noi...) - test
    /// thuc te tren 1 trang so do mang that cua PTC1 (TBA Quynh Luu), model roi vao vong lap
    /// sinh chu vo nghia ("Hop dong thiet bi" lap lai hang tram lan trong 84 giay) thay vi tra
    /// loi that, khong trich duoc bat ky IP/ten thiet bi nao co that trong so do. Day la gioi
    /// han nang luc co huu (khong phai loi cau hinh) - KHONG duoc "sua" bang cach doi prompt de
    /// ep model doan noi dung so do. Cach xu ly dung: de heuristic chat luong
    /// (PdfTextExtractor.CoDauHieuChuRac) chan truong hop nay lai (da kiem chung: cau tra loi
    /// loi noi tren co ty le tu pho bien = 0.07, duoi nguong 7.0 nen bi chan dung) va bao ro
    /// cho nguoi dung tu xem anh trang goc, dung nguyen tac "khong ro thi tra KhongRo".
    /// </summary>
    public static class DeepSeekOcrClient
    {
        private const int TimeoutGiay = 150; // do thuc te 2026-12-07: 1 trang ~18-85s, du don luc model phai nap lai vao VRAM

        private static string OllamaHost => ConfigurationManager.AppSettings["OllamaHost"] ?? "http://10.6.0.42:11435";
        private static string OcrModel => ConfigurationManager.AppSettings["OcrModel"] ?? "deepseek-ocr:3b";

        /// <summary>
        /// Goi OCR cho 1 anh PNG (1 trang PDF da rasterize qua PdfPageImageRenderer). Chi lam 1
        /// viec: tra ve van ban tho model doc duoc - KHONG tu kiem tra chat luong o day. Noi goi
        /// (Controller) PHAI tu chay PdfTextExtractor.CoDauHieuFontCu/CoDauHieuChuRac tren
        /// KetQuaOcrTrang.VanBan truoc khi tin dung, giong het cach da lam cho nhanh (1)/(2) -
        /// khong lap lai logic kiem tra o day de tranh 2 noi cung kiem tra 1 dieu kien theo 2
        /// cach khac nhau.
        /// </summary>
        public static async Task<KetQuaOcrTrang> GoiOcrAsync(byte[] anhPng)
        {
            if (anhPng == null || anhPng.Length == 0)
                return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = "Không có ảnh để nhận dạng." };

            string anhBase64 = Convert.ToBase64String(anhPng);

            var payload = new
            {
                model = OcrModel,
                prompt = "Free OCR.",
                images = new[] { anhBase64 },
                stream = false
            };

            // MaxJsonLength mac dinh cua JavaScriptSerializer chi 2.097.152 ky tu (2MB) - anh
            // PNG 1 trang render o 200 DPI, sau khi encode base64 (tang ~33% kich thuoc), THUONG
            // VUOT qua gioi han nay (phat hien thuc te 2026-12-07 khi test: nem
            // InvalidOperationException "exceeds maxJsonLength" ngay o buoc Serialize, truoc ca
            // khi goi HTTP). Phai tang rieng cho serializer nay (khong doi cau hinh global cua
            // ca ung dung) vi day la truong hop dac biet co payload rat lon (anh), khac han cac
            // request JSON thong thuong khac trong du an.
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            string json = serializer.Serialize(payload);

            // H: chi gui toi may noi bo, khong dung mo hinh dam may, khong theo chuyen huong.
            string loiCauHinh = SoBoKiemTraService.KiemHostNoiBo(OllamaHost) ?? SoBoKiemTraService.KiemModel(OcrModel);
            if (loiCauHinh != null) return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = loiCauHinh };

            try
            {
                using (var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(TimeoutGiay) })
                {
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var resp = await client.PostAsync(OllamaHost.TrimEnd('/') + "/api/generate", content);

                    if (!resp.IsSuccessStatusCode)
                    {
                        string body = await resp.Content.ReadAsStringAsync();
                        // Khong ghi than phan hoi tho vao log (co the chua lai noi dung trang ho so) -
                        // chi ghi do dai + 200 ky tu dau sau khi bo xuong dong.
                        string tomTat = (body ?? "").Replace("\r", " ").Replace("\n", " ");
                        if (tomTat.Length > 200) tomTat = tomTat.Substring(0, 200) + "...";
                        Cls_Log.LogWrite("DeepSeekOcrClient: HTTP " + (int)resp.StatusCode + " - do dai phan hoi=" + (body ?? "").Length + " - " + tomTat);
                        return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = "Máy chủ OCR nội bộ trả lỗi (HTTP " + (int)resp.StatusCode + ")." };
                    }

                    string respBody = await resp.Content.ReadAsStringAsync();
                    dynamic outer = serializer.DeserializeObject(respBody);
                    string vanBan = outer["response"] != null ? Convert.ToString(outer["response"]) : "";

                    return new KetQuaOcrTrang { ThanhCong = true, VanBan = vanBan };
                }
            }
            catch (TaskCanceledException)
            {
                return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = "Hết thời gian chờ máy chủ OCR nội bộ (quá " + TimeoutGiay + " giây)." };
            }
            catch (HttpRequestException ex)
            {
                Cls_Log.LogWrite("DeepSeekOcrClient: khong ket noi duoc " + OllamaHost + " - " + ex);
                return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = "Không kết nối được tới máy chủ OCR nội bộ. Có thể máy không ở trong mạng nội bộ PTC1." };
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("DeepSeekOcrClient: loi " + ex);
                return new KetQuaOcrTrang { ThanhCong = false, ThongBaoLoi = "Có lỗi xảy ra khi nhận dạng bằng OCR." };
            }
        }
    }
}
