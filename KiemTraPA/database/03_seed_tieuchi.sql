/* =====================================================================
   03_seed_tieuchi.sql — Danh muc Tieu chi ANM/ATTT (Agent B)
   Nguon: CLAUDE.md muc 8 (Nhom A-K), muc 8.1 (QD1936 cao hon QD1118),
   muc 8.2 (thuc hanh TIER1). Chi tao du lieu vao bang dbo.TieuChi da co
   san trong database\01_schema.sql (BIGINT IDENTITY, cot DieuKienApDung
   la CSV tag: OT,NhaThau,TruyCapTuXa,USB - xem cach doc trong
   database\15_sp_danhgia.sql: sp_DanhGia_TieuChiApDung_GetByPhuongAnId,
   NULL/rong = luon ap dung, co tag thi ap dung khi khop IT NHAT 1 tag).
   KHONG tao/sua bang. Target: SQL Server 2016+.

   Nguyen tac tach tieu chi (atomic hoa):
   - Moi dong trong CLAUDE.md muc 8 goc gop nhieu y, ngan boi ';'. Moi y
     ngan boi ';' duoc tach thanh 1 tieu chi con, ma hoa ATTT-{Nhom}-{STT}.
   - Dong khong co ';' (chi co dau phay) giu nguyen la 1 tieu chi (tranh bia
     tach nho hon muc can thiet).
   - DieuKhoanCanCu cua tieu chi con = DieuKhoanCanCu cua dong goc (CLAUDE.md
     khong chia nho can cu theo tung y).
   - MucDoMacDinh la GOI Y suy tu bang phan loai de xuat o CLAUDE.md muc 7
     (chinh bang do da duoc CLAUDE.md ghi ro la de xuat, can Ban KHCN/ATTT
     xac nhan). Uu tien dung dung vi du CLAUDE.md da liet ke (vi du "thieu
     dau moi bao cao su co" -> Nhe; "Bo sung kich ban dung thao tac khi nghi
     bi tan cong" duoc liet ke duoi "Khuyen nghi" nen J-01/J-04 = KhuyenNghi,
     khong phai Nang/Nhe). Nguoi danh gia co the doi muc theo tung vu viec
     thuc te (DanhGia_ChiTiet.MucDo, khong sua TieuChi.MucDoMacDinh).
   - Nhom "L" (Vien thong va kenh truyen bao ve) la nhom MOI do nguoi viet
     seed nay dat ra, vi CLAUDE.md muc 8.1 co 1 dong (QD1936 Dieu 11, 12)
     khong thuoc nhom A-K nao. Noi dung tieu chi van lay nguyen tu quy dinh
     (khong bia), chi nhan nhom la tu dat - can Ban KHCN/ATTT xac nhan cach
     phan nhom nay khi dua vao dung chinh thuc.
   ===================================================================== */

SET NOCOUNT ON;
GO

-- ====================================================================
-- A. KET NOI MANG VA OT (can cu goc: Đ19 khoan 2,3; Đ18 khoan 2,3; PL III muc 1,2)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Có kết nối từ mạng ngoài vào OT không; nếu có, có phương án và phê duyệt của ĐVQLVH + Chủ quản HTTT"
-- Nguồn: CLAUDE.md mục 8, dòng "Kênh làm việc an toàn được giám sát; dữ liệu truyền một chiều/Replica" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "Không vừa nối mạng nội bộ vừa Internet"
-- Nguồn: CLAUDE.md mục 8, dòng "Không tự ý đấu nối thiết bị mạng, wifi, thiết bị phát sóng"
-- Nguồn: CLAUDE.md mục 8.1, dòng "Kết nối từ ngoài vào OT: thêm ý kiến chuyên môn của ĐVCT ANM&ATTT + văn bản phê duyệt của Chủ quản HTTT (Đ45.2)"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-A-01', N'A', N'Kết nối mạng và OT', N'Có kết nối từ mạng ngoài vào OT không; nếu có, phải có phương án và được phê duyệt của ĐVQLVH và Chủ quản HTTT', N'Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2', N'QD1118', N'NghiemTrong', 0, N'OT', 1),
(N'ATTT-A-02', N'A', N'Kết nối mạng và OT', N'Kênh làm việc an toàn được giám sát', N'Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2', N'QD1118', N'Nang', 0, N'OT', 2),
(N'ATTT-A-03', N'A', N'Kết nối mạng và OT', N'Dữ liệu truyền một chiều/Replica', N'Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2', N'QD1118', N'Nang', 0, N'OT', 3),
(N'ATTT-A-04', N'A', N'Kết nối mạng và OT', N'Không vừa nối mạng nội bộ vừa Internet', N'Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2', N'QD1118', N'NghiemTrong', 0, N'OT', 4),
(N'ATTT-A-05', N'A', N'Kết nối mạng và OT', N'Không tự ý đấu nối thiết bị mạng, wifi, thiết bị phát sóng', N'Đ19 khoản 2, 3; Đ18 khoản 2, 3; PL III mục 1, 2', N'QD1118', N'NghiemTrong', 0, N'OT', 5),
(N'ATTT-A-06', N'A', N'Kết nối mạng và OT', N'Kết nối từ ngoài vào OT phải có thêm ý kiến chuyên môn của ĐVCT ANM&ATTT và văn bản phê duyệt của Chủ quản HTTT', N'Đ45.2', N'QD1936', N'Nang', 0, N'OT', 6);
GO

