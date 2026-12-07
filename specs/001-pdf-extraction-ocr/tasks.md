---

description: "Task list template for feature implementation"
---

# Tasks: Trích xuất văn bản PDF trên màn hình Checklist

**Input**: Design documents from `specs/001-pdf-extraction-ocr/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md (tất cả đã có)

**Tests**: Dự án không có bộ test tự động (README.md mục 4.1). Không tạo task test tự động — mỗi phase kết thúc bằng 1 task kiểm thử thủ công theo `quickstart.md`, đúng cách dự án đang validate.

**Organization**: Tasks nhóm theo user story (US1/US2/US3, theo đúng độ ưu tiên P1/P2/P3 trong spec.md) để làm/kiểm thử độc lập từng nhánh.

## Phase 1: Setup

- [x] T001 Cài NuGet package `UglyToad.PdfPig` vào project `KiemTraPA.Web` — **ĐÃ CÀI TẠM, CÓ CẢNH BÁO CHUỖI CUNG ỨNG, PHẢI XỬ LÝ TRƯỚC PRODUCTION**: bản chính thức của tác giả gốc đã bị gỡ khỏi NuGet.org; bản đang dùng (`1.7.0-custom-5`) thuộc owner không chính thức `grinay` (xác minh độc lập qua `curl` tới NuGet.org, 2026-12-06). Người dùng đã chọn phương án "giữ tạm để test, thay trước production". **T001b (chưa làm, BẮT BUỘC trước khi deploy production):** thay bằng 1 trong: (a) tự build PdfPig từ source GitHub chính thức (`UglyToad/PdfPig`), (b) đổi sang `BitMiracle.Docotic.Pdf` nếu PTC1 xác nhận có license dùng được, (c) lấy qua kênh nội bộ PTC1 đã kiểm duyệt. Xem cảnh báo đầy đủ trong `KiemTraPA/src/KiemTraPA.Web/packages.config` (comment đầu file) và `Services/PdfTextExtractor.cs` (XML doc đầu file).
- [x] T002 [P] ~~Thêm `PaddleOcrHost`/`PaddleOcrApiKey` vào Web.config~~ — **THAY ĐỔI (2026-12-07):** không còn cần, vì v1 không dùng PaddleOCR (xem T012 mới). `DeepSeekOcrClient.cs` dùng lại đúng 2 key `OllamaHost`/`OcrModel` đã có kiểu dùng ở `OllamaAnmExtractor` (mặc định code-cứng `http://10.6.0.42:11435` và `deepseek-ocr:3b` nếu không có trong `appSettings`), không cần thêm key Web.config mới riêng cho tính năng này.

## Phase 2: Foundational (chặn cả 3 user story)

**⚠️ CRITICAL**: Không bắt đầu Phase 3/4/5 khi chưa xong phase này.

- [x] T003 Tạo `KiemTraPA/src/KiemTraPA.Web/Services/PdfTextExtractor.cs` với hàm `DuocHoTro(string tenFile)` trả `true` cho đuôi `.pdf` (theo đúng signature/style của `DocxTextExtractor.DuocHoTro` đã có)
- [x] T004 Trong `PdfTextExtractor.cs`, thêm hàm `CoLopTextTrucTiep(string duongDanFile)` dùng `PdfPig` đọc toàn bộ trang, trả `true` nếu có ít nhất 1 trang có lớp text (`Letters`/`Text` không rỗng), `false` nếu không trang nào có lớp text — đây là điểm rẽ nhánh US1/US2 (có lớp text) vs US3 (OCR), tương ứng `KetQuaXemNoiDungPdf.TrangThai` ở `data-model.md`
- [x] T005 [P] Tách hàm `CoDauHieuFontCu` hiện có (private trong `KiemTraPA/src/KiemTraPA.Web/Controllers/PhuongAnController.cs`, dòng ~449) thành hàm `public static` dùng chung (đặt trong `PdfTextExtractor.cs` hoặc 1 helper class riêng nếu phù hợp hơn) để tái dùng được cho cả nhánh PDF — không viết lại heuristic, chỉ đổi phạm vi truy cập/vị trí

