# Data Model: Trích xuất văn bản PDF trên màn hình Checklist

Không có bảng CSDL mới (xem Technical Context trong `plan.md` — Storage: N/A). Tính năng
này chỉ thêm 1 **value object tạm thời** (trong bộ nhớ, không lưu DB), dùng để trả kết
quả JSON từ action `XemNoiDungFile` về `Checklist.cshtml`.

> **Lưu ý triển khai thật (2026-12-07)**: code thật ở `PhuongAnController` không dựng
> đúng enum `TrangThai` 4 giá trị dưới đây thành 1 kiểu riêng — trả JSON phẳng hơn
> (`success`, `nguon` = `"OCR"` hoặc trực tiếp, `noiDung`/`toanVan`, `canhBao` cho cảnh
> báo trang lỗi/bị cắt khi OCR, `message` khi lỗi). Bảng dưới đây vẫn đúng về Ý NGHĨA/
> validation rule cần giữ, chỉ khác tên trường cụ thể so với thiết kế ban đầu —
> `contracts/xem-noi-dung-file.md` cần đối chiếu lại tên trường thật trước khi coi là
> hợp đồng chính thức.

## KetQuaXemNoiDungPdf (value object, không persist)

| Trường | Kiểu | Ý nghĩa |
|---|---|---|
| `TrangThai` | enum: `TrichXuatTrucTiep` \| `FontCuChuaHoTro` \| `KetQuaOcr` \| `Loi` | Phân biệt rõ nguồn gốc nội dung cho người dùng (spec.md FR-002, FR-003, FR-004) — KHÔNG gộp chung 1 cờ `success` như code `.docx` hiện tại, vì cần phân biệt "trích trực tiếp" với "OCR" ngay cả khi cả hai đều "thành công". |
| `NoiDung` | string, nullable | Toàn văn trích được. `null`/rỗng khi `TrangThai` là `FontCuChuaHoTro` hoặc `Loi`. |
| `ThongBao` | string | Thông báo hiển thị cho người dùng (lý do lỗi, hoặc nhãn cảnh báo kèm theo khi là `KetQuaOcr`). |

Validation rules (từ spec.md Functional Requirements):
- `TrangThai = KetQuaOcr` luôn phải kèm `ThongBao` chứa cảnh báo "có thể có sai sót" — không được để trống (FR-004).
- `TrangThai = FontCuChuaHoTro` → `NoiDung` PHẢI là `null`/rỗng (FR-003, không hiển thị chữ rác).
- `TrangThai = Loi` → `NoiDung` PHẢI là `null`/rỗng, `ThongBao` PHẢI mô tả cụ thể loại lỗi (hết thời gian chờ / không kết nối được / file mã hóa / v.v., FR-006, FR-007).

## Quan hệ với dữ liệu đã có

- Đọc từ `PhuongAn_File` hiện có (không đổi schema) — dùng `DuongDan` để lấy file vật lý,
  `DonViId` để kiểm tra quyền qua `ClaimsHelper.CoQuyenDonVi` (đã có, không viết lại).
- Không ghi lại vào `DanhGia_ChiTiet` hay bất kỳ bảng đánh giá nào — đúng constitution
  Principle IV (AI/trích xuất chỉ hiển thị, không tự động ảnh hưởng dữ liệu đánh giá).
