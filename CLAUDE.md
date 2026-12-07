# CLAUDE.md — Phần mềm Kiểm tra phương án thi công về An ninh mạng (Kiem_Tra_PA)

> Outline v0.1. Mục đích: kiểm tra phương án thi công, biện pháp an toàn của đội công tác có tuân thủ quy định An ninh mạng / An toàn thông tin (ANM/ATTT) hay không; chấm điểm, phân loại mức vi phạm, xuất báo cáo.

---

## 1. Mục tiêu và phạm vi

- Đầu vào: hồ sơ phương án thi công + biện pháp an toàn của một đội công tác (file Word/PDF/nhập tay) kèm thông tin: **tên đội công tác, ngày giờ thực hiện, kế hoạch thực hiện**.
- Xử lý: đối chiếu từng nội dung của phương án với bộ tiêu chí rút ra từ quy định ATTT.
- Đầu ra: kết luận **Đạt / Đạt có điều kiện / Không đạt**, danh sách điểm vi phạm có phân loại mức độ, trích dẫn điều khoản, khuyến nghị sửa; biên bản đánh giá (xuất Word/PDF).
- Ngoài phạm vi v1: kiểm tra an toàn lao động điện (quy trình an toàn điện), phê duyệt phiếu công tác. Chỉ đánh giá phần ANM/ATTT của phương án. **Lưu ý (xác nhận từ người dùng):** trong thực tế, mọi phương án thi công/biện pháp an toàn đều phải được kiểm tra CẢ an toàn điện VÀ ANM/ATTT — một hồ sơ thật (file đính kèm) sẽ có cả hai phần nội dung này trộn lẫn. Phần mềm KiemTraPA **chủ động chỉ chấm phần ATTT/ANM**, không phải bỏ sót phần an toàn điện; phần an toàn điện do quy trình/phần mềm khác (ngoài KiemTraPA) xử lý. Khi đọc file đính kèm (trích text, OCR, AI gợi ý), phần nội dung về an toàn điện trong cùng hồ sơ không cần/không nên bị chấm theo tiêu chí ATTT.

## 2. Căn cứ quy định (thư mục `quy_dinh_ATTT/`)

| Mã nguồn | Văn bản | Dùng để |
|---|---|---|
| QD1118 | Quy định bảo đảm An ninh mạng của EVN, QĐ 1118/QĐ-EVN (27/9/2026) | Nguồn chính của bộ tiêu chí (Điều 11, 13, 14, 16, 18, 19, 20, 24; Phụ lục III, IV, V) |
| QD1936 | Quy định VT-CNTT-TĐH-ANM của EVNNPT, QĐ 1936/QĐ-EVNNPT (1/10/2025), 173 trang; phần ANM&ATTT là Điều 35–57 | Tiêu chí “cao hơn” QĐ 1118 (Điều 45 OT, 46, 51; Điều 11–12 công tác trên hệ thống viễn thông/kênh truyền bảo vệ; Điều 16 mật khẩu; Điều 49 báo cáo sự cố) |
| CV5808 | Văn bản 5808/EVNNPT-KHCN ngày 23/10/2026 (bản ký, file `20261016_CV_huong_dan_ap_dung_QD_1118_EVN_v6.pdf`/`.docx`; "v6" và ngày 16/10 trong tên file là của bản dự thảo, số/ngày thật ở trang ký là 5808, 23/10/2026): hướng dẫn áp dụng QĐ 1118 tại EVNNPT, kèm **Phụ lục 20 dòng đối chiếu QĐ 1936 – QĐ 1118 – cột "Lưu ý áp dụng tại EVNNPT"** | Quy tắc ưu tiên áp dụng giữa QĐ 1118 và QĐ 1936/QĐ-EVNNPT; cột "Lưu ý áp dụng tại EVNNPT" của Phụ lục là căn cứ ưu tiên để chọn `NguonApDung` cho từng tiêu chí (ưu tiên hơn việc tự suy luận cao/thấp) |
| TIER1 | Đào tạo An ninh mạng cho lực lượng trực ca Tier 1 (EVNNPT) | Bản tổng hợp thực hành cho vận hành (32 slide): hành vi bị cấm, yêu cầu OT bắt buộc, thói quen an toàn, bàn giao ca, diễn tập, 4 tình huống mẫu, phân loại và thời hạn báo cáo sự cố. Dùng làm nguồn chính cho tiêu chí thực hành và bộ ca kiểm thử |
| CV187_EVNNPT | Công văn 187/EVNNPT-VTCNTT+KT "V/v tăng cường bảo mật cho hệ thống thông tin quan trọng của EVNNPT" (~đầu 2024) | Nguồn cho 16 tiêu chí mới `ATTT-B-15..19`, `ATTT-E-09..14`, `ATTT-G-04..08` (mục 13.11, script `20_seed_tieuchi_cv187.sql`) — PL III kiểm tra máy tính trước khi kết nối OT, PL II trích xuất dữ liệu OT |
| CV3580_EVNNPT | Công văn 3580/EVNNPT-VTCNTT "V/v phổ biến và rút kinh nghiệm sự kiện mã độc trong hệ thống ĐKMT" (27/6/2024) | Danh mục công cụ điều tra ATTT đã phê duyệt (nhóm E) + ví dụ sự cố thật minh họa nhóm E/F/H (mục 13.4) — **chưa có file trong `quy_dinh_ATTT/`** |
| QD1290_EVN | Bộ quy tắc cấu hình An toàn thông tin của EVN, QĐ 1290/QĐ-EVN | Căn cứ "khóa màn hình 05 phút", "tắt Auto-Run", "ngắt thiết bị lưu trữ" (nhóm B, C — mục 13.9), dùng cùng `ATTT-C-12` |
| TCVN11930 | TCVN 11930:2017 — Yêu cầu cơ bản về an toàn HTTT theo cấp độ | Nguồn gốc của `CapDoHTTT` (1.0–5.0 + ANQG), dùng cho modifier nâng bậc mục 7 (mục 13.5) |
| QD696_EVN | QĐ 696/QĐ-EVN — Quy định công tác VT-CNTT-TĐH của EVN | Khung tổ chức VT-CNTT, tham khảo cho module CNTT/WAN tương lai (mục 14) |
| TT31_2017 | Thông tư 31/2017/TT-BTTTT — hướng dẫn đánh giá ATTT | Căn cứ cho nhóm I (giám sát), tham khảo thêm cho module CNTT/WAN |
| QD99_EVN | QĐ 99/QĐ-EVN (18/1/2021) — **đã hết hiệu lực**, bị QĐ 717/QĐ 1118 thay thế | Chỉ lưu để tra cứu lịch sử/đối chiếu các văn bản khác còn dẫn tới QĐ 99 (ví dụ CV187) — **KHÔNG dùng làm `NguonApDung` cho tiêu chí đang hiệu lực** |

**Quy tắc ưu tiên (CV5808):** QĐ 1936 quy định thấp hơn hoặc chưa quy định → áp dụng QĐ 1118; QĐ 1936 quy định cao hơn và không trái QĐ 1118 → giữ QĐ 1936. Mỗi tiêu chí có trường `NguonApDung` để ghi rõ đang theo văn bản nào. QĐ 1936 đã có trong thư mục. Các điểm QĐ 1936 cao hơn/chi tiết hơn QĐ 1118 được ghi ở mục 8.1. QĐ 1936 còn viện dẫn văn bản đã hết hiệu lực (QĐ 1828/QĐ-EVN, NĐ 53/2022): không dùng các căn cứ này, chỉ lấy phần yêu cầu kỹ thuật. QĐ 1118 có hiệu lực từ 12/10/2026 (theo CV5808). CV5808 còn ghi: tiếp tục áp dụng các nội dung của QĐ 1936 không trái QĐ 1118; vướng mắc thì báo cáo Tổng công ty; QĐ 1936 dự kiến sửa trong Quý I/2027.

**Đã xác nhận (người dùng, 2026-12-06):** các phương án thi công thật của đơn vị (Nghệ An, Ninh Bình...) dẫn **Quyết định 717/QĐ-EVN (31/5/2025)** vì được lập **trước khi QĐ 1118 có hiệu lực** — 717 là quy định cũ, 1118 là quy định mới nhất. Phần mềm **dùng QĐ 1118 làm căn cứ đánh giá, kể cả khi đánh giá lại các phương án đã lập trước ngày 1118 có hiệu lực** (không coi việc phương án dẫn căn cứ 717 là một vi phạm cần chấm điểm — đó chỉ là dấu hiệu phương án được soạn trước khi 1118 ra đời, không tự động trừ điểm vì lý do này). Tiêu chí liên quan tới "căn cứ pháp lý nêu trong phương án" (nếu có) chỉ nên gợi ý cập nhật tham chiếu cho lần nộp sau, không xếp vào nhóm vi phạm Nghiêm trọng/Nặng/Nhẹ.

Quy ước: file quy định là **nguồn sự thật duy nhất**. Không thêm tiêu chí không có căn cứ; tiêu chí nào do nhóm đề xuất phải gắn cờ `DeXuat = true`.