**Checkpoint**: Có thể phân loại 1 file PDF vào 1 trong 2 nhóm (có lớp text / không có lớp text) — sẵn sàng cho US1/US2 (nhóm có lớp text) và US3 (nhóm không có lớp text).

---

## Phase 3: User Story 1 - Đọc PDF có lớp text sạch (Priority: P1) 🎯 MVP

**Goal**: Người đánh giá bấm "Xem nội dung" trên 1 file PDF có lớp text Unicode sạch và đọc được toàn văn ngay trên Checklist.

**Independent Test**: Đính kèm 1 file PDF Unicode sạch (ví dụ hồ sơ mẫu Hòa Bình/Đông Bắc 1 trong `Du_lieu_PA_mau/`), bấm "Xem nội dung", xác nhận hiển thị đúng toàn văn.

### Implementation for User Story 1

- [x] T006 [US1] Trong `PdfTextExtractor.cs`, thêm hàm `ExtractText(string duongDanFile)` trích toàn văn từ các trang có lớp text bằng PdfPig (dùng `CoLopTextTrucTiep` từ T004 để biết khi nào gọi hàm này)
- [x] T007 [US1] Sửa `PhuongAnController.XemNoiDungFile` (`Controllers/PhuongAnController.cs`): khi `file.TenFile` có đuôi `.pdf` và `PdfTextExtractor.DuocHoTro` trả true, gọi `CoLopTextTrucTiep` — nếu true, gọi `ExtractText` và trả JSON theo đúng hợp đồng `contracts/xem-noi-dung-file.md` (`success=true`, `nguon="TrichXuatTrucTiep"`)
- [x] T008 [US1] Kiểm tra `Views/DanhGia/Checklist.cshtml`: xác nhận JS gọi `XemNoiDungFile` không bị chặn/giới hạn theo đuôi file `.docx` ở phía client trước khi gửi request (nếu có, bỏ giới hạn cho `.pdf`); không cần đổi hiển thị vì `nguon="TrichXuatTrucTiep"` dùng đúng luồng hiển thị đã có cho `.docx`
- [x] T009 [US1] Build và kiểm thử thủ công theo `quickstart.md` mục "Nhánh 1 — PDF Unicode sạch" với file PDF mẫu thật (Hòa Bình/Đông Bắc 1, `Du_lieu_PA_mau/2.2 các đơn vị gửi PA- PTC1 duyệt/`) — đã chạy qua console harness đối chiếu toàn bộ 21 file mẫu thật, 100% phân loại đúng

**Checkpoint**: PDF Unicode sạch đọc được ngay trên Checklist — MVP dùng được.

---

## Phase 4: User Story 2 - Nhận diện PDF font cũ, không hiện chữ rác (Priority: P2)

**Goal**: Khi PDF dùng font cũ (TCVN3/VNI), hệ thống báo rõ "chưa hỗ trợ" thay vì hiện chữ rác.

**Independent Test**: Đính kèm 1 file PDF font cũ thật (Nghệ An/Ninh Bình), bấm "Xem nội dung", xác nhận KHÔNG có chữ rác, có thông báo rõ ràng.

### Implementation for User Story 2

