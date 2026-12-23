using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web.Services
{
    /// <summary>1 truong goi y tu AI, kem bang chung (cau goc trich tu van ban) de nguoi dung tu doi chieu nhanh.</summary>
    public class TruongGoiYAi
    {
        /// <summary>"Co" / "Khong" / "KhongRo" - KHONG dung bool de AI co the tra loi "khong ro" thay vi bi ep chon Co/Khong.</summary>
        public string GiaTri { get; set; }
        public string BangChung { get; set; }
    }

    /// <summary>Ket qua goi y AI cho 1 phuong an - TAT CA chi la DE XUAT, nguoi dung tu xac nhan tung muc.</summary>
    public class KetQuaGoiYAi
    {
        public bool ThanhCong { get; set; }
        public string ThongBaoLoi { get; set; }

        /// <summary>"IT" / "OT" / "IT_OT" / "KhongRo".</summary>
        public string LoaiHeThong { get; set; }
        public string LoaiHeThongBangChung { get; set; }

        public TruongGoiYAi TruyCapTuXa { get; set; }
        public TruongGoiYAi SuDungUSB { get; set; }
        public TruongGoiYAi SaoLuuTruocKhi { get; set; }
        public TruongGoiYAi CoNhaThauDoiTac { get; set; }
        public string NhaThauDoiTacMoTa { get; set; }

        /// <summary>Do dai (so ky tu) toan van goc.</summary>
        public int DoDaiVanBanGoc { get; set; }
        /// <summary>
        /// Truoc day (den 2026-12-07): so ky tu CUOI van ban bi cat bo IM LANG vi AI chi doc
        /// 20.000 ky tu dau - phat hien la bug/UX te (nguoi dung yeu cau: "Khong gioi han do
        /// dai... neu van ban dai qua khong danh gia duoc" thay vi cat im lang). Da sua: van
        /// ban dai gio duoc CHIA DOAN va AI doc het TOAN BO (xem PhanTichAsync/ChiaDoan/
        /// GopKetQuaCacDoan), nen truong nay trong tinh huong thanh cong (ThanhCong=true) luon
        /// la 0. Van giu truong nay (khong xoa, tranh vo hop dong JSON voi client cu) - chi con
        /// dung khi van ban VUOT QUA kha nang xu ly toi da (ThanhCong=false, xem MaxKyTuXuLy):
        /// luc do day la so ky tu KHONG duoc phan tich vi bi tu choi hoan toan, khong phai cat
        /// mot phan roi van tra ket qua "thanh cong".
        /// </summary>
        public int SoKyTuDaCat { get; set; }
    }

    /// <summary>
    /// Dung AI cuc bo (Ollama tai may chu noi bo PTC1 - KHONG phai dich vu cloud cong cong,
    /// dung quy dinh CLAUDE.md muc 3) de GOI Y mot vai truong kho xac dinh bang regex don
    /// gian (truy cap tu xa, USB, sao luu, nha thau...) tu noi dung van xuoi cua phuong an.
    ///
    /// NGUYEN TAC AN TOAN (CLAUDE.md muc 4.6, 12):
    /// - AI CHI duoc tra loi dua tren noi dung van ban da cho, KHONG duoc suy dien/bia them.
    /// - Neu van ban khong nhac den, AI PHAI tra ve "KhongRo", KHONG duoc doan "Khong" mac dinh
    ///   (vi "khong nhac den" khac voi "chac chan khong lam") - day la diem de AI "ao giac" neu
    ///   khong rang buoc ro trong prompt.
    /// - Moi truong phai kem BANG CHUNG (trich nguyen van cau trong tai lieu) de nguoi dung
    ///   tu doi chieu nhanh, khong phai tin tuyet doi vao AI.
    /// - Day CHI la GOI Y - giao dien KHONG duoc tu dong tick checkbox/dien gia tri, nguoi
    ///   dung phai tu bam "Ap dung" cho tung truong rieng le.
    /// </summary>
    public static class OllamaAnmExtractor
    {
        private const int TimeoutGiay = 90; // model lon, lan dau co the phai nap vao VRAM

        // Chia doan + gioi han so doan (sua 2026-12-07 theo yeu cau nguoi dung: "Khong gioi
        // han do dai, neu van ban dai qua nang luc AI/GPU thi CHIA RA; neu dai qua khong danh
        // gia duoc" - thay cho hanh vi cu la CAT IM LANG 20.000 ky tu dau roi van bao "thanh
        // cong"). KichThuocDoan=20.000 giu nguyen muc da xac nhan an toan voi num_ctx=32768
        // (xem comment o PhanTichMotDoanAsync). SoDoanToiDa=8 (= 160.000 ky tu) la gioi han
        // THOI GIAN CHAP NHAN DUOC khi goi AI TUAN TU tung doan (toi da ~8*90s=720s, van nam
        // trong executionTimeout=900s moi cua Web.config) - vuot qua muc nay thi TU CHOI ro
        // rang (ThanhCong=false), KHONG cat bot roi doan "thanh cong" mot phan.
        private const int KichThuocDoan = 20000;
        private const int SoDoanToiDa = 8;
        private const int MaxKyTuXuLy = KichThuocDoan * SoDoanToiDa;

        private static string OllamaHost => ConfigurationManager.AppSettings["OllamaHost"] ?? "http://10.6.0.42:11435";
        private static string OllamaModel => ConfigurationManager.AppSettings["OllamaModel"] ?? "qwen3.5:9b";

        /// <summary>
        /// Diem vao: van ban ngan (<=KichThuocDoan) goi AI 1 lan nhu truoc. Van ban dai hon se
        /// duoc CHIA DOAN (ChiaDoan) va goi AI TUAN TU cho TUNG doan (KHONG goi dong thoi, tranh
        /// qua tai may chu GPU dung chung - cung ly do nhu "Nhap nhanh" nhieu file), roi GOP ket
        /// qua (GopKetQuaCacDoan). Neu MOT doan bi loi (timeout/mat ket noi/HTTP loi) thi DUNG
        /// NGAY va bao loi cho ca yeu cau - KHONG tra ket qua gop mot phan roi coi la "thanh
        /// cong" (nguoi dung se khong biet phan con lai chua duoc AI doc toi).
        /// </summary>
        public static async Task<KetQuaGoiYAi> PhanTichAsync(string toanVanNoiDung)
        {
            if (string.IsNullOrWhiteSpace(toanVanNoiDung))
                return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "Không có nội dung để phân tích." };

            int doDaiGoc = toanVanNoiDung.Length;

            if (doDaiGoc > MaxKyTuXuLy)
            {
                Cls_Log.LogWrite("OllamaAnmExtractor.PhanTichAsync: van ban " + doDaiGoc +
                    " ky tu vuot qua MaxKyTuXuLy=" + MaxKyTuXuLy + ", tu choi phan tich (khong doan mot phan).");
                return new KetQuaGoiYAi
                {
                    ThanhCong = false,
                    ThongBaoLoi = "Văn bản quá dài (" + doDaiGoc.ToString("N0") + " ký tự) để AI nội bộ phân tích hết trong 1 lần " +
                        "(hiện xử lý tối đa " + MaxKyTuXuLy.ToString("N0") + " ký tự, chia thành " + SoDoanToiDa + " đoạn). " +
                        "Không tự suy đoán cho phần vượt quá — vui lòng tự đọc và nhập tay các trường, hoặc tách phương án thành các hồ sơ nhỏ hơn.",
                    DoDaiVanBanGoc = doDaiGoc,
                    SoKyTuDaCat = doDaiGoc - MaxKyTuXuLy
                };
            }

            var cacDoan = ChiaDoan(toanVanNoiDung, KichThuocDoan);
            var ketQuaCacDoan = new List<KetQuaGoiYAi>();

            foreach (var doan in cacDoan)
            {
                var kqDoan = await PhanTichMotDoanAsync(doan);
                if (!kqDoan.ThanhCong)
                {
                    kqDoan.DoDaiVanBanGoc = doDaiGoc;
                    return kqDoan;
                }

                // Xac minh bang chung cua TUNG doan ngay, doi chieu voi TOAN VAN GOC (khong chi
                // doan do) - trich dan cua 1 doan chac chan la tap con cua toan van nen van tim
                // thay dung, giu nguyen nguyen tac "AI chi trich xuat, khong suy dien".
                XacMinhBangChung(kqDoan, toanVanNoiDung);
                ketQuaCacDoan.Add(kqDoan);
            }

            var ketQuaGop = GopKetQuaCacDoan(ketQuaCacDoan);
            ketQuaGop.DoDaiVanBanGoc = doDaiGoc;
            ketQuaGop.SoKyTuDaCat = 0; // van ban dai da duoc doc HET qua chia doan, khong con phan nao bi bo qua
            return ketQuaGop;
        }

        /// <summary>Goi AI cho DUY NHAT 1 doan van ban (da bao dam <=KichThuocDoan ky tu, khong can cat them).</summary>
        private static async Task<KetQuaGoiYAi> PhanTichMotDoanAsync(string doanVanBan)
        {
            string prompt = TaoPrompt(doanVanBan);

            var payload = new
            {
                model = OllamaModel,
                messages = new[]
                {
                    new { role = "system", content =
                        "Bạn là công cụ trích xuất thông tin, KHÔNG phải trợ lý tư vấn. " +
                        "Chỉ được trả lời dựa trên nguyên văn đoạn văn bản được cung cấp. " +
                        "TUYỆT ĐỐI không suy đoán, không bịa thêm thông tin không có trong văn bản. " +
                        "Nếu văn bản không đề cập rõ ràng đến một nội dung, bắt buộc trả lời \"KhongRo\" cho nội dung đó " +
                        "(KHÔNG được tự suy ra \"Khong\" chỉ vì văn bản không nhắc tới - \"không nhắc tới\" khác với \"chắc chắn không làm\"). " +
                        "Trả lời DUY NHẤT bằng JSON đúng theo cấu trúc yêu cầu, không thêm chữ nào khác ngoài JSON." },
                    new { role = "user", content = prompt }
                },
                stream = false,
                format = "json",
                think = false, // tat thinking tokens (dung JSON trong "think", khong dung "/no_think" trong prompt text)
                // num_ctx = 32768: DA XAC NHAN qua ket noi thuc toi 10.6.0.42:11435 (2026-12-07,
                // GET /api/tags) - model "qwen3.5:9b" ton tai dung ten, context_length goc cua
                // model la 262144 token, nen 32768 nam an toan trong gioi han, khong bi cat
                // ngam o tang model. Da test POST /api/chat thuc voi dung payload nay (model,
                // messages, format=json, think=false, options) va xac nhan: (1) response tra
                // ve dung cau truc message.content la JSON parse duoc dung ParseKetQua; (2) voi
                // van ban KHONG nhac ro mot noi dung, model tra dung "KhongRo" nhu prompt yeu
                // cau (khong tu doan "Khong"). CHON 32768 (thap hon muc toi da model ho tro) de
                // can bang voi toc do phan hoi tren may chu dung chung nhieu model - 1 doan
                // <=20.000 ky tu van xuoi (KichThuocDoan) + system prompt + JSON tra loi nam
                // gon trong muc nay.
                options = new { temperature = 0, num_ctx = 32768 }
            };

            var serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(payload);

            // H: chi gui toi may noi bo, khong dung mo hinh dam may, khong theo chuyen huong.
            string loiCauHinh = SoBoKiemTraService.KiemHostNoiBo(OllamaHost) ?? SoBoKiemTraService.KiemModel(OllamaModel);
            if (loiCauHinh != null) return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = loiCauHinh };

            try
            {
                using (var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(TimeoutGiay) })
                {
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var resp = await client.PostAsync(OllamaHost.TrimEnd('/') + "/api/chat", content);

                    if (!resp.IsSuccessStatusCode)
                    {
                        string body = await resp.Content.ReadAsStringAsync();
                        // Loi nghiep vu (6): KHONG ghi than phan hoi tho vao log (co the chua lai noi
                        // dung phuong an) - chi do dai + sha256 de doi chieu khi can.
                        Cls_Log.LogWrite("OllamaAnmExtractor: HTTP " + (int)resp.StatusCode + " - " + MoTaAnToan(body));
                        return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "Máy chủ AI nội bộ trả lỗi (HTTP " + (int)resp.StatusCode + ")." };
                    }

                    string respBody = await resp.Content.ReadAsStringAsync();
                    dynamic outer = serializer.DeserializeObject(respBody);
                    string noiDungTraLoi = outer["message"]["content"];

                    // Nguyen tac "AI chi trich xuat, khong suy dien" (CLAUDE.md muc 3/12,
                    // .specify\memory\constitution.md Principle IV) duoc ap dung o PhanTichAsync
                    // (goi XacMinhBangChung cho tung doan ngay sau khi ham nay tra ve), khong
                    // lam o day vi ham nay khong co toan van goc de doi chieu (chi co 1 doan).
                    return ParseKetQua(noiDungTraLoi);
                }
            }
            catch (TaskCanceledException)
            {
                return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "Hết thời gian chờ máy chủ AI nội bộ (quá " + TimeoutGiay + " giây)." };
            }
            catch (HttpRequestException ex)
            {
                Cls_Log.LogWrite("OllamaAnmExtractor: khong ket noi duoc " + OllamaHost + " - " + ex);
                return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "Không kết nối được tới máy chủ AI nội bộ. Có thể máy không ở trong mạng nội bộ PTC1." };
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("OllamaAnmExtractor: loi " + ex);
                return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "Có lỗi xảy ra khi phân tích bằng AI." };
            }
        }

        /// <summary>Tao prompt cho DUNG 1 doan van ban (da bao dam <=KichThuocDoan ky tu boi ChiaDoan/PhanTichAsync).</summary>
        private static string TaoPrompt(string vanBan)
        {
            return
@"Đọc đoạn văn bản ""Phương án thi công"" dưới đây (có thể chỉ là MỘT PHẦN của một văn bản dài hơn,
bị cắt ngắn ở đầu/cuối - không coi việc một câu bị cắt ngang là lỗi của bạn) và trả lời CHÍNH XÁC
theo cấu trúc JSON sau (moi truong GiaTri chi duoc la 1 trong 3 gia tri: ""Co"", ""Khong"", ""KhongRo""):