**Chưa có trong thư mục này, cần bổ sung file gốc trước khi dùng làm `NguonApDung` chính thức (xem mục 13.5, 13.9):**
- ~~**TCVN 11930:2017**~~ — **đã copy vào `quy_dinh_ATTT/` và seed `VanBanQuyDinh` (mã `TCVN11930`), 2026-12-06.** 5 định nghĩa cấp độ HTTT (mục 3.16–3.20: Cấp 1 "tổn hại quyền/lợi ích hợp pháp tổ chức, cá nhân"... đến Cấp 5 "tổn hại đặc biệt nghiêm trọng quốc phòng, an ninh quốc gia") — nguồn gốc thật của `CapDoHTTT`.
- ~~**CV 3580/EVNNPT-VTCNTT**~~ — **đã copy vào `quy_dinh_ATTT/` và seed `VanBanQuyDinh` (mã `CV3580_EVNNPT`), 2026-12-06.** Nội dung xác nhận từ bản ký thật: "V/v phổ biến và rút kinh nghiệm sự kiện mã độc trong hệ thống ĐKMT" — sự cố mã độc WannaMine khai thác lỗ hổng EternalBlue (TCP 445) trên máy ĐKMT Siemens tại 1 TBA 220kV (13–16/6/2024), nguyên nhân gồm: thiếu giám sát liên tục, thiếu nhật ký, **kiểm soát chưa chặt trong các đợt bên thi công cải tạo/nâng cấp** (nguy cơ mã độc lọt vào qua chính phương án thi công — liên hệ trực tiếp nhóm F/E), chưa khóa cổng TCP 445, dữ liệu sao lưu chưa quét sạch trước khi dùng (liên hệ nhóm H). Đây là **bằng chứng sự cố thật** nên dùng làm ví dụ minh họa khi giải thích vì sao nhóm E/F/H quan trọng, dù văn bản này chủ yếu là danh mục công cụ điều tra (Autoruns, Process Explorer/Monitor, TCPView, Sysmon, USBDeview, BrowsingHistoryView, LastActivityView — kèm hash SHA256), không có điều/khoản đánh số để trích dẫn `DieuKhoanCanCu`.
- ~~Thông báo 2009/TB-A05-TTANMQG~~ — **rút lại**, rà soát sâu hơn trong kho tham khảo (mục 13.9) KHÔNG tìm thấy văn bản này; đây có thể là suy đoán sai ở lượt đọc trước. Nguồn thật cho "khóa màn hình 05 phút" là **QĐ 1290/QĐ-EVN** (xem mục 13.9), không phải A05-2009.

## 3. Công nghệ và quy ước code

- ASP.NET MVC 5, .NET Framework 4.6, C# 7.3, Razor, SQL Server (Visual Studio 2019).
- Mẫu 4 file cho mỗi module: `DataAccess`, `Models`, `Controller`, `View`.
- Dùng lại hạ tầng có sẵn: `Cls_ConnData`, `Cls_DanhMuc`, `ClaimsHelper.DonViId`; `[Authorize]` + `AntiForgeryToken` cho mọi action POST.
- ID lớn dùng kiểu `string` (tránh mất chính xác khi JSON serialize).
- Không dùng dịch vụ AI/đám mây công cộng để xử lý hồ sơ phương án (Phụ lục III mục 10 cấm đưa dữ liệu vận hành hệ thống điện lên nền tảng AI/đám mây công cộng khi chưa được phê duyệt). Nếu dùng AI để đọc hồ sơ: chạy **cục bộ** (Ollama/pgvector), dữ liệu không ra ngoài mạng nội bộ.
- Xử lý lỗi đầy đủ, ghi log thao tác người dùng (ai đánh giá, lúc nào, phiên bản bộ tiêu chí nào).

## 4. Chức năng chính (module)

1. **Quản lý hồ sơ phương án**: tạo, sửa, đính kèm file, trạng thái (Nháp → Chờ đánh giá → Đã đánh giá → Đã duyệt / Trả lại).
2. **Danh mục tiêu chí**: quản lý bộ tiêu chí, điều khoản căn cứ, mức độ, phiên bản; bật/tắt tiêu chí theo loại công việc.
3. **Đánh giá phương án**: chạy checklist, người đánh giá xác nhận/sửa từng mục, ghi bằng chứng (trích đoạn trong phương án).
4. **Phân loại vi phạm và kết luận** theo quy tắc ở mục 7.
5. **Báo cáo**: biên bản đánh giá từng phương án; thống kê theo đơn vị, đội công tác, nhóm vi phạm, theo thời gian.
6. **Lịch sử và truy vết**: mọi lần đánh giá lưu lại, so sánh được giữa các lần nộp lại.

## 5. Giao diện quản lý (yêu cầu bắt buộc)

### 5.1 Màn hình danh sách hồ sơ
Cột: Mã hồ sơ | **Tên đội công tác** | Đơn vị | Công việc / địa điểm (TBA, đường dây) | **Ngày giờ thực hiện** (từ – đến) | **Kế hoạch thực hiện** (tóm tắt các bước + mốc giờ) | Loại hệ thống tác động (IT / OT) | Trạng thái | Kết luận | Số vi phạm theo mức (Nghiêm trọng / Nặng / Nhẹ).
Bộ lọc: đội công tác, khoảng ngày, đơn vị, trạng thái, kết luận, mức vi phạm. Sắp xếp theo ngày giờ thực hiện (hồ sơ sắp tới hạn lên trên).

### 5.2 Màn hình nhập/sửa hồ sơ
- Thông tin đội: tên đội, đội trưởng, số người, nội bộ hay nhà thầu, danh sách nhân sự tham gia.
- **Ngày giờ thực hiện**: bắt đầu, kết thúc, kiểm tra hợp lệ (kết thúc sau bắt đầu; cảnh báo nếu ngoài cửa sổ bảo trì đã duyệt).
- **Kế hoạch thực hiện**: bảng các bước (STT, nội dung, thời gian, người phụ trách, thiết bị/hệ thống tác động, thiết bị mang vào, kiểu kết nối).
- Thông tin ANM khai báo: hệ thống tác động và cấp độ HTTT, thiết bị/máy tính/USB sử dụng, truy cập từ xa (có/không), tài khoản sử dụng, nhà thầu/đối tác, sao lưu trước khi thao tác, phương án khôi phục, đầu mối báo cáo sự cố.
- Đính kèm file phương án, biện pháp an toàn.

### 5.3 Màn hình kết quả đánh giá
Hiển thị tên đội công tác, ngày giờ thực hiện, tóm tắt kế hoạch ở đầu trang; bên dưới là bảng tiêu chí với: kết quả (Đạt / Không đạt / Chưa đủ thông tin / Không áp dụng), **mức vi phạm** (màu theo mức), điều khoản căn cứ, trích đoạn bằng chứng, khuyến nghị. Có tổng hợp số vi phạm theo mức và kết luận cuối trang; nút xuất biên bản.

## 6. Mô hình dữ liệu (đề xuất ban đầu — xem ghi chú "đã lệch với schema thật" cuối mục)

- `DoiCongTac` (Id, Ten, DonViId, TruongDoi, LoaiDoi [NoiBo/NhaThau], ...)
- `PhuongAn` (Id, DoiCongTacId, TenCongViec, DiaDiem, ThoiGianBatDau, ThoiGianKetThuc, LoaiHeThong [IT/OT], CapDoHTTT, KeHoachTomTat, TrangThai, FileDinhKem, NguoiTao, NgayTao)
- `PhuongAn_Buoc` (Id, PhuongAnId, STT, NoiDung, ThoiGian, NguoiPhuTrach, HeThongTacDong, ThietBiSuDung, KieuKetNoi)
- `TieuChi` (Id, Ma, Nhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, PhienBan, HieuLuc)
- `DanhGia` (Id, PhuongAnId, LanDanhGia, NguoiDanhGia, KetLuan, SoNghiemTrong, SoNang, SoNhe, NgayDanhGia, PhienBanTieuChi)
- `DanhGia_ChiTiet` (Id, DanhGiaId, TieuChiId, KetQua, MucDo, BangChung, KhuyenNghi)
- `VanBanQuyDinh` (Id, Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile)

**Đã lệch với schema thật (phát hiện qua review Opus, mục 15) — chưa đồng bộ lại hết:**
- `PhuongAn.FileDinhKem` ở trên **không tồn tại** trong schema thật — file đính kèm nằm ở bảng riêng `PhuongAn_File` (PhuongAnId, DonViId, TenFile, DuongDan, ...).
- `PhuongAn` schema thật còn có: `SoCongVanDonVi`, `NgayCongVanDonVi`, `SoCongVanPheDuyet`, `NgayPheDuyet`, `NguoiKyPheDuyet`, `ChucVuKy`, `PhongBanXuLy` (mục 13.1, script `05_schema_congvan.sql`) và `CoGiamSat` (BIT NULL, mục 7 modifier (c), script `06_schema_snapshot_giamsat.sql`).
- `DanhGia` schema thật còn có `TrangThai`, `NguoiDuyetId`, `LastModifiedAt` (chống mất dữ liệu khi lưu đồng thời, script `06_schema_snapshot_giamsat.sql`).
- `DanhGia_ChiTiet` schema thật còn có 4 cột snapshot: `NoiDungSnapshot`, `DieuKhoanSnapshot`, `MucDoGoc`, `MucDoSauDieuChinh` (chống "biên bản tự đổi" sau khi duyệt, cùng script trên).

