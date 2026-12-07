# Handoff — 2026-12-07 (phiên làm việc buổi chiều/tối)

Tài liệu bàn giao ngắn cho người/phiên Claude tiếp theo. Không thay thế CLAUDE.md
(vẫn là nguồn sự thật chính về nghiệp vụ/kiến trúc) — tài liệu này chỉ ghi lại
**những gì vừa đổi trong phiên này, tại sao, và đã kiểm chứng tới đâu**.

## Bối cảnh bắt đầu phiên

Phiên trước đã: cập nhật `Checklist.cshtml` hiển thị `canhBao`/`nguon` OCR, sửa
lỗi khoá hồ sơ (optimistic lock bị vô hiệu do `JsonResult` serialize `DateTime`
sai định dạng), và tạo **commit gốc đầu tiên** của repo (`914475c`, 172 file,
26055 dòng — repo trước đó chưa từng có git history).

Phiên này tiếp tục từ đó, bắt đầu bằng người dùng gửi ảnh chụp màn hình "Tạo hồ
sơ phương án" khi thử nhập file PDF mẫu thật `GL_PA Ứng cứu xử lý sự cố ATTT.pdf`.

## Các thay đổi trong phiên này (chưa commit tại thời điểm viết file này)

### 1. Sửa thông báo sai gây hiểu lầm khi file bị từ chối (`Form.cshtml`)

**Vấn đề phát hiện:** khi file PDF bị từ chối vì "chữ rác" (xem mục 2 CLAUDE.md,
phát hiện trên chính file mẫu `GL_PA...`), nút "Xem toàn văn đã trích xuất" và
"Phân tích bằng AI nội bộ" vẫn bấm được, và báo "Vui lòng chọn file ở mục Nhập
nhanh trước" — sai, vì người dùng RÕ RÀNG đã chọn file. Thông báo này là guard
cũ viết trước khi trường hợp "file chọn rồi nhưng đọc không được" tồn tại.

**Fix:** 2 nút này giờ tự vô hiệu hoá (`disabled` + `title` giải thích) khi
không có nội dung khả dụng từ bất kỳ file nào đã chọn; thông báo fallback (nếu
nút vẫn bị bấm bằng cách nào đó) cũng đổi thành câu đúng ngữ cảnh.

### 2. Thêm OCR dự phòng cho PDF "có lớp text nhưng là chữ rác" (`PhuongAnController.cs`)

**Quyết định của người dùng (hỏi qua AskUserQuestion, đã chọn):** thay vì chỉ từ
chối file dạng này, hệ thống nên **thử OCR trước khi bỏ cuộc**, vì hạ tầng OCR
(DeepSeek-OCR qua Ollama nội bộ, `10.6.0.42:11435`) đã có sẵn và đang rảnh.

**Trước đây:** OCR CHỈ được gọi khi `PdfTextExtractor.CoLopTextTrucTiep() ==
false` (file hoàn toàn không có lớp text — ảnh scan thật). File có lớp text
nhưng lớp đó hỏng (`CoDauHieuChuRac` — nghi do ToUnicode CMap hỏng, không phải
font cũ TCVN3/VNI) thì bị từ chối thẳng, OCR không bao giờ được gọi — đây chính
là lý do `GL_PA Ứng cứu xử lý sự cố ATTT.pdf` trước đó không hề kích hoạt OCR.

**Sau khi sửa:** cả 2 action đều có fallback giống nhau khi gặp "chữ rác" mà
file là `.pdf` (không áp dụng cho `.docx` — không có "ảnh trang" để OCR, chữ rác
ở `.docx` là lỗi file thật, OCR không giúp được):
- `XemNoiDungFile` (file đã lưu trên đĩa, dùng path) — dùng
  `PdfScanOcrService.OcrFileAsync(full)`.
- `TrichXuatGoiY` (file chưa lưu, dùng stream lúc tạo hồ sơ) — reset stream về
  đầu (`Seek(0, SeekOrigin.Begin)`) rồi gọi
  `PdfScanOcrService.OcrFileAsync(file.InputStream)`.

Nếu OCR thành công và có nội dung: trả `success=true, nguon="OCR"` kèm
`canhBao` cảnh báo rõ "kết quả OCR có thể sai sót, vui lòng kiểm tra kỹ" (cộng
dồn thêm cảnh báo trang không đọc được / bị cắt bớt nếu có, tái dùng đúng logic
đã có ở nhánh ảnh-scan-thật). Nếu OCR cũng thất bại: trả lại thông báo từ chối
gốc, chỉ thêm "đã thử đọc lại bằng OCR nhưng cũng không đủ tin cậy".

`PdfScanOcrService` tự lọc lại CHẤT LƯỢNG từng trang OCR bằng chính 2 heuristic
(`CoDauHieuFontCu`/`CoDauHieuChuRac`) nên nhánh mới này không cần kiểm tra lại
kết quả OCR — đã tái dùng, không viết logic kiểm tra mới.

`Form.cshtml` ("Nhập nhanh"): JS giờ nhận thêm `nguon`/`canhBao` từ
`TrichXuatGoiY` và hiển thị cảnh báo OCR trong `thongBaoNhapNhanh` kể cả khi
`success=true` (trước đây chỉ hiển thị cảnh báo khi `success=false`).

### Đã kiểm chứng bằng chạy thật (không chỉ đọc code)

- Build qua MSBuild: **thành công**, không lỗi.
- Restart IIS Express (`localhost:8090`, PID mới), xác nhận trang load được
  (HTTP 302 redirect sang login — đúng hành vi khi chưa đăng nhập).
