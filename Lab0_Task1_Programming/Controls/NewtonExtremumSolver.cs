using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab0_Task1_Programming.Controls
{
    // Решаем f'(x)=0 методом Ньютона. Половинный шаг сохраняет интервал
    // смены знака производной, если обычный шаг Ньютона ненадёжен.
    internal static class NewtonExtremumSolver
    {
        internal sealed record Iteration(int Number, double X, double Y, double First,
            double Second, double Left, double Right, string Action);
        internal sealed record Result(double X, double Y, bool IsMinimum,
            IReadOnlyList<Iteration> History, double Left, double Right,
            string Note, int CandidatesFound);
        private sealed record Bracket(double Left, double Right, double DL, double DR, bool Minimum);
        private const int ScanCount = 8192;
        private const int MaxIterations = 256;

        private static double Eval(Func<double, double> f, double x)
        {
            double y = f(x);
            if (!double.IsFinite(y)) throw new ArithmeticException($"f(x) не определена при x={x:G17}.");
            return y;
        }
        private static double Mid(double a, double b) => a + (b - a) * 0.5;
        private static bool BeforeRoot(double d, bool min) => min ? d < 0 : d > 0;
        private static double Resolution(double x) => Math.Max(Math.Abs(Math.BitIncrement(x) - x), Math.Abs(x - Math.BitDecrement(x)));

        private static List<Bracket> FindBrackets(Func<double, (double First, double Second)> derivative,
            double a, double b, out int invalid, out int zeros)
        {
            var candidates = new List<Bracket>();
            invalid = 0; zeros = 0;
            double previousX = a, previousD = 0;
            bool havePrevious = false;
            int consecutiveZeros = 0;
            for (int i = 0; i <= ScanCount; i++)
            {
                double x = i == ScanCount ? b : a + (b - a) * (i / (double)ScanCount);
                try
                {
                    double d = derivative(x).First;
                    if (!double.IsFinite(d)) throw new ArithmeticException();
                    if (d == 0)
                    {
                        zeros++; consecutiveZeros++;
                        // Один нулевой отсчёт может быть точным корнем. Длинное плато
                        // не выдаём за изолированную стационарную точку.
                        if (consecutiveZeros > 1) havePrevious = false;
                        continue;
                    }
                    if (havePrevious && x > previousX && Math.Sign(previousD) != Math.Sign(d))
                        candidates.Add(new Bracket(previousX, x, previousD, d, previousD < 0));
                    previousX = x; previousD = d; havePrevious = true; consecutiveZeros = 0;
                }
                catch (ArithmeticException) { havePrevious = false; consecutiveZeros = 0; invalid++; }
            }
            return candidates;
        }

        private static Result? SolveBracket(Func<double, double> f,
            Func<double, (double First, double Second)> derivative, double a, double b,
            double e, Bracket bracket, int count, double? initial)
        {
            double left = bracket.Left, right = bracket.Right;
            double dl = bracket.DL, dr = bracket.DR;
            double x = initial.HasValue && initial.Value > left && initial.Value < right
                ? initial.Value : Mid(left, right);
            double referenceSlope = Math.Max(Math.Abs(dl), Math.Abs(dr));
            // Сужаем сильнее заданного e, если это позволяет double. Это уменьшает
            // риск неверного округления и позволяет отличить полюс от корня f'.
            double target = Math.Min(e * 0.5, (right - left) * 1e-10);
            var history = new List<Iteration>();
            bool min = bracket.Minimum;
            bool converged = false;
            for (int i = 0; i < MaxIterations; i++)
            {
                var (d1, d2) = derivative(x);
                double y = Eval(f, x);
                if (d1 == 0)
                {
                    // Проверяем, что это изолированный корень, а не плато/артефакт.
                    // Исходный интервал уже имеет строго противоположные знаки.
                    history.Add(new Iteration(history.Count, x, y, d1, d2, left, right, "Точный нуль f' (в арифметике double)"));
                    converged = true;
                    break;
                }
                if (BeforeRoot(d1, min)) { left = x; dl = d1; }
                else { right = x; dr = d1; }
                double width = right - left;
                double mid = Mid(left, right);
                if (width <= Math.Max(target, 4 * Resolution(mid)) || mid <= left || mid >= right)
                {
                    if (width > e) return null;
                    // Из оставшихся точек выбираем наименьшую |f'|.
                    double best = Math.Abs(dl) <= Math.Abs(dr) ? left : right;
                    double bestD = Math.Min(Math.Abs(dl), Math.Abs(dr));
                    if (mid > left && mid < right && Math.Abs(derivative(mid).First) < bestD) best = mid;
                    if (best != x) history.Add(new Iteration(history.Count, x, y, d1, d2, left, right, "Интервал уточнён"));
                    x = best; converged = true; break;
                }
                double next = double.NaN;
                if (double.IsFinite(d2) && d2 != 0) next = x - d1 / d2;
                string action = "Шаг Ньютона";
                // Обычный шаг приоритетен. Если он не уменьшает рабочий интервал
                // достаточно, половинный шаг гарантирует дальнейшее сужение.
                if (!double.IsFinite(next) || next <= left || next >= right || next == x ||
                    next < left + width * 0.05 || next > right - width * 0.05)
                {
                    next = mid; action = "Половинный защитный шаг";
                }
                history.Add(new Iteration(history.Count, x, y, d1, d2, left, right, action));
                x = next;
            }
            if (!converged || !(x > a && x < b)) return null;
            var (slope, curvature) = derivative(x);
            double yFinal = Eval(f, x);
            // Не принимаем скачок производной или полюс за корень.
            if (slope != 0 && Math.Abs(slope) / referenceSlope > 1e-4) return null;
            // Проверяем знаки по обе стороны от ответа в исходной локальной скобке.
            double probe = Math.Min(x - bracket.Left, bracket.Right - x) * 0.5;
            if (probe <= 0) probe = (bracket.Right - bracket.Left) * 0.125;
            double p = Math.Max(a, x - probe), q = Math.Min(b, x + probe);
            if (!(p < x && x < q)) return null;
            double dp = derivative(p).First, dq = derivative(q).First;
            if (dp == 0 || dq == 0 || !BeforeRoot(dp, min) || BeforeRoot(dq, min)) return null;
            double yp = Eval(f, p), yq = Eval(f, q);
            double valueTolerance = 32 * Math.Max(Resolution(yFinal), Math.Max(Resolution(yp), Resolution(yq)));
            if (min ? (yFinal - yp > valueTolerance || yFinal - yq > valueTolerance)
                    : (yp - yFinal > valueTolerance || yq - yFinal > valueTolerance)) return null;
            if (history.Count == 0 || history[^1].X != x)
                history.Add(new Iteration(history.Count, x, yFinal, slope, curvature, left, right, "Найденная точка"));
            else history[^1] = history[^1] with { Action = "Найденная точка" };
            return new Result(x, yFinal, min, history, left, right,
                "Подтверждена смена знака f' и проверены соседние значения f(x).", count);
        }

        internal static Result? Find(Func<double, double> f, Func<double, (double First, double Second)> derivative,
            double a, double b, double e, bool minimum, double? x0, out string diagnostics)
        {
            if (!(a < b) || !(e > 0) || !double.IsFinite(b - a) || !double.IsFinite(e))
                throw new ArgumentException("Проверьте a, b, e: требуется конечный интервал a < b, e > 0.");
            if (e < Math.Max(Resolution(a), Resolution(b)))
                throw new ArgumentException("Точность e меньше разрешения double на данном интервале.");
            var brackets = FindBrackets(derivative, a, b, out int invalid, out int zeros)
                .Where(p => p.Minimum == minimum).ToList();
            var solutions = new List<Result>();
            foreach (Bracket bracket in brackets)
            {
                try
                {
                    Result? result = SolveBracket(f, derivative, a, b, e, bracket, brackets.Count, x0);
                    if (result != null) solutions.Add(result);
                }
                catch (ArithmeticException) { /* Не подтверждаем проблемную точку. */ }
            }
            string kind = minimum ? "минимум" : "максимум";
            string warning = invalid > 0 ? $" На {invalid} отсчётах функция или производная не определена." : "";
            if (zeros == ScanCount + 1) warning += " Производная равна нулю на всех отсчётах; изолированный экстремум не определён.";
            if (solutions.Count == 0)
            {
                diagnostics = $"Внутренний стационарный {kind} не подтверждён. " +
                    "Возможны граница, излом, разрыв или слишком узкий экстремум. Попробуйте сузить интервал." + warning;
                return null;
            }
            Result selected = x0.HasValue ? solutions.OrderBy(p => Math.Abs(p.X - x0.Value)).First()
                : minimum ? solutions.OrderBy(p => p.Y).First() : solutions.OrderByDescending(p => p.Y).First();
            diagnostics = $"{(minimum ? "Минимум" : "Максимум")}: подтверждено точек {solutions.Count}. " +
                (x0.HasValue ? "Выбрана ближайшая к x0." : "Выбрана лучшая по f(x) среди найденных.") +
                (solutions.Count < brackets.Count ? " Часть кандидатов не прошла проверку." : "") + warning;
            return selected;
        }
    }
}
