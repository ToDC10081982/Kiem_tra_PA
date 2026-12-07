/* =====================================================================
   06_schema_snapshot_giamsat.sql
   Bo sung cot cho module Danh gia (xem CLAUDE.md muc 7, 9 va
   database\15_sp_danhgia.sql):
   - DanhGia_ChiTiet: snapshot noi dung/dieu khoan tieu chi + muc vi pham
     (goc va sau dieu chinh) tai thoi diem DUYET (Viec 1). Tu khi ho so
     chuyen DaDuyet, man hinh KetQua/BienBan/XuatWord phai doc 4 cot nay
     thay vi tinh/doc lai tu PhuongAn/DoiCongTac/TieuChi hien tai (du lieu
     song co the da doi sau khi duyet).
   - DanhGia: LastModifiedAt - kiem soat tranh chap don gian (optimistic
     concurrency) khi luu checklist (Viec 3), dung boi
     sp_DanhGia_LuuChiTietVaKetLuan.
   - PhuongAn: CoGiamSat - modifier (c) "nha thau/doi tac thuc hien ma
     khong co giam sat" (Viec 4) doc truong nay thay vi luon gia dinh
     KHONG co giam sat khi la doi nha thau.

   Chi ALTER TABLE them cot NULL (khong anh huong du lieu/SP cu, idempotent
   - kiem tra sys.columns truoc khi them de chay lai an toan, va de tranh
   loi neu agent khac (PhuongAnController/PhuongAnModels/20_*.sql) cung dang
   them cot CoGiamSat). KHONG sua 01_schema.sql, 14_sp_phuongan.sql, 20_*.sql.
   Chay sau 15_sp_danhgia.sql theo thu tu so nhung TRUOC khi ung dung thuc
   thi SP nao (deferred name resolution cua SQL Server cho phep CREATE
   PROCEDURE tham chieu cot chua ton tai, chi can co cot truoc luc EXEC).
   ===================================================================== */

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DanhGia_ChiTiet') AND name = N'NoiDungSnapshot')
    ALTER TABLE dbo.DanhGia_ChiTiet ADD NoiDungSnapshot NVARCHAR(MAX) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DanhGia_ChiTiet') AND name = N'DieuKhoanSnapshot')
    ALTER TABLE dbo.DanhGia_ChiTiet ADD DieuKhoanSnapshot NVARCHAR(500) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DanhGia_ChiTiet') AND name = N'MucDoGoc')
    ALTER TABLE dbo.DanhGia_ChiTiet ADD MucDoGoc NVARCHAR(20) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DanhGia_ChiTiet') AND name = N'MucDoSauDieuChinh')
    ALTER TABLE dbo.DanhGia_ChiTiet ADD MucDoSauDieuChinh NVARCHAR(20) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DanhGia') AND name = N'LastModifiedAt')
    ALTER TABLE dbo.DanhGia ADD LastModifiedAt DATETIME NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PhuongAn') AND name = N'CoGiamSat')
    ALTER TABLE dbo.PhuongAn ADD CoGiamSat BIT NULL;
GO

/* Khoi tao LastModifiedAt cho cac DanhGia da co san truoc khi co cot nay, de
   khong de NULL tran lan (NULL duoc sp_DanhGia_LuuChiTietVaKetLuan hieu la
   "chua co du lieu de so sanh" -> bo qua kiem tra tranh chap cho lan luu dau). */
UPDATE dbo.DanhGia SET LastModifiedAt = NgayDanhGia WHERE LastModifiedAt IS NULL;
GO

PRINT N'06_schema_snapshot_giamsat.sql: Da bo sung cot snapshot (DanhGia_ChiTiet), LastModifiedAt (DanhGia), CoGiamSat (PhuongAn).';
GO
