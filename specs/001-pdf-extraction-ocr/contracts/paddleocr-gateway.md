# Contract: Gọi cổng OCR nội bộ PaddleOCR (10.6.0.42:8119)

> **TẠM HOÃN (deferred), 2026-12-07 — không dùng cho v1.** Khóa ví dụ `dev-gsat` dưới đây
> bị cổng từ chối thật (`403 forbidden` trên `/status`, `/docs`, `/openapi.json`; chỉ
> `/health` phản hồi được mà không cần khóa) — không xin được khóa thật/tài liệu endpoint
> nhận file từ quản trị hạ tầng PTC1 để xác minh schema, nên không thể implement theo
> đúng nguyên tắc "không suy đoán". v1 dùng **DeepSeek-OCR qua Ollama (`10.6.0.42:11435`)**
> thay thế — xem `Services\DeepSeekOcrClient.cs` và `research.md` Quyết định 2. File này
> giữ lại để tham khảo/xác minh lại sau nếu PaddleOCR được dùng làm engine OCR thứ 2 cho
> hybrid OCR trong tương lai; không xóa.

**CHƯA XÁC MINH TRỰC TIẾP** — thông tin dưới đây lấy từ skill nội bộ `phat-trien-ptc1`
mục 4.3 (chỉ xác nhận: địa chỉ `10.6.0.42:8119`, xác thực header `X-API-Key`, có endpoint
`/status`). **Chưa đọc được tài liệu API đầy đủ của cổng OCR này** (endpoint nhận file,
tên tham số, format response) — đây là việc PHẢI làm ở bước `/speckit-tasks` /
`/speckit-implement`, không suy đoán thêm ở bước lập kế hoạch này.

## Đã xác nhận được (từ skill phat-trien-ptc1)

```bash
curl -s -H "X-API-Key: dev-gsat" http://10.6.0.42:8119/status
```

- Header xác thực: `X-API-Key: <key>` — **KHÔNG** dùng `Authorization: Bearer <key>`
  (lỗi 403 đã từng xảy ra thật trong tổ chức khi dùng sai header này).
- Key thật dùng cho môi trường production PHẢI lấy từ người quản trị hạ tầng PTC1, không
  dùng giá trị `dev-gsat` ở ví dụ trên cho production.

## Giả định cần xác minh trước khi implement (KHÔNG implement nếu chưa xác minh)

- Endpoint nhận file để OCR (ví dụ có thể là `POST /ocr` hay tương tự) — tên đường dẫn,
  tham số (upload file nhị phân hay base64, định dạng ảnh/PDF được chấp nhận trực tiếp
  hay phải tự chuyển PDF trang → ảnh trước khi gửi).
- Format response (text thuần, JSON có tọa độ bounding box, hay JSON chỉ có text).
- Giới hạn kích thước file/timeout khuyến nghị phía server OCR.
- Có hỗ trợ nhận trực tiếp PDF nhiều trang hay chỉ nhận ảnh từng trang (nếu chỉ nhận ảnh,
  cần thêm bước chuyển trang PDF → ảnh phía ứng dụng trước khi gọi, ảnh hưởng Primary
  Dependencies ở `plan.md` — có thể cần thêm thư viện render PDF→ảnh ngoài PdfPig).

## Hành động bắt buộc ở bước tasks/implement

1. Liên hệ người quản trị hạ tầng PTC1 (đầu mối giống skill đã nêu cho GPU server) để lấy
   tài liệu API thật hoặc ví dụ `curl` thành công của endpoint OCR nhận file.
2. Thử gọi thật với 1 file ảnh scan mẫu (ví dụ từ `Du_lieu_PA_mau/`) TRƯỚC khi viết
   `PaddleOcrClient.cs` theo giả định — không viết code gọi API theo suy đoán schema rồi
   mới kiểm thử sau.
3. Nếu cổng chỉ nhận ảnh (không nhận PDF trực tiếp), cập nhật lại Primary Dependencies ở
   `plan.md` để thêm thư viện render PDF→ảnh, và cập nhật research.md Quyết định tương ứng.
