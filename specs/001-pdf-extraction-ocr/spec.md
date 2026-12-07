# Feature Specification: Trích xuất văn bản PDF trên màn hình Checklist

**Feature Branch**: `001-pdf-extraction-ocr`

**Created**: 2026-12-06

**Status**: Draft

**Input**: User description: "Xây dựng tính năng trích xuất văn bản từ file PDF đính kèm hồ sơ phương án, để người đánh giá đọc được nội dung ngay trên trang Checklist (màn hình DanhGia/Checklist) giống như đã làm cho .docx, không cần mở file riêng. PDF chia 3 nhóm: (1) lớp text Unicode sạch → trích trực tiếp; (2) lớp text font cũ TCVN3/VNI → không hiện chữ rác, phải báo rõ chưa hỗ trợ; (3) ảnh scan thật, không có lớp text → gọi cổng OCR nội bộ PTC1 (PaddleOCR `10.6.0.42:8119`, header `X-API-Key`). Không gửi dữ liệu ra ngoài mạng nội bộ. Không tự động chấm hộ tiêu chí nào. Phải phân biệt rõ cho người dùng: trích xuất trực tiếp vs kết quả OCR (có thể sai, cần đối chiếu bản gốc). Người dùng: NguoiDanhGia trên màn hình Checklist."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Đọc PDF có lớp text sạch ngay trên trang Checklist (Priority: P1)

Người đánh giá mở màn hình Checklist của một hồ sơ có file PDF đính kèm (file PDF gốc, có lớp văn bản Unicode đọc được — ví dụ loại hồ sơ như của Hòa Bình, Đông Bắc 1 trong hồ sơ mẫu thật). Người đánh giá bấm "Xem nội dung" và đọc được toàn văn ngay trên trang, không cần mở file PDF riêng.

**Why this priority**: Đây là nhóm PDF phổ biến nhất trong hồ sơ thật và mang lại giá trị ngay — không cần OCR, không cần xử lý phức tạp, triển khai trước tiên để có MVP dùng được ngay.

**Independent Test**: Tải lên một file PDF có lớp text Unicode sạch, bấm "Xem nội dung" trên Checklist, xác nhận toàn văn hiển thị đúng, khớp với nội dung thật của file.

**Acceptance Scenarios**:

1. **Given** hồ sơ có 1 file PDF đính kèm với lớp text Unicode đọc được, **When** người đánh giá bấm "Xem nội dung" trên file đó, **Then** hệ thống hiển thị đúng toàn văn trích xuất được ngay trên trang Checklist, có ghi rõ đây là nội dung trích xuất trực tiếp từ file (không phải OCR).
2. **Given** hồ sơ có cả file `.docx` và file PDF (loại lớp text sạch) đính kèm, **When** người đánh giá bấm "Xem nội dung" cho từng file, **Then** cả hai đều hiển thị đúng nội dung tương ứng, dùng cùng một kiểu giao diện hiển thị.

---

### User Story 2 - Nhận diện và báo rõ PDF dùng font cũ không hỗ trợ (Priority: P2)

Người đánh giá mở một hồ sơ có file PDF dùng font cũ không-Unicode (TCVN3/VNI — loại như hồ sơ mẫu của Nghệ An, Ninh Bình). Thay vì hiển thị chữ rác gây hiểu lầm, hệ thống nhận diện được trường hợp này và báo rõ ràng rằng file dùng font cũ, chưa hỗ trợ hiển thị tự động, hướng dẫn người đánh giá mở file gốc để đọc.

**Why this priority**: Phát hiện từ hồ sơ mẫu thật cho thấy một tỷ lệ đáng kể PDF thật thuộc nhóm này — nếu không xử lý, người đánh giá sẽ thấy chữ rác và có thể hiểu nhầm là lỗi hệ thống hoặc bỏ qua không đọc nội dung.

**Independent Test**: Tải lên một file PDF dùng font TCVN3/VNI thật, bấm "Xem nội dung", xác nhận hệ thống KHÔNG hiển thị chữ rác mà hiển thị thông báo rõ ràng là chưa hỗ trợ font này.

**Acceptance Scenarios**:

1. **Given** hồ sơ có file PDF mà lớp text dùng font cũ không-Unicode, **When** người đánh giá bấm "Xem nội dung", **Then** hệ thống hiển thị thông báo "văn bản dùng font cũ, chưa hỗ trợ hiển thị tự động — vui lòng mở file gốc" và KHÔNG hiển thị bất kỳ đoạn chữ rác nào.
2. **Given** một file PDF có lớp text Unicode sạch, **When** người đánh giá bấm "Xem nội dung", **Then** hệ thống KHÔNG nhận nhầm là font cũ (không có false positive) và vẫn hiển thị nội dung bình thường (đã có ở User Story 1).

---

### User Story 3 - Trích xuất bằng OCR cho PDF dạng ảnh scan (Priority: P3)

