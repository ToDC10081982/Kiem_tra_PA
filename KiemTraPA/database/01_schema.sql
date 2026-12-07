/* =====================================================================
   01_schema.sql
   Phan mem Kiem tra phuong an thi cong ve An ninh mang (KiemTraPA)
   FILE SCHEMA DUY NHAT cua toan he thong - KHONG agent nao khac duoc sua
   file nay. Moi module tu viet stored procedure rieng trong file SP
   rieng cua minh (vi du: database\20_sp_<module>.sql), chi duoc doc
   schema o day, khong duoc tao/sua bang.
   Target: SQL Server 2016+ (tuong thich SQL Server dang dung tai PTC1)
   ===================================================================== */

SET NOCOUNT ON;
GO

IF DB_ID(N'KiemTraPA') IS NULL
BEGIN
    PRINT N'Hay tao database KiemTraPA truoc, hoac chay script nay trong context dung database.';
END
GO

/* ---------------------------------------------------------------------
   1. DonVi - danh muc don vi (EVNNPT / PTC1 / Doi truyen tai...)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DonVi', N'U') IS NOT NULL DROP TABLE dbo.DonVi;
GO
CREATE TABLE dbo.DonVi
(
    Id          BIGINT IDENTITY(1,1) NOT NULL,
    Ma          NVARCHAR(50)     NULL,
    Ten         NVARCHAR(255)    NOT NULL,
    CapDonVi    NVARCHAR(50)     NULL,
    HieuLuc     BIT              NOT NULL CONSTRAINT DF_DonVi_HieuLuc DEFAULT (1),
    CONSTRAINT PK_DonVi PRIMARY KEY CLUSTERED (Id)
);
GO
CREATE UNIQUE INDEX UX_DonVi_Ma ON dbo.DonVi(Ma) WHERE Ma IS NOT NULL;
GO

/* ---------------------------------------------------------------------
   2. TaiKhoan - nguoi dung dang nhap he thong
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL DROP TABLE dbo.TaiKhoan;
GO
CREATE TABLE dbo.TaiKhoan
(
    Id              BIGINT IDENTITY(1,1) NOT NULL,
    HoTen           NVARCHAR(255)   NOT NULL,
    Email           NVARCHAR(255)   NOT NULL,
    TenDangNhap     NVARCHAR(100)   NOT NULL,
    MatKhauHash     NVARCHAR(255)   NOT NULL,
    MatKhauSalt     NVARCHAR(255)   NOT NULL,
    VaiTro          NVARCHAR(50)    NOT NULL, -- 'Admin','NguoiDanhGia','LanhDaoDuyet'
    DonViId         BIGINT          NULL,
    HieuLuc         BIT             NOT NULL CONSTRAINT DF_TaiKhoan_HieuLuc DEFAULT (1),
    NgayTao         DATETIME        NOT NULL CONSTRAINT DF_TaiKhoan_NgayTao DEFAULT (GETDATE()),
    CONSTRAINT PK_TaiKhoan PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_TaiKhoan_Email UNIQUE (Email),
    CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE (TenDangNhap),
    CONSTRAINT FK_TaiKhoan_DonVi FOREIGN KEY (DonViId) REFERENCES dbo.DonVi(Id)
);
GO
CREATE INDEX IX_TaiKhoan_DonViId ON dbo.TaiKhoan(DonViId);
GO

/* ---------------------------------------------------------------------
   3. DoiCongTac - doi cong tac thi cong
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DoiCongTac', N'U') IS NOT NULL DROP TABLE dbo.DoiCongTac;
GO
CREATE TABLE dbo.DoiCongTac
(
    Id          BIGINT IDENTITY(1,1) NOT NULL,
    Ten         NVARCHAR(255)   NOT NULL,
    DonViId     BIGINT          NULL,
    TruongDoi   NVARCHAR(255)   NULL,
    SoNguoi     INT             NULL,
    LoaiDoi     NVARCHAR(20)    NOT NULL, -- 'NoiBo','NhaThau'
    DienThoai   NVARCHAR(50)    NULL,
    HieuLuc     BIT             NOT NULL CONSTRAINT DF_DoiCongTac_HieuLuc DEFAULT (1),
    NgayTao     DATETIME        NOT NULL CONSTRAINT DF_DoiCongTac_NgayTao DEFAULT (GETDATE()),
    CONSTRAINT PK_DoiCongTac PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_DoiCongTac_DonVi FOREIGN KEY (DonViId) REFERENCES dbo.DonVi(Id)
);
GO
CREATE INDEX IX_DoiCongTac_DonViId ON dbo.DoiCongTac(DonViId);
GO

/* ---------------------------------------------------------------------
   4. DoiCongTac_NhanSu - danh sach nhan su trong doi cong tac
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DoiCongTac_NhanSu', N'U') IS NOT NULL DROP TABLE dbo.DoiCongTac_NhanSu;
GO
CREATE TABLE dbo.DoiCongTac_NhanSu
(
    Id              BIGINT IDENTITY(1,1) NOT NULL,
    DoiCongTacId    BIGINT          NOT NULL,
    HoTen           NVARCHAR(255)   NOT NULL,
    ChucVu          NVARCHAR(100)   NULL,
    SoCCCD          NVARCHAR(50)    NULL,
    CONSTRAINT PK_DoiCongTac_NhanSu PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_DoiCongTac_NhanSu_DoiCongTac FOREIGN KEY (DoiCongTacId) REFERENCES dbo.DoiCongTac(Id)
);
GO
CREATE INDEX IX_DoiCongTac_NhanSu_DoiCongTacId ON dbo.DoiCongTac_NhanSu(DoiCongTacId);
GO

/* ---------------------------------------------------------------------
   5. PhuongAn - ho so phuong an thi cong
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.PhuongAn', N'U') IS NOT NULL DROP TABLE dbo.PhuongAn;
GO
CREATE TABLE dbo.PhuongAn
(
    Id                  BIGINT IDENTITY(1,1) NOT NULL,
    MaHoSo              NVARCHAR(50)    NOT NULL,
    DoiCongTacId        BIGINT          NOT NULL,
    TenCongViec         NVARCHAR(500)   NOT NULL,
    DiaDiem             NVARCHAR(500)   NULL,
    ThoiGianBatDau      DATETIME        NOT NULL,
    ThoiGianKetThuc     DATETIME        NOT NULL,
    LoaiHeThong         NVARCHAR(10)    NOT NULL, -- 'IT','OT','IT_OT'
    CapDoHTTT           NVARCHAR(20)    NULL,
    KeHoachTomTat       NVARCHAR(MAX)   NULL,
    TruyCapTuXa         BIT             NOT NULL CONSTRAINT DF_PhuongAn_TruyCapTuXa DEFAULT (0),
    TaiKhoanSuDung      NVARCHAR(500)   NULL,
    SuDungUSB           BIT             NOT NULL CONSTRAINT DF_PhuongAn_SuDungUSB DEFAULT (0),
    NhaThauDoiTac       NVARCHAR(500)   NULL,
    SaoLuuTruocKhi      BIT             NOT NULL CONSTRAINT DF_PhuongAn_SaoLuuTruocKhi DEFAULT (0),
    PhuongAnKhoiPhuc    NVARCHAR(MAX)   NULL,
    DauMoiBaoCaoSuCo    NVARCHAR(255)   NULL,
    TrangThai           NVARCHAR(30)    NOT NULL CONSTRAINT DF_PhuongAn_TrangThai DEFAULT (N'Nhap'), -- Nhap/ChoDanhGia/DaDanhGia/DaDuyet/TraLai
    DonViId             BIGINT          NULL,
    NguoiTaoId          BIGINT          NULL,
    NgayTao             DATETIME        NOT NULL CONSTRAINT DF_PhuongAn_NgayTao DEFAULT (GETDATE()),
    CONSTRAINT PK_PhuongAn PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PhuongAn_MaHoSo UNIQUE (MaHoSo),
    CONSTRAINT FK_PhuongAn_DoiCongTac FOREIGN KEY (DoiCongTacId) REFERENCES dbo.DoiCongTac(Id),
    CONSTRAINT FK_PhuongAn_DonVi FOREIGN KEY (DonViId) REFERENCES dbo.DonVi(Id),
    CONSTRAINT FK_PhuongAn_NguoiTao FOREIGN KEY (NguoiTaoId) REFERENCES dbo.TaiKhoan(Id)
);
GO
CREATE INDEX IX_PhuongAn_ThoiGianBatDau ON dbo.PhuongAn(ThoiGianBatDau);
CREATE INDEX IX_PhuongAn_DoiCongTacId ON dbo.PhuongAn(DoiCongTacId);
CREATE INDEX IX_PhuongAn_DonViId ON dbo.PhuongAn(DonViId);
CREATE INDEX IX_PhuongAn_TrangThai ON dbo.PhuongAn(TrangThai);
GO

/* ---------------------------------------------------------------------
   6. PhuongAn_Buoc - cac buoc trong ke hoach thuc hien
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.PhuongAn_Buoc', N'U') IS NOT NULL DROP TABLE dbo.PhuongAn_Buoc;
GO
CREATE TABLE dbo.PhuongAn_Buoc
(
    Id                  BIGINT IDENTITY(1,1) NOT NULL,
    PhuongAnId          BIGINT          NOT NULL,
    STT                 INT             NOT NULL,
    NoiDung             NVARCHAR(1000)  NOT NULL,
    ThoiGian            NVARCHAR(100)   NULL,
    NguoiPhuTrach       NVARCHAR(255)   NULL,
    HeThongTacDong      NVARCHAR(255)   NULL,
    ThietBiSuDung       NVARCHAR(255)   NULL,
    KieuKetNoi          NVARCHAR(255)   NULL,
    CONSTRAINT PK_PhuongAn_Buoc PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_PhuongAn_Buoc_PhuongAn FOREIGN KEY (PhuongAnId) REFERENCES dbo.PhuongAn(Id)
);
GO
CREATE INDEX IX_PhuongAn_Buoc_PhuongAnId ON dbo.PhuongAn_Buoc(PhuongAnId);
GO

/* ---------------------------------------------------------------------
   7. PhuongAn_File - file dinh kem (phuong an, bien phap an toan...)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.PhuongAn_File', N'U') IS NOT NULL DROP TABLE dbo.PhuongAn_File;
GO
CREATE TABLE dbo.PhuongAn_File
(
    Id          BIGINT IDENTITY(1,1) NOT NULL,
    PhuongAnId  BIGINT          NOT NULL,
    TenFile     NVARCHAR(500)   NOT NULL,
    DuongDan    NVARCHAR(1000)  NOT NULL,
    LoaiFile    NVARCHAR(50)    NULL,
    NgayUpload  DATETIME        NOT NULL CONSTRAINT DF_PhuongAn_File_NgayUpload DEFAULT (GETDATE()),
    CONSTRAINT PK_PhuongAn_File PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_PhuongAn_File_PhuongAn FOREIGN KEY (PhuongAnId) REFERENCES dbo.PhuongAn(Id)
);
GO
CREATE INDEX IX_PhuongAn_File_PhuongAnId ON dbo.PhuongAn_File(PhuongAnId);
GO

/* ---------------------------------------------------------------------
   8. TieuChi - danh muc bo tieu chi kiem tra ANM/ATTT
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.TieuChi', N'U') IS NOT NULL DROP TABLE dbo.TieuChi;
GO
CREATE TABLE dbo.TieuChi
(
    Id                  BIGINT IDENTITY(1,1) NOT NULL,
    Ma                  NVARCHAR(30)    NOT NULL,
    Nhom                NVARCHAR(10)    NOT NULL,
    TenNhom             NVARCHAR(255)   NULL,
    NoiDung             NVARCHAR(MAX)   NOT NULL,
    DieuKhoanCanCu      NVARCHAR(500)   NULL,
    NguonApDung         NVARCHAR(50)    NOT NULL, -- QD1118/QD1936/QD1118+QD1936/TIER1
    MucDoMacDinh        NVARCHAR(20)    NOT NULL, -- NghiemTrong/Nang/Nhe/KhuyenNghi
    DeXuat              BIT             NOT NULL CONSTRAINT DF_TieuChi_DeXuat DEFAULT (0),
    DieuKienApDung      NVARCHAR(255)   NULL, -- tag CSV: OT,NhaThau,TruyCapTuXa,USB (NULL = luon ap dung)
    ThuTu               INT             NOT NULL,
    PhienBan            INT             NOT NULL CONSTRAINT DF_TieuChi_PhienBan DEFAULT (1),
    HieuLuc             BIT             NOT NULL CONSTRAINT DF_TieuChi_HieuLuc DEFAULT (1),
    CONSTRAINT PK_TieuChi PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_TieuChi_Ma UNIQUE (Ma)
);
GO
CREATE INDEX IX_TieuChi_Nhom ON dbo.TieuChi(Nhom);
CREATE INDEX IX_TieuChi_HieuLuc ON dbo.TieuChi(HieuLuc);
GO

/* ---------------------------------------------------------------------
   9. DanhGia - mot lan danh gia phuong an
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DanhGia', N'U') IS NOT NULL DROP TABLE dbo.DanhGia;
GO
CREATE TABLE dbo.DanhGia
(
    Id                  BIGINT IDENTITY(1,1) NOT NULL,
    PhuongAnId          BIGINT          NOT NULL,
    LanDanhGia          INT             NOT NULL,
    NguoiDanhGiaId      BIGINT          NULL,
    KetLuan             NVARCHAR(30)    NULL, -- Dat/DatCoDieuKien/KhongDat
    SoNghiemTrong       INT             NOT NULL CONSTRAINT DF_DanhGia_SoNghiemTrong DEFAULT (0),
    SoNang              INT             NOT NULL CONSTRAINT DF_DanhGia_SoNang DEFAULT (0),
    SoNhe               INT             NOT NULL CONSTRAINT DF_DanhGia_SoNhe DEFAULT (0),
    TrangThai           NVARCHAR(30)    NOT NULL CONSTRAINT DF_DanhGia_TrangThai DEFAULT (N'DangDanhGia'), -- DangDanhGia/ChoDuyet/DaDuyet
    NgayDanhGia         DATETIME        NOT NULL CONSTRAINT DF_DanhGia_NgayDanhGia DEFAULT (GETDATE()),
    PhienBanTieuChi     INT             NOT NULL,
    NguoiDuyetId        BIGINT          NULL,
    NgayDuyet           DATETIME        NULL,
    GhiChuDuyet         NVARCHAR(1000)  NULL,
    CONSTRAINT PK_DanhGia PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_DanhGia_PhuongAn FOREIGN KEY (PhuongAnId) REFERENCES dbo.PhuongAn(Id),
    CONSTRAINT FK_DanhGia_NguoiDanhGia FOREIGN KEY (NguoiDanhGiaId) REFERENCES dbo.TaiKhoan(Id),
    CONSTRAINT FK_DanhGia_NguoiDuyet FOREIGN KEY (NguoiDuyetId) REFERENCES dbo.TaiKhoan(Id)
);
GO
CREATE INDEX IX_DanhGia_PhuongAnId ON dbo.DanhGia(PhuongAnId);
CREATE INDEX IX_DanhGia_TrangThai ON dbo.DanhGia(TrangThai);
GO

/* ---------------------------------------------------------------------
   10. DanhGia_ChiTiet - ket qua tung tieu chi trong mot lan danh gia
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DanhGia_ChiTiet', N'U') IS NOT NULL DROP TABLE dbo.DanhGia_ChiTiet;
GO
CREATE TABLE dbo.DanhGia_ChiTiet
(
    Id          BIGINT IDENTITY(1,1) NOT NULL,
    DanhGiaId   BIGINT          NOT NULL,
    TieuChiId   BIGINT          NOT NULL,
    KetQua      NVARCHAR(30)    NOT NULL, -- Dat/KhongDat/ChuaDuThongTin/KhongApDung
    MucDo       NVARCHAR(20)    NULL,     -- NghiemTrong/Nang/Nhe/KhuyenNghi
    BangChung   NVARCHAR(MAX)   NULL,
    KhuyenNghi  NVARCHAR(MAX)   NULL,
    CONSTRAINT PK_DanhGia_ChiTiet PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_DanhGia_ChiTiet_DanhGia FOREIGN KEY (DanhGiaId) REFERENCES dbo.DanhGia(Id),
    CONSTRAINT FK_DanhGia_ChiTiet_TieuChi FOREIGN KEY (TieuChiId) REFERENCES dbo.TieuChi(Id)
);
GO
CREATE INDEX IX_DanhGia_ChiTiet_DanhGiaId ON dbo.DanhGia_ChiTiet(DanhGiaId);
CREATE INDEX IX_DanhGia_ChiTiet_TieuChiId ON dbo.DanhGia_ChiTiet(TieuChiId);
GO

/* ---------------------------------------------------------------------
   11. VanBanQuyDinh - danh muc van ban can cu (QD1118, QD1936, CV5808, TIER1...)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.VanBanQuyDinh', N'U') IS NOT NULL DROP TABLE dbo.VanBanQuyDinh;
GO
CREATE TABLE dbo.VanBanQuyDinh
(
    Id              BIGINT IDENTITY(1,1) NOT NULL,
    Ma              NVARCHAR(30)    NOT NULL,
    TenVanBan       NVARCHAR(500)   NOT NULL,
    SoHieu          NVARCHAR(100)   NULL,
    NgayHieuLuc     DATE            NULL,
    DuongDanFile    NVARCHAR(1000)  NULL,
    CONSTRAINT PK_VanBanQuyDinh PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_VanBanQuyDinh_Ma UNIQUE (Ma)
);
GO

/* ---------------------------------------------------------------------
   12. NhatKyThaoTac - nhat ky thao tac nguoi dung (audit trail)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.NhatKyThaoTac', N'U') IS NOT NULL DROP TABLE dbo.NhatKyThaoTac;
GO
CREATE TABLE dbo.NhatKyThaoTac
(
    Id              BIGINT IDENTITY(1,1) NOT NULL,
    TaiKhoanId      BIGINT          NULL,
    HanhDong        NVARCHAR(255)   NOT NULL,
    DoiTuong        NVARCHAR(255)   NULL,
    DoiTuongId      BIGINT          NULL,
    ThoiGian        DATETIME        NOT NULL CONSTRAINT DF_NhatKyThaoTac_ThoiGian DEFAULT (GETDATE()),
    ChiTiet         NVARCHAR(MAX)   NULL,
    CONSTRAINT PK_NhatKyThaoTac PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_NhatKyThaoTac_TaiKhoan FOREIGN KEY (TaiKhoanId) REFERENCES dbo.TaiKhoan(Id)
);
GO
CREATE INDEX IX_NhatKyThaoTac_TaiKhoanId ON dbo.NhatKyThaoTac(TaiKhoanId);
CREATE INDEX IX_NhatKyThaoTac_ThoiGian ON dbo.NhatKyThaoTac(ThoiGian);
GO

PRINT N'01_schema.sql: Da tao xong 12 bang.';
GO
