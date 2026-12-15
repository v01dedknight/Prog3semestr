using System.Globalization;

namespace Lab0_Task1_Programming.Controls
{
    public partial class Lab8CoordinateDescentControl : UserControl
    {
        private CoordinateExpression? _expression;
        private IReadOnlyList<CoordinateDescentSolver.Step> _history = Array.Empty<CoordinateDescentSolver.Step>();
        private bool _updating;
        private double _initialH;
        private bool _ready, _curveMode = true, _refreshing;
        private string _manualY = "3";

        public Lab8CoordinateDescentControl()
        {
            InitializeComponent();
            _ready = true;
            RefreshInputMode();
        }

        private static double ReadReal(TextBox box, string name)
        {
            if (!double.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value) || !double.IsFinite(value))
                throw new FormatException($"Некорректное значение {name}. Введите вещественное число.");
            return value;
        }

        private void Calculate_Click(object? sender, EventArgs e) => Run(true);
        private void Graph_Click(object? sender, EventArgs e) => Run(false);
        private void Clear_Click(object? sender, EventArgs e)
        {
            ClearResults();
            statusLabel.Text = "Результаты очищены. Введите данные и запустите расчёт.";
        }
        private void Generate_Click(object? sender, EventArgs e)
        {
            var r = Random.Shared;
            int a = r.Next(-5, 6), b = r.Next(-5, 6);
            if (_curveMode)
            {
                SetExample($"{r.Next(1, 5)}*(x-({a}))^2+({b})",
                    (a + r.Next(2, 7)).ToString(CultureInfo.InvariantCulture), "", "1", "0,001");
                statusLabel.Text = "Случайные данные сгенерированы. Запустите расчёт через меню.";
                return;
            }
            SetExample($"{r.Next(1, 5)}*(x-({a}))^2+{r.Next(1, 5)}*(y-({b}))^2", 
                (a + r.Next(2, 7)).ToString(CultureInfo.InvariantCulture),
                (b - r.Next(2, 7)).ToString(CultureInfo.InvariantCulture), "1", "0,001");
            statusLabel.Text = "Случайные данные сгенерированы. Запустите расчёт через меню.";
        }
        private void ExampleCurve_Click(object? sender, EventArgs e)
        {
            SetExample("(27-18*x+2*x^2)*exp(x/3)", "5", "", "1", "0,001"); Run(true);
        }
        private void ExampleCurve2_Click(object? sender, EventArgs e)
        {
            SetExample("(27-18*x+2*x^2)*exp(x)/3", "5", "", "1", "0,001"); Run(true);
        }
        private void Example1_Click(object? sender, EventArgs e)
        {
            SetExample("(x-2)^2+(y+1)^2", "5", "3", "1", "0,001"); Run(true);
        }
        private void Example2_Click(object? sender, EventArgs e)
        {
            SetExample("x^2+x*y+y^2", "4", "-3", "1", "0,001"); Run(true);
        }
        private void Example3_Click(object? sender, EventArgs e)
        {
            SetExample("(x-1,3)^2+2*(y+0,7)^2+5", "4", "2", "1", "0,001"); Run(true);
        }
        private void SetExample(string formula, string x, string y, string h, string epsilon)
        {
            ClearResults();
            _refreshing = true;
            try
            {
                formulaTextBox.Text = formula; xTextBox.Text = x;
                if (!string.IsNullOrEmpty(y)) _manualY = y;
                hTextBox.Text = h; epsilonTextBox.Text = epsilon;
            }
            finally { _refreshing = false; }
            RefreshInputMode();
            if (!_curveMode) yTextBox.Text = _manualY;
        }
        private void Input_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Run(true); }
        }
        private void Input_TextChanged(object? sender, EventArgs e)
        {
            if (!_ready || _refreshing) return;
            if (sender == yTextBox && !_curveMode) _manualY = yTextBox.Text;
            if (_history.Count != 0)
            {
                ClearResults();
                statusLabel.Text = "Входные данные изменены. Постройте график или повторите расчёт.";
            }
            if (sender == formulaTextBox || sender == xTextBox) RefreshInputMode();
        }
        private void RefreshInputMode()
        {
            if (!_ready || _refreshing) return;
            CoordinateExpression expression;
            try { expression = new CoordinateExpression(formulaTextBox.Text); }
            catch (FormatException) { if (_curveMode) SetAutoY("—"); return; }
            bool curve = !expression.UsesY;
            _refreshing = true;
            try
            {
                if (curve && !_curveMode) _manualY = yTextBox.Text;
                if (!curve && _curveMode) yTextBox.Text = _manualY;
                _curveMode = curve;
                formulaLabel.Text = curve ? "y = f(x):" : "f(x, y) =";
                yLabel.Text = curve ? "y₀ (авто):" : "y₀:";
                yTextBox.ReadOnly = curve;
                yTextBox.TabStop = !curve;
                historyGroup.Text = curve ? "История шагов по X" : "История шагов (X, затем Y)";
                graphGroup.Text = curve ? "График y=f(x) и траектория" : "График f(x,y) — карта высот и траектория";
                valueColumn.Visible = !curve; // Y уже содержит значение функции.
                if (curve)
                {
                    double v = double.NaN;
                    try { v = CoordinateDescentSolver.SafeValue(expression.Evaluate, ReadReal(xTextBox, "x₀"), 0); }
                    catch (FormatException) { }
                    yTextBox.Text = double.IsFinite(v) ? Detail(v) : "—";
                }
            }
            finally { _refreshing = false; }
        }
        private void SetAutoY(string text)
        {
            _refreshing = true;
            try { yTextBox.Text = text; }
            finally { _refreshing = false; }
        }
        private void ClearResults()
        {
            _updating = true;
            try
            {
                _expression = null;
                _history = Array.Empty<CoordinateDescentSolver.Step>();
                historyGrid.Rows.Clear();
                stepTrackBar.Value = 0;
                stepTrackBar.Maximum = 0;
                stepTrackBar.Enabled = false;
                stepLabel.Text = "Шаг: —";
                plotPanel.ClearPlot();
                resultLabel.Text = "Результат: —";
            }
            finally { _updating = false; }
        }
        private void Run(bool calculate)
        {
            ClearResults();
            try
            {
                var expression = new CoordinateExpression(formulaTextBox.Text);
                bool curve = !expression.UsesY;
                double x = ReadReal(xTextBox, "x₀"), y = curve ? 0 : ReadReal(yTextBox, "y₀");
                double h = ReadReal(hTextBox, "h"), epsilon = ReadReal(epsilonTextBox, "e");
                if (Math.Abs(x) > CoordinateDescentSolver.CoordinateLimit || Math.Abs(y) > CoordinateDescentSolver.CoordinateLimit)
                    throw new ArgumentException("Координаты по модулю не должны превышать 1e100.");
                if (h <= 0 || h > CoordinateDescentSolver.CoordinateLimit || epsilon < 1e-15 || epsilon > h)
                    throw new ArgumentException("Требуется 1e-15 ≤ e ≤ h ≤ 1e100.");
                double initialValue = CoordinateDescentSolver.SafeValue(expression.Evaluate, x, y);
                if (!double.IsFinite(initialValue)) throw new ArgumentException("Функция не определена в начальной точке.");
                CoordinateDescentSolver.Result? result = calculate
                    ? (curve ? CoordinateDescentSolver.SolveCurve(expression.Evaluate, x, h, epsilon)
                        : CoordinateDescentSolver.Solve(expression.Evaluate, x, y, h, epsilon)) : null;
                if (curve) y = initialValue;
                var history = result?.History ?? new[] { new CoordinateDescentSolver.Step(0, "Старт", x, y, initialValue, h) };
                _expression = expression; _initialH = h; _history = history;
                _updating = true;
                try
                {
                    historyGrid.SuspendLayout();
                    for (int i = 0; i < history.Count; i++)
                    {
                        var s = history[i];
                        // История показывает дополнительные значащие цифры для контроля шагов.
                        historyGrid.Rows.Add(i, s.Cycle, s.Action, Detail(s.X), Detail(s.Y), Detail(s.Value), Detail(s.H));
                    }
                    stepTrackBar.Maximum = history.Count - 1;
                    stepTrackBar.Enabled = history.Count > 1;
                    stepTrackBar.Value = history.Count - 1;
                    if (curve) plotPanel.DisplayCurve(expression.Evaluate, history, h, stepTrackBar.Value);
                    else plotPanel.Display(expression.Evaluate, history, h, stepTrackBar.Value);
                    SelectRow(stepTrackBar.Value);
                    UpdateStepLabel(stepTrackBar.Value);
                }
                finally { historyGrid.ResumeLayout(); _updating = false; }
                if (result == null)
                {
                    resultLabel.Text = curve ? $"Старт: x₀ = {Detail(x)}; y₀ = f(x₀) = {Detail(y)}"
                        : $"Старт: x₀ = {Detail(x)}; y₀ = {Detail(y)}; f = {Detail(initialValue)}";
                    statusLabel.Text = "График построен. Для поиска минимума запустите расчёт.";
                    return;
                }
                string F(double v) => ResultPrecisionFormatter.Format(v, epsilonTextBox.Text);
                var last = result.Last;
                string prefix = result.Reason == CoordinateDescentSolver.StopReason.Accuracy ? "Найденное приближение" : "Лучшее найденное значение";
                resultLabel.Text = (curve ? $"{prefix}: x = {F(last.X)}; y = f(x) = {F(last.Value)}\n"
                    : $"{prefix}: x = {F(last.X)}; y = {F(last.Y)}; f = {F(last.Value)}\n") +
                    $"Циклов: {result.Cycles}; перемещений: {result.Moves}; вычислений f: {result.Evaluations}; конечный h = {Detail(last.H)}";
                statusLabel.Text = result.Reason switch
                {
                    CoordinateDescentSolver.StopReason.Accuracy => curve ? "На шаге h ≤ e улучшения по X нет. Глобальный минимум не гарантируется."
                        : "На шаге h ≤ e улучшения по X и Y нет. Глобальный минимум не гарантируется.",
                    CoordinateDescentSolver.StopReason.NumericLimit => "Остановка: предел числовой точности или диапазона координат. Сходимость не подтверждена.",
                    _ => "Остановка: достигнут предел 5000 циклов. Сходимость не подтверждена."
                };
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or ArithmeticException)
            {
                ClearResults();
                statusLabel.Text = ex.Message;
                MessageBox.Show(this, ex.Message, "Лабораторная №8", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private static string Detail(double value) => value.ToString("G12", CultureInfo.CurrentCulture);
        private void SelectRow(int index)
        {
            if (index < 0 || index >= historyGrid.Rows.Count) return;
            historyGrid.ClearSelection();
            historyGrid.CurrentCell = historyGrid.Rows[index].Cells[0];
            historyGrid.Rows[index].Selected = true;
            if (historyGrid.DisplayedRowCount(false) > 0 && !historyGrid.Rows[index].Displayed)
                historyGrid.FirstDisplayedScrollingRowIndex = index;
        }
        private void UpdateStepLabel(int index)
        {
            var p = _history[index];
            stepLabel.Text = _curveMode
                ? $"Шаг {index}/{_history.Count - 1}: {p.Action}; x = {Detail(p.X)}; y = f(x) = {Detail(p.Value)}; h = {Detail(p.H)}"
                : $"Шаг {index}/{_history.Count - 1}: {p.Action}; x = {Detail(p.X)}; y = {Detail(p.Y)}; f = {Detail(p.Value)}; h = {Detail(p.H)}";
        }
        private void Track_ValueChanged(object? sender, EventArgs e)
        {
            if (_updating || _history.Count == 0) return;
            _updating = true;
            try
            {
                int index = stepTrackBar.Value;
                SelectRow(index); plotPanel.ShowStep(index); UpdateStepLabel(index);
            }
            finally { _updating = false; }
        }
        private void History_SelectionChanged(object? sender, EventArgs e)
        {
            if (_updating || _history.Count == 0 || historyGrid.CurrentRow == null) return;
            int index = historyGrid.CurrentRow.Index;
            if (index < 0 || index >= _history.Count) return;
            _updating = true;
            try { stepTrackBar.Value = index; plotPanel.ShowStep(index); UpdateStepLabel(index); }
            finally { _updating = false; }
        }
        private void Enlarge_Click(object? sender, EventArgs e)
        {
            if (_expression == null) Run(false);
            if (_expression == null || _history.Count == 0) return;
            using var window = new Form { Text = "Лабораторная №8 — График покоординатного спуска", Size = new Size(920, 820), StartPosition = FormStartPosition.CenterParent };
            var panel = new CoordinateDescentPlotPanel { Dock = DockStyle.Fill };
            if (_expression.UsesY) panel.Display(_expression.Evaluate, _history, _initialH, stepTrackBar.Value);
            else panel.DisplayCurve(_expression.Evaluate, _history, _initialH, stepTrackBar.Value);
            window.Controls.Add(panel);
            window.ShowDialog(this);
        }
    }
}