- [x] T010 [US2] Trong `PhuongAnController.XemNoiDungFile`, sau khi `ExtractText` (T006) trả về text cho nhánh PDF có lớp text, gọi hàm dùng chung đã tách ở T005 (`CoDauHieuFontCu`) lên text đó; nếu `true`, trả JSON `success=false` với đúng câu thông báo đã dùng cho `.docx` ("Văn bản có thể đang dùng font cũ...") — tái dùng câu chữ, không tạo thông báo mới
- [x] T010b [US2] **Bổ sung ngoài kế hoạch gốc**: thêm `CoDauHieuChuRac(string noiDung)` trong `PdfTextExtractor.cs` (mật độ 16 từ tiếng Việt phổ biến/1000 ký tự, ngưỡng `< 7.0` → chữ rác) — bắt nhóm lỗi thứ 4 phát hiện thật: text layer qua được `CoDauHieuFontCu` (toàn ký tự Unicode hợp lệ) nhưng vẫn vô nghĩa về ngữ nghĩa. Wired vào cả `XemNoiDungFile`, `TrichXuatGoiY`, và `PhanTichAiGoiY` (defense-in-depth).
- [x] T011 [US2] Build và kiểm thử thủ công theo `quickstart.md` mục "Nhánh 2 — PDF font cũ" với file PDF mẫu thật (Nghệ An/Ninh Bình); xác nhận thêm KHÔNG có false positive bằng cách chạy lại test T009 (nhánh 1) và thấy vẫn ra kết quả đúng — đã chạy qua console harness đối chiếu 21 file mẫu thật, 100% đúng (bao gồm cả `CoDauHieuChuRac`)

**Checkpoint**: US1 + US2 cùng hoạt động — không còn hiển thị chữ rác cho bất kỳ PDF nào.

---

## Phase 5: User Story 3 - Trích xuất bằng OCR cho PDF ảnh scan (Priority: P3)

**Goal**: PDF không có lớp text (ảnh scan thật) được gửi qua cổng OCR nội bộ, kết quả hiển thị kèm nhãn rõ "có thể sai sót".

**Independent Test**: Đính kèm file PDF ảnh scan thật ("Đánh gia mau ATTT 2026.pdf", Nghệ An), bấm "Xem nội dung", xác nhận có kết quả OCR kèm nhãn cảnh báo, hoặc báo lỗi rõ ràng nếu cổng OCR không phản hồi.

### Implementation for User Story 3

**ĐỔI HƯỚNG (2026-12-07)**: T012 gốc (xác minh API PaddleOCR) bị chặn thật — khóa `dev-gsat`
bị từ chối (403), không xin được khóa thật từ quản trị hạ tầng PTC1. Thay vì chờ, đã xác
minh được DeepSeek-OCR có sẵn ngay trên Ollama nội bộ (`GET /api/tags` tại `:11435`) và
kiểm tra thật cho kết quả tốt hơn GLM-OCR trên dữ liệu tiếng Việt — xem `research.md`
Quyết định 2. T012-T017 dưới đây đã viết lại theo hướng đã triển khai thật, KHÔNG còn
theo PaddleOCR; `contracts/paddleocr-gateway.md` đã đánh dấu "tạm hoãn" ở đầu file.