## 7. Phân loại mức vi phạm

**Lưu ý quan trọng:** QĐ 1118 chỉ phân loại **sự cố** ANM (Phụ lục IV: Nghiêm trọng SCANM_01, Nặng SCANM_02, Nhẹ SCANM_03) và liệt kê **hành vi bị cấm** (Phụ lục III). Cả QĐ 1118 lẫn QĐ 1936 (Điều 49) đều không có bảng phân loại mức vi phạm riêng cho phương án thi công. Bảng dưới đây là **đề xuất** suy ra từ hai phụ lục đó; cần Ban KHCN/ATTT xác nhận trước khi dùng chính thức.

| Mức | Tiêu chí xếp mức | Ví dụ trong phương án |
|---|---|---|
| **Nghiêm trọng** | Phương án có hành vi bị cấm (Phụ lục III) hoặc dùng từ “cấm” trong Điều 19, và có thể gây sự cố mức SCANM_01 (mất quyền điều khiển, gián đoạn diện rộng, lộ lọt dữ liệu cốt lõi) | Kết nối trực tiếp từ mạng ngoài vào OT; cắm USB/thiết bị lưu trữ ngoài vào máy tính điều khiển không có văn bản phê duyệt; đưa máy tính/thiết bị cá nhân vào OT; chia sẻ tài khoản đặc quyền cho đội nhà thầu; gỡ hoặc vô hiệu biện pháp bảo vệ; một máy vừa nối mạng nội bộ vừa Internet; đưa dữ liệu vận hành lên AI/đám mây công cộng |
| **Nặng** | Thiếu biện pháp kiểm soát bắt buộc, có thể gây sự cố mức SCANM_02 (mất kiểm soát hệ thống cục bộ, lộ lọt dữ liệu nhạy cảm/cá nhân) | Không quét mã độc file/firmware trước khi chép vào hệ thống điều khiển; máy kỹ thuật viên không đăng ký, không có nhật ký sử dụng; nhà thầu thao tác không qua máy trung gian, không giám sát; tài khoản dùng chung, không định danh; thiếu MFA cho truy cập từ xa/tài khoản quản trị; thiếu cam kết bảo mật; làm ngoài cửa sổ bảo trì đã duyệt; không có sao lưu, phương án khôi phục |
| **Nhẹ** | Thiếu sót về hồ sơ, ghi chép, không trực tiếp tạo đường xâm nhập, tương đương SCANM_03 | Nhật ký chưa đủ trường; thiếu đầu mối báo cáo sự cố; thiếu danh sách nhân sự chi tiết; mật khẩu không đủ độ phức tạp theo quy định; thiếu giới hạn thời gian phiên truy cập |
| **Khuyến nghị** | Không vi phạm nhưng nên cải thiện | Bổ sung kịch bản dừng thao tác khi nghi bị tấn công; diễn tập trước khi thi công |

**Cơ sở lấy từ file Tier 1 (slide 19, 28, 30):** Tier 1 áp dụng ba mức Nghiêm trọng / Nặng / Nhẹ cho **sự cố** và nêu rõ mức quyết định báo ai, trong bao lâu, ai chỉ huy:

| Mức sự cố | Báo cáo | Chỉ huy xử lý |
|---|---|---|
| Nghiêm trọng (SCANM_01) và Nặng (SCANM_02) | Khẩn ≤ 15 phút, đồng thời tới Thường trực BCĐ ANM EVN, Thường trực BCĐ ANM EVNNPT, Đội CSIRT EVNNPT; báo cáo chính thức trong 02 giờ / 04 giờ | Ban Chỉ đạo ANM EVN |
| Nhẹ (SCANM_03) | Trong 30 phút (theo QĐ 1936) | BCĐ ANM cấp đơn vị; Đội CSIRT EVNNPT |

Phần mềm dùng bảng này theo cách sau: mỗi vi phạm trong phương án được xếp mức theo **mức sự cố có thể xảy ra nếu vi phạm đó bị khai thác**. Ví dụ Tier 1 minh họa: lệnh mở máy cắt không do ai thao tác là sự cố Nặng (slide 28); cảnh báo quét IEC 104 từ địa chỉ lạ bắt đầu ở mức Nhẹ, nâng lên Nặng khi có dấu hiệu lan sang hệ thống cấp độ cao hoặc mất quyền điều khiển (slide 30). Chính ví dụ sau là căn cứ cho quy tắc nâng bậc dưới đây. Tier 1 không có bảng phân loại mức **vi phạm** của phương án thi công: phần xếp mức vi phạm vẫn là đề xuất, cần xác nhận.

**Điều chỉnh mức (modifier):** nâng một bậc nếu (a) hệ thống tác động là OT hoặc HTTT cấp độ 3 trở lên / HTTT quan trọng về ANQG; (b) vi phạm lặp lại ở hồ sơ trước của cùng đội; (c) nhà thầu/bên thứ ba thực hiện mà không có giám sát. Quy tắc nâng bậc cũng là đề xuất, cần xác nhận.

**Quy tắc kết luận (đề xuất):**
- Có ≥ 1 vi phạm Nghiêm trọng → **Không đạt** (không được thi công cho đến khi sửa phương án).
- Không có Nghiêm trọng, có ≥ 1 Nặng → **Không đạt** hoặc **Đạt có điều kiện** nếu có biện pháp thay thế được cấp có thẩm quyền chấp nhận (ghi rõ người duyệt).
- Chỉ có Nhẹ → **Đạt có điều kiện** (sửa trong hồ sơ, không chặn thi công).
- Không có vi phạm → **Đạt**.
- Tiêu chí “Chưa đủ thông tin” không được tính là Đạt: trả hồ sơ yêu cầu bổ sung.

## 8. Bộ tiêu chí kiểm tra (nhóm và căn cứ)

Mỗi dòng sẽ được cụ thể hóa thành các tiêu chí con (mã `ATTT-xx-yy`) ở giai đoạn 1.

| Nhóm | Nội dung cần kiểm tra trong phương án | Căn cứ QĐ 1118 |
|---|---|---|
| A. Kết nối mạng và OT | Có kết nối từ mạng ngoài vào OT không; nếu có, có phương án và phê duyệt của ĐVQLVH + Chủ quản HTTT; kênh làm việc an toàn được giám sát; dữ liệu truyền một chiều/Replica; không vừa nối mạng nội bộ vừa Internet; không tự ý đấu nối thiết bị mạng, wifi, thiết bị phát sóng | Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2 |
| B. Thiết bị, USB, máy tính | USB/thiết bị lưu trữ ngoài vào máy điều khiển OT có văn bản phê duyệt không; máy tính kỹ thuật viên có đăng ký, phê duyệt, nhật ký; cấm máy tính/thiết bị cá nhân vào OT; máy tính tự trang bị vá lỗi, có phần mềm diệt mã độc; thiết bị luân chuyển giữa nhiều trạm | Đ19 khoản 4; Đ18 khoản 5; PL III mục 3 |
| C. Tài khoản và truy cập | Tài khoản định danh, phân quyền theo vai trò; không chia sẻ tài khoản đặc quyền; MFA cho tài khoản quản trị và truy cập từ xa; mật khẩu đủ độ dài/phức tạp; đổi mật khẩu theo chu kỳ; tài khoản nhà thầu có đăng ký, giới hạn phiên, thời gian, thiết bị; thu hồi sau khi xong việc | Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9 |
| D. Nhà thầu, đối tác | Cam kết bảo mật; điều khoản ANM trong hợp đồng; thao tác qua máy trung gian có kiểm soát đặc quyền; giám sát liên tục; nhật ký giám sát ghi thông tin đối tác, thời gian, dịch vụ | Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4 |
| E. Mã độc, file, firmware | Quét mã độc file trước khi chép vào hệ thống điều khiển; rà quét firmware trước cập nhật; nguồn phần mềm/bản vá hợp lệ | Đ19 khoản 7; Đ18 khoản 5 |
| F. Bảo trì, thay đổi | Làm trong kế hoạch dừng máy/cửa sổ bảo trì đã duyệt; theo quy trình hãng hoặc phương án kỹ thuật đã được Chủ quản HTTT thông qua; không tự ý đổi cấu hình, trạng thái, dữ liệu, kết nối; kiểm thử ANM ưu tiên môi trường mô phỏng/ngoại tuyến | Đ19 khoản 1, 8; Đ20 khoản 7; PL III mục 3, 5 |
| G. Dữ liệu | Dữ liệu vận hành, cấu hình, bản ghi sự cố (COMTRADE…) không đưa ra ngoài, không lên AI/đám mây công cộng, không gửi qua Zalo/Viber; mã hóa tệp nhạy cảm | Đ16; PL III mục 8, 10, 12; Đ18 khoản 5(đ) |
| H. Sao lưu và khôi phục | Có sao lưu cấu hình/dữ liệu trước khi tác động; phương án khôi phục, tiêu chí RTO/RPO nếu áp dụng | Đ16; PL V mục 1, 2, 4 |
| I. Giám sát và nhật ký | Hoạt động đội công tác được ghi nhật ký; có người giám sát; thông báo SOC/đầu mối ANM trước khi thực hiện (theo yêu cầu nội bộ, cần xác nhận) | Đ19 khoản 6; Đ22; Đ18 khoản 4(d) |
| J. Ứng phó sự cố | Có kịch bản khi nghi ngờ bị tấn công: dừng thao tác, không tắt/khởi động lại máy, không xóa log, không tự cắm thiết bị kiểm tra; báo cáo khẩn ≤ 15 phút với sự cố Nặng/Nghiêm trọng | Đ24; PL IV, VI; TIER1 (slide 18–20) |
| K. Nhân sự | Nhân sự được đào tạo ANM; vị trí tiếp xúc dữ liệu nhạy cảm đã ký cam kết | Đ9, 10, 11 |
| L. Viễn thông và kênh truyền bảo vệ | Công tác ảnh hưởng đơn vị khác/kênh truyền bảo vệ đường dây: đăng ký kế hoạch trước, thống nhất với đơn vị quản lý thiết bị bị ảnh hưởng, cô lập bảo vệ với Trung tâm điều độ trước khi thao tác, chỉ thao tác sau khi được thông báo, nghiệm thu kênh truyền sau khi xong (đã seed `ATTT-L-01`, trước đây thiếu dòng này ở bảng mục 8, chỉ có ở mục 8.1) | Đ11, Đ12 (QĐ 1936) |

