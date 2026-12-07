<!--
Sync Impact Report
==================
Version change: TEMPLATE → 1.0.0 (initial ratification)
Modified principles: n/a (first fill of template placeholders)
Added sections:
  - Core Principles I–VII (derived from CLAUDE.md mục 3 và mục 12)
  - Yêu cầu bảo mật & toàn vẹn dữ liệu (Section 2)
  - Quy trình phát triển và ranh giới đề xuất/chính thức (Section 3)
  - Governance
Removed sections: none (template placeholders only)
Deferred items:
  - RATIFICATION_DATE đặt theo ngày tạo CLAUDE.md gốc (2026-12-03) vì các nguyên tắc này
    đã tồn tại trong CLAUDE.md từ đầu dự án, không phải mới đặt ra hôm nay — không có
    TODO còn lại.
Templates requiring follow-up: không có template plan/spec/tasks nào cần sửa ngay — các
template đó đọc constitution tại runtime, không cần đồng bộ thủ công thêm.
-->

# KiemTraPA Constitution

Phần mềm Kiểm tra phương án thi công về An ninh mạng (EVNNPT/PTC1). Hiến pháp này hệ
thống hóa các nguyên tắc đã có trong `CLAUDE.md` mục 3 và mục 12 — không thay thế
CLAUDE.md, mà là bản tóm tắt bắt buộc tuân thủ cho mọi lần lập đặc tả/kế hoạch/triển
khai qua Spec Kit. Khi hai tài liệu lệch nhau, `CLAUDE.md` là nguồn sự thật đầy đủ hơn
(có trích dẫn điều khoản cụ thể); hiến pháp này chỉ nêu nguyên tắc ở mức bắt buộc/cấm.

## Core Principles

### I. Không đưa dữ liệu vận hành lên AI/đám mây công cộng
Mọi xử lý hồ sơ phương án bằng AI PHẢI chạy cục bộ trong mạng nội bộ PTC1 (ví dụ máy chủ
Ollama tại `10.6.0.42`). TUYỆT ĐỐI không gửi nội dung hồ sơ, dữ liệu vận hành hệ thống
điện, hay bất kỳ tài liệu nội bộ nào lên dịch vụ AI/cloud công khai chưa được phê duyệt.
Lý do: Phụ lục III mục 10 của QĐ 1118/QĐ-EVN cấm rõ việc này; vi phạm nguyên tắc này là
vi phạm nghiêm trọng nhất có thể xảy ra trong chính quá trình xây dựng công cụ kiểm tra
ATTT.

### II. Không bịa căn cứ pháp lý
Mỗi tiêu chí trong bảng `TieuChi` PHẢI có số điều/khoản/phụ lục cụ thể trong văn bản quy
định đã có file tại `quy_dinh_ATTT/`. Nếu chưa có căn cứ rõ ràng (ví dụ suy ra từ tài
liệu đào tạo/tham khảo ngoài dự án), tiêu chí đó PHẢI gắn cờ `DeXuat = true` và không
được dùng để chấm chính thức cho tới khi được xác nhận. Không tự suy luận một văn bản
"cao hơn" hay "thấp hơn" văn bản khác khi chưa có văn bản hướng dẫn ưu tiên áp dụng rõ
ràng (xem CV5808 đối với QĐ 1118/QĐ 1936).

### III. Không tự động kết luận "Đạt" khi thiếu thông tin
Nếu bất kỳ tiêu chí nào trong một hồ sơ có kết quả "Chưa đủ thông tin", hệ thống PHẢI
chặn việc ra kết luận Đạt/Đạt có điều kiện/Không đạt và trả hồ sơ về trạng thái yêu cầu
bổ sung. Đây là bất biến (invariant) của quy trình đánh giá, không phải gợi ý UX.

### IV. AI chỉ trích xuất, không suy diễn (Extraction-only)
Mọi tính năng dùng AI/LLM trong dự án PHẢI tuân nguyên tắc: (a) chỉ trả lời dựa trên nội
dung văn bản đã cho, không suy đoán hay bịa thêm; (b) khi văn bản không nói rõ, PHẢI trả
giá trị "không rõ" — KHÔNG được tự suy ra giá trị phủ định mặc định; (c) mọi câu trả lời
PHẢI kèm bằng chứng (trích nguyên văn) để người dùng tự đối chiếu; (d) AI chỉ đưa ra GỢI
Ý — giao diện KHÔNG được tự động áp dụng/tick chọn thay người dùng. Mở rộng sang "AI
phản biện/góp ý tự do" cho văn bản bất kỳ (ngoài phạm vi phương án thi công có cấu trúc)
bị CẤM trừ khi tách thành tính năng riêng và đáp ứng đủ điều kiện ở CLAUDE.md mục 16.

### V. Phân quyền theo đơn vị là bắt buộc, không suy đoán theo tham số client
Mọi action đọc hoặc ghi dữ liệu PHẢI kiểm tra quyền theo `DonViId` của người dùng đang
đăng nhập (qua `ClaimsHelper.DonViId`), không tin tham số đơn vị do client gửi lên khi
ghi dữ liệu. Vi phạm nguyên tắc này là lỗi IDOR nghiêm trọng, đã từng xảy ra thật trong
dự án này và phải coi là lớp kiểm tra bắt buộc cho MỌI controller mới, không chỉ
controller đang có.

