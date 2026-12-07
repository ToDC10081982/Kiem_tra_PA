using System;
using System.Data;
using System.Globalization;
using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Wrapper xuat Excel tu DataTable, dung truc tiep DocumentFormat.OpenXml.Spreadsheet
    /// (KHONG dung ClosedXML - ban ClosedXML restore duoc tren he thong nay (0.102.2) chi
    /// co target netstandard2.0/2.1, khong co net46, nen khong tham chieu duoc tu project
    /// .NET Framework 4.6 cua du an nay). DocumentFormat.OpenXml co san ban net46 (goi
    /// NuGet "DocumentFormat.OpenXml" da khai bao san trong packages.config).
    /// Can tham chieu them "WindowsBase" (GAC) - da co trong KiemTraPA.Web.csproj.
    /// </summary>
    public static class ClsExcel
    {
        // Style index trong Stylesheet (xem TaoStylesheet)
        private const uint StyleHeader = 1U;
        private const uint StyleTitle = 2U;
        private const uint StyleData = 3U;
        private const uint StyleDataDate = 4U;
        private const uint NumFmtIdNgay = 164U; // id tu dat cho numFmt "dd/mm/yyyy" (custom phai >= 164)

        /// <summary>
        /// Xuat 1 DataTable thanh file Excel (1 sheet), tra ve MemoryStream de Controller
        /// tra ve bang File(stream, contentType, tenFile).
        /// </summary>
        /// <param name="dt">Du lieu nguon.</param>
        /// <param name="tenSheet">Ten sheet (mac dinh "Sheet1").</param>
        /// <param name="tieuDe">Tieu de hien thi o dong dau (gop toan bo cot), co the null.</param>
        public static MemoryStream ExportDataTable(DataTable dt, string tenSheet = "Sheet1", string tieuDe = null)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));

            var stream = new MemoryStream();
            int soCot = Math.Max(dt.Columns.Count, 1);

            using (var doc = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
            {
                var wbPart = doc.AddWorkbookPart();
                wbPart.Workbook = new Workbook();

                var stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
                stylesPart.Stylesheet = TaoStylesheet();
                stylesPart.Stylesheet.Save();

                var wsPart = wbPart.AddNewPart<WorksheetPart>();
                var sheetData = new SheetData();
                wsPart.Worksheet = new Worksheet(sheetData);

                uint rowIndex = 1;

                if (!string.IsNullOrEmpty(tieuDe) && dt.Columns.Count > 0)
                {
                    var titleRow = new Row { RowIndex = rowIndex };
                    titleRow.Append(TaoCellText(1, rowIndex, tieuDe, StyleTitle));
                    sheetData.Append(titleRow);

                    var merge = new MergeCells();
                    merge.Append(new MergeCell
                    {
                        Reference = CellRef(1, rowIndex) + ":" + CellRef(soCot, rowIndex)
                    });
                    wsPart.Worksheet.InsertAfter(merge, sheetData);

                    rowIndex += 2; // de 1 dong trong sau tieu de
                }

                // Dong header ten cot
                var headerRow = new Row { RowIndex = rowIndex };
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    headerRow.Append(TaoCellText(c + 1, rowIndex, dt.Columns[c].ColumnName, StyleHeader));
                }
                sheetData.Append(headerRow);
                rowIndex++;

                // Du lieu
                foreach (DataRow r in dt.Rows)
                {
                    var row = new Row { RowIndex = rowIndex };
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        row.Append(TaoCellTuGiaTri(c + 1, rowIndex, r[c]));
                    }
                    sheetData.Append(row);
                    rowIndex++;
                }

                var sheets = wbPart.Workbook.AppendChild(new Sheets());
                sheets.Append(new Sheet
                {
                    Id = wbPart.GetIdOfPart(wsPart),
                    SheetId = 1U,
                    Name = LamSachTenSheet(string.IsNullOrEmpty(tenSheet) ? "Sheet1" : tenSheet)
                });

                wbPart.Workbook.Save();
            }

            stream.Position = 0;
            return stream;
        }

        /// <summary>Gan gia tri cho cell theo kieu du lieu goc (giu nguyen quy uoc cua ban cu).</summary>
        private static Cell TaoCellTuGiaTri(int col, uint row, object value)
        {
            if (value == null || value == DBNull.Value)
                return TaoCellText(col, row, string.Empty, StyleData);

            switch (value)
            {
                case DateTime dt:
                    return TaoCellSo(col, row, dt.ToOADate().ToString(CultureInfo.InvariantCulture), StyleDataDate);
                case int i:
                    return TaoCellSo(col, row, i.ToString(CultureInfo.InvariantCulture), StyleData);
                case long l:
                    // So BIGINT lon: ghi duoi dang text de tranh Excel hien ky thuat so / mat chinh xac
                    return TaoCellText(col, row, l.ToString(CultureInfo.InvariantCulture), StyleData);
                case decimal dec:
                    return TaoCellSo(col, row, dec.ToString(CultureInfo.InvariantCulture), StyleData);
                case double dbl:
                    return TaoCellSo(col, row, dbl.ToString(CultureInfo.InvariantCulture), StyleData);
                case bool b:
                    return TaoCellText(col, row, b ? "Co" : "Khong", StyleData);
                default:
                    return TaoCellText(col, row, value.ToString(), StyleData);
            }
        }

        private static Cell TaoCellText(int col, uint row, string text, uint styleIndex)
        {
            return new Cell
            {
                CellReference = CellRef(col, row),
                StyleIndex = styleIndex,
                DataType = CellValues.InlineString,
                InlineString = new InlineString { Text = new Text(text ?? string.Empty) }
            };
        }

        private static Cell TaoCellSo(int col, uint row, string soDaFormat, uint styleIndex)
        {
            return new Cell
            {
                CellReference = CellRef(col, row),
                StyleIndex = styleIndex,
                DataType = CellValues.Number,
                CellValue = new CellValue(soDaFormat)
            };
        }

        /// <summary>Chuyen so thu tu cot (1-based) + dong sang dia chi cell kieu Excel (A1, B2, AA10...).</summary>
        private static string CellRef(int col, uint row)
        {
            return ColumnLetter(col) + row.ToString(CultureInfo.InvariantCulture);
        }

        private static string ColumnLetter(int col)
        {
            string result = string.Empty;
            while (col > 0)
            {
                int rem = (col - 1) % 26;
                result = (char)('A' + rem) + result;
                col = (col - 1) / 26;
            }
            return result;
        }

        /// <summary>Ten sheet Excel khong duoc chua : \ / ? * [ ] va toi da 31 ky tu.</summary>
        private static string LamSachTenSheet(string ten)
        {
            foreach (char ky in new[] { ':', '\\', '/', '?', '*', '[', ']' })
                ten = ten.Replace(ky, '-');
            return ten.Length > 31 ? ten.Substring(0, 31) : ten;
        }

        /// <summary>
        /// Stylesheet co dinh: 0=mac dinh, 1=header (dam, nen xam, vien), 2=title (dam, co 14, giua),
        /// 3=data (vien mong), 4=data ngay (vien mong + numFmt dd/mm/yyyy).
        /// </summary>
        private static Stylesheet TaoStylesheet()
        {
            var numberingFormats = new NumberingFormats(
                new NumberingFormat { NumberFormatId = NumFmtIdNgay, FormatCode = "dd/mm/yyyy" }
            );

            var fonts = new Fonts(
                new Font(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),                         // 0: normal
                new Font(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),              // 1: bold
                new Font(new Bold(), new FontSize { Val = 14 }, new FontName { Val = "Calibri" })               // 2: bold title
            );

            var fills = new Fills(
                new Fill(new PatternFill { PatternType = PatternValues.None }),                                 // 0: none
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),                              // 1: mac dinh Excel yeu cau
                new Fill(new PatternFill(new ForegroundColor { Rgb = "FFE9ECEF" }) { PatternType = PatternValues.Solid }) // 2: xam nhat (header)
            );

            var borders = new Borders(
                new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder()), // 0: khong vien
                new Border(
                    new LeftBorder { Style = BorderStyleValues.Thin },
                    new RightBorder { Style = BorderStyleValues.Thin },
                    new TopBorder { Style = BorderStyleValues.Thin },
                    new BottomBorder { Style = BorderStyleValues.Thin },
                    new DiagonalBorder())  // 1: vien mong 4 canh
            );

            var cellFormats = new CellFormats(
                new CellFormat { FontId = 0, FillId = 0, BorderId = 0 }, // 0: mac dinh
                new CellFormat { FontId = 1, FillId = 2, BorderId = 1, ApplyFont = true, ApplyFill = true, ApplyBorder = true }, // 1: header
                new CellFormat
                {
                    FontId = 2, FillId = 0, BorderId = 0, ApplyFont = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Center }
                }, // 2: title
                new CellFormat { FontId = 0, FillId = 0, BorderId = 1, ApplyBorder = true }, // 3: data
                new CellFormat { FontId = 0, FillId = 0, BorderId = 1, NumberFormatId = NumFmtIdNgay, ApplyBorder = true, ApplyNumberFormat = true } // 4: data ngay
            );

            return new Stylesheet(numberingFormats, fonts, fills, borders, cellFormats);
        }
    }
}