### 8.1 Điểm QĐ 1936 cao hơn QĐ 1118 (áp dụng theo CV5808, tiêu chí `NguonApDung = QD1936`)

| Nội dung | QĐ 1118 | QĐ 1936 (cao hơn) | Căn cứ 1936 |
|---|---|---|---|
| Cổng USB/Ethernet trên máy tính điều khiển OT | Vô hiệu hóa logic; dùng ngoại lệ phải có văn bản phê duyệt | Vô hiệu hóa logic **và niêm phong vật lý**; khi cần dùng (sao lưu offline, điều tra số, kiểm tra ANM) phải theo phương án do bộ phận chuyên trách ANM kiểm tra và Lãnh đạo đơn vị phê duyệt | Đ45.4 |
| Kết nối từ ngoài vào OT | Phê duyệt của ĐVQLVH và Chủ quản HTTT | Thêm **ý kiến chuyên môn của ĐVCT ANM&ATTT** + văn bản phê duyệt của Chủ quản HTTT | Đ45.2 |
| Máy tính kỹ thuật viên cấu hình/sao lưu OT | Đăng ký, phê duyệt, nhật ký | Thêm: HĐH còn được hỗ trợ, tắt dịch vụ không cần thiết, cất giữ nơi có khóa; nhật ký ghi thời gian, mục đích, người thực hiện, **kết quả kiểm tra ANM trước/sau sử dụng**; lãnh đạo phụ trách ANM phê duyệt | Đ45.4b |
| Nhân viên bảo trì, nhà thầu, khách vào phòng máy TTĐK/TTGSVH, TBA | (không nêu riêng) | Phải đăng ký và được Lãnh đạo Đội truyền tải điện phê duyệt | Đ45.4đ |
| Máy tính trong OT | Cấm máy cá nhân vào OT | Thêm: cấm nối máy tính trong OT vào các mạng khác | Đ45.4c |
| Nhà thầu/đối tác thao tác OT | Qua máy trung gian, giám sát liên tục | Thêm: **Lãnh đạo phụ trách ANM phê duyệt nội dung** trước khi cài đặt/cập nhật/cấu hình; đơn vị cử cán bộ giám sát, ghi nhật ký quá trình | Đ45.6 |
| Phần mềm trước khi cài đặt | Quét file trước khi chép vào hệ thống điều khiển | Thêm: kiểm tra, dò quét mã độc phần mềm trước khi cài đặt; cập nhật IoC; EDR cho HTTT quan trọng | Đ45.7, Đ51 |
| Mật khẩu hệ thống viễn thông/CNTT | Đ18: MFA, độ dài, chu kỳ đổi | Phân cấp mật khẩu 3 cấp: cấp 1 (cao nhất) do Phó Giám đốc/Trưởng-Phó Phòng ĐĐVT nắm; đội kỹ thuật cấp 2, 3; đội vận hành chỉ cấp 3 | Đ16 |
| Công tác ảnh hưởng đơn vị khác / kênh truyền bảo vệ đường dây | (không nêu) | Đăng ký công tác kế hoạch trước; thống nhất với đơn vị quản lý thiết bị bị ảnh hưởng; cô lập bảo vệ với Trung tâm điều độ trước khi thao tác, chỉ thao tác sau khi được thông báo, nghiệm thu kênh truyền sau khi xong | Đ11, Đ12 |
| Thời hạn báo cáo sự cố ANM | Nặng/Nghiêm trọng: khẩn ≤ 15 phút | SCANM_01: ngay lập tức; SCANM_02: ≤ 15 phút; SCANM_03: ≤ 30 phút; báo cáo kết thúc ≤ 01 ngày | Đ49 — **lưu ý:** Phụ lục đối chiếu của CV5808 chỉ xác nhận SCANM_03 ≤ 30 phút và "QĐ 1936 chưa quy định thời hạn báo cáo chính thức 02 giờ/04 giờ nên theo QĐ 1118 (Mục 4.2 Phụ lục VI)"; dòng "SCANM_01: ngay lập tức" và "báo cáo kết thúc ≤ 01 ngày" **chưa được Phụ lục CV5808 xác nhận lại**, cần đối chiếu trực tiếp Điều 49 QĐ 1936 trước khi dùng chính thức |
| Mật khẩu khi không có MFA | Đ18 k5 đ(h): tối thiểu 14 ký tự | QĐ 1936: tối thiểu 10 ký tự, đổi định kỳ 03 tháng/lần. Có MFA → giữ QĐ 1936; không MFA → 14 ký tự (QĐ 1118) | QD1118 + QD1936 (theo CV5808) |
| Mật khẩu tài khoản quản trị/đặc quyền | Đ18 k4 điểm b, k | Bắt buộc MFA; đổi tối đa 60 ngày/lần; hệ thống PAM/jump server hoặc OT không hỗ trợ đổi tự động → đổi thủ công có biên bản lưu vết (điểm c khoản 4 Điều 18) | QD1118 (theo CV5808) |
| Khóa màn hình khi rời vị trí | Đ18 k5 điểm i: 05 phút | QĐ 1936 quy định 10 phút → áp QĐ 1118 (05 phút, cao hơn) | QD1118 (theo CV5808) |
| Sao lưu/khôi phục — RTO/RPO | — | RTO ≤ 4 giờ, RPO ≤ 15 phút, kiểm thử khôi phục 01 lần/quý (QT.14) | QD1936 (theo CV5808) |

Các mục hai quy định giống nhau thì ghi `NguonApDung = QD1118 + QD1936`.

### 8.2 Tiêu chí thực hành bổ sung từ file Tier 1

Các mục này lấy từ slide 15, 20, 23–25. **Cập nhật:** nhờ Phụ lục đối chiếu của CV5808, hai chi tiết sau nay đã có căn cứ QĐ 1118 xác nhận (không còn chỉ là "đề xuất từ Tier 1"):
- Khóa màn hình 05 phút, mật khẩu không MFA tối thiểu 14 ký tự → Điều 18 khoản 5 điểm h, i.
- USB/thiết bị lưu trữ ngoài: phê duyệt bằng văn bản, quét qua máy tính trung gian/trạm làm sạch, ghi chép lưu vết, có người giám sát → Điều 19 khoản 4 điểm a.

Hai dòng này đổi `NguonApDung` từ `TIER1` thành `QD1118 + TIER1`. Các mục còn lại trong bảng dưới (nhà thầu/laptop, truy cập từ xa, Nmap, firmware, bàn giao ca, kịch bản tấn công, đối chiếu lịch) vẫn giữ `NguonApDung = TIER1`, chưa đối chiếu được điều khoản gốc, cần làm tiếp trước khi dùng chính thức.

**Phát hiện từ hồ sơ mẫu thật (`Du_lieu_PA_mau/`):** PATC của một số đơn vị dùng **DVD** (không phải USB) để chuyển công cụ vào máy điều khiển, nhằm né hẳn yêu cầu kiểm soát USB. Tiêu chí nhóm B nên coi DVD một lần ghi là lựa chọn tương đương/an toàn hơn USB, không chỉ kiểm tra "USB có phê duyệt chưa".