### VI. Kiến trúc thống nhất và hạ tầng dùng lại
Mỗi module PHẢI theo đúng mẫu 4 file: `DataAccess` / `Models` / `Controller` / `View`.
PHẢI dùng lại hạ tầng có sẵn (`Cls_ConnData`, `Cls_DanhMuc`, `ClaimsHelper`) thay vì viết
lại. Mọi action POST PHẢI có `[Authorize]` và `AntiForgeryToken`. ID kiểu lớn (BIGINT)
PHẢI serialize thành `string` trong JSON để tránh mất độ chính xác ở JavaScript.

### VII. Script database chỉ được thêm, không sửa lại
Thay đổi schema PHẢI đi bằng script `ALTER TABLE` mới (thêm cột `NULL`), không sửa lại
nội dung các script đã chạy trước đó trong `database/`. Dữ liệu tiêu chí/văn bản mới
PHẢI đi bằng script `INSERT`/`UPDATE` mới, có `IF NOT EXISTS` để chạy lại an toàn. Số thứ
tự file PHẢI phản ánh đúng thứ tự phụ thuộc thực tế (một thủ tục tham chiếu cột nào thì
script tạo cột đó phải mang số nhỏ hơn) — vi phạm nguyên tắc này đã từng làm cài đặt mới
thất bại hoàn toàn trong dự án này (xem README.md mục 3).

## Yêu cầu bảo mật & toàn vẹn dữ liệu

- Ghi log đầy đủ thao tác người dùng: ai đánh giá, lúc nào, dùng phiên bản bộ tiêu chí
  nào (`PhienBanTieuChi`) — để truy vết và so sánh được giữa các lần đánh giá lại.
- Biên bản đã duyệt (`TrangThai = DaDuyet`) PHẢI đọc từ dữ liệu đã "chụp" (snapshot) tại
  thời điểm duyệt, không tính lại từ dữ liệu sống — tránh việc sửa `PhuongAn`/`TieuChi`
  sau này làm biên bản cũ tự đổi nội dung.
- Lưu dữ liệu đồng thời (nhiều người đánh giá cùng lúc) PHẢI có kiểm soát tranh chấp
  (optimistic concurrency) và PHẢI nằm trong transaction — không được xóa-rồi-ghi-lại mà
  không khóa.
- Không log token, mật khẩu, connection string. Không để `debug="true"` hay tắt
  `CustomErrors` trên môi trường production. Response lỗi không lộ stack trace.

## Quy trình phát triển và ranh giới đề xuất/chính thức

- Bộ tiêu chí ANM/ATTT (`TieuChi`) và bảng phân loại mức vi phạm Nghiêm trọng/Nặng/Nhẹ
  ở CLAUDE.md mục 7 hiện là ĐỀ XUẤT của nhóm xây dựng, CHƯA được Ban KHCN/ATTT của
  EVNNPT/PTC1 xác nhận chính thức. Mọi đặc tả (`spec.md`) viết qua `/speckit-specify`
  liên quan tới các bảng này PHẢI nêu rõ ràng giới này, không ngầm coi là đã phê duyệt.
- Khi dùng Spec Kit cho module mới: PHẢI chạy `/speckit-clarify` trước `/speckit-plan`
  nếu đặc tả còn điểm chưa rõ liên quan tới căn cứ pháp lý hoặc dữ liệu thật (ví dụ module
  CNTT/WAN ở CLAUDE.md mục 14 — còn nhiều điểm `[NEEDS CLARIFICATION]` thật, không nên
  bỏ qua bước này để code sớm).
- Mọi thay đổi đặc tả/kế hoạch PHẢI đối chiếu lại với `CLAUDE.md` — nếu phát sinh lệch
  (drift) giữa `CLAUDE.md`, schema thật, và code thật, PHẢI ghi nhận vào `CLAUDE.md`
  (mục 15 hoặc mục tương ứng) ngay khi phát hiện, không để tích lũy ngầm.

## Governance

Hiến pháp này có hiệu lực cao hơn quyết định tùy biến của một agent/một lượt chat đơn
lẻ, nhưng KHÔNG cao hơn `CLAUDE.md` — khi hai tài liệu mâu thuẫn, sửa hiến pháp này để
khớp lại với CLAUDE.md (không sửa ngược). Sửa đổi hiến pháp PHẢI: (a) nêu rõ nguyên tắc
nào thêm/sửa/xóa và lý do; (b) tăng version theo semver (THÊM nguyên tắc mới = MINOR,
sửa/xóa nguyên tắc đã có = MAJOR, chỉ sửa câu chữ = PATCH); (c) cập nhật `LAST_AMENDED_DATE`.
Mọi `/speckit-plan` và review PR liên quan tới KiemTraPA PHẢI kiểm tra khớp với các
nguyên tắc ở đây; vi phạm PHẢI được giải thích rõ lý do trong đặc tả (Complexity Tracking)
hoặc bị từ chối. Dùng `/speckit-analyze` định kỳ để phát hiện lệch giữa hiến pháp, đặc tả,
và code thật.

**Version**: 1.0.0 | **Ratified**: 2026-12-03 | **Last Amended**: 2026-12-06
