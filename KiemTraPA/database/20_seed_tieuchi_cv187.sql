/* =====================================================================
   20_seed_tieuchi_cv187.sql — Bo sung tieu chi tu Phu luc II va III cua
   Cong van 187/EVNNPT-VTCNTT+KT (V/v tang cuong bao mat cho HTTT quan
   trong cua EVNNPT), da seed vao dbo.VanBanQuyDinh ma 'CV187_EVNNPT'
   trong 04_seed_vanban.sql.

   Nguon: CLAUDE.md muc 13.11. Phu luc III "Huong dan kiem tra, cau hinh
   may tinh truoc khi ket noi vao he thong dieu khien TBA (khi thuc hien
   cong tac theo phuong an thi cong)" dung dung pham vi phan mem nay.
   Phu luc II "Huong dan cach thuc copy du lieu ra mang ngoai phuc vu
   bao cao, nghien cuu, phan tich" bo sung nhom G.

   Tiep noi danh so ThuTu tu 74 (03_seed_tieuchi.sql da dung het den 73).
   Dung IF NOT EXISTS theo tung dong (khac 03_seed_tieuchi.sql khong co
   guard) vi day la script bo sung chay sau tren DB da co du lieu goc,
   co the chay lai an toan. KHONG tao/sua bang dbo.TieuChi.
   Target: SQL Server 2016+.
   ===================================================================== */

SET NOCOUNT ON;
GO

-- ====================================================================
-- B. THIET BI, USB, MAY TINH — bo sung tu PL III CV187 (chuan bi, tat
-- wifi, cau hinh firewall theo phuong an, doi chieu MAC, don dep sau khi lam)
-- ====================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-B-15')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-15', N'B', N'Thiết bị, USB, máy tính', N'Chuẩn bị USB lưu công cụ kiểm tra và kết quả thu thập; khuyến khích dùng thẻ nhớ SD có khóa Read-Only, chuyển sang Read-only khi kết nối vào máy cần kiểm tra', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'KhuyenNghi', 0, N'USB,OT', 74);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-B-16')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-16', N'B', N'Thiết bị, USB, máy tính', N'Tắt kết nối mạng không dây (wifi) của máy tính trước khi kết nối vào hệ thống điều khiển TBA', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 75);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-B-17')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-17', N'B', N'Thiết bị, USB, máy tính', N'Cấu hình mạng có dây cho máy tính làm việc: chỉ bật Firewall mở đúng dịch vụ đã liệt kê trong phương án thi công, không khai báo DNS Server và Gateway/Router', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 76);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-B-18')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-18', N'B', N'Thiết bị, USB, máy tính', N'Đối chiếu địa chỉ MAC của card mạng máy tính làm việc với hồ sơ đăng ký trước khi kết nối vào hệ thống điều khiển TBA', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 77);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-B-19')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-B-19', N'B', N'Thiết bị, USB, máy tính', N'Sau khi hoàn tất công tác: gỡ dịch vụ giám sát tạm thời đã cài trên máy tính làm việc, thu thập và gửi log về bộ phận VTCNTT của đơn vị, so sánh sự kiện từ lúc bắt đầu đến lúc kết thúc công tác để rà soát bất thường, ghi chép thời điểm kết thúc công tác', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 78);
GO

-- ====================================================================
-- E. MA DOC, FILE, FIRMWARE — bo sung tu PL III CV187 (quet/kiem tra
-- may tinh truoc khi ket noi vao OT, bang cong cu da duoc EVNNPT huong dan)
-- ====================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-09')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-09', N'E', N'Mã độc, file, firmware', N'Quét mã độc toàn bộ máy tính bằng phần mềm diệt mã độc cập nhật mới nhất trước khi kết nối vào hệ thống điều khiển TBA', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 79);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-10')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-10', N'E', N'Mã độc, file, firmware', N'Kiểm tra các tiến trình đang chạy trên máy tính làm việc bằng công cụ chuyên dụng (đường dẫn file, chữ ký điện tử, đối chiếu hash/chữ ký trên VirusTotal — CHỈ tra cứu hash, KHÔNG tải file lên VirusTotal để tránh lộ dữ liệu) trước khi kết nối vào hệ thống điều khiển', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 80);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-11')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-11', N'E', N'Mã độc, file, firmware', N'Rà soát các chương trình tự động khởi chạy trên máy tính làm việc để phát hiện chương trình bất thường (đường dẫn lạ, không có chữ ký số, tra hash bị báo mã độc trên VirusTotal — CHỈ tra cứu hash, KHÔNG tải file lên, dòng lệnh bất thường) trước khi kết nối vào hệ thống điều khiển', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 81);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-12')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-12', N'E', N'Mã độc, file, firmware', N'Kiểm tra các tiến trình đang kết nối mạng trên máy tính làm việc để phát hiện tiến trình lạ hoặc dịch vụ bất thường trước khi kết nối vào hệ thống điều khiển', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 82);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-13')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-13', N'E', N'Mã độc, file, firmware', N'Kiểm tra file ẩn và file hệ thống trong thư mục chứa công cụ thực hiện công tác để phát hiện file lạ trước khi kết nối vào hệ thống điều khiển', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 83);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-E-14')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-E-14', N'E', N'Mã độc, file, firmware', N'Kiểm tra Event Viewer (log hệ thống, log PowerShell) trên máy tính làm việc để phát hiện tiến trình tắt bất thường hoặc lệnh bất thường trước khi kết nối vào hệ thống điều khiển', N'PL III CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 84);
GO