-- ====================================================================
-- B. THIET BI, USB, MAY TINH (can cu goc: Đ19 khoan 4; Đ18 khoan 5; PL III muc 3)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "USB/thiết bị lưu trữ ngoài vào máy điều khiển OT có văn bản phê duyệt không"
-- Nguồn: CLAUDE.md mục 8, dòng "Máy tính kỹ thuật viên có đăng ký, phê duyệt, nhật ký"
-- Nguồn: CLAUDE.md mục 8, dòng "Cấm máy tính/thiết bị cá nhân vào OT"
-- Nguồn: CLAUDE.md mục 8, dòng "Máy tính tự trang bị vá lỗi, có phần mềm diệt mã độc"
-- Nguồn: CLAUDE.md mục 8, dòng "Thiết bị luân chuyển giữa nhiều trạm (kiểm soát riêng)"
-- Nguồn: CLAUDE.md mục 8.1, dòng "Cổng USB/Ethernet trên máy tính điều khiển OT: Vô hiệu hóa logic và niêm phong vật lý; khi cần dùng theo phương án do bộ phận chuyên trách ANM kiểm tra và Lãnh đạo đơn vị phê duyệt (Đ45.4)" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8.1, dòng "Máy tính KTV cấu hình/sao lưu OT: HĐH còn hỗ trợ, tắt dịch vụ không cần thiết, cất giữ nơi có khóa; nhật ký ghi kết quả kiểm tra ANM trước/sau sử dụng; lãnh đạo phụ trách ANM phê duyệt (Đ45.4b)" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8.1, dòng "Nhân viên bảo trì/nhà thầu/khách vào phòng máy TTĐK/TTGSVH/TBA: phải đăng ký, Lãnh đạo Đội truyền tải điện phê duyệt (Đ45.4đ)"
-- Nguồn: CLAUDE.md mục 8.1, dòng "Máy tính trong OT: cấm nối vào các mạng khác (Đ45.4c)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "USB/lưu trữ ngoài: phê duyệt văn bản, quét qua trạm làm sạch, ghi sổ, có người giám sát, mở/niêm phong lại cổng; không sạc điện thoại qua máy điều khiển (Slide 23,24,29)" (tách theo ';')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-01', N'B', N'Thiết bị, USB, máy tính', N'USB/thiết bị lưu trữ ngoài vào máy điều khiển OT phải có văn bản phê duyệt', N'Đ19 khoản 4; Đ18 khoản 5; PL III mục 3', N'QD1118', N'NghiemTrong', 0, N'USB,OT', 7),
(N'ATTT-B-02', N'B', N'Thiết bị, USB, máy tính', N'Máy tính kỹ thuật viên có đăng ký, phê duyệt, nhật ký', N'Đ19 khoản 4; Đ18 khoản 5; PL III mục 3', N'QD1118', N'Nang', 0, N'OT', 8),
(N'ATTT-B-03', N'B', N'Thiết bị, USB, máy tính', N'Cấm máy tính/thiết bị cá nhân vào OT', N'Đ19 khoản 4; Đ18 khoản 5; PL III mục 3', N'QD1118', N'NghiemTrong', 0, N'OT', 9),
(N'ATTT-B-04', N'B', N'Thiết bị, USB, máy tính', N'Máy tính tự trang bị vá lỗi, có phần mềm diệt mã độc', N'Đ19 khoản 4; Đ18 khoản 5; PL III mục 3', N'QD1118', N'Nang', 0, N'OT', 10),
(N'ATTT-B-05', N'B', N'Thiết bị, USB, máy tính', N'Thiết bị luân chuyển giữa nhiều trạm có kiểm soát riêng', N'Đ19 khoản 4; Đ18 khoản 5; PL III mục 3', N'QD1118', N'Nhe', 0, N'OT', 11),
(N'ATTT-B-06', N'B', N'Thiết bị, USB, máy tính', N'Cổng USB/Ethernet trên máy tính điều khiển OT: vô hiệu hóa logic VÀ niêm phong vật lý', N'Đ45.4', N'QD1936', N'Nang', 0, N'OT', 12),
(N'ATTT-B-07', N'B', N'Thiết bị, USB, máy tính', N'Khi cần dùng ngoại lệ cổng USB/Ethernet OT (sao lưu offline, điều tra số, kiểm tra ANM) phải theo phương án do bộ phận chuyên trách ANM kiểm tra và Lãnh đạo đơn vị phê duyệt', N'Đ45.4', N'QD1936', N'Nang', 0, N'OT', 13),
(N'ATTT-B-08', N'B', N'Thiết bị, USB, máy tính', N'Máy tính kỹ thuật viên dùng cấu hình/sao lưu OT: hệ điều hành còn được hỗ trợ, tắt dịch vụ không cần thiết, cất giữ nơi có khóa', N'Đ45.4b', N'QD1936', N'Nhe', 0, N'OT', 14),
(N'ATTT-B-09', N'B', N'Thiết bị, USB, máy tính', N'Nhật ký máy tính kỹ thuật viên ghi kết quả kiểm tra ANM trước/sau khi sử dụng', N'Đ45.4b', N'QD1936', N'Nhe', 0, N'OT', 15),
(N'ATTT-B-10', N'B', N'Thiết bị, USB, máy tính', N'Lãnh đạo phụ trách ANM phê duyệt việc sử dụng máy tính kỹ thuật viên cấu hình/sao lưu OT', N'Đ45.4b', N'QD1936', N'Nang', 0, N'OT', 16),
(N'ATTT-B-11', N'B', N'Thiết bị, USB, máy tính', N'Nhân viên bảo trì, nhà thầu, khách vào phòng máy TTĐK/TTGSVH/TBA phải đăng ký và được Lãnh đạo Đội truyền tải điện phê duyệt', N'Đ45.4đ', N'QD1936', N'Nang', 0, NULL, 17),
(N'ATTT-B-12', N'B', N'Thiết bị, USB, máy tính', N'Máy tính trong OT không được nối vào các mạng khác', N'Đ45.4c', N'QD1936', N'NghiemTrong', 0, N'OT', 18),
(N'ATTT-B-13', N'B', N'Thiết bị, USB, máy tính', N'USB/thiết bị lưu trữ ngoài: có văn bản phê duyệt, quét qua trạm làm sạch, ghi sổ, có người giám sát, mở rồi niêm phong lại cổng', N'Đ19 k4 đ(a); TIER1 Slide 23, 24, 29', N'QD1118+TIER1', N'Nang', 0, N'USB', 19),
(N'ATTT-B-14', N'B', N'Thiết bị, USB, máy tính', N'Không sạc điện thoại qua máy điều khiển', N'TIER1 Slide 23, 24, 29', N'TIER1', N'Nhe', 1, N'USB', 20);
GO