- **Người dùng tự tay thử lại** upload đúng file `GL_PA Ứng cứu xử lý sự cố
  ATTT.pdf` qua UI thật, theo dõi qua live-tail log
  (`App_Data/Logs/log_20261207.txt`):
  - `18:32:41` — thấy log `PdfScanOcrService: ket qua OCR trang 10 khong du tin
    cay... da loai bo` → xác nhận OCR **đã thực sự được gọi** lần này (khác hẳn
    hành vi cũ), xử lý tới trang 10 (giới hạn `SoTrangToiDaXuLy = 10`), loại bỏ
    đúng 1 trang chất lượng thấp — đúng thiết kế, không phải lỗi.
  - `18:45:37` — thấy log `OllamaAnmExtractor: trich dan cua truong
    'SuDungUSB'/'SaoLuuTruocKhi' khong tim thay nguyen van... da bac bo ve
    KhongRo` → xác nhận: (a) OCR lần này **tạo ra được nội dung dùng được**
    (nếu không thì nút "Phân tích AI" vẫn bị khoá theo mục 1), và (b)
    `OllamaAnmExtractor` (đã có từ trước, không đổi trong phiên này) từ chối
    đúng cách khi không tìm được trích dẫn nguyên văn — hành vi an toàn đúng
    thiết kế (CLAUDE.md mục 16: không suy đoán).
  - Chưa thấy log dòng cuối cùng xác nhận toàn bộ response trả về UI thành
    công 100% (ví dụ chưa chụp lại màn hình kết quả cuối sau khi áp dụng gợi
    ý) — nên coi là **đã kiểm chứng luồng OCR + AI chạy được, chưa kiểm chứng
    toàn bộ UI cuối cùng hiển thị đẹp/đúng hết mọi trường**.

## Việc CHƯA làm / cần biết trước khi làm tiếp

1. **Chưa benchmark thời gian thực tế của nhánh fallback mới này.** Theo comment
   có sẵn trong `PdfScanOcrService.cs`: mỗi trang OCR qua Ollama tốn ~18-85
   giây thực tế — nhánh "chữ rác" mới thêm hôm nay dùng CHUNG service này nên
   cũng sẽ chậm tương tự (ví dụ file 10 trang có thể mất vài phút). Đây là vấn
   đề đã biết từ trước (ghi trong `PdfScanOcrService.cs` dòng ~46-53), KHÔNG
   phải vấn đề mới, nhưng giờ áp dụng cho CẢ 2 trường hợp (ảnh scan thật + chữ
   rác có lớp text hỏng) nên tần suất gặp sẽ cao hơn. Giới hạn 10 trang đầu vẫn
   áp dụng (`SoTrangToiDaXuLy`), các trang sau bị cắt — người dùng được báo rõ
   qua `canhBao`/`BiCatBotViQuaNhieuTrang`, nhưng vẫn CHƯA có xử lý nền
   (background job) — vẫn là tác vụ đồng bộ trong 1 request HTTP.
2. **Chưa viết test tự động cho nhánh mới.** Dự án hiện không có bộ test tự
   động (ghi nhận từ phiên trước) — việc kiểm chứng ở trên là test tay qua UI
   thật + đọc log, không phải unit/integration test.
3. **Chưa cập nhật CLAUDE.md** để ghi lại quyết định "thêm OCR dự phòng cho chữ
   rác không-font-cũ" — nên cân nhắc thêm 1 dòng vào mục 10 (Giai đoạn 5) hoặc
   mục 13 khi có dịp, để quyết định này không bị quên như vài trường hợp trước
   đó trong file (ví dụ vụ "2009/TB-A05-TTANMQG" phải rút lại).
4. **`UglyToad.PdfPig` vẫn là package NuGet không chính thức** (ghi nhận từ
   phiên trước, chưa xử lý — xem comment đầu `PdfTextExtractor.cs`). Không liên
   quan trực tiếp tới thay đổi hôm nay nhưng vẫn là rủi ro chuỗi cung ứng mở.
5. **Chưa commit tại thời điểm viết file này** — xem phần "Commit" bên dưới,
   sẽ cập nhật ngay sau khi commit xong.

## File đã đổi (sẽ nằm trong commit tiếp theo)

- `KiemTraPA/src/KiemTraPA.Web/Controllers/PhuongAnController.cs` — thêm OCR dự
  phòng cho nhánh "chữ rác" ở cả `XemNoiDungFile` và `TrichXuatGoiY`.
- `KiemTraPA/src/KiemTraPA.Web/Views/PhuongAn/Form.cshtml` — vô hiệu hoá 2 nút
  khi không có nội dung khả dụng; hiển thị cảnh báo OCR dự phòng trong "Nhập
  nhanh".

## Môi trường chạy thử (để tái lập nhanh)

- IIS Express: `C:\Program Files\IIS Express\iisexpress.exe /path:"D:\AITest\Kiem_Tra_PA\KiemTraPA\src\KiemTraPA.Web" /port:8090`
  (hoặc `KiemTraPA\run_iisexpress.bat`).
- Build: MSBuild tại
  `C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe`
  trên `KiemTraPA.Web.csproj`.
- **Lưu ý IIS lock DLL**: phải `Stop-Process -Force` tiến trình `iisexpress`
  trước khi rebuild, nếu không MSBuild báo lỗi MSB3026/MSB3027.
- Log realtime: `KiemTraPA/src/KiemTraPA.Web/App_Data/Logs/log_{yyyyMMdd}.txt`
  (chỉ ghi lỗi + 1 số sự kiện OCR/AI cụ thể, KHÔNG ghi mọi request).
- Máy chủ OCR/AI nội bộ: `10.6.0.42:11435` (Ollama, model `deepseek-ocr:3b`
  cho OCR, các model khác cho `OllamaAnmExtractor`) — đã xác nhận reachable
  (phản hồi `/api/tags` trong ~30ms) tại thời điểm viết tài liệu này.