| Nội dung cần thấy trong phương án | Nguồn |
|---|---|
| USB/lưu trữ ngoài: phê duyệt bằng văn bản, quét qua trạm làm sạch, ghi sổ, có người giám sát, mở niêm phong rồi niêm phong lại cổng; không sạc điện thoại qua máy điều khiển | Slide 23, 24, 29 |
| Nhà thầu/laptop bảo trì: có phiếu công tác, thao tác qua máy trung gian, ca trực giám sát suốt thời gian làm việc, ghi sổ thiết bị mang vào/ra | Slide 24 |
| Truy cập từ xa: chỉ qua kênh được phê duyệt, có MFA, đúng thời gian đăng ký, cắt ngay khi xong việc | Slide 24 |
| Tài khoản: mỗi người một tài khoản; không có MFA thì mật khẩu tối thiểu 14 ký tự; khóa màn hình sau 05 phút | Slide 23, 24, 31 |
| Không tự chạy công cụ quét chủ động (Nmap, script OT) vào thiết bị điều khiển (có thể làm treo thiết bị) | Slide 17 |
| Firmware: rà quét trước khi nạp; phương án cập nhật được Chủ quản HTTT thông qua | Slide 23, 29 |
| Sau thi công: thu hồi quyền truy cập, thông tin, dữ liệu đã cấp cho đối tác; rà soát tài khoản nhà thầu sau mỗi đợt bảo trì; cập nhật hồ sơ cấu hình đã thay đổi | Slide 25 |
| Bàn giao ca: ghi nhận thiết bị lạ, thay đổi cấu hình trong ca, nhà thầu/truy cập từ xa đang mở hoặc theo lịch | Slide 25, 31 |
| Kịch bản khi nghi bị tấn công: báo trưởng ca và Điều hành cơ sở, giữ nguyên log/bằng chứng, không tự tắt/khởi động lại, không cắm thiết bị kiểm tra, không gửi log qua Zalo/Viber | Slide 20 |
| Đối chiếu lịch: hoạt động của đội công tác phải khớp lịch bảo trì/lịch nhà thầu để ca giám sát ANM xác minh được cảnh báo | Slide 17, 30 |

### 8.3 Bộ ca kiểm thử (từ 4 tình huống mẫu của Tier 1, slide 27–30)

Dùng làm dữ liệu mẫu để kiểm thử logic chấm: (1) nhà thầu xin cắm USB cập nhật firmware vào máy EWS → phương án thiếu phê duyệt văn bản/quét/giám sát phải ra mức Nghiêm trọng hoặc Nặng; (2) đội thí nghiệm mang thiết bị vào trạm mà không đăng ký → thiết bị lạ, phải bị đánh dấu; (3) và (4) kiểm tra quy tắc nâng bậc khi hệ thống tác động là OT.

Bộ tiêu chí lưu trong DB (bảng `TieuChi`), không hard-code, để cập nhật khi quy định thay đổi (ví dụ khi QĐ 1936 được sửa trong Quý I/2027 theo CV5808).

## 9. Quy trình xử lý một hồ sơ

1. Nhập hồ sơ (thông tin đội, ngày giờ, kế hoạch, file đính kèm).
2. Kiểm tra đủ thông tin bắt buộc; thiếu thì trả lại.
3. Sinh checklist theo loại công việc (IT/OT, có nhà thầu, có truy cập từ xa, có dùng USB/laptop…).
4. Đối chiếu từng tiêu chí: người đánh giá chọn kết quả, ghi bằng chứng; (tùy chọn) AI cục bộ gợi ý bằng chứng từ file, người dùng xác nhận.
5. Phần mềm tính mức vi phạm, nâng bậc theo modifier, đưa ra kết luận theo mục 7.
6. Lãnh đạo duyệt kết luận; xuất biên bản; lưu lịch sử.
7. Hồ sơ nộp lại: đánh giá lại, so sánh với lần trước.

## 10. Lộ trình đề xuất

- **Giai đoạn 1**: cụ thể hóa bộ tiêu chí (đọc đầy đủ Điều 9–24 và PL III–VI của QĐ 1118; Điều 11–12, 16, 35–57 của QĐ 1936; TIER1) → nhập vào bảng `TieuChi`; chốt bảng mức vi phạm với Ban KHCN/ATTT.
- **Giai đoạn 2**: module hồ sơ + màn hình danh sách/nhập liệu (mục 5.1, 5.2).
- **Giai đoạn 3**: đánh giá thủ công theo checklist + kết luận + biên bản (mục 5.3, 7).
- **Giai đoạn 4**: báo cáo thống kê; (tùy chọn) AI cục bộ đọc file phương án để gợi ý.
- **Giai đoạn 5 (chưa làm — xác nhận lại khi tới):**
  - **OCR cho PDF scan/ảnh thật — ĐÃ LÀM, xem cập nhật bên dưới (bullet này giữ lại phần lịch sử thiết kế ban đầu).** Hiện trạng lúc viết lần đầu: chức năng trích xuất text mới có cho `.docx` (`Services\DocxTextExtractor.cs`); PDF bị action từ chối ngay, chưa có pipeline trích xuất PDF nào trong code. Yêu cầu thiết kế đã rút ra được từ phân tích hồ sơ mẫu thật (mục 13.3): phải phân loại PDF thành 3 nhóm trước khi xử lý — (1) lớp text Unicode sạch → trích trực tiếp; (2) lớp text nhưng font cũ TCVN3/VNI → cần bảng ánh xạ giải mã, KHÔNG dùng OCR; (3) ảnh scan thật, không có lớp text → cần OCR. **Cập nhật (skill `phat-trien-ptc1`, 2026-12-06):** hạ tầng PTC1 đã có sẵn **cổng OCR PaddleOCR tại `10.6.0.42:8119`** (xác thực header `X-API-Key`, KHÔNG dùng `Authorization: Bearer`) — nên **gọi cổng này** cho nhánh (3) thay vì tự cài Tesseract cục bộ mới. Cùng máy chủ `10.6.0.42` đang dùng cho `OllamaAnmExtractor` (cổng `:11435` cho pipeline, **không dùng `:11434`** — đó là instance khác dành cho DOffice/Hermes).
    **Cập nhật (2026-12-07):** pipeline nhánh (3) đã triển khai xong và dùng thật — **đổi hướng so với kế hoạch trên: dùng DeepSeek-OCR qua Ollama nội bộ (`10.6.0.42:11435`, model `deepseek-ocr:3b`), KHÔNG dùng cổng PaddleOCR `:8119`** (không xin được khoá thực tế từ quản trị hạ tầng PTC1 — xem `specs/001-pdf-extraction-ocr/research.md` Quyết định 2). Code: `Services/PdfTextExtractor.cs` (phân loại 3 nhánh), `Services/PdfPageImageRenderer.cs` (render trang PDF ra ảnh bằng PdfiumViewer — xem cảnh báo chuỗi cung ứng ở mục 15 về `UglyToad.PdfPig`), `Services/DeepSeekOcrClient.cs`, `Services/PdfScanOcrService.cs` (điều phối, giới hạn `SoTrangToiDaXuLy = 10` trang/lần, chạy đồng bộ trong 1 request — CHƯA có xử lý nền/background job cho file nhiều trang, vẫn là hạn chế đã biết).
    **Quyết định mới cùng ngày (2026-12-07, xác nhận qua AskUserQuestion khi debug hồ sơ mẫu thật `GL_PA Ứng cứu xử lý sự cố ATTT.pdf` của Gia Lộc/Đông Bắc 2):** phát hiện một nhóm lỗi PDF thứ 4 ngoài 3 nhóm nêu trên — PDF **CÓ** lớp text (không rơi vào nhánh (3)) nhưng lớp đó hỏng/vô nghĩa ("chữ rác", khác nhóm (2) font cũ TCVN3/VNI vì không có ký tự lạ nào, nghi do ToUnicode CMap hỏng trong font nhúng — heuristic phát hiện: `PdfTextExtractor.CoDauHieuChuRac`, ngưỡng kiểm chứng trên 21 file mẫu thật PTC1, xem comment trong file). Trước đây nhóm này bị từ chối thẳng, OCR không bao giờ được gọi tới. Người dùng xác nhận: **nên thử OCR dự phòng cho đúng nhóm này** (hạ tầng đã có sẵn và đang rảnh) thay vì chỉ từ chối. Đã triển khai trong `PhuongAnController.cs` (`XemNoiDungFile`, `TrichXuatGoiY`): khi gặp "chữ rác" mà file là `.pdf`, thử render lại trang + OCR trước khi từ chối; nếu OCR đọc được thì dùng kết quả đó, LUÔN kèm cảnh báo rõ ràng "kết quả OCR có thể sai sót, vui lòng kiểm tra kỹ" (`nguon="OCR"` + `canhBao`); nếu OCR cũng thất bại thì mới từ chối như cũ. **Không áp dụng cho `.docx`** — không có "ảnh trang" để OCR, chữ rác ở `.docx` là lỗi file thật, OCR không giúp được. Đã kiểm chứng qua chạy thật (không chỉ đọc code): build, restart IIS Express, người dùng tự tay upload lại đúng file mẫu trên qua UI, theo dõi log thấy OCR thực sự được gọi (`PdfScanOcrService` xử lý tới trang 10, loại 1 trang chất lượng thấp) và `OllamaAnmExtractor` phân tích được nội dung OCR thành công. Chi tiết đầy đủ: `HANDOFF.md` ở gốc repo (viết cùng ngày).
  - **Tra cứu/hỏi đáp phương án cũ.** Chưa có (không có controller/module dạng tra cứu, hỏi đáp qua lại trong code hiện tại). Nếu làm, phải tuân CLAUDE.md mục 3: chạy AI cục bộ (Ollama tại máy chủ nội bộ, pgvector), không đưa dữ liệu phương án ra ngoài mạng nội bộ/lên cloud công khai.