{
  ""LoaiHeThong"": ""IT"" | ""OT"" | ""IT_OT"" | ""KhongRo"",
  ""LoaiHeThongBangChung"": ""câu trích trong văn bản làm căn cứ, hoặc rỗng nếu KhongRo"",
  ""TruyCapTuXa"": { ""GiaTri"": ""Co|Khong|KhongRo"", ""BangChung"": ""câu trích hoặc rỗng"" },
  ""SuDungUSB"": { ""GiaTri"": ""Co|Khong|KhongRo"", ""BangChung"": ""câu trích hoặc rỗng"" },
  ""SaoLuuTruocKhi"": { ""GiaTri"": ""Co|Khong|KhongRo"", ""BangChung"": ""câu trích hoặc rỗng"" },
  ""CoNhaThauDoiTac"": { ""GiaTri"": ""Co|Khong|KhongRo"", ""BangChung"": ""câu trích hoặc rỗng"" },
  ""NhaThauDoiTacMoTa"": ""tên đơn vị/nhà thầu nếu có nhắc tới, hoặc rỗng""
}

Giải thích từng mục:
- LoaiHeThong: hệ thống công nghệ vận hành/điều khiển (SCADA, gateway, HMI, rơ le bảo vệ...) là OT; hệ thống CNTT văn phòng thông thường là IT; có cả hai thì IT_OT.
- TruyCapTuXa: có ai truy cập/thao tác hệ thống từ xa (remote, VPN, qua mạng ngoài) không.
- SuDungUSB: có dùng USB/thiết bị lưu trữ ngoài cắm vào máy tính điều khiển không.
- SaoLuuTruocKhi: có backup/sao lưu dữ liệu/cấu hình trước khi thực hiện công việc không.
- CoNhaThauDoiTac: có đơn vị/nhà thầu/đối tác BÊN NGOÀI tham gia không. Chỉ thấy ""đội công
  tác"" một mình, không kèm chữ nhà thầu/đối tác/công ty thuê ngoài, thì phải trả ""KhongRo"",
  không suy ra ""Co"".