Người đánh giá mở một hồ sơ có file PDF là bản scan thật (không có lớp text nào, ví dụ hồ sơ đã ký đóng dấu rồi scan lại). Hệ thống gọi cổng OCR nội bộ của PTC1 để trích xuất nội dung và hiển thị cho người đánh giá đọc, có ghi rõ đây là kết quả OCR nên có thể có sai sót.

**Why this priority**: Giá trị thấp hơn 2 story trên (số lượng file thuộc nhóm này ít hơn trong hồ sơ mẫu đã khảo sát, và độ phức tạp/rủi ro cao hơn do phải gọi dịch vụ ngoài tiến trình web và xử lý độ chính xác OCR tiếng Việt) — làm sau khi 2 nhóm trên đã ổn định.

**Independent Test**: Tải lên một file PDF dạng ảnh scan thật (không có lớp text), bấm "Xem nội dung", xác nhận hệ thống gọi được cổng OCR nội bộ và hiển thị kết quả kèm nhãn rõ "kết quả OCR — có thể có sai sót, đối chiếu bản gốc khi cần".

**Acceptance Scenarios**:

1. **Given** hồ sơ có file PDF không có lớp text nào (ảnh scan thật), **When** người đánh giá bấm "Xem nội dung", **Then** hệ thống gọi cổng OCR nội bộ, hiển thị văn bản nhận dạng được, có nhãn rõ "kết quả OCR, có thể sai sót — đối chiếu bản gốc khi cần".
2. **Given** cổng OCR nội bộ không phản hồi được (lỗi mạng, timeout, dịch vụ tạm ngưng), **When** người đánh giá bấm "Xem nội dung" cho file ảnh scan, **Then** hệ thống báo lỗi rõ ràng ("không kết nối được dịch vụ OCR nội bộ, vui lòng mở file gốc") — KHÔNG hiển thị nội dung trống hoặc sai lặng lẽ.

---

### Edge Cases

- File PDF có nhiều trang, một số trang là text sạch, một số trang là ảnh scan (PDF hỗn hợp) → hệ thống xử lý theo đa số/toàn bộ thế nào? (xem FR-007 — xử lý ở mức "không chắc" như font cũ, không đoán).
- File PDF bị mã hóa/đặt mật khẩu mở → không trích xuất được, phải báo lỗi rõ, không phải lỗi "font cũ" hay "ảnh scan".
- File PDF quá lớn (nhiều trang, nhiều chục MB) → cổng OCR hoặc việc đọc lớp text có thể chậm hoặc timeout — phải có giới hạn thời gian chờ rõ ràng, báo lỗi khi vượt ngưỡng, không để trang treo.
- Dịch vụ OCR nội bộ đang bận/quá tải (nhiều người đánh giá cùng xem file ảnh scan) → cần xử lý timeout/hàng đợi hợp lý, không chặn luôn toàn bộ trang Checklist của người dùng khác.
- Người dùng không có quyền trên hồ sơ (khác đơn vị) cố xem nội dung file → phải bị chặn giống các action khác trên Checklist (đã có cơ chế `CoQuyenDonVi`).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Hệ thống MUST cho phép người đánh giá xem nội dung văn bản của file PDF đính kèm hồ sơ ngay trên màn hình Checklist, theo cùng cơ chế nút "Xem nội dung" đang có cho file `.docx`.
- **FR-002**: Khi file PDF có lớp văn bản Unicode đọc được, hệ thống MUST hiển thị đúng toàn văn trích xuất được, có ghi rõ là "trích xuất trực tiếp từ file" (phân biệt với kết quả OCR).
- **FR-003**: Hệ thống MUST nhận diện được trường hợp lớp văn bản PDF dùng font cũ không-Unicode (ví dụ TCVN3, VNI) và trong trường hợp này KHÔNG hiển thị nội dung trích xuất được (chữ rác), thay vào đó hiển thị thông báo rõ ràng rằng file dùng font cũ, chưa hỗ trợ hiển thị tự động.
- **FR-004**: Khi file PDF không có lớp văn bản nào (ảnh scan), hệ thống MUST gọi dịch vụ OCR nội bộ của PTC1 (trong mạng nội bộ) để trích xuất nội dung, và hiển thị kết quả kèm nhãn rõ ràng là "kết quả OCR, có thể có sai sót".
- **FR-005**: Hệ thống MUST KHÔNG đưa nội dung file phương án ra ngoài mạng nội bộ PTC1 dưới bất kỳ hình thức nào khi thực hiện trích xuất/OCR.
- **FR-006**: Khi việc trích xuất hoặc gọi dịch vụ OCR thất bại (lỗi kết nối, hết thời gian chờ, dịch vụ trả lỗi), hệ thống MUST hiển thị thông báo lỗi rõ ràng cho người dùng, và KHÔNG được hiển thị nội dung trống hoặc nội dung sai mà không báo.
- **FR-007**: Đối với các trường hợp không chắc chắn khác (PDF hỗn hợp nhiều loại trang, PDF bị mã hóa không mở được, v.v.), hệ thống MUST ưu tiên báo rõ tình trạng "chưa xác định được / chưa hỗ trợ" hơn là đoán và hiển thị nội dung có thể sai.
- **FR-008**: Tính năng này MUST chỉ hiển thị nội dung để người đánh giá đọc — KHÔNG được tự động điền, tự động tick, hoặc tự động suy ra kết quả cho bất kỳ tiêu chí nào trong checklist dựa trên nội dung trích xuất được.
- **FR-009**: Hệ thống MUST kiểm tra quyền truy cập hồ sơ theo đơn vị (`DonViId` của người dùng đăng nhập) trước khi cho phép xem nội dung file, nhất quán với các action khác đang có trên Checklist/PhuongAn.
- **FR-010**: Hệ thống SHOULD giới hạn thời gian chờ khi gọi dịch vụ OCR và khi đọc file PDF lớn, trả về thông báo lỗi "quá thời gian chờ" rõ ràng khi vượt ngưỡng, không để yêu cầu treo vô thời hạn.