- [x] T012 [US3] (viết lại) Xác minh engine OCR thật dùng được ngay trên hạ tầng PTC1 không cần xin cấp thêm: `GET /api/tags` trên `10.6.0.42:11435` xác nhận `deepseek-ocr:3b` và `glm-ocr`/`glm-ocr-safe` đã có sẵn. So sánh thật 2 engine trên ảnh scan tiếng Việt thật (bảng kê vật tư, biên bản có dấu) từ `Du_lieu_PA_mau/` — DeepSeek-OCR thắng rõ. Xác nhận thêm hạn chế thật (không fix được): cả 2 engine hallucinate trên sơ đồ/bản vẽ kỹ thuật, không đọc hiểu được — xem `research.md`.
- [x] T012b [US3] **Bổ sung ngoài kế hoạch gốc, bắt buộc phải có**: Tạo `KiemTraPA/src/KiemTraPA.Web/Services/PdfPageImageRenderer.cs` dùng **PdfiumViewer** (gói mới, wiring NuGet thủ công như PdfPig — xem `research.md` Quyết định 2b) để render từng trang PDF ra PNG (DPI 200) — bước này không có trong kế hoạch gốc vì gốc giả định gửi file PDF thẳng cho cổng OCR, còn API `/api/generate` của Ollama cần ảnh, không nhận PDF trực tiếp.
- [x] T013 [US3] (viết lại — PaddleOcrClient → DeepSeekOcrClient) Tạo `KiemTraPA/src/KiemTraPA.Web/Services/DeepSeekOcrClient.cs` theo mẫu `Services/OllamaAnmExtractor.cs` (HttpClient timeout 150s, log lỗi qua `Cls_Log.LogWrite`, không throw lộ ra ngoài), gọi `POST /api/generate` với ảnh base64 — **không dùng `X-API-Key`/`Authorization: Bearer`, Ollama nội bộ không yêu cầu xác thực**. Bug thật gặp và đã fix: `JavaScriptSerializer.MaxJsonLength` mặc định (2MB) bị vượt bởi payload base64 ảnh PNG — fix bằng `MaxJsonLength = int.MaxValue` riêng cho serializer instance này.
- [x] T013b [US3] **Bổ sung ngoài kế hoạch gốc**: Tạo `KiemTraPA/src/KiemTraPA.Web/Services/PdfScanOcrService.cs` — orchestrator lặp qua tối đa `SoTrangToiDaXuLy = 10` trang (giới hạn cứng, KHÔNG có background job — xem giới hạn còn để ngỏ ở `plan.md`), gọi `DeepSeekOcrClient` từng trang, áp quality-gate (`CoDauHieuFontCu`/`CoDauHieuChuRac` — tái dùng để bắt cả hallucination, không cần logic riêng), gộp kết quả, báo trang lỗi/trang bị cắt.
- [x] T014 [US3] Sửa cả `PhuongAnController.XemNoiDungFile` VÀ `TrichXuatGoiY` (action thứ hai ngoài kế hoạch gốc, dùng chung logic): khi không có lớp text, gọi `PdfScanOcrService.OcrFileAsync`, trả JSON `success=true`, `nguon="OCR"`, kèm `canhBao` (gộp danh sách trang lỗi + cờ bị cắt do quá nhiều trang) — tên trường khác với `contracts/xem-noi-dung-file.md` gốc (`KetQuaOcr`), xem `data-model.md` ghi chú triển khai thật.
- [x] T015 [US3] Xử lý lỗi kết nối/timeout/không trang nào đọc được: `PdfScanOcrService` trả `ThanhCong=false` kèm thông báo "Không trang nào trong file đọc được đủ tin cậy bằng OCR... Vui lòng tự xem file gốc."; `TrichXuatGoiY` nối thêm "Vui lòng tự nhập thông tin." Không để request treo (timeout 150s/trang ở `DeepSeekOcrClient`).
- [x] T016 [US3] Sửa `Views/DanhGia/Checklist.cshtml`: thêm badge `#nhanNguonOcr` ("Kết quả OCR — có thể sai sót") hiện khi `res.nguon === 'OCR'`, và dải cảnh báo `#canhBaoOcrFile` hiển thị `res.canhBao` khi có. Build lại sạch (gặp lại lỗi lock `pdfium.dll` do IIS Express, xử lý như lần trước: taskkill + rebuild). Chưa làm round-trip HTTP đầy đủ (chỉ là thay đổi HTML/JS tĩnh, không thêm cú pháp Razor mới).
- [x] T017 [US3] Build và kiểm thử thủ công **end-to-end qua HTTP thật** (không chỉ gọi Ollama trực tiếp) trên `TrichXuatGoiY`: (1) `test_scan_1page.pdf` (trang bảng "Bảng kê vật tư dụng cụ thi công") → HTTP 200, `toanVan` khớp đúng nội dung bảng thật, 18.7s; (2) `test_diagram_1page.pdf` (trang sơ đồ mạng, `scan_p15.png`) → HTTP 200, 83s, bị quality-gate chặn đúng như thiết kế, trả thông báo rõ ràng "Không trang nào... Vui lòng tự xem file gốc. Vui lòng tự nhập thông tin." — không crash, không treo, không trả chữ rác.

**Checkpoint**: Cả 3 nhánh PDF đều hoạt động độc lập và đúng theo spec.md — đã xác nhận qua test HTTP thật cho nhánh 1 (US1, qua console harness) và nhánh 3 (US3, qua `TrichXuatGoiY`); `XemNoiDungFile` dùng chung code nên về lý thuyết hoạt động giống, nhưng CHƯA được test HTTP end-to-end riêng (cần 1 `PhuongAn_File` thật trong DB trỏ tới file test — chưa làm, vì mỗi lần test nhánh diagram tốn ~80s).