-- ====================================================================
-- C. TAI KHOAN VA TRUY CAP (can cu goc: Đ18 khoan 4, 5(h); Đ19 khoan 5; PL III muc 9)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Tài khoản định danh, phân quyền theo vai trò; không chia sẻ tài khoản đặc quyền" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "MFA cho tài khoản quản trị và truy cập từ xa (ApDung: TruyCapTuXa)"
-- Nguồn: CLAUDE.md mục 8, dòng "Mật khẩu đủ độ dài/phức tạp; đổi mật khẩu theo chu kỳ" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "Tài khoản nhà thầu có đăng ký, giới hạn phiên, thời gian, thiết bị; thu hồi sau khi xong việc (ApDung: NhaThau)" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8.1, dòng "Mật khẩu hệ thống viễn thông/CNTT: phân cấp mật khẩu 3 cấp... (Đ16)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Truy cập từ xa: chỉ qua kênh phê duyệt, có MFA, đúng thời gian đăng ký, cắt ngay khi xong (ApDung: TruyCapTuXa — Slide 24)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Tài khoản: mỗi người một tài khoản; không MFA thì mật khẩu tối thiểu 14 ký tự; khóa màn hình sau 05 phút (Slide 23,24,31)" (tách theo ';')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-C-01', N'C', N'Tài khoản và truy cập', N'Tài khoản định danh, phân quyền theo vai trò', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nang', 0, NULL, 21),
(N'ATTT-C-02', N'C', N'Tài khoản và truy cập', N'Không chia sẻ tài khoản đặc quyền', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'NghiemTrong', 0, NULL, 22),
(N'ATTT-C-03', N'C', N'Tài khoản và truy cập', N'MFA cho tài khoản quản trị và truy cập từ xa', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nang', 0, N'TruyCapTuXa', 23),
(N'ATTT-C-04', N'C', N'Tài khoản và truy cập', N'Mật khẩu đủ độ dài/phức tạp theo quy định', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nhe', 0, NULL, 24),
(N'ATTT-C-05', N'C', N'Tài khoản và truy cập', N'Đổi mật khẩu theo chu kỳ quy định', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nang', 0, NULL, 25),
(N'ATTT-C-06', N'C', N'Tài khoản và truy cập', N'Tài khoản nhà thầu có đăng ký, giới hạn phiên, thời gian, thiết bị', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nang', 0, N'NhaThau', 26),
(N'ATTT-C-07', N'C', N'Tài khoản và truy cập', N'Thu hồi tài khoản nhà thầu sau khi xong việc', N'Đ18 khoản 4, 5(h); Đ19 khoản 5; PL III mục 9', N'QD1118', N'Nang', 0, N'NhaThau', 27),
(N'ATTT-C-08', N'C', N'Tài khoản và truy cập', N'Mật khẩu hệ thống viễn thông/CNTT phân cấp 3 cấp theo vai trò (cấp 1: Phó Giám đốc/Trưởng-Phó Phòng ĐĐVT; cấp 2: đội kỹ thuật; cấp 3: đội vận hành)', N'Đ16', N'QD1936', N'Nang', 0, NULL, 28),
(N'ATTT-C-09', N'C', N'Tài khoản và truy cập', N'Truy cập từ xa chỉ qua kênh được phê duyệt, có MFA, đúng thời gian đăng ký, cắt ngay khi xong việc', N'TIER1 Slide 24', N'TIER1', N'Nang', 1, N'TruyCapTuXa', 29),
(N'ATTT-C-10', N'C', N'Tài khoản và truy cập', N'Mỗi người một tài khoản, không dùng chung', N'TIER1 Slide 23, 24, 31', N'TIER1', N'Nang', 1, NULL, 30),
(N'ATTT-C-11', N'C', N'Tài khoản và truy cập', N'Không có MFA thì mật khẩu tối thiểu 14 ký tự', N'Đ18 k5 đ(h); TIER1 Slide 23, 24, 31', N'QD1118+TIER1', N'Nhe', 0, NULL, 31),
(N'ATTT-C-12', N'C', N'Tài khoản và truy cập', N'Khóa màn hình sau 05 phút không hoạt động', N'Đ18 k5 đ(i); QD1290_EVN PL muc II.7; TIER1 Slide 23, 24, 31', N'QD1118+QD1290_EVN+TIER1', N'Nhe', 0, NULL, 32);
GO

-- ====================================================================
-- D. NHA THAU, DOI TAC (can cu goc: Đ11 khoan 1; Đ13 khoan 3; Đ19 khoan 6; Đ16 khoan 4)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Cam kết bảo mật; điều khoản ANM trong hợp đồng" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "Thao tác qua máy trung gian có kiểm soát đặc quyền; giám sát liên tục" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "Nhật ký giám sát ghi thông tin đối tác, thời gian, dịch vụ"
-- Nguồn: CLAUDE.md mục 8.1, dòng "Nhà thầu/đối tác thao tác OT: Lãnh đạo phụ trách ANM phê duyệt nội dung trước khi cài đặt/cập nhật/cấu hình; đơn vị cử cán bộ giám sát, ghi nhật ký quá trình (Đ45.6)" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8.2, dòng "Nhà thầu/laptop bảo trì: phiếu công tác, qua máy trung gian, ca trực giám sát suốt thời gian, ghi sổ thiết bị mang vào/ra (Slide 24)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Sau thi công: thu hồi quyền truy cập/thông tin/dữ liệu đã cấp đối tác; rà soát tài khoản nhà thầu sau mỗi đợt bảo trì; cập nhật hồ sơ cấu hình đã thay đổi (Slide 25)" (tách theo ';', phần "cập nhật hồ sơ cấu hình" đưa vào nhóm F)
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-D-01', N'D', N'Nhà thầu, đối tác', N'Cam kết bảo mật của nhà thầu/đối tác', N'Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4', N'QD1118', N'Nang', 0, N'NhaThau', 33),
(N'ATTT-D-02', N'D', N'Nhà thầu, đối tác', N'Điều khoản ANM trong hợp đồng với nhà thầu/đối tác', N'Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4', N'QD1118', N'Nhe', 0, N'NhaThau', 34),
(N'ATTT-D-03', N'D', N'Nhà thầu, đối tác', N'Nhà thầu/đối tác thao tác qua máy trung gian có kiểm soát đặc quyền', N'Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4', N'QD1118', N'Nang', 0, N'NhaThau', 35),
(N'ATTT-D-04', N'D', N'Nhà thầu, đối tác', N'Giám sát liên tục khi nhà thầu/đối tác thao tác', N'Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4', N'QD1118', N'Nang', 0, N'NhaThau', 36),
(N'ATTT-D-05', N'D', N'Nhà thầu, đối tác', N'Nhật ký giám sát ghi thông tin đối tác, thời gian, dịch vụ', N'Đ11 khoản 1; Đ13 khoản 3; Đ19 khoản 6; Đ16 khoản 4', N'QD1118', N'Nhe', 0, N'NhaThau', 37),
(N'ATTT-D-06', N'D', N'Nhà thầu, đối tác', N'Lãnh đạo phụ trách ANM phê duyệt nội dung trước khi nhà thầu cài đặt/cập nhật/cấu hình OT', N'Đ45.6', N'QD1936', N'Nang', 0, N'NhaThau', 38),
(N'ATTT-D-07', N'D', N'Nhà thầu, đối tác', N'Đơn vị cử cán bộ giám sát nhà thầu và ghi nhật ký quá trình', N'Đ45.6', N'QD1936', N'Nhe', 0, N'NhaThau', 39),
(N'ATTT-D-08', N'D', N'Nhà thầu, đối tác', N'Nhà thầu/laptop bảo trì có phiếu công tác, thao tác qua máy trung gian, ca trực giám sát suốt thời gian làm việc, ghi sổ thiết bị mang vào/ra', N'TIER1 Slide 24', N'TIER1', N'Nang', 1, N'NhaThau', 40),
(N'ATTT-D-09', N'D', N'Nhà thầu, đối tác', N'Sau thi công, thu hồi quyền truy cập, thông tin, dữ liệu đã cấp cho đối tác', N'TIER1 Slide 25', N'TIER1', N'Nang', 1, N'NhaThau', 41),
(N'ATTT-D-10', N'D', N'Nhà thầu, đối tác', N'Rà soát tài khoản nhà thầu sau mỗi đợt bảo trì', N'TIER1 Slide 25', N'TIER1', N'Nhe', 1, N'NhaThau', 42);
GO

-- ====================================================================
-- E. MA DOC, FILE, FIRMWARE (can cu goc: Đ19 khoan 7; Đ18 khoan 5)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Quét mã độc file trước khi chép vào hệ thống điều khiển"
-- Nguồn: CLAUDE.md mục 8, dòng "Rà quét firmware trước cập nhật"
-- Nguồn: CLAUDE.md mục 8, dòng "Nguồn phần mềm/bản vá hợp lệ"
-- Nguồn: CLAUDE.md mục 8.1, dòng "Phần mềm trước khi cài đặt: kiểm tra, dò quét mã độc phần mềm trước khi cài đặt; cập nhật IoC; EDR cho HTTT quan trọng (Đ45.7, Đ51)" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8.2, dòng "Firmware: rà quét trước khi nạp; phương án cập nhật được Chủ quản HTTT thông qua (Slide 23,29)" (tách theo ';')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-01', N'E', N'Mã độc, file, firmware', N'Quét mã độc file trước khi chép vào hệ thống điều khiển', N'Đ19 khoản 7; Đ18 khoản 5', N'QD1118', N'Nang', 0, NULL, 43),
(N'ATTT-E-02', N'E', N'Mã độc, file, firmware', N'Rà quét firmware trước cập nhật', N'Đ19 khoản 7; Đ18 khoản 5', N'QD1118', N'Nang', 0, NULL, 44),
(N'ATTT-E-03', N'E', N'Mã độc, file, firmware', N'Nguồn phần mềm/bản vá hợp lệ', N'Đ19 khoản 7; Đ18 khoản 5', N'QD1118', N'Nhe', 0, NULL, 45),
(N'ATTT-E-04', N'E', N'Mã độc, file, firmware', N'Kiểm tra, dò quét mã độc phần mềm trước khi cài đặt', N'Đ45.7, Đ51', N'QD1936', N'Nang', 0, NULL, 46),
(N'ATTT-E-05', N'E', N'Mã độc, file, firmware', N'Cập nhật IoC (chỉ dấu xâm nhập - Indicator of Compromise)', N'Đ45.7, Đ51', N'QD1936', N'Nhe', 0, NULL, 47),
(N'ATTT-E-06', N'E', N'Mã độc, file, firmware', N'Trang bị/kích hoạt EDR cho HTTT quan trọng', N'Đ45.7, Đ51', N'QD1936', N'Nang', 0, NULL, 48),
(N'ATTT-E-07', N'E', N'Mã độc, file, firmware', N'Rà quét firmware trước khi nạp', N'TIER1 Slide 23, 29', N'TIER1', N'Nang', 1, NULL, 49),
(N'ATTT-E-08', N'E', N'Mã độc, file, firmware', N'Phương án cập nhật firmware được Chủ quản HTTT thông qua', N'TIER1 Slide 23, 29', N'TIER1', N'Nang', 1, NULL, 50);
GO

-- ====================================================================
-- F. BAO TRI, THAY DOI (can cu goc: Đ19 khoan 1, 8; Đ20 khoan 7; PL III muc 3, 5)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Làm trong kế hoạch dừng máy/cửa sổ bảo trì đã duyệt"
-- Nguồn: CLAUDE.md mục 8, dòng "Theo quy trình hãng hoặc phương án kỹ thuật đã được Chủ quản HTTT thông qua"
-- Nguồn: CLAUDE.md mục 8, dòng "Không tự ý đổi cấu hình, trạng thái, dữ liệu, kết nối"
-- Nguồn: CLAUDE.md mục 8, dòng "Kiểm thử ANM ưu tiên môi trường mô phỏng/ngoại tuyến"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Không tự chạy công cụ quét chủ động (Nmap, script OT) vào thiết bị điều khiển (có thể làm treo thiết bị) (Slide 17)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "...cập nhật hồ sơ cấu hình đã thay đổi (Slide 25)" (phần tách từ dòng "Sau thi công" của nhóm D)
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-F-01', N'F', N'Bảo trì, thay đổi', N'Làm trong kế hoạch dừng máy/cửa sổ bảo trì đã duyệt', N'Đ19 khoản 1, 8; Đ20 khoản 7; PL III mục 3, 5', N'QD1118', N'Nang', 0, NULL, 51),
(N'ATTT-F-02', N'F', N'Bảo trì, thay đổi', N'Theo quy trình hãng hoặc phương án kỹ thuật đã được Chủ quản HTTT thông qua', N'Đ19 khoản 1, 8; Đ20 khoản 7; PL III mục 3, 5', N'QD1118', N'Nang', 0, NULL, 52),
(N'ATTT-F-03', N'F', N'Bảo trì, thay đổi', N'Không tự ý đổi cấu hình, trạng thái, dữ liệu, kết nối', N'Đ19 khoản 1, 8; Đ20 khoản 7; PL III mục 3, 5', N'QD1118', N'NghiemTrong', 0, NULL, 53),
(N'ATTT-F-04', N'F', N'Bảo trì, thay đổi', N'Kiểm thử ANM ưu tiên môi trường mô phỏng/ngoại tuyến', N'Đ19 khoản 1, 8; Đ20 khoản 7; PL III mục 3, 5', N'QD1118', N'Nang', 0, NULL, 54),
(N'ATTT-F-05', N'F', N'Bảo trì, thay đổi', N'Không tự chạy công cụ quét chủ động (Nmap, script OT) vào thiết bị điều khiển', N'TIER1 Slide 17', N'TIER1', N'Nang', 1, N'OT', 55),
(N'ATTT-F-06', N'F', N'Bảo trì, thay đổi', N'Cập nhật hồ sơ cấu hình đã thay đổi sau thi công', N'TIER1 Slide 25', N'TIER1', N'Nhe', 1, NULL, 56);
GO

-- ====================================================================
-- G. DU LIEU (can cu goc: Đ16; PL III muc 8, 10, 12; Đ18 khoan 5(d))
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Dữ liệu vận hành, cấu hình, bản ghi sự cố (COMTRADE…) không đưa ra ngoài"
-- Nguồn: CLAUDE.md mục 8, dòng "Không lên AI/đám mây công cộng, không gửi qua Zalo/Viber"
-- Nguồn: CLAUDE.md mục 8, dòng "Mã hóa tệp nhạy cảm"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-01', N'G', N'Dữ liệu', N'Dữ liệu vận hành, cấu hình, bản ghi sự cố (COMTRADE…) không đưa ra ngoài', N'Đ16; PL III mục 8, 10, 12; Đ18 khoản 5(đ)', N'QD1118', N'Nang', 0, NULL, 57),
(N'ATTT-G-02', N'G', N'Dữ liệu', N'Không lên AI/đám mây công cộng, không gửi qua Zalo/Viber', N'Đ16; PL III mục 8, 10, 12; Đ18 khoản 5(đ)', N'QD1118', N'NghiemTrong', 0, NULL, 58),
(N'ATTT-G-03', N'G', N'Dữ liệu', N'Mã hóa tệp nhạy cảm', N'Đ16; PL III mục 8, 10, 12; Đ18 khoản 5(đ)', N'QD1118', N'Nhe', 0, NULL, 59);
GO

-- ====================================================================
-- H. SAO LUU VA KHOI PHUC (can cu goc: Đ16; PL V muc 1, 2, 4)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Có sao lưu cấu hình/dữ liệu trước khi tác động"
-- Nguồn: CLAUDE.md mục 8, dòng "Phương án khôi phục, tiêu chí RTO/RPO nếu áp dụng"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-H-01', N'H', N'Sao lưu và khôi phục', N'Có sao lưu cấu hình/dữ liệu trước khi tác động', N'Đ16; PL V mục 1, 2, 4', N'QD1118', N'Nang', 0, NULL, 60),
(N'ATTT-H-02', N'H', N'Sao lưu và khôi phục', N'Phương án khôi phục, tiêu chí RTO/RPO nếu áp dụng', N'Đ16; PL V mục 1, 2, 4', N'QD1118', N'Nang', 0, NULL, 61);
GO

-- ====================================================================
-- I. GIAM SAT VA NHAT KY (can cu goc: Đ19 khoan 6; Đ22; Đ18 khoan 4(d))
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Hoạt động đội công tác được ghi nhật ký; có người giám sát" (tách theo ';')
-- Nguồn: CLAUDE.md mục 8, dòng "Thông báo SOC/đầu mối ANM trước khi thực hiện (theo yêu cầu nội bộ, cần xác nhận)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Bàn giao ca: ghi nhận thiết bị lạ, thay đổi cấu hình trong ca, nhà thầu/truy cập từ xa đang mở hoặc theo lịch (Slide 25,31)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Đối chiếu lịch: hoạt động của đội công tác phải khớp lịch bảo trì/lịch nhà thầu để ca giám sát ANM xác minh được cảnh báo (Slide 17,30)"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-I-01', N'I', N'Giám sát và nhật ký', N'Hoạt động đội công tác được ghi nhật ký', N'Đ19 khoản 6; Đ22; Đ18 khoản 4(d)', N'QD1118', N'Nhe', 0, NULL, 62),
(N'ATTT-I-02', N'I', N'Giám sát và nhật ký', N'Có người giám sát', N'Đ19 khoản 6; Đ22; Đ18 khoản 4(d)', N'QD1118', N'Nang', 0, NULL, 63),
(N'ATTT-I-03', N'I', N'Giám sát và nhật ký', N'Thông báo SOC/đầu mối ANM trước khi thực hiện (theo yêu cầu nội bộ, cần xác nhận)', N'Đ19 khoản 6; Đ22; Đ18 khoản 4(d)', N'QD1118', N'Nhe', 1, NULL, 64),
(N'ATTT-I-04', N'I', N'Giám sát và nhật ký', N'Bàn giao ca ghi nhận thiết bị lạ, thay đổi cấu hình trong ca, nhà thầu/truy cập từ xa đang mở hoặc theo lịch', N'TIER1 Slide 25, 31', N'TIER1', N'Nhe', 1, NULL, 65),
(N'ATTT-I-05', N'I', N'Giám sát và nhật ký', N'Đối chiếu lịch: hoạt động của đội công tác phải khớp lịch bảo trì/lịch nhà thầu để ca giám sát ANM xác minh được cảnh báo', N'TIER1 Slide 17, 30', N'TIER1', N'Nhe', 1, NULL, 66);
GO

-- ====================================================================
-- J. UNG PHO SU CO (can cu goc: Đ24; PL IV, VI; NguonApDung "QD1118+TIER1" theo chi dinh CLAUDE.md)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Có kịch bản khi nghi ngờ bị tấn công: dừng thao tác, không tắt/khởi động lại máy, không xóa log, không tự cắm thiết bị kiểm tra"
--   (Luu y: CLAUDE.md muc 7 liet ke chinh vi du nay ("Bổ sung kịch bản dừng thao tác khi nghi bị tấn công")
--    duoi hang "Khuyến nghị" - nen MucDoMacDinh o day lay theo Khuyến nghị, khong phai Nang/Nhe.)
-- Nguồn: CLAUDE.md mục 8, dòng "Báo cáo khẩn ≤15 phút với sự cố Nặng/Nghiêm trọng"
--   (Luu y: muc 7 liet ke "thiếu đầu mối báo cáo sự cố" la vi du muc Nhẹ, nen lay MucDoMacDinh = Nhe.)
-- Nguồn: CLAUDE.md mục 8.1, dòng "Thời hạn báo cáo sự cố ANM: SCANM_01 ngay lập tức, SCANM_02 ≤15 phút, SCANM_03 ≤30 phút, báo cáo kết thúc ≤01 ngày (Đ49)"
-- Nguồn: CLAUDE.md mục 8.2, dòng "Kịch bản khi nghi bị tấn công: báo trưởng ca và Điều hành cơ sở, giữ nguyên log/bằng chứng, không tự tắt/khởi động lại, không cắm thiết bị kiểm tra, không gửi log qua Zalo/Viber (Slide 20)"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-J-01', N'J', N'Ứng phó sự cố', N'Có kịch bản khi nghi ngờ bị tấn công: dừng thao tác, không tắt/khởi động lại máy, không xóa log, không tự cắm thiết bị kiểm tra', N'Đ24; PL IV, VI', N'QD1118+TIER1', N'KhuyenNghi', 0, NULL, 67),
(N'ATTT-J-02', N'J', N'Ứng phó sự cố', N'Báo cáo khẩn trong vòng 15 phút đối với sự cố mức Nặng/Nghiêm trọng', N'Đ24; PL IV, VI', N'QD1118+TIER1', N'Nhe', 0, NULL, 68),
(N'ATTT-J-03', N'J', N'Ứng phó sự cố', N'Thời hạn báo cáo sự cố ANM: SCANM_01 ngay lập tức, SCANM_02 trong vòng 15 phút, SCANM_03 trong vòng 30 phút, báo cáo kết thúc trong vòng 01 ngày', N'Đ49', N'QD1936', N'Nhe', 0, NULL, 69),
(N'ATTT-J-04', N'J', N'Ứng phó sự cố', N'Khi nghi bị tấn công: báo trưởng ca và Điều hành cơ sở, giữ nguyên log/bằng chứng, không tự tắt/khởi động lại, không cắm thiết bị kiểm tra, không gửi log qua Zalo/Viber', N'TIER1 Slide 20', N'TIER1', N'KhuyenNghi', 1, NULL, 70);
GO

-- ====================================================================
-- K. NHAN SU (can cu goc: Đ9, 10, 11)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8, dòng "Nhân sự được đào tạo ANM"
-- Nguồn: CLAUDE.md mục 8, dòng "Vị trí tiếp xúc dữ liệu nhạy cảm đã ký cam kết"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-K-01', N'K', N'Nhân sự', N'Nhân sự được đào tạo ANM', N'Đ9, 10, 11', N'QD1118', N'Nang', 0, NULL, 71),
(N'ATTT-K-02', N'K', N'Nhân sự', N'Vị trí tiếp xúc dữ liệu nhạy cảm đã ký cam kết', N'Đ9, 10, 11', N'QD1118', N'Nhe', 0, NULL, 72);
GO

-- ====================================================================
-- L. VIEN THONG VA KENH TRUYEN BAO VE (nhom moi - xem ghi chu dau file)
-- ====================================================================
-- Nguồn: CLAUDE.md mục 8.1, dòng "Công tác ảnh hưởng đơn vị khác / kênh truyền bảo vệ đường dây: đăng ký công tác kế hoạch trước; thống nhất với đơn vị quản lý thiết bị bị ảnh hưởng; cô lập bảo vệ với Trung tâm điều độ trước khi thao tác, chỉ thao tác sau khi được thông báo, nghiệm thu kênh truyền sau khi xong (Đ11, Đ12)"
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-L-01', N'L', N'Viễn thông và kênh truyền bảo vệ', N'Công tác ảnh hưởng đơn vị khác/kênh truyền bảo vệ đường dây: đăng ký kế hoạch trước, thống nhất với đơn vị quản lý thiết bị bị ảnh hưởng, cô lập bảo vệ với Trung tâm điều độ trước khi thao tác, nghiệm thu kênh truyền sau khi xong', N'Đ11, Đ12', N'QD1936', N'Nang', 0, NULL, 73);
GO

PRINT N'03_seed_tieuchi.sql: Da seed 73 tieu chi (Nhom A-L).';
GO
