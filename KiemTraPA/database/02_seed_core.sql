/* =====================================================================
   02_seed_core.sql
   Seed du lieu mau ban dau cho KiemTraPA (chi phan "core" do Agent A
   phu trach: DonVi). Cac bang danh muc khac (TieuChi, VanBanQuyDinh...)
   se duoc seed boi cac agent phu trach module tuong ung (Giai doan 1).

   LUU Y QUAN TRONG:
   - KHONG hard-code tai khoan admin (HoTen/Email/MatKhauHash) trong file
     SQL nay. Tai khoan admin duoc tu dong sinh (seed) luc
     Application_Start boi Cls_ConnData.BootstrapAdminIfEmpty() khi bang
     TaiKhoan rong, dung dung ham Hash/GenerateSalt trong
     KiemTraPA.Web.Helpers.ClaimsHelper de bao dam dong bo thuat toan
     hash giua luc seed va luc dang nhap. Tai khoan mac dinh:
         TenDangNhap = admin
         MatKhau     = (khong co mac dinh: lay tu bien moi truong
                        KIEMTRAPA_ADMIN_PASSWORD hoac tep mot lan
                        App_Data\admin_mat_khau_lan_dau.txt; bat buoc doi
                        o lan dang nhap dau)
         VaiTro      = Admin
     PHAI doi mat khau nay ngay sau khi trien khai production.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.DonVi WHERE Ma = N'PTC1')
BEGIN
    INSERT INTO dbo.DonVi (Ma, Ten, CapDonVi, HieuLuc)
    VALUES (N'PTC1', N'Cong ty Truyen tai dien 1 (PTC1) - don vi mau, cap don vi truyen tai', N'CongTy', 1);
END
GO

PRINT N'02_seed_core.sql: Da seed 1 dong DonVi mau (PTC1). Tai khoan admin se duoc tu tao luc Application_Start neu bang TaiKhoan dang rong.';
GO