## 11. Điểm cần xác nhận trước khi xây

1. Bảng mức vi phạm Nghiêm trọng / Nặng / Nhẹ ở mục 7 có theo mẫu nội bộ nào của EVNNPT/PTC1 không (quy định hiện có chỉ phân loại sự cố, không phân loại vi phạm phương án).
2. QĐ 1936 đã được đối chiếu (mục 8.1). Còn thiếu các quy trình thi công, phiếu công tác hiện hành và quy trình QT.09–QT.14 mà QĐ 1936 viện dẫn (mã độc, vá lỗi, sao lưu, chính sách bảo mật) nếu muốn tiêu chí chi tiết hơn.
3. Người đánh giá là ai (phòng ATTT, kỹ thuật, an toàn) và ai duyệt kết luận.
4. Phạm vi v1: chỉ OT (TBA, rơ le, SCADA) hay cả IT; có nhà thầu bên ngoài không.
5. Có cần AI đọc tự động file phương án ngay v1 hay chỉ checklist thủ công (khuyến nghị bắt đầu bằng checklist thủ công, đơn giản nhất).
6. ~~Quan hệ giữa QĐ 717/QĐ-EVN và QĐ 1118/QĐ-EVN~~ — **đã xác nhận** (xem mục 2): 717 là quy định cũ, dùng 1118 để đánh giá cả phương án lập trước khi 1118 có hiệu lực.

## 12. Điều không làm

- Không bịa điều khoản: mỗi tiêu chí phải có số điều/khoản/phụ lục trong file quy định, nếu không thì gắn `DeXuat`.
- Không gửi nội dung hồ sơ phương án lên dịch vụ AI/đám mây công cộng.
- Không tự động kết luận “Đạt” khi thiếu thông tin.

## 13. Gap phát hiện từ hồ sơ mẫu thật (`Du_lieu_PA_mau/2.2 các đơn vị gửi PA- PTC1 duyệt`)

Phân tích 7 đơn vị gửi PA thật (Nghệ An, Đông Bắc 1/2/3, Hà Tĩnh, Ninh Bình, Hòa Bình) cho thấy quy trình thật khác mô hình v1 ở hai điểm cấu trúc, cần bổ sung trước khi dùng chính thức:

1. **Luồng công văn 2 cấp chưa có trong mô hình.** Thực tế mọi hồ sơ đi theo: đơn vị gửi bằng văn bản (số + ngày) → PTC1 phê duyệt bằng văn bản (số + ngày + người ký + chức vụ, phòng xử lý thường là KT+ĐĐVT). Bảng `PhuongAn` (mục 6) cần thêm cột: `SoCongVanDonVi`, `NgayCongVanDonVi`, `SoCongVanPheDuyet`, `NgayPheDuyet`, `NguoiKyPheDuyet`, `ChucVuKy`, `PhongBanXuLy`.
2. **Một công văn thường gộp nhiều trạm/địa điểm (1–N), không phải 1–1.** Ví dụ 1 công văn của Ninh Bình kèm 7 phương án con theo từng TBA; Hòa Bình kèm 4. `PhuongAn.DiaDiem` hiện là 1 chuỗi đơn, không mô hình được việc này — **cần xác nhận với người dùng trước khi sửa** (có thể cần bảng `PhuongAn_DiaDiem` con, ảnh hưởng tới cả màn hình nhập liệu và màn hình đánh giá nếu muốn chấm riêng từng TBA trong 1 công văn). Chưa triển khai trong v1.
3. **Trích xuất văn bản PDF có 3 nhóm, không phải 2 như mục 4.7 (README) giả định:** PDF Unicode sạch (đọc được ngay); PDF có text nhưng font cũ không-Unicode (TCVN3/VNI — trích ra chữ rác, KHÔNG phải ảnh scan nên không nên rơi vào nhánh OCR); PDF scan ảnh thật (cần OCR, đúng lộ trình Giai đoạn 2 đã định). Cần thêm bước nhận diện font cũ trước khi hiển thị, tránh hiển thị chữ rác cho người đánh giá.
4. **Danh mục công cụ ATTT đã được phê duyệt** được một số phương án dẫn làm căn cứ cho nhóm E (mã độc/file/firmware) — hiện chưa có bảng danh mục để đối chiếu tự động; tối thiểu ghi chú tiêu chí nhóm E yêu cầu đối chiếu thủ công với văn bản phê duyệt tương ứng, không hard-code tên công cụ. **Đính chính (đọc trực tiếp văn bản, mục này trước đây ghi sai số hiệu):** danh mục công cụ thật nằm ở **CV 3580/EVNNPT-VTCNTT (27/6/2024)** — "Phổ biến, rút kinh nghiệm ICS Malware và DS công cụ điều tra" — gồm nhóm Microsoft Sysinternals (Autoruns, Process Explorer, Process Monitor, TCPView, Sysmon) và nhóm NirSoft (USBDeview, BrowsingHistoryView, LastActivityView), mỗi công cụ kèm mã hash SHA256 để kiểm tra toàn vẹn trước khi dùng trên máy ĐKMT. **1184/EVNNPT-VTCNTT (18/3/2025) không phải danh mục công cụ** — đó là số hiệu của văn bản "EVNNPT - Quy trình Kiểm tra, đánh giá ATTT ICS (v1.1)" (quy trình cho đoàn kiểm tra kỹ thuật, khác phạm vi phương án thi công). Phương án Gia Lộc (Đông Bắc 2) dẫn nhầm/hoặc dẫn đúng ngữ cảnh khác — cần đối chiếu lại khi gặp. Hồ sơ tham khảo thêm 2 công cụ **"win-usb-scanner"** và **"BabyFTP"** đang dùng thực tế tại PTC1 nhưng KHÔNG có trong CV 3580 — chưa thấy căn cứ phê duyệt chính thức, cần Ban KHCN/ATTT xác nhận trước khi đưa vào danh mục.
5. **Văn bản căn cứ còn thiếu trong mục 2/`VanBanQuyDinh`** (phát hiện khi đọc "EVNNPT - Quy trình Kiểm tra, đánh giá ATTT ICS (v1.1)" và "Checklist Kiểm tra ATTT v1.0" thật tại PTC1): cả hai đều dựa trên **TCVN 11930:2017** (khung cấp độ HTTT 1.0–5.0 + ANQG) nhiều hơn QĐ 1118/1936 — đây mới là nguồn gốc thật của trường `CapDoHTTT` đang dùng trong `PhuongAn`. Modifier nâng bậc ở mục 7 ("HTTT cấp độ 3 trở lên") nên tham chiếu đúng thang TCVN 11930 (dữ liệu thật dùng số thập phân 3.0/4.0/5.0/ANQG cho từng yêu cầu riêng lẻ, không phải 1 cấp độ chung cho cả hệ thống). ~~Thông báo 2009/TB-A05-TTANMQG~~ — **rút lại** (xem điểm 9 dưới): rà soát sâu hơn trong kho tham khảo không tìm thấy văn bản này, có thể là suy đoán sai ở lượt đọc trước, không dùng tên này nữa.
9. **Nguồn thật cho "khóa màn hình 05 phút"** (đọc trực tiếp văn bản, thay cho suy đoán 2009/TB-A05-TTANMQG ở điểm 5): là **QĐ 1290/QĐ-EVN "Bộ quy tắc cấu hình ATTT EVN"**, Phụ lục mục II.7 "khóa màn hình sau 5 phút" — khớp và củng cố thêm cho căn cứ QĐ 1118 Điều 18 khoản 5 điểm i đã xác nhận qua CV5808 (mục 8.2). Phụ lục QĐ 1290 còn có mục II.10 "tắt Auto-Run" và II.16 "ngắt thiết bị lưu trữ, đọc ghi dữ liệu" — bổ sung căn cứ cho nhóm B. **Đã làm xong (2026-12-06):** copy `1290_EVN.pdf` + phụ lục vào `quy_dinh_ATTT/`, seed `VanBanQuyDinh` (mã `QD1290_EVN`), và đổi `NguonApDung` của `ATTT-C-12` (khóa màn hình) và `ATTT-C-11` (mật khẩu 14 ký tự không MFA, Đ18 k5 đ(h)) trong `03_seed_tieuchi.sql` sang `QD1118+QD1290_EVN+TIER1`/`QD1118+TIER1`, bỏ cờ `DeXuat`.
10. **Tài liệu "717 Quy định đảm bảo ANM/ATTT EVN"** tìm thấy trong kho tham khảo là **bản dự thảo** (số QĐ để trống, hiệu lực dự kiến 1/6/2025, thay thế QĐ 99/QĐ-EVN) — cấu trúc chương/điều/phụ lục giống QĐ 1118 nhưng **lệch số điều** (nội dung OT/USB/nhà thầu ở Điều 15 bản dự thảo này, còn ở Điều 19 trong QĐ 1118 chính thức 27/9/2026 mà CLAUDE.md đang trích) và còn dẫn QĐ 1828/QĐ-EVN đã hết hiệu lực. **Không dùng số điều của file "717" này để đối chiếu** — các trích dẫn Điều 18/19/20... trong CLAUDE.md đã lấy từ file QĐ 1118 chính thức trong `quy_dinh_ATTT/`, không phải từ bản dự thảo này, nên không có xung đột, chỉ cảnh báo để không nhầm khi tra cứu thêm. Đã copy file này + `QD99-EVN.pdf` (bị thay thế), `696 Quy định công tác VT CNTT và TĐH.pdf`, `thong-tu-31-2017...pdf` vào `quy_dinh_ATTT/` và seed `VanBanQuyDinh` (mã `QD99_EVN` — ghi rõ hết hiệu lực, không dùng làm `NguonApDung` cho tiêu chí đang hiệu lực; `QD696_EVN`; `TT31_2017`) để tra cứu/đối chiếu sau, **chưa gắn vào tiêu chí nào**.
11. **Công văn EVNNPT-VTCNTT+KT "Tăng cường bảo mật HTTT ĐKMT"** — Phụ lục III có tên "Hướng dẫn kiểm tra, cấu hình máy tính trước khi kết nối vào hệ thống điều khiển TBA (khi thực hiện công tác theo phương án thi công)" — đúng phạm vi đội công tác: chuẩn bị USB Sysinternals + diệt mã độc, kiểm tra Process Explorer/Autoruns/TCPView, tắt wifi, cấu hình firewall theo phương án, đối chiếu MAC với hồ sơ đăng ký, thu log trước/sau công tác — bổ sung chi tiết cụ thể cho nhóm B, E. Phụ lục II của công văn này cũng có quy trình trích xuất dữ liệu OT ra ngoài qua máy trung gian Linux/SFTP + xóa cấu hình sau khi dùng — bổ sung nhóm G. **Đã copy vào `quy_dinh_ATTT/` và seed `VanBanQuyDinh` (mã `CV187_EVNNPT`)**. **Đã tách thành 16 tiêu chí con mới (2026-12-06)**, file `database\20_seed_tieuchi_cv187.sql`: `ATTT-B-15..19` (chuẩn bị USB, tắt wifi, firewall theo phương án, đối chiếu MAC, dọn dẹp sau khi làm), `ATTT-E-09..14` (quét mã độc, Process Explorer, Autoruns, TCPView, file ẩn, Event Viewer — trước khi kết nối OT), `ATTT-G-04..08` (máy trung gian Linux riêng biệt, cô lập+đấu cáp chéo, SFTP 1 chiều, DVD thay USB, dọn cấu hình sau khi dùng). Tổng bộ tiêu chí: 73 → 89. File zip đầy đủ kèm công cụ chính thức (`NPTconfig.xml.xml`, 2 script PowerShell thu log, `windows_hardening.cmd.txt`) cũng đã có trong `quy_dinh_ATTT/` để tra cứu, đúng tên được trích trong PL III.
6. **Mâu thuẫn thang đo mức độ.** Quy trình ICS v1.1 thật và checklist Excel thật đang dùng **ma trận rủi ro (Khả năng xảy ra × Tác động, điểm CVSS)** để xếp hạng phát hiện, KHÔNG dùng thang Nghiêm trọng/Nặng/Nhẹ như mục 7 — đây là bằng chứng thực tế củng cố việc mục 7/11 đã tự nhận bảng mức vi phạm là **đề xuất, chưa có mẫu chính thức**, cần ưu tiên xác nhận với Ban KHCN/ATTT trước khi dùng kết luận Đạt/Không đạt làm căn cứ chính thức.
7. **Checklist ATTT v1.0 (thật, 4 sheet) có nhiều mục kỹ thuật chi tiết hơn seed hiện tại** (73 mã ATTT-A..L): tắt IPv6, tắt AutoRun thiết bị ngoại vi, chặn Wifi từ màn hình khóa, bật audit log Event ID 4688 (ghi log command-line), kiểm tra toàn vẹn file hệ thống (DISM/sfc), thời hạn lưu log theo cấp độ (6 tháng cấp 4, 12 tháng cấp 5), kiểm kê tài sản tối đa 6 tháng/lần. **Đây là checklist audit hệ thống định kỳ, phạm vi rộng hơn "phương án thi công của đội công tác"** — khi bổ sung tiêu chí, chỉ nên lấy phần liên quan trực tiếp tới thao tác của đội công tác (USB, mã độc, cấu hình tạm thời khi thi công) vào nhóm B/E/F, không copy nguyên checklist audit hệ thống vào bộ tiêu chí phương án.
8. **Checklist ATTT cho switch/WAN chưa đọc được nội dung** — file thật tại PTC1 bị mã hóa, mật khẩu do NPTS giữ theo cam kết bảo mật với nhà thầu (đầu mối: CV Đỗ Tiến Hiệp). Cần xin lại checklist không mã hóa (hoặc mật khẩu) trước khi xây nhóm tiêu chí switch/WAN cho module CNTT/WAN ở mục 14 — hiện mục 14 chưa có dữ liệu thật cho phần này.

