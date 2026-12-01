using ClosedXML.Excel;
using SlauLab6.Models;

namespace SlauLab6.Services;

public static class ExcelService
{
    public static IReadOnlyList<string> ListSheets(string filePath)
    {
        using var workbook = new XLWorkbook(filePath);
        return workbook.Worksheets.Select(ws => ws.Name).ToArray();
    }

    public static LinearSystem Import(string filePath, string sheetName)
    {
        using var workbook = new XLWorkbook(filePath);
        var sheet = workbook.Worksheet(sheetName);
        var used = sheet.RangeUsed();
        if (used == null) throw new FormatException("Выбранный лист Excel пуст.");

        var rows = new List<IReadOnlyList<string>>();
        for (int r = used.RangeAddress.FirstAddress.RowNumber;
            r <= used.RangeAddress.LastAddress.RowNumber; r++)
        {
            var values = new List<string>();
            int lastCol = used.RangeAddress.LastAddress.ColumnNumber;
            for (int c = 1; c <= lastCol; c++)
                {
                var cell = sheet.Cell(r, c);
                values.Add(cell.TryGetValue<double>(out var number) && cell.DataType == XLDataType.Number
                    ? TabularData.Format(number) : cell.GetString());
                }
            rows.Add(values);
        }
        return TabularData.Parse(rows);
    }

    /// <summary>Добавляет НОВЫЙ лист; существующие листы Excel не изменяются.</summary>
    public static string Export(string filePath, LinearSystem system,
        IReadOnlyDictionary<SolutionMethod, SolveResult> results)
    {
        using var workbook = File.Exists(filePath) ? new XLWorkbook(filePath) : new XLWorkbook();
        string name = UniqueSheetName(workbook);
        var sheet = workbook.Worksheets.Add(name);
        var data = TabularData.Serialize(system, results);
        for (int i = 0; i < data.Count; i++)
        {
            for (int j = 0; j < data[i].Count; j++)
            {
                var cell = sheet.Cell(i + 1, j + 1);
                string raw = data[i][j];
                if (i > 0 && TabularData.TryNumber(raw, out double number))
                    cell.Value = number;
                else
                    cell.Value = raw;
            }
        }
        var title = sheet.Range(1, 1, 1, system.Size + 4);
        title.Style.Font.Bold = true;
        title.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDEAF7");
        title.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        sheet.SheetView.FreezeRows(1);
        sheet.Columns(1, system.Size + 4).Width = 14;
        sheet.Range(2, 1, system.Size + 1, system.Size + 4).Style.NumberFormat.Format = "0.000000";
        workbook.SaveAs(filePath);
        return name;
    }

    private static string UniqueSheetName(XLWorkbook workbook)
    {
        string name = "СЛАУ_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        if (!workbook.Worksheets.Any(ws => ws.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return name;
        for (int i = 2; i <= 99; i++)
        {
            var candidate = $"{name}_{i}";
            if (!workbook.Worksheets.Any(ws => ws.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
                return candidate;
        }
        throw new IOException("Не удалось подобрать уникальное имя листа Excel.");
    }
}
