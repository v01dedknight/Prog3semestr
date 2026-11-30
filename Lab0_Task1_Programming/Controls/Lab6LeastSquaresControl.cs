using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab0_Task1_Programming.Controls
{
    public partial class Lab6LeastSquaresControl : UserControl
    {
        private bool updating;
        private bool loading;
        public Lab6LeastSquaresControl()
        {
            InitializeComponent();
            // Пример: y = 1 + 2x + x².
            SetPoints(Enumerable.Range(-2, 5).Select(x => new ApproximationPoint(x, 1 + 2*x + x*x)));
            Calculate();
        }
        private static string N(double x) => x.ToString("G12", CultureInfo.GetCultureInfo("ru-RU"));
        private void SetPoints(IEnumerable<ApproximationPoint> points)
        {
            updating = true;
            try
            {
                pointsGrid.Rows.Clear();
                foreach (var p in points) pointsGrid.Rows.Add(p.X.ToString("G17", CultureInfo.InvariantCulture), p.Y.ToString("G17", CultureInfo.InvariantCulture));
            }
            finally { updating = false; }
            InvalidateResults();
        }
        private List<ApproximationPoint> ReadPoints()
        {
            pointsGrid.EndEdit();
            var points = new List<ApproximationPoint>();
            foreach (DataGridViewRow row in pointsGrid.Rows)
            {
                if (row.IsNewRow) continue;
                string? x = Convert.ToString(row.Cells[0].Value), y = Convert.ToString(row.Cells[1].Value);
                if (string.IsNullOrWhiteSpace(x) && string.IsNullOrWhiteSpace(y)) continue;
                if (!LeastSquaresImport.TryNumber(x, out double xx) || !LeastSquaresImport.TryNumber(y, out double yy))
                    throw new ArgumentException($"Строка {row.Index + 1}: введите числовые x и y (|число| ≤ 1e100).");
                if (points.Count >= LeastSquaresImport.MaxPoints) throw new ArgumentException("Слишком много точек (максимум 10000).");
                points.Add(new ApproximationPoint(xx, yy));
            }
            if (points.Count == 0) throw new ArgumentException("Введите точки.");
            return points;
        }
        private void InvalidateResults()
        {
            if (updating) return;
            resultBox.Clear(); plot.SetData(Array.Empty<ApproximationPoint>(), Array.Empty<LeastSquaresResult>());
            statusLabel.Text = "Данные изменены. Выберите Расчёт → Рассчитать.";
        }
        private void PointsChanged(object? sender, EventArgs e) => InvalidateResults();
        private void CalculateClick(object? sender, EventArgs e) => Calculate();
        private void Calculate()
        {
            if (loading) return;
            try
            {
                var points = ReadPoints(); var fits = new List<LeastSquaresResult>();
                var output = new System.Text.StringBuilder();
                foreach (int degree in new[] {1, 2})
                {
                    output.AppendLine(degree == 1 ? "n = 1 — линейная аппроксимация" : "n = 2 — квадратичная аппроксимация");
                    try
                    {
                        var fit = LeastSquaresSolver.Fit(points, degree); fits.Add(fit);
                        var a = fit.Coefficients;
                        string Term(double c, string power) => (c < 0 ? " − " : " + ") + N(Math.Abs(c)) + power;
                        output.AppendLine("f(x) = " + N(a[0]) + Term(a[1], "·x") + (degree == 2 ? Term(a[2], "·x²") : ""));
                        for (int j = 0; j < a.Length; j++) output.AppendLine($"a{j} = {N(a[j])}");
                        output.AppendLine($"S = Σ(yᵢ − f(xᵢ))² = {N(fit.Sse)}");
                        output.AppendLine($"RMSE = {N(fit.Rmse)}");
                    }
                    catch (ArgumentException ex) { output.AppendLine(ex.Message); }
                    catch (ArithmeticException ex) { output.AppendLine(ex.Message); }
                    output.AppendLine();
                }
                resultBox.Text = output.ToString(); plot.SetData(points, fits);
                statusLabel.Text = $"Точек: {points.Count}. Рассчитано моделей: {fits.Count} из 2.";
            }
            catch (Exception ex) when (ex is ArgumentException || ex is ArithmeticException)
            { InvalidateResults(); statusLabel.Text = ex.Message; }
        }
        private void ClearClick(object? sender, EventArgs e) { SetPoints(Array.Empty<ApproximationPoint>()); statusLabel.Text = "Введите пары x, y."; }
        private void GenerateClick(object? sender, EventArgs e)
        {
            if (!int.TryParse(countBox.Text, out int n) || n < 3 || n > LeastSquaresImport.MaxPoints)
            { statusLabel.Text = "Число точек должно быть целым от 3 до 10000."; return; }
            // Квадратичная зависимость с небольшим случайным шумом.
            var random = new Random();
            SetPoints(Enumerable.Range(0, n).Select(i => { double x = -5 + 10.0 * i / (n - 1); return new ApproximationPoint(x, 1 + 2*x + .5*x*x + (random.NextDouble() - .5)*3); }));
            Calculate();
        }
        private void ExampleClick(object? sender, EventArgs e)
        { SetPoints(Enumerable.Range(-2, 5).Select(x => new ApproximationPoint(x, 1 + 2*x + x*x))); Calculate(); }
        private void ExcelClick(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx", Title = "Выберите файл с координатами X и Y" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { SetPoints(LeastSquaresImport.FromExcel(dialog.FileName)); Calculate(); }
            catch (Exception ex) { statusLabel.Text = "Ошибка импорта Excel: " + ex.Message; }
        }
        private async void GoogleClick(object? sender, EventArgs e)
        {
            if (loading) return;
            try
            {
                string url = LeastSquaresImport.GoogleCsvUrl(googleBox.Text);
                loading = true; mainMenu.Enabled = false; pointsGrid.Enabled = false;
                statusLabel.Text = "Загрузка Google Sheets…";
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                string csv = await client.GetStringAsync(url);
                var points = LeastSquaresImport.FromCsv(csv);
                if (IsDisposed) return;
                SetPoints(points); loading = false; Calculate();
            }
            catch (Exception ex) { if (!IsDisposed) statusLabel.Text = "Ошибка Google Sheets (проверьте доступ по ссылке): " + ex.Message; }
            finally { loading = false; if (!IsDisposed) { mainMenu.Enabled = true; pointsGrid.Enabled = true; } }
        }
        private void PasteClick(object? sender, EventArgs e)
        {
            // Вставка двух столбцов, скопированных из Excel / Sheets.
            try
            {
                string[] lines = Clipboard.GetText().Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
                var points = new List<ApproximationPoint>(); bool first = true;
                for (int i = 0; i < lines.Length; i++)
                {
                    var cells = lines[i].Split('\t');
                    LeastSquaresImport.AddRow(points, cells.ElementAtOrDefault(0), cells.ElementAtOrDefault(1), i + 1, ref first);
                }
                if (points.Count == 0) throw new ArgumentException("Буфер обмена не содержит двух столбцов.");
                SetPoints(points); Calculate();
            }
            catch (Exception ex) { statusLabel.Text = "Ошибка вставки: " + ex.Message; }
        }
    }
}