-- ====================================================================
-- G. DU LIEU — bo sung tu PL II CV187 (trich xuat du lieu OT ra ngoai
-- qua may tinh trung gian, khong dung lai cho ca nhan de kien)
-- ====================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-G-04')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-04', N'G', N'Dữ liệu', N'Trích xuất dữ liệu từ hệ thống điều khiển TBA ra ngoài phải qua máy tính trung gian chạy hệ điều hành khác với máy nguồn, đặt IP tĩnh, có dịch vụ SFTP, có ổ ghi DVD/CD, cài phần mềm diệt mã độc cập nhật đầy đủ', N'PL II CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 85);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-G-05')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-05', N'G', N'Dữ liệu', N'Khi máy tính trung gian kết nối trực tiếp vào máy chứa dữ liệu, phải cô lập máy chứa dữ liệu và đấu cáp chéo trực tiếp giữa 2 máy', N'PL II CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nang', 0, N'OT', 86);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-G-06')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-06', N'G', N'Dữ liệu', N'Khi trích xuất dữ liệu từ hệ thống điều khiển TBA ra ngoài theo quy trình PL II, dữ liệu phải được máy chứa dữ liệu chủ động đẩy lên máy tính trung gian qua SFTP, không cho máy tính trung gian chủ động lấy dữ liệu về', N'PL II CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 87);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-G-07')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-07', N'G', N'Dữ liệu', N'Khi cần mang dữ liệu đã trích xuất từ máy tính trung gian (theo quy trình PL II) ra ngoài, ghi ra CD/DVD trắng thay vì USB — không áp dụng cho việc dùng USB đã được phê duyệt theo ATTT-B-01/B-13', N'PL II CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 88);

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE Ma = N'ATTT-G-08')
INSERT INTO dbo.TieuChi (Ma, Nhom, TenNhom, NoiDung, DieuKhoanCanCu, NguonApDung, MucDoMacDinh, DeXuat, DieuKienApDung, ThuTu) VALUES
(N'ATTT-G-08', N'G', N'Dữ liệu', N'Sau khi hoàn tất trích xuất dữ liệu theo quy trình PL II, xóa cấu hình IP/Gateway và tắt dịch vụ SFTP trên máy tính trung gian', N'PL II CV187/EVNNPT-VTCNTT+KT', N'CV187_EVNNPT', N'Nhe', 0, N'OT', 89);
GO

-- Danh dau 16 tieu chi moi la PhienBan 2, de DanhGia.PhienBanTieuChi (= MAX(PhienBan)
-- cua tieu chi dang hieu luc, xem DanhGiaController.cs) phan biet duoc danh gia lam
-- TRUOC script nay (PhienBanTieuChi=1, chi co 73 tieu chi) voi danh gia lam SAU
-- (PhienBanTieuChi=2, co du 89 tieu chi) - truoc khi sua, ca 2 deu ghi PhienBan=1
-- (mac dinh cua bang) nen khong the phan biet, mat kha nang truy vet.
UPDATE dbo.TieuChi SET PhienBan = 2
WHERE Ma IN (N'ATTT-B-15', N'ATTT-B-16', N'ATTT-B-17', N'ATTT-B-18', N'ATTT-B-19',
             N'ATTT-E-09', N'ATTT-E-10', N'ATTT-E-11', N'ATTT-E-12', N'ATTT-E-13', N'ATTT-E-14',
             N'ATTT-G-04', N'ATTT-G-05', N'ATTT-G-06', N'ATTT-G-07', N'ATTT-G-08')
  AND PhienBan = 1;
GO

PRINT N'20_seed_tieuchi_cv187.sql: Da bo sung 16 tieu chi (ATTT-B-15..19, ATTT-E-09..14, ATTT-G-04..08) tu PL II/III cong van 187/EVNNPT-VTCNTT+KT, PhienBan=2. Tong so tieu chi tu 73 len 89.';
GO
