# Research: Trích xuất văn bản PDF trên màn hình Checklist

## Quyết định 1: Thư viện đọc lớp text PDF cho .NET Framework 4.6

**Decision**: Dùng **PdfPig** (NuGet `UglyToad.PdfPig`).

**Rationale**:
- Giấy phép Apache 2.0/MIT-tương đương, miễn phí, không cần mua/xin phê duyệt license mới
  — khớp với cách dự án đã xử lý vấn đề license trước đây (xem README.md mục 4.2: đã bỏ
  `ClosedXML` vì không tương thích .NET Framework 4.6, chuyển sang
  `DocumentFormat.OpenXml` — ưu tiên thư viện mã nguồn mở, tương thích Framework, không
  phụ thuộc bản build riêng).
- Thư viện .NET quản lý hoàn toàn (managed), không cần binary native/Ghostscript ngoài,
  nên không thêm rủi ro triển khai trên IIS giống `Microsoft.CodeDom.Providers`
  (README mục 4.3) đã từng gặp.
- Cho phép đọc TỪNG TRANG riêng và biết trang đó có `Letters`/`Text` hay không — dùng
  trực tiếp để phân biệt: có lớp text (nhánh 1/2) hay hoàn toàn không có lớp text, chỉ có
  ảnh (nhánh 3, cần OCR) — đúng yêu cầu FR-004 của spec.md.