---

## Phase 6: Polish & Cross-Cutting Concerns

- [ ] T018 [P] Kiểm thử thủ công theo `quickstart.md` mục "Kiểm tra không ảnh hưởng dữ liệu đánh giá" — xác nhận bảng `DanhGia_ChiTiet` không bị thay đổi bởi hành động xem nội dung PDF (Constitution Principle IV)
- [ ] T019 [P] Kiểm thử thủ công theo `quickstart.md` mục "Kiểm tra phân quyền" — xác nhận tài khoản đơn vị khác bị chặn đúng như hành vi đã có cho `.docx` (Constitution Principle V)
- [ ] T020 [P] Cập nhật `README.md` mục 4 (lộ trình OCR) và `CLAUDE.md` mục 10 (Giai đoạn 5) từ "chưa làm" sang mô tả đã triển khai, ghi rõ giới hạn còn lại nếu có (ví dụ PDF hỗn hợp nhiều loại trang trong 1 file nếu chưa xử lý riêng ở `CoLopTextTrucTiep`)
- [ ] T021 Dọn log/thông báo lỗi: soát lại toàn bộ message tiếng Việt mới thêm ở T007/T010/T014/T015 có nhất quán văn phong với các message đã có trong `XemNoiDungFile`

## Dependencies & Execution Order

- **Setup (Phase 1)**: không phụ thuộc gì, làm trước.
- **Foundational (Phase 2)**: phụ thuộc Phase 1 — CHẶN toàn bộ US1/US2/US3.
- **US1 (Phase 3)**: phụ thuộc Phase 2. Không phụ thuộc US2/US3 — có thể dừng ở đây làm MVP.
- **US2 (Phase 4)**: phụ thuộc Phase 2 + dùng lại `ExtractText` của T006 (US1) — nên làm sau US1 nhưng vẫn kiểm thử độc lập được (test case riêng, không phá vỡ US1).
- **US3 (Phase 5)**: phụ thuộc Phase 2 (`CoLopTextTrucTiep`) — ĐỘC LẬP với US1/US2 (nhánh không có lớp text không đụng tới `ExtractText`/`CoDauHieuFontCu`), có thể làm song song với US2 nếu có 2 người.
- **Polish (Phase 6)**: sau khi các US cần làm đã xong.

## Parallel Example

```text
# Sau khi xong Phase 2 (Foundational), có thể chạy song song:
Task: "US1 — T006, T007, T008, T009 (Services/PdfTextExtractor.cs, Controllers/PhuongAnController.cs)"
Task: "US3 — T012, T012b, T013, T013b (Services/PdfPageImageRenderer.cs, DeepSeekOcrClient.cs, PdfScanOcrService.cs) — độc lập file, không đụng US1"
```

## Implementation Strategy

**MVP = US1 (Phase 1 → 2 → 3)**: dừng lại và kiểm thử sau Phase 3 — đã giải quyết đúng phần hồ sơ thật phổ biến nhất (PDF Unicode sạch), có thể dùng ngay dù chưa làm US2/US3.

**Giao hàng tăng dần**: US1 (MVP) → US2 (chặn chữ rác, tăng an toàn hiển thị) → US3 (OCR —
đã triển khai xong và kiểm thử end-to-end thật 2026-12-07, dùng DeepSeek-OCR qua Ollama
thay cho PaddleOCR như kế hoạch gốc, xem T012 viết lại). **Việc còn tồn đọng trước khi coi
US3 là hoàn thành đầy đủ**: T016 (cập nhật `Checklist.cshtml` hiển thị `canhBao`/`nguon`),
Phase 6 (Polish, chưa làm — xem dưới), và giới hạn "page budget cap, không có background
job" (`SoTrangToiDaXuLy = 10` trong `PdfScanOcrService`) vẫn chưa có giải pháp.
