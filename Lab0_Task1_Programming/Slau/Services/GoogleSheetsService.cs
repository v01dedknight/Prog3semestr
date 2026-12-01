using System.Text.RegularExpressions;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using SlauLab6.Models;

namespace SlauLab6.Services;

/// <summary>
/// Google Sheets API v4. Авторизация через локальный JSON ключ сервисного аккаунта.
/// Открытый пользователем документ должен быть доступен этому аккаунту через «Поделиться».
/// </summary>
public static class GoogleSheetsService
{
    public static string ParseSpreadsheetId(string urlOrId)
    {
        string value = urlOrId.Trim();
        var match = Regex.Match(value, @"/spreadsheets/d/([a-zA-Z0-9_-]+)");
        if (match.Success) return match.Groups[1].Value;
        if (Regex.IsMatch(value, "^[a-zA-Z0-9_-]{15,}$")) return value;
        throw new FormatException("Укажи URL вида https://docs.google.com/spreadsheets/d/ID/edit или сам ID таблицы.");
    }

    public static async Task<LinearSystem> ImportAsync(
        string jsonKeyPath, string urlOrId, string? tabName, CancellationToken cancellationToken = default)
    {
        using var service = CreateService(jsonKeyPath);
        string spreadsheetId = ParseSpreadsheetId(urlOrId);
        string sheetName = string.IsNullOrWhiteSpace(tabName)
            ? await FirstSheetNameAsync(service, spreadsheetId, cancellationToken)
            : tabName.Trim();
        var range = $"'{EscapeTab(sheetName)}'!A1:BD55";
        var request = service.Spreadsheets.Values.Get(spreadsheetId, range);
        request.ValueRenderOption = SpreadsheetsResource.ValuesResource.GetRequest.ValueRenderOptionEnum.UNFORMATTEDVALUE;
        var response = await request.ExecuteAsync(cancellationToken);
        var rows = (response.Values ?? new List<IList<object>>())
            .Select(row => (IReadOnlyList<string>)row.Select(v => v?.ToString() ?? "").ToArray())
            .ToList();
        return TabularData.Parse(rows);
    }

    public static async Task<string> ExportAsync(
        string jsonKeyPath, string urlOrId, LinearSystem system,
        IReadOnlyDictionary<SolutionMethod, SolveResult> results,
        CancellationToken cancellationToken = default)
    {
        using var service = CreateService(jsonKeyPath);
        string id = ParseSpreadsheetId(urlOrId);
        string sheetName = "СЛАУ_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

        var addSheet = new BatchUpdateSpreadsheetRequest
        {
            Requests = new List<Request>
            {
                new()
                {
                    AddSheet = new AddSheetRequest
                    {
                        Properties = new SheetProperties
                        {
                            Title = sheetName,
                            GridProperties = new GridProperties
                            {
                                RowCount = Math.Max(100, system.Size + 10),
                                ColumnCount = Math.Max(26, system.Size + 5),
                                FrozenRowCount = 1
                            }
                        }
                    }
                }
            }
        };
        await service.Spreadsheets.BatchUpdate(addSheet, id).ExecuteAsync(cancellationToken);

        var rows = TabularData.Serialize(system, results);
        var valueRows = new List<IList<object>>();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = new List<object>();
            foreach (string value in rows[i])
                row.Add(i > 0 && TabularData.TryNumber(value, out double number)
                    ? number : value);
            valueRows.Add(row);
        }

        var payload = new ValueRange { Values = valueRows };
        var update = service.Spreadsheets.Values.Update(payload, id, $"'{EscapeTab(sheetName)}'!A1");
        update.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.RAW;
        await update.ExecuteAsync(cancellationToken);
        return sheetName;
    }

    private static SheetsService CreateService(string jsonKeyPath)
    {
        if (!File.Exists(jsonKeyPath))
            throw new FileNotFoundException("JSON-ключ сервисного аккаунта не найден.", jsonKeyPath);
        var credential = GoogleCredential.FromFile(jsonKeyPath)
            .CreateScoped(SheetsService.Scope.Spreadsheets);
        return new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "СЛАУ — Лабораторная №6"
        });
    }

    private static async Task<string> FirstSheetNameAsync(
        SheetsService service, string id, CancellationToken token)
    {
        var spreadsheet = await service.Spreadsheets.Get(id).ExecuteAsync(token);
        return spreadsheet.Sheets?.FirstOrDefault()?.Properties?.Title
            ?? throw new FormatException("В Google Таблице нет ни одного листа.");
    }

    private static string EscapeTab(string title) => title.Replace("'", "''");
}
