# Implementation Plan: Trích xuất văn bản PDF trên màn hình Checklist

**Branch**: `001-pdf-extraction-ocr` | **Date**: 2026-12-06 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-pdf-extraction-ocr/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Mở rộng nút "Xem nội dung" đã có trên Checklist (hiện chỉ hỗ trợ `.docx` qua
`Services\DocxTextExtractor.cs`, gọi từ `PhuongAnController.XemNoiDungFile`) để hỗ trợ
thêm file PDF, theo 4 nhánh thật (3 nhánh gốc + 1 nhánh lỗi phát hiện thêm trong quá
trình làm — xem `research.md` và mục 13.3 CLAUDE.md): (1) PDF có lớp text Unicode sạch →
trích trực tiếp bằng thư viện đọc PDF cục bộ; (2) PDF có lớp text nhưng font cũ
(TCVN3/VNI) hoặc chữ rác khác (`CoDauHieuFontCu`/`CoDauHieuChuRac`) → báo "chưa hỗ trợ/
không đọc được" thay vì hiện chữ rác; (3) PDF không có lớp text (ảnh scan thật) → render
từng trang ra ảnh PNG bằng `PdfiumViewer`, gửi ảnh cho **DeepSeek-OCR** qua Ollama nội bộ
PTC1 (`10.6.0.42:11435`, model `deepseek-ocr:3b`, không cần header xác thực) — **đã đổi
so với thiết kế ban đầu (PaddleOCR `10.6.0.42:8119`), xem `research.md` Quyết định 2 để
biết lý do đổi**; kết quả OCR mỗi trang vẫn chạy lại qua cổng chất lượng
`CoDauHieuFontCu`/`CoDauHieuChuRac` để bắt các trang model đọc sai/hallucinate (ví dụ sơ
đồ/bản vẽ kỹ thuật — xem giới hạn đã xác nhận ở `research.md`). Không thêm bảng CSDL mới
(xem Phase 1 — không có entity mới cần lưu lâu dài).

**Trạng thái triển khai (2026-12-07): đã code xong và kiểm thử end-to-end thành công**
cho cả `XemNoiDungFile` và `TrichXuatGoiY` (action trích xuất gợi ý AI khi tạo hồ sơ, dùng
chung `PdfTextExtractor`/`PdfScanOcrService`) — xem Phase 2 (`tasks.md`) cần cập nhật lại
theo đúng các task đã hoàn thành thật, không còn đúng 100% với task list gốc (vốn viết
theo thiết kế PaddleOCR).

## Technical Context

**Language/Version**: C# 7.3 trên .NET Framework 4.6 (ASP.NET MVC 5) — khớp toàn bộ dự
án hiện có, không đổi.

**Primary Dependencies**: **PdfPig** (`UglyToad.PdfPig`, NuGet, Apache/MIT-tương đương,
miễn phí) để đọc lớp text theo trang và biết trang có lớp text hay không (phân biệt
nhánh 1/2 với nhánh 3) — quyết định và phương án thay thế đã cân nhắc: xem
[research.md](./research.md) Quyết định 1. **PdfiumViewer** (`PdfiumViewer` 2.13.0 +
`PdfiumViewer.Native.x86_64.v8-xfa` 2018.4.8.256, Apache 2.0, wiring NuGet thủ công như
PdfPig) để render trang PDF ra ảnh PNG cho nhánh 3 (OCR) — PdfPig không làm được việc này,
xem Quyết định 2b. Không còn phụ thuộc `PaddleOcrClient`/cổng PaddleOCR cho v1 (xem
Quyết định 2 — tạm hoãn, không loại hẳn).

**Storage**: Không cần bảng mới. File vật lý đã lưu theo `PhuongAn_File.DuongDan` hiện
có; kết quả trích xuất là dữ liệu hiển thị tạm thời (xem Assumptions trong spec.md) —
N/A cho lưu trữ lâu dài trong phạm vi plan này.

**Testing**: Theo quy ước hiện có của dự án (không có bộ test tự động cho web app này —
xem README.md mục 4.1 "chưa qua kiểm thử nghiệp vụ đầy đủ"); validation = test tay theo
`quickstart.md` (Phase 1) với file mẫu thật đã khảo sát trong `Du_lieu_PA_mau/`.

