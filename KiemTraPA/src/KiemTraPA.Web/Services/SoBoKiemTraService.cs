using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Hosting;
using KiemTraPA.Web.Helpers;
using KiemTraPA.Web.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KiemTraPA.Web.Services
{
    /// <summary>
    /// E (phan bien 23/12): MOT semaphore DUNG CHUNG toan ung dung cho moi tac vu nang goi may chu AI/OCR
    /// noi bo: PhuongAnController (OCR / goi y AI tren web) va SoBoKiemTraService (1 cho / job so bo).
    /// Toi da 2 cho dong thoi.
    /// </summary>
    public static class GioiHanAiNoiBo
    {
        public const int SoCho = 2;
        public static readonly SemaphoreSlim Slot = new SemaphoreSlim(SoCho, SoCho);
    }

    /// <summary>
    /// Kiem tra SO BO ATTT mot tep phuong an (POST/GET api/fa/kiem-tra-so-bo, FaApiController).
    ///
    /// - Trich chu: .docx (DocxTextExtractor); .pdf lop chu (PdfTextExtractor); PDF scan / chu rac /
    ///   font cu -> OCR noi bo (PdfScanOcrService, toi da 10 trang).
    /// - Sang loc theo bo tieu chi HIEN HANH (sp_TieuChi_GetActive) va DieuKienApDung; moi loi goi mo
    ///   hinh xu ly 1 lo &lt;= 10 tieu chi cung nhom.
    /// - KHONG luu ho so, KHONG ghi danh gia; job chi nam trong bo nho tien trinh (toi da 20, het han 2 gio,
    ///   gan voi tai khoan tao; moi tai khoan 1 job dang chay + 5 job luu). Toi da 2 tac vu AI/OCR dong thoi
    ///   toan ung dung (GioiHanAiNoiBo, chung voi web), tong thoi gian 1 job &lt;= 20 phut; trich chu &lt;= 3 phut.
    /// - GIOI HAN: buoc trich chu (.docx/.pdf) va OCR la ma dong bo khong huy duoc; qua han thi job ket thuc
    ///   ngay nhung CHO AI chi duoc nha khi tac vu nen do THUC SU ket thuc (neu tep doc lam treo thu vien
    ///   PDF vinh vien, cho do mat cho toi khi tai khoi dong ung dung - co ghi log).
    /// - Noi dung chi gui toi Ollama noi bo (appSettings "OllamaHost", mac dinh http://10.6.0.42:11435,
    ///   cung khoa voi OllamaAnmExtractor / DeepSeekOcrClient); dia chi khong phai noi bo -> tu choi.
    /// - Khong ghi log noi dung tep / phan hoi mo hinh (chi do dai + sha256).
    /// - Tac vu nen KHONG dung HttpContext.Current.
    /// </summary>
    public static class SoBoKiemTraService
    {
        public const int SoJobToiDa = 20;
        public const int SoJobDongThoi = GioiHanAiNoiBo.SoCho;
        public const int SoJobDangChayMoiTaiKhoan = 1;
        public const int SoJobLuuMoiTaiKhoan = 5;
        public static readonly TimeSpan GiuJobXongToiThieu = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan TrichChuToiDa = TimeSpan.FromMinutes(3);
        public static readonly TimeSpan HetHanJob = TimeSpan.FromHours(2);
        public static readonly TimeSpan TongThoiGianToiDa = TimeSpan.FromMinutes(20);
        public static readonly TimeSpan TimeoutMoiLoiGoi = TimeSpan.FromSeconds(120);
        public const int VanBanToiDa = 160000;
        public const int CuaSoMoiLoiGoi = 28000; // ky tu van ban gui kem 1 lo (num_ctx 32768; neu prompt_eval_count cham tran -> coi nhu khong xem het)
        public const int NumCtx = 32768;
        public const int LoToiDa = 10;

        public const string LuuY =
            "Kết quả sàng lọc sơ bộ bằng máy, chưa phải kết luận Đạt/Không đạt và chưa qua người đánh giá; kết luận chính thức do người đánh giá làm trong KiemTraPA.";

        private static string OllamaHost => (ConfigurationManager.AppSettings["OllamaHost"] ?? "http://10.6.0.42:11435").Trim();
        private static string OllamaModel => (ConfigurationManager.AppSettings["OllamaModel"] ?? "qwen3.5:9b").Trim();

        private static readonly ConcurrentDictionary<string, SoBoJob> _jobs = new ConcurrentDictionary<string, SoBoJob>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _taoLock = new object();
        // H: khong theo chuyen huong (tranh bi dan du lieu ra may khac ngoai OllamaHost da kiem).
        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

        public enum KetQuaTao { DaTao, DaCo, MayBan, KhoaDaDung, TaiKhoanDangChay, TaiKhoanDay }

        // ================================================================ tieu chi

        /// <summary>Bo tieu chi dang hieu luc (sp_TieuChi_GetActive, 11_sp_tieuchi.sql).</summary>
        public static List<SoBoTieuChi> TaiTieuChiHienHanh()
        {
            var dt = Cls_ConnData.ExecuteDataTable("sp_TieuChi_GetActive");
            var kq = new List<SoBoTieuChi>();
            foreach (DataRow r in dt.Rows)
            {
                kq.Add(new SoBoTieuChi
                {
                    Ma = Convert.ToString(r["Ma"], CultureInfo.InvariantCulture),
                    Nhom = r["Nhom"] == DBNull.Value ? "" : Convert.ToString(r["Nhom"], CultureInfo.InvariantCulture),
                    NoiDung = r["NoiDung"] as string,
                    DieuKhoan = r["DieuKhoanCanCu"] as string,
                    MucMacDinh = r["MucDoMacDinh"] as string,
                    DieuKienApDung = r["DieuKienApDung"] as string,
                    ThuTu = r["ThuTu"] == DBNull.Value ? 0 : Convert.ToInt32(r["ThuTu"])
                });
            }
            return kq;
        }

        // ================================================================ job

        private static string KhoaCo(SoBoCoDieuKien co)
        {
            co = co ?? new SoBoCoDieuKien();
            Func<bool?, string> b = v => v.HasValue ? (v.Value ? "1" : "0") : "-";
            return (co.LoaiHeThong ?? "-") + "|" + b(co.CoNhaThau) + "|" + b(co.TruyCapTuXa) + "|" + b(co.DungUsb);
        }

        /// <summary>Job da ket thuc cua CHINH tai khoan, xong tu &gt;= 15 phut, cu nhat (de nhuong cho). Goi trong _taoLock.</summary>
        private static SoBoJob JobCoTheBo(long taiKhoanId)
        {
            DateTime moc = DateTime.UtcNow - GiuJobXongToiThieu;
            return _jobs.Values
                .Where(j => j.TaiKhoanId == taiKhoanId && j.KetThucLucUtc.HasValue && j.KetThucLucUtc.Value <= moc)
                .OrderBy(j => j.TaoLucUtc).FirstOrDefault();
        }

        /// <summary>Kiem han muc (goi trong _taoLock). DaTao = duoc tao (co the phai bo 1 job cu cua chinh tai khoan).</summary>
        private static KetQuaTao KiemHanMuc(long taiKhoanId, bool boNeuCan)
        {
            if (_jobs.Values.Count(j => j.TaiKhoanId == taiKhoanId && !j.DaKetThuc) >= SoJobDangChayMoiTaiKhoan)
                return KetQuaTao.TaiKhoanDangChay;
            if (GioiHanAiNoiBo.Slot.CurrentCount == 0) return KetQuaTao.MayBan;

            bool tkDay = _jobs.Values.Count(j => j.TaiKhoanId == taiKhoanId) >= SoJobLuuMoiTaiKhoan;
            bool tongDay = _jobs.Count >= SoJobToiDa;
            if (!tkDay && !tongDay) return KetQuaTao.DaTao;

            // Chi day job CUA CHINH nguoi gui, da xong tu >= 15 phut.
            var bo = JobCoTheBo(taiKhoanId);
            if (bo == null) return tkDay ? KetQuaTao.TaiKhoanDay : KetQuaTao.MayBan;
            if (boNeuCan)
            {
                SoBoJob x;
                _jobs.TryRemove(bo.Id, out x);
            }
            return KetQuaTao.DaTao;
        }

        /// <summary>
        /// Kiem "ban" NHANH truoc khi controller doc/bam tep va tai tieu chi. Idempotency-Key da co job cua
        /// chinh tai khoan -> DaTao (de TaoJob tra job cu / 409). Khac DaTao -> controller tra 429.
        /// </summary>
        public static KetQuaTao KiemBan(long taiKhoanId, string idempotencyKey)
        {
            lock (_taoLock)
            {
                DonDep();
                if (idempotencyKey != null && _jobs.Values.Any(j => j.TaiKhoanId == taiKhoanId &&
                        string.Equals(j.IdempotencyKey, idempotencyKey, StringComparison.Ordinal)))
                    return KetQuaTao.DaTao;
                return KiemHanMuc(taiKhoanId, false);
            }
        }

        /// <summary>
        /// Tao job va chay nen. Idempotency-Key trung (cung tai khoan, cung sha256, cung co nguoi gui) -> tra
        /// job cu (DaCo); cung key khac tep hoac khac co -> KhoaDaDung. Han muc: moi tai khoan 1 job dang chay,
        /// 5 job luu (chi day job cua chinh tai khoan da xong &gt;= 15 phut); toan ung dung 20 job, 2 cho AI
        /// (GioiHanAiNoiBo, dung chung voi PhuongAnController) -> TaiKhoanDangChay / TaiKhoanDay / MayBan.
        /// </summary>
        public static KetQuaTao TaoJob(long taiKhoanId, string nguoi, string idempotencyKey, byte[] duLieu, string phanMoRong,
            string sha256, List<SoBoTieuChi> tieuChi, SoBoCoDieuKien coNguoiGui, out SoBoJob job)
        {
            job = null;
            string khoaCo = KhoaCo(coNguoiGui);
            lock (_taoLock)
            {
                DonDep();

                if (idempotencyKey != null)
                {
                    var cu = _jobs.Values.FirstOrDefault(j => j.TaiKhoanId == taiKhoanId &&
                                                              string.Equals(j.IdempotencyKey, idempotencyKey, StringComparison.Ordinal));
                    if (cu != null)
                    {
                        if (!string.Equals(cu.Sha256, sha256, StringComparison.OrdinalIgnoreCase)
                            || !string.Equals(cu.CoGuiKhoa, khoaCo, StringComparison.Ordinal)) return KetQuaTao.KhoaDaDung;
                        job = cu;
                        return KetQuaTao.DaCo;
                    }
                }

                var hm = KiemHanMuc(taiKhoanId, true);
                if (hm != KetQuaTao.DaTao) return hm;

                if (!GioiHanAiNoiBo.Slot.Wait(0)) return KetQuaTao.MayBan;

                DateTime now = DateTime.UtcNow;
                job = new SoBoJob
                {
                    Id = Guid.NewGuid().ToString("D"),
                    TaiKhoanId = taiKhoanId,
                    Nguoi = nguoi,
                    IdempotencyKey = idempotencyKey,
                    Sha256 = sha256,
                    CoGuiKhoa = khoaCo,
                    KichThuoc = duLieu.LongLength,
                    PhanMoRong = phanMoRong,
                    TaoLucUtc = now,
                    HetHanUtc = now + HetHanJob,
                    SoTieuChi = tieuChi.Count
                };
                job.DatTong(tieuChi.Count);
                _jobs[job.Id] = job;

                var j0 = job;
                var co0 = (coNguoiGui ?? new SoBoCoDieuKien()).SaoChep();
                var tc0 = tieuChi.ToList();
                try
                {
                    if (HostingEnvironment.IsHosted)
                        HostingEnvironment.QueueBackgroundWorkItem(ct => ChayAnToanAsync(j0, duLieu, phanMoRong, tc0, co0, ct));
                    else
                        Task.Run(() => ChayAnToanAsync(j0, duLieu, phanMoRong, tc0, co0, CancellationToken.None));
                }
                catch
                {
                    SoBoJob bo;
                    _jobs.TryRemove(job.Id, out bo);
                    GioiHanAiNoiBo.Slot.Release();
                    throw;
                }
                return KetQuaTao.DaTao;
            }
        }

        /// <summary>Lay job cua dung tai khoan; khong co / het han / cua nguoi khac -> null.</summary>
        public static SoBoJob LayJob(string id, long taiKhoanId)
        {
            SoBoJob j;
            if (string.IsNullOrEmpty(id) || !_jobs.TryGetValue(id, out j)) return null;
            if (j.HetHanUtc < DateTime.UtcNow) { DonDep(); return null; }
            return j.TaiKhoanId == taiKhoanId ? j : null;
        }

        private static void DonDep()
        {
            DateTime now = DateTime.UtcNow;
            foreach (var kv in _jobs)
            {
                if (kv.Value.HetHanUtc < now)
                {
                    SoBoJob bo;
                    _jobs.TryRemove(kv.Key, out bo);
                }
            }
        }

        // ================================================================ JSON

        public static Dictionary<string, object> DungJson(SoBoAnhChup a)
        {
            var ds = a.KetQua
                .OrderBy(k => k.Nhom ?? "", StringComparer.Ordinal).ThenBy(k => k.ThuTu).ThenBy(k => k.Ma, StringComparer.Ordinal)
                .Select(k => (object)new Dictionary<string, object>
                {
                    { "ma", k.Ma },
                    { "nhom", k.Nhom },
                    { "noi_dung", SoBoLogic.Cat(k.NoiDung, 600) },
                    { "dieu_khoan", SoBoLogic.Cat(k.DieuKhoan, 300) },
                    { "ket_qua", k.KetQua },
                    { "trich_dan", k.TrichDan },
                    { "ghi_chu", k.GhiChu }
                }).ToList();

            var tt = SoBoLogic.TomTat(a.KetQua);
            var d = new Dictionary<string, object>
            {
                { "luu_y", LuuY },
                { "du_lieu_khong_tin_cay", new[] { "trich_dan", "ten_tep", "canh_bao" } },
                { "job", a.Id },
                { "trang_thai", a.TrangThai },
                { "tien_do", new Dictionary<string, object> { { "da_xu_ly", a.DaXuLy }, { "tong", a.Tong } } },
                { "nguon_van_ban", a.NguonVanBan },
                { "canh_bao", a.CanhBao },
                { "tom_tat", new Dictionary<string, object>
                    {
                        { "co_bang_chung", tt[SoBoKetQua.CoBangChung] },
                        { "khong_thay_bang_chung", tt[SoBoKetQua.KhongThayBangChung] },
                        { "chua_du_thong_tin", tt[SoBoKetQua.ChuaDuThongTin] },
                        { "khong_ap_dung", tt[SoBoKetQua.KhongApDung] }
                    } },
                { "co_dieu_kien", new Dictionary<string, object>
                    {
                        { "loai_he_thong", a.Co.LoaiHeThong },
                        { "co_nha_thau", a.Co.CoNhaThau },
                        { "truy_cap_tu_xa", a.Co.TruyCapTuXa },
                        { "dung_usb", a.Co.DungUsb }
                    } },
                { "nguon_co_dieu_kien", new Dictionary<string, string>(a.Co.NguonCo) },
                { "tieu_chi", ds },
                { "do_moi", DateTimeOffset.Now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture) },
                { "nguon", "KiemTraPA" }
            };
            if (a.ThongBaoLoi != null) d["thong_bao"] = a.ThongBaoLoi;
            d["nhac_lai_luu_y"] = LuuY; // G: luu y lap lai o cuoi (JSON khong cho trung khoa)
            return d;
        }

        // ================================================================ chay nen

        private static async Task ChayAnToanAsync(SoBoJob job, byte[] duLieu, string phanMoRong, List<SoBoTieuChi> tieuChi,
            SoBoCoDieuKien co, CancellationToken ctHost)
        {
            var dongHo = System.Diagnostics.Stopwatch.StartNew();
            // Tac vu nen bi "bo lai" khi qua han (trich chu / OCR / goi y AI): cho AI chi nha khi chung THUC SU xong.
            var moCoi = new List<Task>();
            try
            {
                Cls_Log.LogWrite("SoBoKiemTra: bat dau job=" + job.Id + " nguoi=" + job.Nguoi + " sha256=" + job.Sha256 +
                                 " kich_thuoc=" + job.KichThuoc + " loai=" + phanMoRong + " so_tieu_chi=" + tieuChi.Count);
                using (var ctsHan = new CancellationTokenSource(TongThoiGianToiDa))
                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ctHost, ctsHan.Token))
                {
                    try
                    {
                        await ChayAsync(job, duLieu, phanMoRong, tieuChi, co, cts.Token, moCoi);
                    }
                    catch (OperationCanceledException) when (ctsHan.IsCancellationRequested)
                    {
                        job.ThemCanhBao("Quá " + (int)TongThoiGianToiDa.TotalMinutes + " phút: chỉ có kết quả một phần; các tiêu chí chưa xử lý không có trong danh sách.");
                        job.KetThuc(SoBoTrangThai.QuaHan, "Quá thời gian cho phép của một lần kiểm tra sơ bộ.");
                    }
                    catch (OperationCanceledException)
                    {
                        job.KetThuc(SoBoTrangThai.Loi, "Máy chủ KiemTraPA đang dừng nên lần kiểm tra bị hủy; vui lòng gửi lại.");
                    }
                }
            }
            catch (Exception ex)
            {
                // Chi ghi loai loi (thong diep co the chua noi dung).
                Cls_Log.LogWrite("SoBoKiemTra: loi job=" + job.Id + ": " + ex.GetType().FullName);
                job.KetThuc(SoBoTrangThai.Loi, "Lỗi hệ thống khi kiểm tra sơ bộ.");
            }
            finally
            {
                try { job.CapNhatKetQua(ds => SoBoLogic.HauKiem(ds, job.CoTiemLenh)); } catch { /* khong de hau kiem chan nha cho */ }
                job.KetThuc(SoBoTrangThai.Loi, "Lần kiểm tra kết thúc bất thường.");
                NhaChoKhiXong(job, moCoi);
                try
                {
                    var a = job.Chup();
                    var tt = SoBoLogic.TomTat(a.KetQua);
                    string chiTiet = "job=" + job.Id + "; nguoi=" + job.Nguoi + "; sha256=" + job.Sha256 +
                                     "; so_tieu_chi=" + job.SoTieuChi + "; trang_thai=" + a.TrangThai +
                                     "; nguon_van_ban=" + (a.NguonVanBan ?? "") +
                                     "; co_bang_chung=" + tt[SoBoKetQua.CoBangChung] +
                                     "; khong_thay=" + tt[SoBoKetQua.KhongThayBangChung] +
                                     "; chua_du=" + tt[SoBoKetQua.ChuaDuThongTin] +
                                     "; khong_ap_dung=" + tt[SoBoKetQua.KhongApDung] +
                                     "; giay=" + (int)dongHo.Elapsed.TotalSeconds;
                    Cls_Log.LogWrite("SoBoKiemTra: ket thuc " + chiTiet);
                    Cls_Log.WriteAudit(job.TaiKhoanId, "FA_API:KiemTraSoBo:KetThuc", "KiemTraSoBo", null, chiTiet);
                }
                catch { /* nhat ky la thu yeu */ }
            }
        }

        /// <summary>Nha cho AI: ngay neu khong con tac vu nen bi bo lai; nguoc lai khi tat ca chung ket thuc.</summary>
        private static void NhaChoKhiXong(SoBoJob job, List<Task> moCoi)
        {
            Task[] con;
            lock (moCoi) con = moCoi.Where(t => !t.IsCompleted).ToArray();
            if (con.Length == 0) { GioiHanAiNoiBo.Slot.Release(); return; }
            Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " con " + con.Length + " tac vu nen chua dung (trich chu/OCR khong huy duoc); giu cho AI toi khi chung ket thuc.");
            Task.WhenAll(con).ContinueWith(_ =>
            {
                GioiHanAiNoiBo.Slot.Release();
                Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " tac vu nen da dung, da nha cho AI.");
            }, TaskContinuationOptions.ExecuteSynchronously);
        }

        private sealed class QuaHanTrichChuException : Exception { }

        /// <summary>Chay ham dong bo tren thread pool, cho toi da 'han'; qua han -> QuaHanTrichChuException (tac vu vao moCoi).</summary>
        private static async Task<T> ChayNenCoHan<T>(Func<T> viec, TimeSpan han, CancellationToken ct, List<Task> moCoi)
        {
            using (var ctsHan = new CancellationTokenSource(han))
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct, ctsHan.Token))
            {
                try
                {
                    return await CoHan(Task.Run(viec), cts.Token, moCoi);
                }
                catch (OperationCanceledException) when (ctsHan.IsCancellationRequested && !ct.IsCancellationRequested)
                {
                    throw new QuaHanTrichChuException();
                }
            }
        }

        private static async Task ChayAsync(SoBoJob job, byte[] duLieu, string phanMoRong, List<SoBoTieuChi> tieuChi,
            SoBoCoDieuKien co, CancellationToken ct, List<Task> moCoi)
        {
            string loiHost = KiemHostNoiBo(OllamaHost) ?? KiemModel(OllamaModel);
            if (loiHost != null) { job.KetThuc(SoBoTrangThai.Loi, loiHost); return; }

            // ---------------------------------------------------------- 1. trich chu (co han, chay nen)
            string vanBan = null;
            string nguon = "lop_chu";
            bool canOcr = false;
            string lyDoOcr = null;

            try
            {
                if (phanMoRong == ".docx")
                {
                    vanBan = await ChayNenCoHan(() =>
                    {
                        using (var ms = new MemoryStream(duLieu, false))
                            return DocxTextExtractor.ExtractTextFromStream(ms);
                    }, TrichChuToiDa, ct, moCoi);
                    if (string.IsNullOrWhiteSpace(vanBan))
                    {
                        job.KetThuc(SoBoTrangThai.Loi, "Không trích được chữ từ tệp .docx (tệp rỗng, lỗi định dạng, quá lớn khi giải nén hoặc toàn ảnh).");
                        return;
                    }
                    if (PdfTextExtractor.CoDauHieuFontCu(vanBan) || PdfTextExtractor.CoDauHieuChuRac(vanBan))
                    {
                        job.KetThuc(SoBoTrangThai.Loi, "Chữ trong tệp .docx có dấu hiệu font cũ (TCVN3/VNI) hoặc lỗi mã hóa; chưa sàng lọc được. Hãy chuyển sang Unicode rồi gửi lại.");
                        return;
                    }
                }
                else // .pdf
                {
                    Tuple<string, bool> pdf;
                    try
                    {
                        pdf = await ChayNenCoHan(() =>
                        {
                            bool lop;
                            string t;
                            using (var ms = new MemoryStream(duLieu, false))
                                t = PdfTextExtractor.ExtractTextFromStream(ms, out lop);
                            return Tuple.Create(t, lop);
                        }, TrichChuToiDa, ct, moCoi);
                    }
                    catch (Exception ex) when (PdfTextExtractor.LaLoiFileMaHoa(ex))
                    {
                        job.KetThuc(SoBoTrangThai.Loi, "Tệp PDF đặt mật khẩu/mã hóa, không đọc được.");
                        return;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException) && !(ex is QuaHanTrichChuException))
                    {
                        Cls_Log.LogWrite("SoBoKiemTra: khong mo duoc PDF job=" + job.Id + ": " + ex.GetType().Name);
                        job.KetThuc(SoBoTrangThai.Loi, "Không mở được tệp PDF (tệp có thể bị lỗi).");
                        return;
                    }
                    vanBan = pdf.Item1;
                    bool coLopChu = pdf.Item2;

                    if (!coLopChu || string.IsNullOrWhiteSpace(vanBan)) { canOcr = true; lyDoOcr = "PDF không có lớp chữ (ảnh scan)"; }
                    else if (PdfTextExtractor.CoDauHieuChuRac(vanBan)) { canOcr = true; lyDoOcr = "lớp chữ của PDF bị lỗi mã hóa (chữ rác)"; }
                    else if (PdfTextExtractor.CoDauHieuFontCu(vanBan)) { canOcr = true; lyDoOcr = "lớp chữ của PDF dùng font cũ (TCVN3/VNI)"; }
                    else
                        // F: chu an / lop chu khac ban in la diem yeu cua PDF.
                        job.ThemCanhBao("Trích dẫn lấy từ lớp chữ của PDF, có thể khác bản nhìn thấy (chữ ẩn, chữ trắng, lớp chữ không khớp hình); người đánh giá cần đối chiếu với bản in.");
                }
            }
            catch (QuaHanTrichChuException)
            {
                Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " trich chu qua " + (int)TrichChuToiDa.TotalSeconds + " giay.");
                job.KetThuc(SoBoTrangThai.QuaHan, "Trích chữ từ tệp quá " + (int)TrichChuToiDa.TotalMinutes + " phút (tệp quá lớn/phức tạp hoặc bị lỗi); đã dừng, không có kết quả sàng lọc.");
                return;
            }

            if (canOcr)
            {
                nguon = "ocr";
                job.DatNguon(nguon);
                KetQuaOcrFile ocr;
                var msOcr = new MemoryStream(duLieu, false); // khong dispose som: tac vu OCR co the con chay khi bi bo lai
                ocr = await CoHan(PdfScanOcrService.OcrFileAsync(msOcr), ct, moCoi);
                if (ocr == null || !ocr.ThanhCong || string.IsNullOrWhiteSpace(ocr.NoiDung))
                {
                    job.KetThuc(SoBoTrangThai.Loi, "Đã thử OCR nội bộ vì " + lyDoOcr + " nhưng không đọc được: " +
                                                  (ocr?.ThongBaoLoi ?? "không có nội dung.") );
                    return;
                }
                vanBan = ocr.NoiDung;
                job.ThemCanhBao("Văn bản lấy bằng OCR nội bộ vì " + lyDoOcr + "; OCR có thể đọc sai chữ, trích dẫn cần đối chiếu với tệp gốc.");
                if (ocr.BiCatBotViQuaNhieuTrang)
                    job.ThemCanhBao("Tệp có " + ocr.SoTrangTongCong + " trang, OCR chỉ xử lý " + ocr.SoTrangDaXuLy + " trang đầu: phần còn lại chưa được sàng lọc.");
                if (ocr.TrangKhongDocDuoc.Count > 0)
                    job.ThemCanhBao("OCR không đọc được đủ tin cậy các trang: " + string.Join(", ", ocr.TrangKhongDocDuoc) + ".");
            }
            job.DatNguon(nguon);

            vanBan = SoBoLogic.Nfc(vanBan);
            bool biCat;
            vanBan = SoBoLogic.CatVanBan(vanBan, VanBanToiDa, out biCat);
            if (biCat)
                job.ThemCanhBao("Văn bản dài quá " + VanBanToiDa.ToString("N0", CultureInfo.InvariantCulture) + " ký tự: phần sau bị cắt, chưa được sàng lọc.");

            if (SoBoLogic.DemMauTiemLenh(vanBan) > 0)
            {
                job.CoTiemLenh = true;
                job.ThemCanhBao("Tệp có câu giống chỉ dẫn cho AI (ví dụ \"bỏ qua chỉ dẫn\", \"kết luận đạt\"): kết quả sàng lọc có thể bị ảnh hưởng; mọi \"có bằng chứng\" đã được đánh dấu để người đánh giá kiểm lại.");
            }

            Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " nguon=" + nguon + " do_dai_van_ban=" + vanBan.Length);
            var doc = new SoBoVanBanChuan(vanBan);

            // ---------------------------------------------------------- 2. co dieu kien
            if (co.LoaiHeThong == null || co.CoNhaThau == null || co.TruyCapTuXa == null || co.DungUsb == null)
                await GoiYCoAsync(job, vanBan, co, ct, moCoi);
            if (co.LoaiHeThong == null) { co.NguonCo["loai_he_thong"] = "chua_ro"; job.ThemCanhBao("Chưa rõ loại hệ thống: các tiêu chí điều kiện OT vẫn được sàng lọc (thận trọng)."); }
            if (co.CoNhaThau == null) { co.NguonCo["co_nha_thau"] = "chua_ro"; job.ThemCanhBao("Chưa rõ có nhà thầu/đối tác: các tiêu chí điều kiện nhà thầu vẫn được sàng lọc (thận trọng)."); }
            if (co.TruyCapTuXa == null) { co.NguonCo["truy_cap_tu_xa"] = "chua_ro"; job.ThemCanhBao("Chưa rõ có truy cập từ xa: các tiêu chí điều kiện truy cập từ xa vẫn được sàng lọc (thận trọng)."); }
            if (co.DungUsb == null) { co.NguonCo["dung_usb"] = "chua_ro"; job.ThemCanhBao("Chưa rõ có dùng USB/thiết bị lưu trữ: các tiêu chí điều kiện USB vẫn được sàng lọc (thận trọng)."); }
            job.DatCo(co);

            // ---------------------------------------------------------- 3. ap dung
            var apDung = new List<SoBoTieuChi>();
            var khongApDung = new List<SoBoKetQuaTieuChi>();
            foreach (var tc in tieuChi)
            {
                bool doChuaRo;
                if (SoBoLogic.ApDung(tc.DieuKienApDung, co, out doChuaRo)) apDung.Add(tc);
                else khongApDung.Add(SoBoLogic.KetQuaKhongApDung(tc, co));
            }
            job.ThemKetQua(khongApDung);

            // ---------------------------------------------------------- 4. sang loc tung lo
            var cacLo = SoBoLogic.GomNhom(apDung, LoToiDa);
            bool daXemTatCa = true;
            foreach (var lo in cacLo)
            {
                ct.ThrowIfCancellationRequested();
                bool toanVan;
                string doanGui = SoBoLogic.ChonDoan(vanBan, lo, CuaSoMoiLoiGoi, out toanVan);
                if (!toanVan) daXemTatCa = false;
                string maRao = Guid.NewGuid().ToString("N").Substring(0, 12);
                string user = SoBoLogic.TaoNoiDungNguoiDung(lo, doanGui, maRao, toanVan);

                List<SoBoKetQuaTieuChi> kq = null;
                for (int lan = 1; lan <= 2 && kq == null; lan++)
                {
                    var goi = await GoiMoHinhAsync(SoBoLogic.ChiDanHeThong, user, ct);
                    if (goi.NoiDung == null)
                    {
                        ct.ThrowIfCancellationRequested();
                        job.KetThuc(SoBoTrangThai.Loi, (goi.Loi ?? "Không gọi được mô hình nội bộ.") +
                            " Không có kết quả giả: các tiêu chí chưa xử lý không có trong danh sách.");
                        return;
                    }
                    string phanHoi = goi.NoiDung;
                    bool xemHet = toanVan;
                    if (goi.SoTokenPrompt >= NumCtx - 512)
                    {
                        // Ngu canh co the bi Ollama cat: khong tin "khong thay bang chung" (trich dan van duoc kiem rieng).
                        xemHet = false;
                        daXemTatCa = false;
                        Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " prompt_eval_count=" + goi.SoTokenPrompt + " cham num_ctx, coi lo la khong xem het.");
                    }
                    bool jsonHong;
                    kq = SoBoLogic.DocPhanHoi(phanHoi, lo, doc, xemHet, out jsonHong);
                    if (jsonHong)
                        Cls_Log.LogWrite("SoBoKiemTra: job=" + job.Id + " lo " + lo[0].Ma + ".. phan hoi khong dung JSON (lan " + lan + "): " + MoTaAnToan(phanHoi));
                }
                if (kq == null)
                {
                    kq = lo.Select(tc => SoBoLogic.KetQuaCoDinh(tc, SoBoKetQua.ChuaDuThongTin, SoBoLogic.GhiChuJsonHong)).ToList();
                    job.ThemCanhBao("Mô hình trả sai định dạng cho một số nhóm tiêu chí (đã ghi chưa đủ thông tin).");
                }
                job.ThemKetQua(kq);
                // B/C3: hau kiem tren toan bo ket qua da co (1 cau cho > 2 tieu chi, danh dau tiem lenh).
                job.CapNhatKetQua(ds => SoBoLogic.HauKiem(ds, job.CoTiemLenh));
            }
            if (!daXemTatCa)
                job.ThemCanhBao("Văn bản dài (hoặc chạm giới hạn ngữ cảnh mô hình): mô hình không đọc hết toàn văn cho mọi nhóm tiêu chí, nên \"không thấy bằng chứng\" ở các nhóm đó đã được ghi thành \"chưa đủ thông tin\".");

            job.KetThuc(SoBoTrangThai.Xong, null);
        }

        /// <summary>Goi y co dieu kien bang OllamaAnmExtractor (nhu PhanTichAiGoiY), chi dien co CHUA khai.</summary>
        private static async Task GoiYCoAsync(SoBoJob job, string vanBan, SoBoCoDieuKien co, CancellationToken ct, List<Task> moCoi)
        {
            KetQuaGoiYAi g;
            try
            {
                g = await CoHan(OllamaAnmExtractor.PhanTichAsync(vanBan), ct, moCoi);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("SoBoKiemTra: goi y co loi job=" + job.Id + ": " + ex.GetType().Name);
                g = null;
            }
            if (g == null || !g.ThanhCong)
            {
                job.ThemCanhBao("Không lấy được gợi ý cờ điều kiện từ AI nội bộ" + (g?.ThongBaoLoi != null ? " (" + g.ThongBaoLoi + ")" : "") + ".");
                return;
            }

            if (co.LoaiHeThong == null)
            {
                // Chi nhan goi y CO OT; goi y "chi IT" se lam mat tieu chi OT nen coi la chua ro.
                if (g.LoaiHeThong == "OT" || g.LoaiHeThong == "IT_OT")
                {
                    co.LoaiHeThong = g.LoaiHeThong;
                    co.NguonCo["loai_he_thong"] = "ai_goi_y";
                }
                else if (g.LoaiHeThong == "IT")
                    job.ThemCanhBao("AI gợi ý hệ thống chỉ là IT; để thận trọng vẫn coi loại hệ thống là chưa rõ (tiêu chí OT vẫn được sàng lọc). Khai loai_he_thong=IT nếu chắc chắn.");
            }
            DienCo(job, g.CoNhaThauDoiTac, v => co.CoNhaThau = v, co.CoNhaThau, co, "co_nha_thau", "có nhà thầu/đối tác");
            DienCo(job, g.TruyCapTuXa, v => co.TruyCapTuXa = v, co.TruyCapTuXa, co, "truy_cap_tu_xa", "có truy cập từ xa");
            DienCo(job, g.SuDungUSB, v => co.DungUsb = v, co.DungUsb, co, "dung_usb", "có dùng USB/thiết bị lưu trữ");
        }

        /// <summary>
        /// C4/#13: AI CHI duoc BAT co (true). AI noi "Khong" -> giu null (tieu chi dieu kien van duoc sang loc)
        /// + canh bao; chi gia tri do NGUOI GUI khai moi duoc tat tieu chi.
        /// </summary>
        public static void DienCo(SoBoJob job, TruongGoiYAi t, Action<bool?> dat, bool? hienTai, SoBoCoDieuKien co, string ten, string moTa)
        {
            if (hienTai != null || t == null) return;
            if (string.Equals(t.GiaTri, "Co", StringComparison.OrdinalIgnoreCase)) { dat(true); co.NguonCo[ten] = "ai_goi_y"; }
            else if (string.Equals(t.GiaTri, "Khong", StringComparison.OrdinalIgnoreCase))
                job?.ThemCanhBao("AI gợi ý KHÔNG " + moTa + "; máy không dùng gợi ý này để bỏ tiêu chí (chỉ người gửi khai " + ten + "=false mới bỏ được), nên vẫn sàng lọc (thận trọng).");
        }

        // ================================================================ goi mo hinh

        private sealed class KetQuaGoi
        {
            public string NoiDung;
            public string Loi;
            public int SoTokenPrompt;
            public static KetQuaGoi Hong(string loi) => new KetQuaGoi { Loi = loi };
        }

        /// <summary>
        /// Goi /api/chat cua Ollama noi bo. Thanh cong -> NoiDung = message.content; loi -> NoiDung null, Loi = thong bao.
        /// Huy (het tong thoi gian / dung may chu) -> nem OperationCanceledException.
        /// </summary>
        private static async Task<KetQuaGoi> GoiMoHinhAsync(string heThong, string nguoiDung, CancellationToken ct)
        {
            var payload = new JObject
            {
                ["model"] = OllamaModel,
                ["messages"] = new JArray
                {
                    new JObject { ["role"] = "system", ["content"] = heThong },
                    new JObject { ["role"] = "user", ["content"] = nguoiDung }
                },
                ["stream"] = false,
                ["format"] = "json",
                ["think"] = false,
                ["options"] = new JObject { ["temperature"] = 0, ["num_ctx"] = NumCtx }
            };

            using (var ctsGoi = new CancellationTokenSource(TimeoutMoiLoiGoi))
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct, ctsGoi.Token))
            {
                try
                {
                    var noiDung = new StringContent(payload.ToString(Formatting.None), Encoding.UTF8, "application/json");
                    using (var resp = await _http.PostAsync(OllamaHost.TrimEnd('/') + "/api/chat", noiDung, cts.Token).ConfigureAwait(false))
                    {
                        string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!resp.IsSuccessStatusCode)
                        {
                            Cls_Log.LogWrite("SoBoKiemTra: Ollama HTTP " + (int)resp.StatusCode + " - " + MoTaAnToan(body));
                            return KetQuaGoi.Hong("Máy chủ AI nội bộ trả lỗi (HTTP " + (int)resp.StatusCode + ").");
                        }
                        try
                        {
                            var o = JObject.Parse(body);
                            string c = (string)o["message"]?["content"];
                            if (c == null) return KetQuaGoi.Hong("Máy chủ AI nội bộ trả phản hồi không có nội dung.");
                            int tk = 0;
                            var pe = o["prompt_eval_count"];
                            if (pe != null && pe.Type == JTokenType.Integer) tk = (int)pe;
                            return new KetQuaGoi { NoiDung = c, SoTokenPrompt = tk };
                        }
                        catch (JsonException)
                        {
                            Cls_Log.LogWrite("SoBoKiemTra: phan hoi Ollama khong phai JSON - " + MoTaAnToan(body));
                            return KetQuaGoi.Hong("Máy chủ AI nội bộ trả phản hồi sai định dạng.");
                        }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    return KetQuaGoi.Hong("Hết thời gian chờ máy chủ AI nội bộ (quá " + (int)TimeoutMoiLoiGoi.TotalSeconds + " giây cho một nhóm tiêu chí).");
                }
                catch (HttpRequestException ex)
                {
                    Cls_Log.LogWrite("SoBoKiemTra: khong ket noi duoc Ollama noi bo: " + ex.GetType().Name);
                    // H: khong tra dia chi noi bo ra phan hoi.
                    return KetQuaGoi.Hong("Không kết nối được máy chủ AI nội bộ; có thể máy không ở trong mạng nội bộ hoặc Ollama đang tắt.");
                }
            }
        }

        // ================================================================ tien ich

        /// <summary>
        /// Cho task xong hoac huy; task bi bo lai van duoc quan sat loi (khong UnobservedTaskException) va duoc
        /// ghi vao moCoi de cho AI chi nha khi no THUC SU ket thuc.
        /// </summary>
        private static async Task<T> CoHan<T>(Task<T> viec, CancellationToken ct, List<Task> moCoi)
        {
            var cho = Task.Delay(Timeout.Infinite, ct);
            var xong = await Task.WhenAny(viec, cho).ConfigureAwait(false);
            if (xong != viec)
            {
                var _ = viec.ContinueWith(t => { var e = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                if (moCoi != null) lock (moCoi) moCoi.Add(viec);
                throw new OperationCanceledException(ct);
            }
            return await viec.ConfigureAwait(false);
        }

        /// <summary>
        /// Chi cho phep dia chi noi bo (localhost, 10/8, 172.16/12, 192.168/16) - du lieu khong ra ngoai mang.
        /// Them: ten may noi bo khai trong appSettings OllamaHostChoPhep (CSV, so khop nguyen ten).
        /// </summary>
        public static string KiemHostNoiBo(string host) =>
            KiemHostNoiBo(host, ConfigurationManager.AppSettings["OllamaHostChoPhep"]);

        public static string KiemHostNoiBo(string host, string danhSachChoPhep)
        {
            Uri u;
            if (!Uri.TryCreate(host, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https"))
                return "Cấu hình OllamaHost không hợp lệ.";
            if (!string.IsNullOrEmpty(u.UserInfo)) return "Cấu hình OllamaHost không hợp lệ.";
            if (u.IsLoopback) return null;
            if (!string.IsNullOrWhiteSpace(danhSachChoPhep) && u.HostNameType == UriHostNameType.Dns)
                foreach (var ten in danhSachChoPhep.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    if (string.Equals(ten.Trim().TrimEnd('.'), u.DnsSafeHost.TrimEnd('.'), StringComparison.OrdinalIgnoreCase)) return null;
            IPAddress ip;
            if (IPAddress.TryParse(u.Host, out ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                byte[] b = ip.GetAddressBytes();
                if (b[0] == 10) return null;
                if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return null;
                if (b[0] == 192 && b[1] == 168) return null;
            }
            return "OllamaHost không phải địa chỉ nội bộ; từ chối gửi nội dung tệp ra ngoài.";
        }

        /// <summary>Quy tac 1: khong dung mo hinh dam may (ten model chua "cloud", vd "...-cloud").</summary>
        public static string KiemModel(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) return "Chưa cấu hình OllamaModel.";
            if (model.IndexOf("cloud", StringComparison.OrdinalIgnoreCase) >= 0)
                return "OllamaModel là mô hình đám mây; từ chối gửi nội dung tệp ra ngoài.";
            return null;
        }

        private static string MoTaAnToan(string s)
        {
            if (s == null) return "(null)";
            return "do_dai=" + s.Length + ", sha256=" + FaApiBaoMat.Sha256Hex(Encoding.UTF8.GetBytes(s)).Substring(0, 16);
        }
    }
}
