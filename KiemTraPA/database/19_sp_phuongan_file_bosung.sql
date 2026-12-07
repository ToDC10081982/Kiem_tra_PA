/* =====================================================================
   19_sp_phuongan_file_bosung.sql
   Bo sung 1 stored procedure: lay 1 file dinh kem theo Id (dung cho tinh
   nang "Xem noi dung file .docx" tren man hinh Checklist danh gia -
   xem Services\DocxTextExtractor.cs va PhuongAnController.XemNoiDungFile).
   Khong sua lai 14_sp_phuongan.sql.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.sp_PhuongAn_File_GetById', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_PhuongAn_File_GetById;
GO
CREATE PROCEDURE dbo.sp_PhuongAn_File_GetById
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  f.Id, f.PhuongAnId, f.TenFile, f.DuongDan, f.LoaiFile, f.NgayUpload,
            pa.DonViId
    FROM    dbo.PhuongAn_File f
            INNER JOIN dbo.PhuongAn pa ON pa.Id = f.PhuongAnId
    WHERE   f.Id = @Id;
END
GO

PRINT N'19_sp_phuongan_file_bosung.sql: Da tao xong sp_PhuongAn_File_GetById.';
GO