**Target Platform**: IIS/IIS Express trên Windows Server/Windows 11, trong mạng nội bộ
PTC1 có thể gọi tới `10.6.0.42:11435` (Ollama — dùng cho cả `OllamaAnmExtractor` sẵn có
VÀ `DeepSeekOcrClient` mới của tính năng này; KHÔNG dùng cổng `:11434`, instance đó dành
riêng cho DOffice/Hermes). Cổng PaddleOCR `10.6.0.42:8119` không còn là phụ thuộc bắt
buộc cho v1 (xem Quyết định 2).

**Project Type**: Web application (ASP.NET MVC 5, monolith, không tách frontend/backend).

**Performance Goals**: Nhánh 1/2 (đọc lớp text) phải trả kết quả trong vài giây (tương
đương trải nghiệm hiện có của `.docx`). Nhánh 3 (gọi OCR) có thể chậm hơn (ảnh scan nhiều
trang) nhưng PHẢI có timeout rõ ràng (xem FR-010 trong spec.md), không để request treo —
đã đo thật: 1 trang bảng OCR thành công ~18.7s; 1 trang sơ đồ bị model hallucinate rồi bị
cổng chất lượng chặn lại mất tới ~83s (timeout từng trang đặt 150s trong
`DeepSeekOcrClient`, đủ dư nhưng tính theo giây/trang, nhiều trang hallucinate liên tiếp
có thể cộng dồn lâu — xem giới hạn "page budget cap" dưới đây).

**Constraints**: Không gửi nội dung file ra ngoài mạng nội bộ PTC1 dưới bất kỳ hình thức
nào (Constitution Principle I). AI/trích xuất chỉ hiển thị, không tự động tick/điền kết
quả checklist (Constitution Principle IV, spec.md FR-008). Mọi action đọc file phải qua
kiểm tra `ClaimsHelper.CoQuyenDonVi` như `XemNoiDungFile` hiện có (Constitution Principle
V, spec.md FR-009).

**Scale/Scope**: Mở rộng 2 action có sẵn (`XemNoiDungFile` và `TrichXuatGoiY` — action
thứ hai không có trong thiết kế gốc, được gộp vào vì dùng chung đúng logic phân nhánh/
quality-gate, tránh trùng code) + 4 service mới: `PdfTextExtractor` (đọc lớp text +
2 heuristic chất lượng `CoDauHieuFontCu`/`CoDauHieuChuRac`), `PdfPageImageRenderer`
(render trang ra PNG bằng PdfiumViewer), `DeepSeekOcrClient` (gọi Ollama OCR), và
`PdfScanOcrService` (orchestrator: lặp qua tối đa `SoTrangToiDaXuLy = 10` trang, gọi OCR
từng trang, áp quality-gate, gộp kết quả). Không có view/controller mới.

**Giới hạn còn để ngỏ, CHƯA giải quyết (ghi rõ để không bị coi là đã xong)**: `PdfScanOcrService`
giới hạn cứng 10 trang đầu mỗi file (`SoTrangToiDaXuLy`), chạy đồng bộ trong vòng đời
request HTTP (không có background job/queue) — file scan nhiều hơn 10 trang chỉ được xử
lý phần đầu, có cờ `BiCatBotViQuaNhieuTrang` báo cho người dùng biết bị cắt, nhưng chưa có
cách xử lý phần còn lại. Chưa cập nhật `Checklist.cshtml` để hiển thị trường `canhBao`
mới trả về từ `XemNoiDungFile` (cảnh báo trang không đọc được / bị cắt bớt) — JSON
contract đã đổi (`contracts/xem-noi-dung-file.md` cần cập nhật) nhưng phần JS hiển thị
trên View chưa làm.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Đối chiếu `.specify/memory/constitution.md`:

| Nguyên tắc | Đánh giá |
|---|---|
| I. Không đưa dữ liệu lên AI/cloud công khai | PASS — engine OCR thật dùng (`DeepSeek-OCR` qua Ollama `10.6.0.42:11435`, đổi từ PaddleOCR `:8119` dự kiến ban đầu) vẫn nằm trong mạng nội bộ PTC1, không phải dịch vụ cloud công khai — đúng nguyên tắc, chỉ khác cổng/engine cụ thể so với spec.md gốc. |
| II. Không bịa căn cứ pháp lý | N/A — tính năng này không thêm tiêu chí ATTT nào, chỉ là tiện ích đọc file. |
| III. Không tự kết luận Đạt khi thiếu thông tin | N/A — không đụng tới logic kết luận checklist. |
| IV. AI chỉ trích xuất, không suy diễn | PASS — kết quả OCR chỉ hiển thị kèm nhãn "có thể sai sót", không tự tick checklist (spec.md FR-008); không suy diễn nội dung khi không chắc (font cũ → báo rõ, không đoán). |
| V. Phân quyền theo đơn vị | PASS — tái dùng đúng `ClaimsHelper.CoQuyenDonVi` đã có trong `XemNoiDungFile`, không thêm action mới cần kiểm tra lại từ đầu. |
| VI. Kiến trúc thống nhất, hạ tầng dùng lại | PASS — không tạo module mới (không cần đủ 4 file DataAccess/Models/Controller/View), chỉ mở rộng Service hiện có theo đúng pattern `DocxTextExtractor`/`OllamaAnmExtractor`. |
| VII. Script DB chỉ thêm, không sửa lại | N/A — không có thay đổi schema trong tính năng này (xem Storage ở trên). |

**Kết quả**: PASS, không có vi phạm cần ghi vào Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/001-pdf-extraction-ocr/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/
│   ├── xem-noi-dung-file.md      # Hợp đồng response JSON (mở rộng action có sẵn)
│   └── paddleocr-gateway.md      # Giả định/việc cần xác minh về cổng OCR
└── tasks.md             # Phase 2 output (/speckit-tasks — chưa tạo ở bước này)
```

### Source Code (repository root)

Dự án là 1 ứng dụng web ASP.NET MVC 5 duy nhất (không tách frontend/backend, không có
option "mobile"/"library" nào áp dụng). Cấu trúc thật tại
`KiemTraPA\src\KiemTraPA.Web\` — tính năng này CHỈ thêm/sửa các file sau, không tạo
module mới theo mẫu 4 file (vì không phải 1 "module nghiệp vụ" mới, chỉ mở rộng 1 action
đã có):

```text
KiemTraPA/src/KiemTraPA.Web/
├── Services/
│   ├── DocxTextExtractor.cs        # ĐÃ CÓ — không đổi, chỉ đọc để theo đúng pattern
│   ├── PdfTextExtractor.cs         # MỚI — đọc lớp text PDF bằng PdfPig; CoDauHieuFontCu
│   │                                 (font cũ TCVN3/VNI) + CoDauHieuChuRac (chữ rác khác,
│   │                                 ngưỡng mật độ từ phổ biến < 7.0/1000 ký tự) + xác
│   │                                 định trang không có lớp text (→ cần OCR)
│   ├── PdfPageImageRenderer.cs     # MỚI — render trang PDF ra PNG bằng PdfiumViewer
│   ├── DeepSeekOcrClient.cs        # MỚI — gọi DeepSeek-OCR qua Ollama (:11435), thay cho
│   │                                 PaddleOcrClient dự kiến ban đầu (xem research.md)
│   └── PdfScanOcrService.cs        # MỚI — orchestrator: lặp trang (tối đa 10 trang,
│                                     SoTrangToiDaXuLy), gọi DeepSeekOcrClient từng trang,
│                                     áp quality-gate, gộp kết quả, báo trang lỗi/bị cắt
├── Controllers/
│   └── PhuongAnController.cs       # SỬA — mở rộng nhánh trong XemNoiDungFile VÀ
│                                     TrichXuatGoiY cho .pdf (cả 2 action dùng chung logic)
└── Views/DanhGia/
    └── Checklist.cshtml            # CHƯA SỬA — JS hiển thị nhãn "nguon"/"canhBao" mới
                                      từ XemNoiDungFile vẫn còn là việc tồn đọng
```

**Structure Decision**: Không tạo module/controller/view mới — mở rộng 2 action đã có
(`XemNoiDungFile`, `TrichXuatGoiY` — action thứ hai phát sinh ngoài dự kiến ban đầu khi
code thật) và thêm 4 Service mới cạnh `DocxTextExtractor` (nhiều hơn 2 service dự kiến
ban đầu, vì render ảnh PDF và orchestrator nhiều trang là các trách nhiệm tách biệt, giữ
mỗi file 1 trách nhiệm theo đúng pattern Service hiện có của dự án), giữ đúng ranh giới
tối thiểu nêu ở Summary và Constitution Check (Principle VI). `Checklist.cshtml` nêu ở
thiết kế gốc vẫn CHƯA được sửa — là việc tồn đọng, không phải đã hoàn thành.

## Complexity Tracking

> Không có vi phạm Constitution Check cần biện minh — bảng này để trống.