VĂN BẢN PHƯƠNG ÁN:
""""""
" + vanBan + @"
""""""";
        }

        private static KetQuaGoiYAi ParseKetQua(string jsonTraLoi)
        {
            try
            {
                var serializer = new JavaScriptSerializer();
                dynamic d = serializer.DeserializeObject(jsonTraLoi);

                // Da quan sat thuc te (2026-12-07, test voi qwen3.5:9b): doi khi AI tra ve truc
                // tiep chuoi "Co"/"Khong"/"KhongRo" cho mot truong thay vi dung object long
                // {GiaTri, BangChung} nhu prompt yeu cau (lech schema, khong phai loi HTTP/JSON).
                // Phai doc duoc ca 2 dang, KHONG de mot truong tra sai dang lam hong toan bo
                // ket qua (vi cac truong khac van dung dinh dang va van dung).
                TruongGoiYAi DocTruong(string ten)
                {
                    object gt = d[ten];
                    if (gt == null) return new TruongGoiYAi { GiaTri = "KhongRo", BangChung = "" };

                    if (gt is System.Collections.Generic.Dictionary<string, object> obj)
                    {
                        return new TruongGoiYAi
                        {
                            GiaTri = obj.ContainsKey("GiaTri") ? Convert.ToString(obj["GiaTri"]) : "KhongRo",
                            BangChung = obj.ContainsKey("BangChung") ? Convert.ToString(obj["BangChung"]) : ""
                        };
                    }

                    // AI tra ve chuoi don gian (lech schema) - lay chuoi do lam GiaTri, khong
                    // co BangChung kem theo nen XacMinhBangChung se khong co gi de xac minh.
                    Cls_Log.LogWrite("OllamaAnmExtractor.ParseKetQua: truong '" + ten +
                        "' AI tra ve dang chuoi don gian thay vi object {GiaTri,BangChung} nhu yeu cau, da tu doc GiaTri tu chuoi do.");
                    return new TruongGoiYAi { GiaTri = Convert.ToString(gt), BangChung = "" };
                }

                return new KetQuaGoiYAi
                {
                    ThanhCong = true,
                    LoaiHeThong = d["LoaiHeThong"] != null ? Convert.ToString(d["LoaiHeThong"]) : "KhongRo",
                    LoaiHeThongBangChung = d["LoaiHeThongBangChung"] != null ? Convert.ToString(d["LoaiHeThongBangChung"]) : "",
                    TruyCapTuXa = DocTruong("TruyCapTuXa"),
                    SuDungUSB = DocTruong("SuDungUSB"),
                    SaoLuuTruocKhi = DocTruong("SaoLuuTruocKhi"),
                    CoNhaThauDoiTac = DocTruong("CoNhaThauDoiTac"),
                    NhaThauDoiTacMoTa = d["NhaThauDoiTacMoTa"] != null ? Convert.ToString(d["NhaThauDoiTacMoTa"]) : ""
                };
            }
            catch (Exception ex)
            {
                // Loi nghiep vu (6): khong ghi phan hoi AI tho (co the trich nguyen van ho so) vao log.
                Cls_Log.LogWrite("OllamaAnmExtractor.ParseKetQua loi doc JSON tra ve tu AI: " + ex.GetType().Name + ": " + ex.Message +
                    " | phan hoi AI: " + MoTaAnToan(jsonTraLoi));
                return new KetQuaGoiYAi { ThanhCong = false, ThongBaoLoi = "AI trả về dữ liệu không đúng định dạng, không thể đọc gợi ý." };
            }
        }

        /// <summary>
        /// Xac minh tung trich dan (BangChung) AI tra ve co thuc su xuat hien trong van ban
        /// goc (toanVanNoiDung, chua bi cat o TaoPrompt) khong. Khong xac minh duoc -> khong
        /// tin trich dan, dua GiaTri ve "KhongRo" va bo trong BangChung (nguyen tac "AI chi
        /// trich xuat, khong suy dien" - CLAUDE.md muc 3/12, constitution Principle IV).
        /// </summary>
        private static void XacMinhBangChung(KetQuaGoiYAi kq, string toanVanGoc)
        {
            string vanBanChuanHoa = ChuanHoaKhoangTrang(toanVanGoc);

            if (!BangChungHopLe(kq.LoaiHeThongBangChung, vanBanChuanHoa) || KetLuanMaKhongCoBangChung(kq.LoaiHeThong, kq.LoaiHeThongBangChung))
            {
                Cls_Log.LogWrite("OllamaAnmExtractor: trich dan cua truong 'LoaiHeThong' khong tim thay nguyen van trong van ban goc (hoac thieu bang chung cho ket luan khac KhongRo), da bac bo ve KhongRo.");
                kq.LoaiHeThong = "KhongRo";
                kq.LoaiHeThongBangChung = "";
            }

            XacMinhTruong(kq.TruyCapTuXa, "TruyCapTuXa", vanBanChuanHoa);
            XacMinhTruong(kq.SuDungUSB, "SuDungUSB", vanBanChuanHoa);
            XacMinhTruong(kq.SaoLuuTruocKhi, "SaoLuuTruocKhi", vanBanChuanHoa);
            XacMinhTruong(kq.CoNhaThauDoiTac, "CoNhaThauDoiTac", vanBanChuanHoa);

            // Loi nghiep vu (6): "Khong" cho 3 co quyet dinh tieu chi ap dung (truy cap tu xa, USB,
            // nha thau) la ket luan NGUY HIEM neu sai (he thong se bo bot tieu chi nhom A/B/D). Model
            // nho hay suy "Khong" tu viec van ban KHONG NHAC TOI. Vi vay chi giu "Khong" khi chinh cau
            // trich dan co PHU DINH TUONG MINH ("khong", "cam", "chua", "nghiem cam"...); nguoc lai
            // dua ve "KhongRo" de nguoi dung tu xac nhan. SaoLuuTruocKhi khong ap dung quy tac nay
            // (o do "Khong" bat loi cho ho so, khong lam mat tieu chi).
            // C4 (phan bien 23/12): phu dinh phai dung CANH tu khoa cua co ("khong su dung USB", "cam truy cap
            // tu xa", "khong co nha thau"); "USB khong co mat khau" KHONG phai "khong dung USB" -> KhongRo.
            HaKhongVeKhongRoNeuThieuPhuDinh(kq.TruyCapTuXa, "TruyCapTuXa");
            HaKhongVeKhongRoNeuThieuPhuDinh(kq.SuDungUSB, "SuDungUSB");
            HaKhongVeKhongRoNeuThieuPhuDinh(kq.CoNhaThauDoiTac, "CoNhaThauDoiTac");

            // Loi nghiep vu (6): ten nha thau/doi tac AI tra ve phai xuat hien nguyen van trong van ban
            // (tach theo ";" vi GopKetQuaCacDoan noi nhieu ten bang "; "). Ten khong tim thay -> bo.
            if (!string.IsNullOrWhiteSpace(kq.NhaThauDoiTacMoTa))
            {
                var giuLai = kq.NhaThauDoiTacMoTa
                    .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Where(x => x.Length > 0 && vanBanChuanHoa.IndexOf(ChuanHoaKhoangTrang(x), StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
                if (giuLai.Count == 0)
                    Cls_Log.LogWrite("OllamaAnmExtractor: 'NhaThauDoiTacMoTa' AI tra ve khong tim thay nguyen van trong van ban goc, da bo.");
                kq.NhaThauDoiTacMoTa = string.Join("; ", giuLai);
            }
        }

        /// <summary>Tu/cum tu phu dinh tuong minh (tieng Viet co dau, khong dau va tieng Anh co ban).</summary>
        private static readonly Regex PhuDinhTuongMinh = new Regex(
            @"(?<![\p{L}\p{N}])(không|khong|chưa|chua|cấm|nghiêm cấm|ko|không được|không sử dụng|no|not|none|without)(?![\p{L}\p{N}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>True neu cau trich co phu dinh tuong minh (xem PhuDinhTuongMinh).</summary>
        public static bool CoPhuDinhTuongMinh(string bangChung)
        {
            if (string.IsNullOrWhiteSpace(bangChung)) return false;
            return PhuDinhTuongMinh.IsMatch(bangChung.Normalize(NormalizationForm.FormC));
        }

        private static void HaKhongVeKhongRoNeuThieuPhuDinh(TruongGoiYAi truong, string tenTruong)
        {
            if (truong == null) return;
            if (!string.Equals(truong.GiaTri, "Khong", StringComparison.OrdinalIgnoreCase)) return;
            if (CoPhuDinhCanhTuKhoa(truong.BangChung, tenTruong)) return;
            Cls_Log.LogWrite("OllamaAnmExtractor: truong '" + tenTruong + "' AI tra 'Khong' nhung cau trich khong co phu dinh/cam dung canh tu khoa cua co, da ha ve KhongRo.");
            truong.GiaTri = "KhongRo";
        }

        // Tu khoa cua tung co (khong dau, chu thuong).
        private static readonly Dictionary<string, string> TuKhoaCo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "TruyCapTuXa", @"(?:truy cap|truy nhap|ket noi|dieu khien|thao tac|dang nhap)?\s*tu xa|remote|vpn|teamviewer|ultraviewer|anydesk" },
            { "SuDungUSB", @"usb|thiet bi luu tru|o cung di dong|o cung ngoai|o dia ngoai|the nho|o flash" },
            { "CoNhaThauDoiTac", @"nha thau|doi tac|don vi thue ngoai|thue ngoai|don vi ben ngoai|ben thu ba" }
        };

        // Phu dinh/cam + toi da vai tu dem trong danh sach dong (duoc, phep, su dung, co, ket noi...) roi DEN NGAY tu khoa.
        private const string PhuDinhDau = @"(?<![a-z0-9])(?:nghiem cam|cam|khong|chua|ko)";
        private const string TuDem = @"(?:\s+(?:duoc|phep|cho phep|su dung|dung|mang|co|ket noi|cam|thuc hien|tham gia|can|bat ky|bat ki|cac|thiet lap|mo|cua|truy cap|truy nhap|dieu khien|thao tac|dang nhap|qua|bang|lam|hien|thue|moi|nao|toi|vao|su|tham))*";

        /// <summary>
        /// C4: true neu cau trich co phu dinh/cam DUNG CANH tu khoa cua co (truong): vd "không sử dụng USB",
        /// "cấm truy cập từ xa", "không có nhà thầu". "USB không có mật khẩu" -> false (phu dinh dung sau, ve
        /// mat khau). So khong dau, khong phan biet hoa/thuong. Truong la -> dung CoPhuDinhTuongMinh.
        /// </summary>
        public static bool CoPhuDinhCanhTuKhoa(string bangChung, string truong)
        {
            if (string.IsNullOrWhiteSpace(bangChung)) return false;
            string tk;
            if (truong == null || !TuKhoaCo.TryGetValue(truong, out tk)) return CoPhuDinhTuongMinh(bangChung);
            string t = SoBoLogic.GopKhoangTrang(SoBoLogic.BoDau(bangChung.Normalize(NormalizationForm.FormC)).ToLowerInvariant());
            t = Regex.Replace(t, @"[^\p{L}\p{N}\s]", " ");
            t = SoBoLogic.GopKhoangTrang(t);
            return Regex.IsMatch(t, PhuDinhDau + TuDem + @"\s+(?:" + tk + @")(?![a-z0-9])", RegexOptions.CultureInvariant);
        }

        /// <summary>Mo ta an toan 1 chuoi de ghi log: do dai + 16 ky tu dau SHA-256 (khong ghi noi dung).</summary>
        private static string MoTaAnToan(string s)
        {
            if (s == null) return "(null)";
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hex = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
                return "do dai=" + s.Length + " ky tu, sha256=" + hex + "...";
            }
        }

        /// <summary>Xac minh 1 truong TruongGoiYAi, sua tai cho (truong la reference type) neu trich dan khong hop le.</summary>
        private static void XacMinhTruong(TruongGoiYAi truong, string tenTruong, string vanBanChuanHoa)
        {
            if (truong == null) return;
            if (!BangChungHopLe(truong.BangChung, vanBanChuanHoa) || KetLuanMaKhongCoBangChung(truong.GiaTri, truong.BangChung))
            {
                Cls_Log.LogWrite("OllamaAnmExtractor: trich dan cua truong '" + tenTruong + "' khong tim thay nguyen van trong van ban goc (hoac thieu bang chung cho ket luan khac KhongRo), da bac bo ve KhongRo.");
                truong.GiaTri = "KhongRo";
                truong.BangChung = "";
            }
        }

        /// <summary>
        /// True neu AI da ket luan mot gia tri KHAC "KhongRo" (vd "Co"/"Khong"/"OT"...) nhung
        /// lai KHONG kem bang chung (BangChung rong) - vi pham nguyen tac "moi ket luan phai
        /// kem cau trich de nguoi dung doi chieu" (XML doc dau file). Phat hien thuc te
        /// 2026-12-07: AI co the tra GiaTri dang chuoi don gian (xem ParseKetQua.DocTruong)
        /// khong kem BangChung nhung van la 1 ket luan "Co" - truong hop nay KHONG duoc tin,
        /// phai bac bo ve KhongRo giong nhu trich dan sai, vi khong co gi de nguoi dung kiem tra.
        /// </summary>
        private static bool KetLuanMaKhongCoBangChung(string giaTri, string bangChung)
        {
            if (string.IsNullOrWhiteSpace(giaTri)) return false;
            if (string.Equals(giaTri, "KhongRo", StringComparison.OrdinalIgnoreCase)) return false;
            return string.IsNullOrWhiteSpace(bangChung);
        }

        /// <summary>BangChung rong -> khong co gi phai xac minh (coi la hop le). Khong rong -> phai
        /// tim thay (sau khi chuan hoa khoang trang/xuong dong thanh 1 dau cach, khong phan biet hoa/thuong)
        /// nhu 1 doan con trong van ban goc.
        ///
        /// Phat hien thuc te khi test voi tai lieu that (2026-12-07): AI thuong GHEP 2 cau
        /// trich THAT (khong lien tuc trong van ban) bang dau "..." o giua (vi du: "Buoc 2:
        /// Khoi dong lai may tinh tu USB Boot... Su dung USB boot de Ghi cac file Backup ra
        /// ngoai..."). Ca 2 ve deu la trich dan that (tu "co" trong van ban goc), nhung chuoi
        /// GHEP thi KHONG phai 1 doan lien tuc nen se khong bao gio tim thay nguyen van - neu
        /// doi chieu ca chuoi se bac bo oan nhung ket luan dung co bang chung that (qua test
        /// thuc te tren tai lieu PATC Gia Loc: SuDungUSB/SaoLuuTruocKhi/LoaiHeThong deu bi bac
        /// bo oan vi ly do nay). Vi vay: tach theo dau "..." (ca 3 cham ASCII va ky tu U+2026),
        /// MOI doan con (sau khi cat khoang trang 2 dau, bo qua doan rong) PHAI tim thay rieng
        /// le trong van ban goc - khong yeu cau ca chuoi ghep phai lien tuc.</summary>
        private static bool BangChungHopLe(string bangChung, string vanBanChuanHoa)
        {
            string bc = ChuanHoaKhoangTrang(bangChung);
            if (bc.Length == 0) return true;

            string[] doanCon = bc.Replace("…", "...").Split(new[] { "..." }, StringSplitOptions.RemoveEmptyEntries);
            bool coDoanKhongRong = false;
            foreach (string doan in doanCon)
            {
                string d = doan.Trim();
                if (d.Length == 0) continue;
                coDoanKhongRong = true;
                if (vanBanChuanHoa.IndexOf(d, StringComparison.OrdinalIgnoreCase) < 0) return false;
            }
            // Neu sau khi tach toan la doan rong (vd BangChung chi la "...") thi coi nhu khong
            // co trich dan thuc su - khong hop le, tranh "Co" ma khong co gi de doi chieu.
            return coDoanKhongRong;
        }

        /// <summary>Gop moi day khoang trang/tab/xuong dong lien tiep thanh 1 dau cach, cat khoang trang 2 dau.</summary>
        private static string ChuanHoaKhoangTrang(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var parts = s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parts);
        }

        /// <summary>
        /// Chia van ban dai thanh cac doan <= kichThuocToiDa ky tu, uu tien cat tai bien doan
        /// (2 dau xuong dong lien tiep "\n\n") de khong cat ngang giua cau. Neu MOT doan don
        /// (giua 2 lan xuong dong) van dai hon kichThuocToiDa (hiem - vd van ban khong co doan
        /// xuong dong nao) thi buoc phai cat cung theo ky tu tai dung vi tri do.
        /// </summary>
        private static List<string> ChiaDoan(string toanVan, int kichThuocToiDa)
        {
            var ketQua = new List<string>();
            if (toanVan.Length <= kichThuocToiDa) { ketQua.Add(toanVan); return ketQua; }

            var doanGoc = toanVan.Replace("\r\n", "\n").Split(new[] { "\n\n" }, StringSplitOptions.None);
            var hienTai = new StringBuilder();

            void DayDoanHienTai()
            {
                if (hienTai.Length > 0) { ketQua.Add(hienTai.ToString()); hienTai.Clear(); }
            }

            foreach (var doanRaw in doanGoc)
            {
                string phanConLai = doanRaw;
                while (phanConLai.Length > kichThuocToiDa)
                {
                    DayDoanHienTai();
                    ketQua.Add(phanConLai.Substring(0, kichThuocToiDa));
                    phanConLai = phanConLai.Substring(kichThuocToiDa);
                }

                if (hienTai.Length > 0 && hienTai.Length + phanConLai.Length + 2 > kichThuocToiDa)
                    DayDoanHienTai();

                if (hienTai.Length > 0) hienTai.Append("\n\n");
                hienTai.Append(phanConLai);
            }
            DayDoanHienTai();

            return ketQua;
        }

        /// <summary>
        /// Gop ket qua AI cua nhieu doan (van ban dai da chia nho, moi doan phan tich rieng) ve
        /// 1 ket qua duy nhat cho ca van ban. Nguyen tac uu tien cho tung truong Co/Khong/KhongRo:
        /// "Co" (phat hien duoc dau hieu o IT NHAT 1 doan) duoc uu tien hien thi truoc "Khong",
        /// roi moi den "KhongRo" - vi day la GOI Y de nguoi dung tu kiem tra lai, bo sot mot "Co"
        /// that ro hon o doan khac nguy hiem hon nhieu so voi viec hien thi "Co" du doan khac
        /// trong van ban lai ghi "Khong"/"KhongRo" (CLAUDE.md muc 12 - khong duoc "lam mo" mot
        /// dau hieu da phat hien duoc).
        /// </summary>
        private static KetQuaGoiYAi GopKetQuaCacDoan(List<KetQuaGoiYAi> cacDoan)
        {
            var ketQua = new KetQuaGoiYAi
            {
                ThanhCong = true,
                LoaiHeThong = GopLoaiHeThong(cacDoan),
                TruyCapTuXa = GopTruong(cacDoan.Select(k => k.TruyCapTuXa)),
                SuDungUSB = GopTruong(cacDoan.Select(k => k.SuDungUSB)),
                SaoLuuTruocKhi = GopTruong(cacDoan.Select(k => k.SaoLuuTruocKhi)),
                CoNhaThauDoiTac = GopTruong(cacDoan.Select(k => k.CoNhaThauDoiTac)),
                NhaThauDoiTacMoTa = string.Join("; ", cacDoan
                    .Select(k => k.NhaThauDoiTacMoTa)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim())
                    .Distinct())
            };

            ketQua.LoaiHeThongBangChung = cacDoan
                .FirstOrDefault(k => !string.IsNullOrEmpty(k.LoaiHeThong) &&
                                      !string.Equals(k.LoaiHeThong, "KhongRo", StringComparison.OrdinalIgnoreCase))
                ?.LoaiHeThongBangChung ?? "";

            return ketQua;
        }

        private static string GopLoaiHeThong(List<KetQuaGoiYAi> cacDoan)
        {
            bool coIT = cacDoan.Any(k => k.LoaiHeThong == "IT" || k.LoaiHeThong == "IT_OT");
            bool coOT = cacDoan.Any(k => k.LoaiHeThong == "OT" || k.LoaiHeThong == "IT_OT");
            if (coIT && coOT) return "IT_OT";
            if (coOT) return "OT";
            if (coIT) return "IT";
            return "KhongRo";
        }

        /// <summary>Uu tien "Co" > "Khong" > "KhongRo" giua cac doan - xem ly do o GopKetQuaCacDoan.</summary>
        private static TruongGoiYAi GopTruong(IEnumerable<TruongGoiYAi> cacDoan)
        {
            var list = cacDoan.Where(t => t != null).ToList();
            return list.FirstOrDefault(t => string.Equals(t.GiaTri, "Co", StringComparison.OrdinalIgnoreCase))
                ?? list.FirstOrDefault(t => string.Equals(t.GiaTri, "Khong", StringComparison.OrdinalIgnoreCase))
                ?? new TruongGoiYAi { GiaTri = "KhongRo", BangChung = "" };
        }
    }
}
