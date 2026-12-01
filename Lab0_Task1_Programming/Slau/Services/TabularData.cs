using System.Globalization;
using SlauLab6.Models;

namespace SlauLab6.Services;

/// <summary>Общий формат данных для Excel и Google Sheets.</summary>
public static class TabularData
{
    public static LinearSystem Parse(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (rows.Count == 0)
            throw new FormatException("Таблица пустая.");

        bool isHeader = GetCell(rows[0], 0).Trim().Equals("A1", StringComparison.OrdinalIgnoreCase);
        int offset = isHeader ? 1 : 0;
        int n = rows.Count - offset;
        if (n < 2 || n > 50)
            throw new FormatException($"Ожидается от 2 до 50 строк коэффициентов, найдено {n}.");

        double[,] a = new double[n, n];
        double[] b = new double[n];
        for (int row = 0; row < n; row++)
        {
            for (int column = 0; column <= n; column++)
            {
                string raw = GetCell(rows[row + offset], column);
                if (!TryNumber(raw, out double value))
                {
                    string name = column == n ? "B" : $"A{column + 1}";
                    throw new FormatException($"Строка {row + offset + 1}, {name}: требуется действительное число. Получено: «{raw}».");
                }
                if (column < n) a[row, column] = value;
                else b[row] = value;
            }
        }
        return new LinearSystem(a, b);
    }

    public static List<IReadOnlyList<string>> Serialize(
        LinearSystem system,
        IReadOnlyDictionary<SolutionMethod, SolveResult> results)
    {
        int n = system.Size;
        var rows = new List<IReadOnlyList<string>>();
        var header = new List<string>(n + 4);
        for (int j = 0; j < n; j++) header.Add($"A{j + 1}");
        header.AddRange(new[] { "B", "X_Gauss", "X_Gauss_Jordan", "X_Cramer" });
        rows.Add(header);
        for (int i = 0; i < n; i++)
        {
            var row = new List<string>(n + 4);
            for (int j = 0; j < n; j++) row.Add(Format(system.A[i, j]));
            row.Add(Format(system.B[i]));
            foreach (SolutionMethod method in Enum.GetValues<SolutionMethod>())
                row.Add(results.TryGetValue(method, out var result) ? Format(result.X[i]) : "");
            rows.Add(row);
        }
        return rows;
    }

    public static string Format(double value) => value.ToString("G17", CultureInfo.InvariantCulture);

    public static bool TryNumber(string? text, out double value)
    {
        if (double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value)) return true;

        if (double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out value)
            && double.IsFinite(value)) return true;

        // Русский ввод с запятой при англоязычной системной локали.
        string normalized = (text ?? "").Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    private static string GetCell(IReadOnlyList<string> row, int column) =>
        column < row.Count ? row[column] : "";
}
