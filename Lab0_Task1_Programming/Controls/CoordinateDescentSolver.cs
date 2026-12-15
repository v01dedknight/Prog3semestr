using System;
using System.Collections.Generic;

namespace Lab0_Task1_Programming.Controls
{
    // Циклический покоординатный спуск без производных: сначала X, затем Y.
    internal static class CoordinateDescentSolver
    {
        public const int MaximumCycles = 5000;
        public const double CoordinateLimit = 1e100;
        internal enum StopReason { Accuracy, CycleLimit, NumericLimit }
        internal sealed record Step(int Cycle, string Action, double X, double Y, double Value, double H);
        internal sealed record Result(IReadOnlyList<Step> History, int Cycles, int Moves,
            int Evaluations, StopReason Reason)
        {
            public Step Last => History[History.Count - 1];
        }

        internal static double SafeValue(Func<double, double, double> function, double x, double y)
        {
            try
            {
                double f = function(x, y);
                return double.IsFinite(f) ? f : double.NaN;
            }
            catch (ArithmeticException) { return double.NaN; }
        }

        public static Result Solve(Func<double, double, double> function,
            double x, double y, double h, double epsilon, int maxCycles = MaximumCycles)
            => SolveCore(function, x, y, h, epsilon, maxCycles, 2);

        // В одномерном режиме Y — значение функции, не независимая координата.
        public static Result SolveCurve(Func<double, double> function, double x,
            double h, double epsilon, int maxCycles = MaximumCycles)
        {
            var result = SolveCore((px, _) => function(px), x, 0, h, epsilon, maxCycles, 1);
            var history = new List<Step>(result.History.Count);
            foreach (var step in result.History) history.Add(step with { Y = step.Value });
            return result with { History = history };
        }

        private static Result SolveCore(Func<double, double, double> function,
            double x, double y, double h, double epsilon, int maxCycles, int axisCount)
        {
            if (!double.IsFinite(x) || !double.IsFinite(y) || Math.Abs(x) > CoordinateLimit || Math.Abs(y) > CoordinateLimit)
                throw new ArgumentException("Координаты должны быть конечными, по модулю не больше 1e100.");
            if (!double.IsFinite(h) || h <= 0 || h > CoordinateLimit)
                throw new ArgumentException("Шаг h должен быть положительным и не больше 1e100.");
            if (!double.IsFinite(epsilon) || epsilon < 1e-15 || epsilon > h)
                throw new ArgumentException("Точность e должна быть от 1e-15 до h включительно.");
            if (maxCycles < 1 || maxCycles > MaximumCycles)
                throw new ArgumentOutOfRangeException(nameof(maxCycles));
            double value = SafeValue(function, x, y);
            if (!double.IsFinite(value)) throw new ArgumentException("Функция не определена в начальной точке.");
            var history = new List<Step> { new(0, "Старт", x, y, value, h) };
            int moves = 0, evaluations = 1;
            for (int cycle = 1; cycle <= maxCycles; cycle++)
            {
                bool moved = false, blocked = false;
                for (int axis = 0; axis < axisCount; axis++)
                {
                    double bestX = x, bestY = y, bestValue = value;
                    string action = axis == 0 ? "X: нет" : "Y: нет";
                    // Проверяем обе стороны от ОДНОЙ текущей точки, не от пробной.
                    foreach (int direction in new[] { -1, 1 })
                    {
                        double px = axis == 0 ? x + direction * h : x;
                        double py = axis == 1 ? y + direction * h : y;
                        if ((px == x && py == y) || Math.Abs(px) > CoordinateLimit || Math.Abs(py) > CoordinateLimit)
                        { blocked = true; continue; }
                        double candidate = SafeValue(function, px, py);
                        evaluations++;
                        if (double.IsFinite(candidate) && candidate < bestValue)
                        {
                            bestX = px; bestY = py; bestValue = candidate;
                            action = (axis == 0 ? "X" : "Y") + (direction < 0 ? " − h" : " + h");
                        }
                    }
                    if (bestValue < value) { moves++; moved = true; }
                    x = bestX; y = bestY; value = bestValue;
                    history.Add(new(cycle, action, x, y, value, h));
                }
                if (!moved)
                {
                    if (blocked) return new(history, cycle, moves, evaluations, StopReason.NumericLimit);
                    if (h <= epsilon) return new(history, cycle, moves, evaluations, StopReason.Accuracy);
                    h /= 2;
                    history.Add(new(cycle, "h / 2", x, y, value, h));
                }
            }
            return new(history, maxCycles, moves, evaluations, StopReason.CycleLimit);
        }
    }
}
