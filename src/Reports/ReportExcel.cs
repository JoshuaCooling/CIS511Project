using System.Globalization;
using ClosedXML.Excel;
using ReportingDashboard.Data;

namespace ReportingDashboard.Reports;

// Turns a report's table into an Excel file.
public static class ReportExcel
{
    public static byte[] Generate(Report report, ReportTable table, string exportedBy)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Report");

        sheet.Cell(1, 1).Value = report.Title;
        sheet.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        sheet.Cell(2, 1).Value = report.Description;
        sheet.Cell(3, 1).Value = $"Exported {DateTime.Now:g} by {exportedBy}";

        // The table starts on row 5, with the column names first and the totals last.
        var rowNumber = 5;
        AddRow(sheet, rowNumber, table.Columns, bold: true);
        foreach (var row in table.Rows)
        {
            AddRow(sheet, ++rowNumber, row, bold: false);
        }
        AddRow(sheet, ++rowNumber, table.Footer, bold: true);

        sheet.Columns(1, table.Columns.Count).Width = 14;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void AddRow(IXLWorksheet sheet, int rowNumber, List<string> values, bool bold)
    {
        for (var i = 0; i < values.Count; i++)
        {
            var cell = sheet.Cell(rowNumber, i + 1);
            cell.Style.Font.Bold = bold;

            // Save amounts as numbers so they can be added up and sorted in Excel.
            if (decimal.TryParse(values[i], NumberStyles.Currency, CultureInfo.CurrentCulture, out var amount))
            {
                cell.Value = amount;
                cell.Style.NumberFormat.Format = "$#,##0";
            }
            else
            {
                cell.Value = values[i];
            }

            if (i > 0)
            {
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }
    }
}
