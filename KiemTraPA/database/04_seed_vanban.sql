/* =====================================================================
   04_seed_vanban.sql — Danh muc Van ban quy dinh (Agent B)
   Nguon: CLAUDE.md muc 2. Bang dbo.VanBanQuyDinh da co san (BIGINT IDENTITY,
   DuongDanFile NVARCHAR(1000)). KHONG tao/sua bang.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'QD1118')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'QD1118', N'Quy định bảo đảm An ninh mạng của EVN', N'1118/QĐ-EVN', '2026-09-27', N'quy_dinh_ATTT\2026.09.26 Quy dinh bao dam ANM cua EVN 2026_FN3.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'QD1936')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'QD1936', N'Quy định VT-CNTT-TĐH-ANM của EVNNPT', N'1936/QĐ-EVNNPT', '2025-10-01', N'quy_dinh_ATTT\1936.QĐ-EVNNPT. Quy định VT- CNTT- TĐH- ANM EVNNPT (final).pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'CV5808')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'CV5808', N'Văn bản hướng dẫn áp dụng QĐ 1118 tại EVNNPT', N'5808/EVNNPT-KHCN', NULL, N'quy_dinh_ATTT\20261016_CV_huong_dan_ap_dung_QD_1118_EVN_v6.docx');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'TIER1')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'TIER1', N'Đào tạo An ninh mạng cho lực lượng trực ca Tier 1 (EVNNPT)', NULL, NULL, N'quy_dinh_ATTT\Đào tạo An ninh mạng cho lực lượng trực ca - Tier 1.pptx');
END

/* Bo sung tu kho tham khao noi bo PTC1 (CLAUDE.md muc 13.9-13.11), copy vao quy_dinh_ATTT\ ngay 2026-12-06 */

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'QD1290_EVN')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'QD1290_EVN', N'Bộ quy tắc cấu hình An toàn thông tin của EVN', N'1290/QĐ-EVN', NULL, N'quy_dinh_ATTT\1290_EVN.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'TCVN11930')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'TCVN11930', N'Công nghệ thông tin - Các kỹ thuật an toàn - Yêu cầu cơ bản về an toàn hệ thống thông tin theo cấp độ', N'TCVN 11930:2017', NULL, N'quy_dinh_ATTT\TCVN 11930-2017 Công nghệ thông tin-Các kỹ thuật an toàn-Yêu cầu cơ bản về an toàn hệ thống thông tin theo cấp độ.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'QD696_EVN')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'QD696_EVN', N'Quy định công tác Viễn thông, CNTT và Tự động hóa của EVN', N'696/QĐ-EVN', NULL, N'quy_dinh_ATTT\696 Quy định công tác VT CNTT và TĐH.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'TT31_2017')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'TT31_2017', N'Thông tư hướng dẫn đánh giá An toàn thông tin', N'31/2017/TT-BTTTT', NULL, N'quy_dinh_ATTT\thong-tu-31-2017-tt-btttt-bo-thong-tin-va-truyen-thong.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'QD99_EVN')
BEGIN
    /* Da het hieu luc, bi thay the boi QD717/QD1118 - chi luu de tra cuu lich su, KHONG dung lam NguonApDung cho tieu chi dang hieu luc */
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'QD99_EVN', N'Quy định bảo đảm An ninh mạng của EVN (đã hết hiệu lực, bị thay thế)', N'99/QĐ-EVN', '2021-01-18', N'quy_dinh_ATTT\QD99-EVN.pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'CV187_EVNNPT')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'CV187_EVNNPT', N'Công văn EVNNPT V/v tăng cường bảo mật cho hệ thống thông tin quan trọng của EVNNPT (kèm Phụ lục I-IV: biện pháp kỹ thuật, trích xuất dữ liệu OT, kiểm tra máy tính nhà thầu trước khi kết nối OT, phương án ATTT cho dự án mới/nâng cấp)', N'187/EVNNPT-VTCNTT+KT', NULL, N'quy_dinh_ATTT\CV EVNNPT - Tăng cường bảo mật HTTT DKMT (VTCNTT+KT final).pdf');
END

IF NOT EXISTS (SELECT 1 FROM dbo.VanBanQuyDinh WHERE Ma = N'CV3580_EVNNPT')
BEGIN
    INSERT INTO dbo.VanBanQuyDinh (Ma, TenVanBan, SoHieu, NgayHieuLuc, DuongDanFile) VALUES
    (N'CV3580_EVNNPT', N'Công văn EVNNPT V/v phổ biến và rút kinh nghiệm sự kiện mã độc trong hệ thống ĐKMT (kèm danh mục công cụ điều tra Sysinternals/NirSoft, mã hash SHA256)', N'3580/EVNNPT-VTCNTT', '2024-06-27', N'quy_dinh_ATTT\CV EVNNPT - Pho bien, rut kinh nghiem ICS Malware va DS cong cu dieu tra (rev)1.pdf');
END
GO

PRINT N'04_seed_vanban.sql: Da seed 11 van ban quy dinh (QD1118, QD1936, CV5808, TIER1, QD1290_EVN, TCVN11930, QD696_EVN, TT31_2017, QD99_EVN, CV187_EVNNPT, CV3580_EVNNPT).';
GO