## 14. Lộ trình mở rộng (đề xuất): duyệt phương án kỹ thuật nâng cấp/sửa chữa/bảo dưỡng hệ thống thông tin, mạng WAN, CNTT

Đây là nghiệp vụ **khác phạm vi hiện tại** (hiện tại chỉ chấm ANM cho phương án thi công/biện pháp an toàn của đội công tác hiện trường, chủ yếu OT). Nghiệp vụ mới gần với "quản lý thay đổi hệ thống CNTT" (change management), gắn với các điều khoản QĐ 1936/QĐ-EVNNPT Điều 45–51, 11–12 và QĐ 1118 Điều 19–20 về thay đổi/bảo trì mà phần mềm hiện tại chưa khai thác hết — **các số điều/khoản dưới đây chưa được đối chiếu lại văn bản gốc một cách đầy đủ cho ngữ cảnh CNTT/WAN, chỉ là định hướng, cần rà soát trước khi gắn vào tiêu chí thật**.

**Quyết định kiến trúc:** KHÔNG chỉ thêm cột `LoaiHoSo` vào bảng `PhuongAn` hiện tại. Lý do: `PhuongAn.DoiCongTacId` là NOT NULL (phương án kỹ thuật do đơn vị gửi bằng công văn, không có "đội công tác" theo nghĩa hiện tại); hiện chỉ có 1 cấp duyệt trong khi thực tế là nhiều cấp (xem mục 13.1); kết luận khác nhau (Phê duyệt / Yêu cầu bổ sung / Không phê duyệt, khác Đạt/Không đạt). Thay vào đó: **tách module riêng, dùng chung phần lõi** (`TieuChi`, `VanBanQuyDinh`, `DonVi`, lịch sử/truy vết, bộ tính mức vi phạm).

**Bảng mới (đề xuất, chưa triển khai):**
- `HeThongThongTin` (Id, Ten, LoaiHeThong [WAN/CNTT/VienThong/OT], CapDoHTTT, ChuQuanDonViId, DonViVanHanhId) — danh mục hệ thống.
- `PhuongAnKyThuat` (Id, MaHoSo, DonViGuiId, SoCongVanDen, NgayCongVanDen, TenPhuongAn, LoaiThayDoi [NangCap/SuaChua/BaoDuong/KhanCap], HeThongId, MoTaTacDong, CuaSoBatDau/KetThuc, DowntimeDuKienPhut, MoiTruongKiemThu, KetQuaKiemThu, PhuongAnRollback, DieuKienKichHoatRollback, RTOPhut, RPOPhut, TrangThai).
- `PhuongAnKyThuat_AnhHuong` (hệ thống/đơn vị bị ảnh hưởng, đã thống nhất chưa, số văn bản thống nhất).
- `PhuongAnKyThuat_PheDuyet` (nhiều dòng = nhiều cấp duyệt: cấp duyệt, vai trò duyệt, đơn vị duyệt, người duyệt, kết quả, số công văn, ngày công văn, người ký, chức vụ, ý kiến).
- `QuyTrinhDuyet_CauHinh` (cấu hình số cấp duyệt bắt buộc theo loại thay đổi + cấp độ HTTT — lưu trong DB, không viết cứng trong code).
- `DanhGiaKyThuat`, `DanhGiaKyThuat_ChiTiet` (có cột chụp lại nội dung/điều khoản/mức tại thời điểm đánh giá — xem bài học ở mục 13 và phần sửa lỗi "biên bản tự đổi" đang xử lý trong v1).
- `TieuChi` thêm cột `PhamVi` (ThiCong / KyThuat / Chung) để phân biệt tiêu chí dùng cho module nào.

**Code theo đúng mẫu 4 file của dự án:** `PhuongAnKyThuatController` + `PhuongAnKyThuatModels` + `DataAccess` + `Views/PhuongAnKyThuat/*`; module `PheDuyet` (nhiều cấp) riêng; danh mục `HeThongThongTin` riêng; SP mới trong `database/` (không sửa các script đã chạy production, chỉ thêm script mới theo số thứ tự tiếp theo).