- Target framework hỗ trợ .NET Standard 2.0 / .NET Framework — tương thích trực tiếp với
  .NET Framework 4.6 của dự án (cần xác nhận lại đúng version tối thiểu khi cài qua
  NuGet Package Manager trong Visual Studio — nếu bản mới nhất yêu cầu Framework cao hơn
  4.6, dùng bản cũ hơn tương thích, theo đúng cách README mục 2 đã khuyến nghị "Chọn
  phiên bản tương thích .NET Framework 4.6" cho các gói khác).

**Alternatives considered**:
- `BitMiracle.Docotic.Pdf` — đã thấy dùng trong 1 dự án PTC1 khác (`phieu-chinh-dinh`,
  theo skill nội bộ) nên có thể đã có license sẵn trong tổ chức. Ưu điểm: thương mại, hỗ
  trợ đầy đủ, team PTC1 đã có kinh nghiệm dùng. Nhược điểm: cần xác nhận lại license có
  dùng được cho project KiemTraPA này không (license thường gắn theo sản phẩm/máy chủ) —
  **cần người phụ trách license PTC1 xác nhận trước khi chọn hướng này**; nếu xác nhận
  được thì nên đổi sang Docotic.Pdf để nhất quán với project khác trong tổ chức, không
  phải vì PdfPig kém hơn.
- `iTextSharp`/`iText7` — license AGPL (bản free) ép buộc mã nguồn mở hóa phần dùng nó,
  hoặc phải mua license thương mại — không phù hợp phần mềm nội bộ đóng, loại ngay.
- `PDFsharp` — chủ yếu mạnh về TẠO PDF, hỗ trợ đọc/trích text yếu hơn PdfPig — loại.
- Tự parse PDF thủ công — không cần thiết, rủi ro bug cao, không có lý do để tự viết khi
  có thư viện mã nguồn mở ổn định.

## Quyết định 2: Công cụ OCR dùng cho nhánh 3 (PDF ảnh scan) — ĐÃ ĐỔI (2026-12-07)

**Quyết định cũ (không còn áp dụng, giữ lại bên dưới để biết lý do đổi):** gọi cổng
PaddleOCR nội bộ `10.6.0.42:8119` qua `Services\PaddleOcrClient.cs`, xác thực `X-API-Key`.
Bị chặn ở T012 (`tasks.md`): khóa ví dụ `dev-gsat` trong `contracts/paddleocr-gateway.md`
bị cổng từ chối (`403 forbidden`) trên các endpoint `/status`, `/docs`, `/openapi.json`,
chỉ `/health` phản hồi được mà không cần khóa — không có khóa thật/tài liệu endpoint nhận
file từ quản trị hạ tầng PTC1 để xác minh schema thật, nên không thể code US3 theo đúng
nguyên tắc "không suy đoán".

**Decision (mới, đã triển khai)**: Dùng **DeepSeek-OCR** (`deepseek-ocr:3b`), gọi qua
API `/api/generate` của instance Ollama nội bộ đã có sẵn tại `10.6.0.42:11435` (cùng máy
chủ dùng cho `OllamaAnmExtractor`, khác cổng `:11434` — cổng đó dành riêng cho
DOffice/Hermes, không dùng cho KiemTraPA). Triển khai tại `Services\DeepSeekOcrClient.cs`.

**Rationale**:
- Phát hiện qua kiểm tra thật `GET /api/tags` trên instance Ollama: `deepseek-ocr:3b` và
  `glm-ocr`/`glm-ocr-safe` đã có sẵn trên hạ tầng, không cần cài/xin cấp thêm OCR engine
  nào — đúng tinh thần CLAUDE.md mục 10 Giai đoạn 5 "không cần cài thêm OCR engine mới,
  chỉ cần tích hợp gọi cổng có sẵn", chỉ khác là cổng có sẵn thật là Ollama, không phải
  PaddleOCR như ghi chú trước đó giả định.
- So sánh thật (không chỉ dựa benchmark) giữa DeepSeek-OCR và GLM-OCR trên ảnh scan tiếng
  Việt thật (bảng kê vật tư, biên bản có dấu/con dấu) từ `Du_lieu_PA_mau/`: DeepSeek-OCR
  cho kết quả đúng và đầy đủ hơn rõ rệt; GLM-OCR bỏ sót/đổi sai nhiều từ tiếng Việt có dấu.
  Kết quả này ngược với bảng xếp hạng benchmark tổng quát (local-ai-zone.github.io, dùng
  chủ yếu dữ liệu tiếng Anh/Trung) — minh chứng không nên tin benchmark tổng quát cho use
  case cụ thể (văn bản hành chính tiếng Việt, có dấu/con dấu) mà không tự kiểm tra lại.
- **Hạn chế đã xác nhận bằng kiểm tra thật, không fix được bằng prompt engineering**: cả
  DeepSeek-OCR và GLM-OCR (và theo bài phân tích benchmark, cả PaddleOCR-VL) đều KHÔNG đọc
  hiểu được sơ đồ/bản vẽ kỹ thuật (network diagram, sơ đồ đấu nối) — mô hình bị lặp
  (hallucination loop) thay vì báo lỗi rõ ràng. Không xử lý bằng cách đổi prompt; bắt bằng
  cổng chất lượng tái dùng `CoDauHieuFontCu`/`CoDauHieuChuRac` (xem `PdfTextExtractor.cs`)
  — văn bản lặp vô nghĩa do hallucination tạo ra đúng là dạng "chữ rác" mà heuristic này
  đã được thiết kế để bắt, không cần logic phát hiện riêng cho trường hợp này.
- Payload gửi ảnh base64 trong JSON tới `/api/generate` — gặp lỗi thật
  `JavaScriptSerializer.MaxJsonLength` vượt ngưỡng mặc định (2MB) khi ảnh PNG 200 DPI mã
  base64 vượt quá; fix bằng cách set `MaxJsonLength = int.MaxValue` riêng cho instance
  serializer này (không đổi config toàn app).

**Alternatives considered**:
- PaddleOCR gateway `10.6.0.42:8119` — **tạm hoãn (deferred), không loại hẳn**: vẫn có thể
  dùng lại trong tương lai nếu xin được khóa thật, ví dụ làm engine thứ 2 cho hybrid OCR
  (so khớp kết quả 2 engine để tăng tin cậy) — nhưng không phải điều kiện bắt buộc cho v1,
  vì DeepSeek-OCR qua Ollama đã đáp ứng được yêu cầu US3 mà không cần chờ thêm ai.
- GLM-OCR — loại cho vai trò engine chính vì thua DeepSeek-OCR trên dữ liệu tiếng Việt
  thật (xem trên); có thể xem lại nếu sau này cần fallback/hybrid.
- Dùng thư viện OCR cục bộ tự cài (Tesseract .NET wrapper) — vẫn loại, lý do cũ còn đúng:
  hạ tầng PTC1 đã có engine OCR sẵn dùng được ngay (nay là DeepSeek-OCR qua Ollama thay vì
  PaddleOCR), không cần cài thêm trên máy chủ ứng dụng.
- Hybrid/so khớp nhiều engine ngay từ v1 — loại cho v1, vì DeepSeek-OCR đơn lẻ đã đủ tốt
  trên toàn bộ dữ liệu mẫu thật test được, thêm engine thứ 2 ngay từ đầu là tối ưu hoá sớm
  không cần thiết (YAGNI); để ngỏ cho giai đoạn sau nếu phát sinh nhu cầu thật.

## Quyết định 2b: Thư viện render trang PDF ra ảnh (bắt buộc phải có cho OCR)

**Decision**: Dùng **PdfiumViewer** (NuGet `PdfiumViewer` 2.13.0 +
`PdfiumViewer.Native.x86_64.v8-xfa` 2018.4.8.256), triển khai tại
`Services\PdfPageImageRenderer.cs`.

**Rationale**:
- `PdfPig` (Quyết định 1) chỉ đọc được lớp text, không render được ảnh trang — OCR cần ảnh
  bitmap của trang để gửi cho model, nên cần thêm thư viện render riêng, không thể dùng
  lại PdfPig cho việc này.
- `Docnet.Core` (lựa chọn thay thế từng xét) bị loại: xác nhận qua `nuspec`
  (`<dependencies><group targetFramework=".NETStandard2.0" /></dependencies>`) yêu cầu
  .NET Framework 4.6.1+ — project này dùng đúng `v4.6` (xác nhận qua
  `KiemTraPA.Web.csproj`), không tương thích.
- PdfiumViewer xác minh là gói thật, hợp pháp (tác giả Pieter van Ginkel, license Apache
  2.0, mã nguồn `github.com/pvginkel/PdfiumViewer`) qua truy vấn trực tiếp NuGet API —
  theo đúng nguyên tắc thận trọng chuỗi cung ứng (supply-chain) đã áp dụng khi chọn
  `UglyToad.PdfPig` trước đó.
- Áp dụng đúng pattern "wiring NuGet thủ công" đã có sẵn trong dự án cho `PdfPig`: tải
  `.nupkg` qua `curl`, giải nén, đặt vào `packages/<id>.<version>/`, thêm vào
  `packages.config` + `<Reference><HintPath>` trong `.csproj`, và thêm `<Import>` cho
  `.props` của gói native (copy `pdfium.dll` khi build) theo đúng khuôn đã có của
  `Microsoft.CodeDom.Providers.DotNetCompilerPlatform`.
- Render ở DPI=200 kiểm tra thật cho kết quả OCR tốt cho văn bản/bảng; không cải thiện
  được vấn đề hallucination trên sơ đồ/bản vẽ dù tăng DPI (đã thử, không phải vấn đề độ
  phân giải).

**Alternatives considered**: không còn lựa chọn khác khả thi trong .NET Framework 4.6
strict ngoài PdfiumViewer (đã khảo sát `Docnet.Core`, bị loại như trên); không xét tới
việc shell-out gọi `pdftoppm`/Ghostscript ngoài vì tăng rủi ro triển khai IIS tương tự vấn
đề đã gặp với `Microsoft.CodeDom.Providers` (README mục 4.3), trong khi PdfiumViewer là
managed wrapper không cần cài thêm binary ngoài PATH.

## Quyết định 3: Nơi đặt logic phân nhánh (1/2/3)

**Decision**: Thêm nhánh rẽ trong chính `XemNoiDungFile` (giữ nguyên action), gọi
`PdfTextExtractor` mới khi file là `.pdf` (tương tự cách đang gọi `DocxTextExtractor` khi
file là `.docx`), không tách thành action/endpoint riêng.

**Rationale**: `Checklist.cshtml` đã có đúng 1 điểm gọi "Xem nội dung" dùng chung cho mọi
loại file — thêm action riêng cho PDF sẽ buộc sửa cả JS phía View để biết gọi action nào
theo đuôi file, tăng phức tạp không cần thiết. Giữ 1 action, rẽ nhánh theo đuôi file phía
server là cách tối thiểu, đúng nguyên tắc YAGNI.

**Alternatives considered**: Tách `XemNoiDungFilePdf` riêng — bị loại vì lý do trên.
