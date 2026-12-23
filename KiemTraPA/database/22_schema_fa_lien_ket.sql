/* =====================================================================
   22_schema_fa_lien_ket.sql
   Lien ket KiemTraPA voi he thong Fault_Analysis (Gateway tro ly + Portal)
   qua API may-goi-may /api/fa/... (Controllers\FaApiController.cs).

   Chi ALTER TABLE them cot NULL va tao bang MOI (cung quy uoc voi 05_/06_):
   - TaiKhoan.FaTenDangNhap : ten tai khoan cong Fault_Analysis (vd
     "nguyen.van.a") anh xa sang tai khoan KiemTraPA. NULL = tai khoan chua
     duoc phep goi qua API. Quan tri dien tay (xem README muc "Tich hop voi
     Fault_Analysis"). Vai tro + DonViId LUON doc tu dong TaiKhoan nay.
   - FaNap      : moi lan nap ho so tu Portal (POST /api/fa/ho-so), khoa
                  idempotency = ma ke hoach (PlanId) cua Portal.
   - FaNap_Tep  : sha256 + kich thuoc cua tep nap qua API (de canh bao trung
                  tep trong cung don vi). Chi co du lieu cho tep nap qua API,
                  tep tai len tu giao dien web cu khong co sha256.
   Idempotent: chay lai nhieu lan an toan. KHONG sua 01_schema.sql.
   Thu tu chay: sau 01..21 (va 23_* cua dot sua bao mat), truoc 24_sp_fa_api.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.TaiKhoan') AND name = N'FaTenDangNhap')
    ALTER TABLE dbo.TaiKhoan ADD FaTenDangNhap NVARCHAR(100) NULL;
GO

/* Co y KHONG dung unique index co loc (WHERE FaTenDangNhap IS NOT NULL): index co loc bat
   moi lenh INSERT/UPDATE vao TaiKhoan phai chay voi QUOTED_IDENTIFIER ON, ma cac SP cu
   (sp_TaiKhoan_Insert...) neu tung duoc tao bang sqlcmd mac dinh (QUOTED_IDENTIFIER OFF)
   se loi khi ghi. Thay vao do: index thuong + sp_FaApi_TaiKhoan_GetByFa tra TOP 2 va API
   tu choi (403) khi mot ten cong FA anh xa toi 2 tai khoan. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.TaiKhoan') AND name = N'IX_TaiKhoan_FaTenDangNhap')
    CREATE INDEX IX_TaiKhoan_FaTenDangNhap ON dbo.TaiKhoan(FaTenDangNhap);
GO

IF OBJECT_ID(N'dbo.FaNap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FaNap
    (
        Id          BIGINT IDENTITY(1,1) NOT NULL,
        PlanId      NVARCHAR(100)   NOT NULL,   -- Idempotency-Key = ma ke hoach cua Portal
        PhuongAnId  BIGINT          NOT NULL,
        TaiKhoanId  BIGINT          NULL,
        DonViId     BIGINT          NULL,
        Nguon       NVARCHAR(20)    NOT NULL CONSTRAINT DF_FaNap_Nguon DEFAULT (N'portal'),
        NgayTao     DATETIME        NOT NULL CONSTRAINT DF_FaNap_NgayTao DEFAULT (GETDATE()),
        CONSTRAINT PK_FaNap PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_FaNap_PlanId UNIQUE (PlanId),
        CONSTRAINT FK_FaNap_PhuongAn FOREIGN KEY (PhuongAnId) REFERENCES dbo.PhuongAn(Id),
        CONSTRAINT FK_FaNap_TaiKhoan FOREIGN KEY (TaiKhoanId) REFERENCES dbo.TaiKhoan(Id),
        CONSTRAINT FK_FaNap_DonVi FOREIGN KEY (DonViId) REFERENCES dbo.DonVi(Id)
    );
    CREATE INDEX IX_FaNap_PhuongAnId ON dbo.FaNap(PhuongAnId);
END
GO

IF OBJECT_ID(N'dbo.FaNap_Tep', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FaNap_Tep
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        FaNapId         BIGINT          NOT NULL,
        PhuongAnId      BIGINT          NOT NULL,
        PhuongAnFileId  BIGINT          NOT NULL,
        DonViId         BIGINT          NULL,
        TenFile         NVARCHAR(500)   NOT NULL,
        Sha256          CHAR(64)        NOT NULL,
        KichThuoc       BIGINT          NOT NULL,
        NgayTao         DATETIME        NOT NULL CONSTRAINT DF_FaNap_Tep_NgayTao DEFAULT (GETDATE()),
        CONSTRAINT PK_FaNap_Tep PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FaNap_Tep_FaNap FOREIGN KEY (FaNapId) REFERENCES dbo.FaNap(Id),
        CONSTRAINT FK_FaNap_Tep_PhuongAn FOREIGN KEY (PhuongAnId) REFERENCES dbo.PhuongAn(Id),
        -- ON DELETE CASCADE: nguoi dung xoa tep tren giao dien web (sp_PhuongAn_File_Delete)
        -- thi dong sha256 tuong ung tu mat theo, khong chan thao tac xoa cu.
        CONSTRAINT FK_FaNap_Tep_File FOREIGN KEY (PhuongAnFileId) REFERENCES dbo.PhuongAn_File(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_FaNap_Tep_DonVi_Sha ON dbo.FaNap_Tep(DonViId, Sha256);
    CREATE INDEX IX_FaNap_Tep_PhuongAnId ON dbo.FaNap_Tep(PhuongAnId);
END
GO

/* D (phan bien 23/12): bam noi dung lan nap (truong + sha256 tep) de phat hien cung
   Idempotency-Key ma KHAC noi dung -> API tra 409. NULL voi ban ghi cu (khong kiem). */
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.FaNap') AND name = N'PayloadSha256')
    ALTER TABLE dbo.FaNap ADD PayloadSha256 CHAR(64) NULL;
GO

PRINT N'22_schema_fa_lien_ket.sql: Da them TaiKhoan.FaTenDangNhap, bang FaNap (+PayloadSha256), FaNap_Tep.';
GO
