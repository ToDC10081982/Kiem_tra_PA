# Contract: GET /PhuongAn/XemNoiDungFile (mở rộng cho PDF)

> **Cập nhật theo code thật (2026-12-07)**: giá trị `nguon` cho nhánh OCR trong code thật
> là `"OCR"`, không phải `"KetQuaOcr"` như bảng ánh xạ ban đầu dưới đây. Response thật còn
> có thêm trường `canhBao` (gộp cảnh báo trang không đọc được + cờ bị cắt do file quá
> nhiều trang — xem `PdfScanOcrService.KetQuaOcrFile`), không nằm trong bản phác thảo gốc.
> Bảng dưới đây giữ nguyên để biết Ý ĐỊNH thiết kế ban đầu; coi `nguon="OCR"` và trường
> `canhBao` là đúng thực tế khi làm `Checklist.cshtml` (T016, còn tồn đọng).

Action đã có (`PhuongAnController.XemNoiDungFile`), KHÔNG đổi route/tham số — chỉ mở
rộng hành vi khi `file.TenFile` có đuôi `.pdf`. Hợp đồng dữ liệu (response JSON) mở rộng
thêm trường, giữ tương thích ngược với code JS hiện có trên `Checklist.cshtml` (code cũ
đọc `success`, `message`, `noiDung` — các trường này vẫn giữ nguyên tên và ý nghĩa).

## Request

`GET /PhuongAn/XemNoiDungFile?id={fileId}` — không đổi.

## Response (JSON) — mở rộng

```jsonc
{
  "success": true,            // false nếu Loi hoặc FontCuChuaHoTro
  "tenFile": "PATC_TBA_X.pdf",
  "noiDung": "...",           // chỉ có khi success=true
  "nguon": "TrichXuatTrucTiep" // MỚI: "TrichXuatTrucTiep" | "KetQuaOcr" — mặt .docx hiện tại trả "TrichXuatTrucTiep" mặc định để JS cũ không cần đổi gì nếu chưa muốn phân biệt
  "message": "..."            // chỉ có khi success=false, hoặc kèm cảnh báo khi nguon="KetQuaOcr"
}
```

**Các trạng thái cụ thể (ánh xạ từ `KetQuaXemNoiDungPdf.TrangThai` ở data-model.md):**

| `TrangThai` nội bộ | `success` | `nguon` | `message` ví dụ |
|---|---|---|---|
| `TrichXuatTrucTiep` | `true` | `"TrichXuatTrucTiep"` | (không có, hoặc rỗng) |
| `KetQuaOcr` | `true` | `"KetQuaOcr"` | "Kết quả nhận dạng tự động (OCR) — có thể có sai sót, đối chiếu bản gốc khi cần." |
| `FontCuChuaHoTro` | `false` | — | "Văn bản có thể đang dùng font cũ (TCVN3/VNI...), chưa hỗ trợ hiển thị tự động nội dung này. Vui lòng mở file đính kèm để đọc." (giữ nguyên câu đã có cho `.docx`, dùng chung) |
| `Loi` (OCR timeout/không kết nối) | `false` | — | "Không kết nối được dịch vụ nhận dạng văn bản (OCR) nội bộ. Vui lòng mở file đính kèm để đọc." |
| `Loi` (file mã hóa/không mở được) | `false` | — | "Không mở được file PDF (có thể đã đặt mật khẩu). Vui lòng mở file đính kèm để đọc." |

Giao diện (`Checklist.cshtml`) PHẢI hiển thị khác màu/nhãn khi `nguon = "KetQuaOcr"` so
với `"TrichXuatTrucTiep"`, đúng spec.md Acceptance Scenario của User Story 3.