**Nhóm tiêu chí:**
- Tái dùng được: C (tài khoản), D (nhà thầu), E (mã độc/bản vá/firmware), G (dữ liệu), H (sao lưu — nâng thành nhóm trọng tâm cho hạ tầng CNTT/WAN), I (nhật ký), J (ứng phó sự cố), K (nhân sự), và phần kênh truyền ở mục 8.1 (QĐ 1936 Điều 11–12).
- Dùng một phần: A (đấu nối thiết bị mạng/WAN), B (laptop kỹ thuật), F (cửa sổ bảo trì, quy trình được Chủ quản HTTT thông qua).
- Cần thêm mới hoàn toàn (gắn `DeXuat = true` cho tới khi Ban KHCN/ATTT xác nhận điều khoản): đánh giá tác động/phạm vi ảnh hưởng; kiểm thử trước khi lên production; phương án rollback và điều kiện dừng; cửa sổ downtime và thông báo đơn vị bị ảnh hưởng; thẩm quyền phê duyệt nhiều cấp; nghiệm thu và cập nhật hồ sơ cấu hình sau thay đổi.

**Điều kiện tiên quyết trước khi làm module này:** vá xong các lỗi bảo mật/toàn vẹn dữ liệu của v1 đang được xử lý (phân quyền theo đơn vị bị thiếu ở một số controller, khóa hồ sơ khi đang đánh giá, giao dịch khi lưu chi tiết đánh giá, chụp lại mức vi phạm tại thời điểm duyệt) — module mới dùng chung lõi nên sẽ kế thừa đúng các lỗi đó nếu chưa sửa.

## 15. Spec Kit và quy trình phát triển chuyên nghiệp (2026-12-06)

Đã cài **GitHub Spec Kit** vào gốc dự án (`.specify/`, slash command `/speckit-constitution`, `/speckit-specify`, `/speckit-plan`, `/speckit-tasks`, `/speckit-implement`, `/speckit-analyze`, `/speckit-clarify`, `/speckit-checklist`, `/speckit-converge`) và đã `git init` (chưa commit gì — dự án trước đó không phải git repo nên không có cách nào diff để phát hiện lệch giữa các lần sửa).

**Giá trị thực tế hiện tại gần như bằng 0** — mới cài xong, `.specify/memory/constitution.md` vẫn là template mặc định, chưa viết `specs/` nào. Để không biến việc cài đặt thành hình thức:
- **Bắt buộc** chạy `/speckit-constitution` sớm, đưa vào tối thiểu các nguyên tắc đã có trong CLAUDE.md mục 3, 12: không dùng dịch vụ AI/cloud công cộng cho dữ liệu vận hành; không bịa điều khoản (không có căn cứ → gắn `DeXuat`); không tự kết luận "Đạt" khi thiếu thông tin; script database chỉ thêm file mới, không sửa lại script đã chạy; mẫu 4 file/module.
- **Không** chọn module CNTT/WAN (mục 14) làm module đầu tiên để thử Spec Kit — mục 14 còn quá nhiều điểm chưa xác nhận (checklist switch/WAN bị mã hóa — mục 13.8; số điều QĐ1936 cho CNTT/WAN chưa đối chiếu), đặc tả viết lúc này sẽ toàn `[NEEDS CLARIFICATION]` và dễ thành cái cớ code trước khi có đủ dữ liệu. **Nên** chạy thử `/speckit-specify` + `/speckit-plan` đầu tiên cho module nhỏ, có thật, phạm vi gọn hơn: pipeline trích xuất PDF/OCR (Giai đoạn 5, mục 10) — đã biết rõ 3 nhánh cần xử lý và đã có cổng PaddleOCR có sẵn.
- Dùng `/speckit-analyze` định kỳ để bắt tiếp các lệch giữa CLAUDE.md, schema thật và code thật (xem ví dụ cụ thể đã phát hiện ở mục 16 dưới).

**Drift đã phát hiện giữa CLAUDE.md / schema thật / code thật (cần soát tiếp, chưa sửa hết):**
- Mục 6 (mô hình dữ liệu) ghi `PhuongAn.FileDinhKem` — schema thật không có cột này, dùng bảng `PhuongAn_File` riêng. Mục 6 cũng chưa cập nhật `CoGiamSat`, các cột snapshot của `DanhGia_ChiTiet`, `LastModifiedAt` của `DanhGia`.
- Mục 8 chỉ liệt kê nhóm A–K nhưng DB đã seed cả **nhóm L** (`03_seed_tieuchi.sql`) — chưa có mô tả nhóm L trong CLAUDE.md.
- Mục 2 (bảng văn bản căn cứ) chưa liệt kê đủ các mã đã seed vào `VanBanQuyDinh`: `CV187_EVNNPT`, `CV3580_EVNNPT`, `QD1290_EVN`, `TCVN11930`, `QD696_EVN`, `TT31_2017`, `QD99_EVN` (xem mục 13.9–13.11 để biết chi tiết từng văn bản — mục 2 mới chỉ có 4 mã gốc).
- `01_schema.sql` dùng `DROP TABLE` không cảnh báo — **chạy lại script này trên DB production sẽ xóa sạch dữ liệu**, không chỉ là rủi ro lý thuyết của môi trường dev.
- README mục 4.1 vẫn ghi "73 tiêu chí" như một mốc đã kiểm thử — đã ghi chú thêm là mốc lịch sử, số hiện tại là 89 **chưa qua kiểm thử lại**.

## 16. Phản biện: mở rộng sang "phản biện/góp ý ATTT tự do" cho bất kỳ văn bản/công việc

Người dùng đặt câu hỏi phản biện (2026-12-06): phần mềm này có nên mở rộng để góp ý/phản biện về ATTT cho **bất kỳ văn bản hay nội dung công việc nào liên quan ATTT**, không chỉ riêng phương án thi công?

**Kết luận: KHÔNG làm theo hướng "góp ý/phản biện tự do".** Lý do:
- Đây là bài toán khác hẳn về bản chất so với phần còn lại của phần mềm: hiện tại là phân loại trong một tập **đóng** (73→89 tiêu chí cố định, kết quả đối chiếu được), còn "góp ý tự do" là sinh nội dung **mở** — lỗi chuyển từ "bỏ sót" sang "khẳng định sai nhưng nghe hợp lý", khó kiểm chứng hơn nhiều.
- Phá vỡ đúng nguyên tắc an toàn đang áp cho AI trong dự án này (`Services\OllamaAnmExtractor.cs`: "KHÔNG phải trợ lý tư vấn, không suy đoán, không rõ thì trả `KhongRo`") — "góp ý" bắt buộc phải suy đoán, hai nguyên tắc này loại trừ nhau.
- Bằng chứng ngay trong chính quá trình xây CLAUDE.md: đã có nhiều lần trích dẫn sai cần rút lại (ví dụ "2009/TB-A05-TTANMQG" ở mục 13.5, nhầm 1184 với 3580 ở mục 13.4) — do agent AI mạnh thực hiện. Model cục bộ nhỏ hơn (`qwen3.5:9b`) chạy cho người dùng cuối sẽ sai nhiều hơn, mà không có ai rà lại như cách CLAUDE.md đang được rà.
- Ngay cả bảng mức vi phạm hiện tại (mục 7) còn chưa được Ban KHCN/ATTT xác nhận — chưa có "chủ sở hữu nghiệp vụ" nào đứng tên chịu trách nhiệm nếu mở rộng sang góp ý cho hợp đồng, thiết kế hệ thống OT, v.v.

**Nếu sau này vẫn muốn làm**, phải là **tính năng tách biệt hoàn toàn** khỏi module chấm phương án, theo 1 trong 2 hướng hẹp (không phải "góp ý tự do"):
- (a) **Tra cứu quy định có trích dẫn** (RAG trên `quy_dinh_ATTT/`): chỉ trả lời bằng đoạn nguyên văn đã xác minh tồn tại trong văn bản, không tìm thấy thì từ chối trả lời — không suy luận ngoài văn bản.
- (b) **Thêm checklist có cấu trúc riêng cho từng loại văn bản** (ví dụ: hợp đồng nhà thầu → đối chiếu nhóm D; báo cáo sự cố → đối chiếu thời hạn báo cáo ở PL VI/Đ49) — vẫn là mở rộng checklist có tiêu chí cố định, không phải AI phản biện tự do.

**Điều kiện tối thiểu nếu triển khai (a) hoặc (b):** mọi trích dẫn phải được xác minh tự động là tồn tại nguyên văn trong bộ quy định đã đánh phiên bản (không có nguồn thì không xuất kết quả); chỉ nhận văn bản thuộc danh sách loại được phép; luôn gắn nhãn "gợi ý — cần chuyên gia ATTT xác nhận" kèm tên người xác nhận; không bao giờ dùng để tự động phê duyệt/từ chối hay ghi thẳng vào biên bản; có bộ đánh giá vàng đo tỷ lệ ảo giác trước khi phát hành; Ban KHCN/ATTT là chủ sở hữu nghiệp vụ; log đầy đủ nội dung gửi AI và phân quyền theo đơn vị. Chỉ bắt đầu sau khi đã xử lý xong các gap ở mục 13, 15.
