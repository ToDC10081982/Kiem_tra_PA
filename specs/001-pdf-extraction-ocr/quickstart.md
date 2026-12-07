# Quickstart: Kiểm tra tính năng trích xuất văn bản PDF trên Checklist

## Chuẩn bị

1. Build và chạy KiemTraPA.Web (IIS Express — xem README.md mục 3 "Cách chạy thử nhanh").
2. Đăng nhập bằng tài khoản có quyền đánh giá (`NguoiDanhGia`).
3. Có sẵn 3 file PDF mẫu đại diện 3 nhánh, lấy trực tiếp từ `Du_lieu_PA_mau/2.2 các đơn vị gửi PA- PTC1 duyệt/` (đã được khảo sát ở CLAUDE.md mục 13.3):
   - Nhánh 1 (Unicode sạch): ví dụ file PDF của Hòa Bình hoặc Đông Bắc 1.
   - Nhánh 2 (font cũ TCVN3/VNI): ví dụ file PDF của Nghệ An hoặc Ninh Bình.
   - Nhánh 3 (ảnh scan thật): file "Đánh gia mau ATTT 2026.pdf" (Nghệ An) — đã xác nhận 0 ký tự trích được bằng cách đọc thường.
4. Đảm bảo máy chạy ứng dụng có thể truy cập `10.6.0.42:8119` trong mạng nội bộ PTC1 (test bằng `curl -H "X-API-Key: <key>" http://10.6.0.42:8119/status` trước).

## Kịch bản kiểm thử

### Nhánh 1 — PDF Unicode sạch

1. Đính kèm file PDF Hòa Bình/Đông Bắc 1 vào 1 hồ sơ phương án (màn Form).
2. Chuyển hồ sơ sang trạng thái có thể vào Checklist (`ChoDanhGia`).
3. Mở Checklist, bấm "Xem nội dung" cho file PDF này.
4. **Kỳ vọng**: nội dung hiện ra đúng, không có nhãn cảnh báo OCR, không có chữ rác.

### Nhánh 2 — PDF font cũ

1. Đính kèm file PDF Nghệ An/Ninh Bình (loại font cũ).
2. Mở Checklist, bấm "Xem nội dung".
3. **Kỳ vọng**: KHÔNG hiện chữ rác. Hiện đúng thông báo "văn bản dùng font cũ... chưa hỗ trợ hiển thị tự động".

### Nhánh 3 — PDF ảnh scan (gọi OCR)

1. Đính kèm file "Đánh gia mau ATTT 2026.pdf".
2. Mở Checklist, bấm "Xem nội dung".
3. **Kỳ vọng (khi cổng OCR hoạt động)**: hiện nội dung OCR kèm nhãn rõ "kết quả OCR — có thể có sai sót".
4. **Kỳ vọng (khi tắt/chặn tạm mạng tới `10.6.0.42:8119` để giả lập lỗi)**: hiện thông báo lỗi kết nối rõ ràng, KHÔNG hiện nội dung trống hay treo trang vô thời hạn — đo thời gian tới khi hiện thông báo lỗi phải dưới ngưỡng timeout đã cấu hình (xem FR-010 trong spec.md).

### Kiểm tra không ảnh hưởng dữ liệu đánh giá (Constitution Principle IV)

1. Thực hiện cả 3 kịch bản trên.
2. Kiểm tra bảng `DanhGia_ChiTiet` của hồ sơ đó trước/sau khi bấm "Xem nội dung" nhiều lần.
3. **Kỳ vọng**: không có dòng nào bị thêm/sửa do hành động xem nội dung — tính năng này chỉ đọc, không viết.

### Kiểm tra phân quyền (Constitution Principle V)

1. Đăng nhập bằng tài khoản thuộc đơn vị khác với đơn vị sở hữu hồ sơ.
2. Thử gọi `XemNoiDungFile?id=<fileId của hồ sơ đơn vị khác>`.
3. **Kỳ vọng**: bị chặn với thông báo "Không có quyền xem file của hồ sơ đơn vị khác." — giống hành vi đã có cho `.docx`.

## Tham chiếu

- Hợp đồng response JSON: [contracts/xem-noi-dung-file.md](./contracts/xem-noi-dung-file.md)
- Giả định/việc cần xác minh về cổng OCR: [contracts/paddleocr-gateway.md](./contracts/paddleocr-gateway.md)
- Mô hình dữ liệu tạm thời: [data-model.md](./data-model.md)