### Key Entities

- **File đính kèm hồ sơ (PhuongAn_File)**: file PDF/docx đã có trong hệ thống, gắn với 1 `PhuongAnId`; tính năng này đọc nội dung của file đã có, không thêm trường dữ liệu mới vào entity này trừ khi cần lưu kết quả OCR (xem Assumptions).
- **Kết quả trích xuất**: không phải entity lưu trữ lâu dài trong phạm vi đặc tả này (xem Assumptions) — là dữ liệu hiển thị tạm thời trên trang, kèm nhãn nguồn (trích xuất trực tiếp / OCR / không hỗ trợ) để người dùng phân biệt.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Với file PDF có lớp text Unicode sạch, người đánh giá đọc được toàn văn ngay trên trang Checklist mà không cần mở file riêng, trong vòng vài giây sau khi bấm "Xem nội dung".
- **SC-002**: Không có trường hợp nào người đánh giá nhìn thấy chữ rác (ký tự không đọc được) hiển thị như nội dung hợp lệ trên trang — mọi trường hợp không trích xuất sạch được đều có thông báo rõ ràng thay thế.
- **SC-003**: Với file PDF dạng ảnh scan thật, người đánh giá nhận được kết quả OCR có gắn nhãn rõ "có thể sai sót" trong thời gian hợp lý (không bị treo trang vô thời hạn khi dịch vụ OCR không phản hồi).
- **SC-004**: Không có dữ liệu nội dung phương án nào bị gửi ra ngoài mạng nội bộ PTC1 trong toàn bộ quá trình trích xuất/OCR (kiểm tra được qua log/cấu hình điểm đến mạng).
- **SC-005**: Không có tiêu chí nào trong checklist bị tự động điền/thay đổi kết quả do tính năng xem nội dung PDF gây ra (tính năng này không có tác dụng phụ lên dữ liệu đánh giá).

## Assumptions

- Dịch vụ OCR nội bộ (PaddleOCR tại hạ tầng PTC1) đã sẵn sàng nhận yêu cầu và nằm trong cùng mạng nội bộ mà máy chủ ứng dụng KiemTraPA truy cập được — không cần mở thêm kết nối ra ngoài.
- Kết quả trích xuất/OCR được hiển thị theo yêu cầu (on-demand) mỗi khi người đánh giá bấm "Xem nội dung", KHÔNG bắt buộc phải lưu lại vào cơ sở dữ liệu lâu dài trong phạm vi đặc tả này — việc có nên cache/lưu kết quả OCR để tránh gọi lại dịch vụ nhiều lần là quyết định kỹ thuật ở bước lập kế hoạch (`/speckit-plan`), không ảnh hưởng tới hành vi người dùng mô tả ở đây.
- "Font cũ không-Unicode" trong phạm vi đặc tả này chỉ cần được NHẬN DIỆN và báo đúng — việc giải mã/chuyển đổi font cũ sang Unicode để hiển thị đúng nội dung là phạm vi của một tính năng khác, chưa làm ở đây (đúng theo CLAUDE.md mục 10, Giai đoạn 5).
- Phạm vi người dùng: chỉ vai trò đang có quyền xem Checklist của hồ sơ (đã qua kiểm tra `CoQuyenDonVi` hiện có) — không có vai trò/quyền mới nào được thêm cho tính năng này.
- Giới hạn độ dài/kích thước file xử lý được áp dụng tương tự như đã có cho `.docx` (xem cách `DocxTextExtractor.cs` hiện giới hạn), trừ khi lập kế hoạch kỹ thuật xác định cần ngưỡng khác cho PDF/OCR.
