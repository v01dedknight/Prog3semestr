using System.Globalization;
using System.Text;
using System.Windows.Forms;
using SlauLab6.Models;
using SlauLab6.Services;

namespace Lab0_Task1_Programming.Controls;

using SlauLab6.UI;

public sealed class Lab7SlauControl : UserControl
{
    private readonly DataGridView _input = MakeGrid(readOnly: false);
    private readonly DataGridView _output = MakeGrid(readOnly: true);
    private readonly NumericUpDown _sizeInput = new()
    {
        Minimum = 2, Maximum = 50, Value = 3, Width = 70,
        TextAlign = HorizontalAlignment.Center
    };
    private readonly Label _metrics = new()
    {
        Dock = DockStyle.Fill,
        Padding = new Padding(8),
        AutoSize = false,
        Text = "Выполни «Вычисления → Рассчитать всеми методами»."
    };
    private readonly TextBox _log = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        BackColor = Color.FromArgb(248, 250, 252),
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Consolas", 9.2f)
    };
    private readonly ToolStripStatusLabel _status = new("Готово. A · X + B = 0");
    private readonly Dictionary<SolutionMethod, SolveResult> _results = new();
    private readonly Dictionary<SolutionMethod, ToolStripMenuItem> _methodItems = new();
    private readonly List<ToolStripItem> _busyDisabledItems = new();
    private ToolStripMenuItem? _cancelItem;
    private CancellationTokenSource? _cts;
    private bool _busy;
    private bool _loading;
    private string _previousGoogleUrl = "";
    private string _previousGoogleKey = "";

    public Lab7SlauControl()
    {
        Size = new Size(1144, 498);
        Dock = DockStyle.Fill;
        SuspendLayout();
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(243, 247, 252);

        var menu = BuildMenu();
        var strip = new StatusStrip { SizingGrip = false };
        strip.Items.Add(_status);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 45,
            Padding = new Padding(12, 9, 8, 4),
            BackColor = Color.White,
            WrapContents = false
        };
        toolbar.Controls.Add(new Label { Text = "Размер системы N:", AutoSize = true, Margin = new Padding(4, 8, 10, 0) });
        toolbar.Controls.Add(_sizeInput);
        toolbar.Controls.Add(new Label
        {
            Text = "  A·X + B = 0;  A·X = −B.",
            AutoSize = true, ForeColor = Color.FromArgb(80, 97, 120),
            Margin = new Padding(12, 8, 0, 0)
        });

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Size = new Size(1144, 340),
            SplitterDistance = 570,
            Panel1MinSize = 100,
            Panel2MinSize = 100,
            SplitterWidth = 8,
            BackColor = Color.FromArgb(226, 234, 244)
        };
        var inputBox = new GroupBox
        {
            Text = "  Исходные данные  •  матрица A и вектор B  ",
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(27, 60, 108)
        };
        inputBox.Controls.Add(_input);
        split.Panel1.Padding = new Padding(12, 12, 5, 12);
        split.Panel1.Controls.Add(inputBox);

        var outputBox = new GroupBox
        {
            Text = "  Вектор решения X  •  три метода  ",
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(27, 60, 108)
        };
        var right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(4)
        };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        right.Controls.Add(_output, 0, 0);
        right.Controls.Add(_metrics, 0, 1);
        right.Controls.Add(_log, 0, 2);
        outputBox.Controls.Add(right);
        split.Panel2.Padding = new Padding(5, 12, 12, 12);
        split.Panel2.Controls.Add(outputBox);


        Controls.Add(split);
        Controls.Add(toolbar);
        Controls.Add(strip);
        Controls.Add(menu);

        _sizeInput.ValueChanged += (_, _) =>
        {
            if (!_loading && !_busy) ResizeGrids((int)_sizeInput.Value);
        };
        _input.CellEndEdit += (_, e) =>
        {
            if (_loading) return;
            ValidateCellVisual(e.RowIndex, e.ColumnIndex);
            ClearSolutions();
        };
        _input.CellValueChanged += (_, _) =>
        {
            if (!_loading) ClearSolutions();
        };

        LoadSystem(LinearSystem.Example());
        Log("Начальный пример: X = (1; 2; 3). Нажми «Рассчитать всеми методами».");
        ResumeLayout(true);
    }

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip
        {
            AllowMerge = false,
            BackColor = Color.FromArgb(35, 73, 128),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Padding = new Padding(8, 5, 8, 5)
        };

        var file = new ToolStripMenuItem("Файл");
        file.DropDownItems.Add(MakeAction("Импорт из Excel (.xlsx)…", (_, _) => ImportExcel(), disabledWhileBusy: true));
        file.DropDownItems.Add(MakeAction("Импорт из Google Таблиц…", async (_, _) => await ImportGoogleAsync(), true));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MakeAction("Экспорт в Excel — новый лист…", (_, _) => ExportExcel(), true));
        file.DropDownItems.Add(MakeAction("Экспорт в Google Таблицы — новый лист…", async (_, _) => await ExportGoogleAsync(), true));


        var data = new ToolStripMenuItem("Данные");
        data.DropDownItems.Add(MakeAction("Сгенерировать случайную СЛАУ", (_, _) =>
            LoadSystem(LinearSystem.RandomStable((int)_sizeInput.Value)), true));
        data.DropDownItems.Add(MakeAction("Загрузить пример X=(1;2;3)", (_, _) =>
            LoadSystem(LinearSystem.Example()), true));
        data.DropDownItems.Add(MakeAction("Очистить таблицы", (_, _) => ClearInput(), true));

        var solve = new ToolStripMenuItem("Вычисления");
        solve.DropDownItems.Add(MakeAction("Рассчитать всеми методами", async (_, _) => await CalculateAsync(), true));
        solve.DropDownItems.Add(new ToolStripSeparator());
        _cancelItem = new ToolStripMenuItem("Отменить вычисление", null, (_, _) => _cts?.Cancel())
        {
            Enabled = false
        };
        solve.DropDownItems.Add(_cancelItem);

        var help = new ToolStripMenuItem("Справка");
        help.DropDownItems.Add(MakeAction("Как пользоваться", (_, _) => ShowInstructions()));
        help.DropDownItems.Add(MakeAction("О лабораторной работе", (_, _) => MessageBox.Show(this,
            "ЛР №6 (вкладка «Лаб. 7»). Методы Гаусса, Жордана—Гаусса и Крамера.\n" +
            "Вычисления выполняются асинхронно с замером времени.\n" +
            "Матрица A — квадратная, 2 ≤ N ≤ 50.\n" +
            "Формат задачи: A · X + B = 0.", "О проекте")));

        menu.Items.AddRange(new ToolStripItem[] { file, data, solve, help });
        return menu;
    }

    private ToolStripMenuItem MakeAction(
        string label, EventHandler handler, bool disabledWhileBusy = false)
    {
        var item = new ToolStripMenuItem(label, null, handler);
        if (disabledWhileBusy) _busyDisabledItems.Add(item);
        return item;
    }

    private static DataGridView MakeGrid(bool readOnly)
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = readOnly,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersWidth = 66,
            RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            GridColor = Color.FromArgb(223, 232, 243),
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            MultiSelect = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 40,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(224, 235, 251),
                ForeColor = Color.FromArgb(29, 62, 106),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleCenter
            },
            RowHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(232, 240, 249),
                ForeColor = Color.FromArgb(29, 62, 106),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleCenter
            },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 44, 63),
                SelectionBackColor = Color.FromArgb(188, 218, 253),
                SelectionForeColor = Color.Black,
                Format = "G9",
                Alignment = DataGridViewContentAlignment.MiddleRight
            },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(247, 250, 254) }
        };
    }

    private void ResizeGrids(int n)
    {
        _loading = true;
        try
        {
            _input.Columns.Clear();
            _input.Rows.Clear();
            for (int j = 0; j < n; j++)
                _input.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = $"A{j + 1}", HeaderText = $"A{j + 1}", Width = 93,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            _input.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "B", HeaderText = "B", Width = 105,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.FromArgb(255, 247, 218),
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });
            _input.Rows.Add(n);
            for (int i = 0; i < n; i++) _input.Rows[i].HeaderCell.Value = $"{i + 1}";

            _output.Columns.Clear();
            _output.Rows.Clear();
            foreach (string column in new[] { "Гаусс", "Жордан—Гаусс", "Крамер" })
                _output.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = column, HeaderText = column, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 80,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            _output.Rows.Add(n);
            for (int i = 0; i < n; i++) _output.Rows[i].HeaderCell.Value = $"x{i + 1}";
        }
        finally { _loading = false; }
        ClearSolutions();
        _status.Text = $"Размер N = {n}. Введи {n * n} коэффициентов A и {n} элементов B.";
    }

    private void LoadSystem(LinearSystem system)
    {
        _loading = true;
        try { _sizeInput.Value = system.Size; }
        finally { _loading = false; }
        ResizeGrids(system.Size);
        _loading = true;
        try
        {
            for (int i = 0; i < system.Size; i++)
            {
                for (int j = 0; j < system.Size; j++)
                    _input[j, i].Value = TabularData.Format(system.A[i, j]);
                _input[system.Size, i].Value = TabularData.Format(system.B[i]);
            }
        }
        finally { _loading = false; }
        ClearSolutions();
        _status.Text = $"Данные загружены. Размер {system.Size}×{system.Size}.";
    }

    private void ClearInput()
    {
        _loading = true;
        try
        {
            foreach (DataGridViewRow row in _input.Rows)
                foreach (DataGridViewCell cell in row.Cells)
                {
                    cell.Value = null;
                    cell.ErrorText = "";
                    cell.Style.BackColor = Color.Empty;
                }
        }
        finally { _loading = false; }
        ClearSolutions();
        _status.Text = "Поля ввода очищены.";
    }

    private void ClearSolutions()
    {
        _results.Clear();
        foreach (DataGridViewRow row in _output.Rows)
            foreach (DataGridViewCell cell in row.Cells) cell.Value = null;
        _metrics.Text = "Вычислений нет. Меню «Вычисления → Рассчитать всеми методами».";
    }

    private void ValidateCellVisual(int row, int col)
    {
        if (row < 0 || col < 0) return;
        var cell = _input[col, row];
        var raw = Convert.ToString(cell.Value, CultureInfo.CurrentCulture);
        bool ok = TabularData.TryNumber(raw, out _);
        cell.ErrorText = ok ? "" : "Введите действительное число";
        cell.Style.BackColor = ok ? Color.Empty : Color.FromArgb(255, 220, 220);
    }

    private LinearSystem ReadSystem()
    {
        _input.EndEdit();
        int n = (int)_sizeInput.Value;
        var a = new double[n, n];
        var b = new double[n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j <= n; j++)
            {
                ValidateCellVisual(i, j);
                var cell = _input[j, i];
                var raw = Convert.ToString(cell.Value, CultureInfo.CurrentCulture);
                if (!TabularData.TryNumber(raw, out double value))
                {
                    _input.CurrentCell = cell;
                    _input.BeginEdit(true);
                    throw new FormatException(
                        $"Некорректное значение: строка {i + 1}, столбец {(j == n ? "B" : $"A{j + 1}")}. " +
                        "В каждой ячейке обязательно должно быть действительное число.");
                }
                if (j < n) a[i, j] = value;
                else b[i] = value;
            }
        }
        return new LinearSystem(a, b);
    }

    private async Task CalculateAsync()
    {
        if (_busy) return;
        LinearSystem system;
        try { system = ReadSystem(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Неверные входные данные", MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }
        ClearSolutions();
        SetBusy(true);
        _cts = new CancellationTokenSource();
        try
        {
            _status.Text = "Решение тремя методами выполняется асинхронно…";
            var token = _cts.Token;
            var tasks = Enum.GetValues<SolutionMethod>()
                .Select(method => SlauSolver.SolveAsync(system, method, token)).ToArray();
            var solutions = await Task.WhenAll(tasks);
            foreach (var r in solutions) _results[r.Method] = r;
            for (int i = 0; i < system.Size; i++)
            {
                _output[0, i].Value = solutions[0].X[i];
                _output[1, i].Value = solutions[1].X[i];
                _output[2, i].Value = solutions[2].X[i];
            }

            var sb = new StringBuilder("Время выполнения и погрешность:\n");
            foreach (var r in solutions)
                sb.AppendLine($"{MethodName(r.Method)}: {r.Elapsed.TotalMilliseconds:F3} мс; " +
                    $"max |A·X+B| = {r.MaxResidual:E3}");
            _metrics.Text = sb.ToString();

            double maxB = Math.Max(1.0, system.B.Select(Math.Abs).Max());
            bool unreliable = solutions.Any(r => !double.IsFinite(r.MaxResidual) || r.MaxResidual / maxB > 1e-6);
            string summary = unreliable
                ? "ВНИМАНИЕ: большая невязка — матрица может быть плохо обусловлена."
                : "Готово: все методы завершены, невязка проверена.";
            _status.Text = summary;
            Log(summary);
            foreach (var r in solutions)
                Log($"{MethodName(r.Method),-17}: {r.Elapsed.TotalMilliseconds,9:F3} мс | невязка {r.MaxResidual:E3}");
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Расчёт отменён.";
            Log("Пользователь отменил расчёт.");
        }
        catch (Exception ex)
        {
            _status.Text = "Расчёт завершился ошибкой.";
            Log("Ошибка: " + ex.Message);
            MessageBox.Show(this, ex.Message, "СЛАУ не решена", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            SetBusy(false);
        }
    }

    private static string MethodName(SolutionMethod method) => method switch
    {
        SolutionMethod.Gauss => "Гаусс",
        SolutionMethod.GaussJordan => "Жордан—Гаусс",
        SolutionMethod.Cramer => "Крамер",
        _ => "Метод"
    };

    private void SetBusy(bool busy)
    {
        _busy = busy;
        foreach (var item in _busyDisabledItems) item.Enabled = !busy;
        _sizeInput.Enabled = !busy;
        _input.ReadOnly = busy;
        if (_cancelItem != null) _cancelItem.Enabled = busy;
        UseWaitCursor = busy;
    }

    private void ImportExcel()
    {
        if (_busy) return;
        using var dialog = new OpenFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx",
            Title = "Импорт матрицы A и вектора B из Excel"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var sheets = ExcelService.ListSheets(dialog.FileName);
            if (sheets.Count == 0) throw new FormatException("В Excel нет листов.");
            string selected;
            if (sheets.Count == 1) selected = sheets[0];
            else
            {
                using var picker = new SheetPickerDialog(sheets);
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                selected = picker.SelectedSheet;
            }
            var imported = ExcelService.Import(dialog.FileName, selected);
            LoadSystem(imported);
            Log($"Excel импортирован: {Path.GetFileName(dialog.FileName)}, лист «{selected}». ");
        }
        catch (Exception ex) { ShowIOError(ex); }
    }

    private void ExportExcel()
    {
        if (_busy || _results.Count != 3) { RequireCalculated(); return; }
        LinearSystem system;
        try { system = ReadSystem(); }
        catch (Exception ex) { ShowIOError(ex); return; }
        using var dialog = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx",
            Title = "Экспорт в новый лист Excel (выбери существующий или новый файл)",
            FileName = "СЛАУ_результаты.xlsx",
            OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string sheet = ExcelService.Export(dialog.FileName, system, _results);
            Log($"Excel: добавлен лист «{sheet}» в {dialog.FileName}");
            MessageBox.Show(this, $"Новый лист Excel: «{sheet}».\n{dialog.FileName}",
                "Экспорт выполнен", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowIOError(ex); }
    }

    private async Task ImportGoogleAsync()
    {
        if (_busy) return;
        using var dialog = new GoogleSettingsDialog(false, _previousGoogleUrl, _previousGoogleKey);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RememberGoogle(dialog);
        SetBusy(true);
        try
        {
            _status.Text = "Загрузка из Google Sheets…";
            var system = await GoogleSheetsService.ImportAsync(
                dialog.CredentialPath, dialog.SpreadsheetUrl, dialog.TabName);
            LoadSystem(system);
            _status.Text = "Данные Google Sheets загружены.";
            Log("Импортировано из Google Sheets, N=" + system.Size);
        }
        catch (Exception ex) { ShowIOError(ex); }
        finally { SetBusy(false); }
    }

    private async Task ExportGoogleAsync()
    {
        if (_busy || _results.Count != 3) { RequireCalculated(); return; }
        LinearSystem system;
        try { system = ReadSystem(); }
        catch (Exception ex) { ShowIOError(ex); return; }
        using var dialog = new GoogleSettingsDialog(true, _previousGoogleUrl, _previousGoogleKey);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RememberGoogle(dialog);
        SetBusy(true);
        try
        {
            _status.Text = "Экспорт в новый лист Google Sheets…";
            string tab = await GoogleSheetsService.ExportAsync(
                dialog.CredentialPath, dialog.SpreadsheetUrl, system, _results);
            Log("Google Sheets: создан новый лист «" + tab + "». ");
            _status.Text = "Экспорт в Google Sheets выполнен.";
            MessageBox.Show(this, "Добавлен новый лист Google Таблицы:\n" + tab,
                "Экспорт выполнен", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowIOError(ex); }
        finally { SetBusy(false); }
    }

    private void RememberGoogle(GoogleSettingsDialog dialog)
    {
        _previousGoogleUrl = dialog.SpreadsheetUrl;
        _previousGoogleKey = dialog.CredentialPath;
    }

    private void RequireCalculated()
    {
        if (!_busy) MessageBox.Show(this, "Сначала выполни расчёт всеми тремя методами.",
            "Нет результата X", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowIOError(Exception ex)
    {
        _status.Text = "Ошибка ввода/вывода данных.";
        Log("Ошибка импорта/экспорта: " + ex.Message);
        MessageBox.Show(this, ex.Message, "Не удалось выполнить операцию",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Log(string message)
    {
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void ShowInstructions()
    {
        MessageBox.Show(this,
            "1. Выбери N от 2 до 50.\n" +
            "2. Заполни A1…AN и B в каждой строке или сгенерируй данные через «Данные».\n" +
            "3. Выбери «Вычисления → Рассчитать всеми методами».\n" +
            "4. Сравни векторы X и измеренное время каждого метода.\n" +
            "5. Через «Файл» можно читать и сохранять Excel / Google Таблицы.\n\n" +
            "Формат таблиц: первая строка — заголовки A1…AN, B; далее N строк чисел.\n" +
            "После B допускаются готовые колонки X, они игнорируются при импорте.\n\n" +
            "Для Google Sheets нужна авторизация сервисного аккаунта и предоставленный ему " +
            "доступ к нужной Google Таблице.",
            "Инструкция", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
