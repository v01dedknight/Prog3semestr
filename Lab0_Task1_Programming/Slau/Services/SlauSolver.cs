using System.Diagnostics;
using SlauLab6.Models;

namespace SlauLab6.Services;

public enum SolutionMethod { Gauss, GaussJordan, Cramer }

public sealed record SolveResult(
    SolutionMethod Method,
    double[] X,
    TimeSpan Elapsed,
    double MaxResidual);

public static class SlauSolver
{
    // Порог относительно наибольшего исходного коэффициента.
    private const double RelativePivotTolerance = 1e-12;

    public static Task<SolveResult> SolveAsync(
        LinearSystem system, SolutionMethod method, CancellationToken token)
    {
        return Task.Run(() =>
        {
            var stopwatch = Stopwatch.StartNew();
            var x = method switch
            {
                SolutionMethod.Gauss => Gauss(system, token),
                SolutionMethod.GaussJordan => GaussJordan(system, token),
                SolutionMethod.Cramer => Cramer(system, token),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
            stopwatch.Stop();
            return new SolveResult(method, x, stopwatch.Elapsed, system.MaxResidual(x));
        }, token);
    }

    public static double[] Gauss(LinearSystem system, CancellationToken token = default)
    {
        int n = system.Size;
        double[,] a = (double[,])system.A.Clone();
        double[] rhs = system.B.Select(v => -v).ToArray();
        double tolerance = PivotTolerance(system.A);

        for (int k = 0; k < n; k++)
        {
            token.ThrowIfCancellationRequested();
            int pivot = PivotRow(a, k);
            if (Math.Abs(a[pivot, k]) <= tolerance) throw SingularException();
            SwapRows(a, rhs, pivot, k);

            for (int i = k + 1; i < n; i++)
            {
                double factor = a[i, k] / a[k, k];
                a[i, k] = 0;
                for (int j = k + 1; j < n; j++)
                    a[i, j] -= factor * a[k, j];
                rhs[i] -= factor * rhs[k];
            }
        }

        var x = new double[n];
        for (int i = n - 1; i >= 0; i--)
        {
            token.ThrowIfCancellationRequested();
            double sum = rhs[i];
            for (int j = i + 1; j < n; j++) sum -= a[i, j] * x[j];
            x[i] = sum / a[i, i];
        }
        EnsureFinite(x);
        return x;
    }

    public static double[] GaussJordan(LinearSystem system, CancellationToken token = default)
    {
        int n = system.Size;
        double[,] a = (double[,])system.A.Clone();
        double[] rhs = system.B.Select(v => -v).ToArray();
        double tolerance = PivotTolerance(system.A);

        for (int k = 0; k < n; k++)
        {
            token.ThrowIfCancellationRequested();
            int pivot = PivotRow(a, k);
            if (Math.Abs(a[pivot, k]) <= tolerance) throw SingularException();
            SwapRows(a, rhs, pivot, k);

            double diagonal = a[k, k];
            for (int j = 0; j < n; j++) a[k, j] /= diagonal;
            rhs[k] /= diagonal;

            for (int i = 0; i < n; i++)
            {
                if (i == k) continue;
                double factor = a[i, k];
                a[i, k] = 0;
                for (int j = 0; j < n; j++)
                {
                    if (j != k) a[i, j] -= factor * a[k, j];
                }
                rhs[i] -= factor * rhs[k];
            }
        }
        EnsureFinite(rhs);
        return rhs;
    }

    /// <summary>
    /// Формулы Крамера: Xi = det(Ai) / det(A); Ai отличается заменой
    /// i-го столбца на -B. Определители вычисляются методом исключения
    /// с частичным выбором ведущего элемента. Логарифмы предотвращают
    /// переполнение произведения диагональных элементов.
    /// </summary>
    public static double[] Cramer(LinearSystem system, CancellationToken token = default)
    {
        int n = system.Size;
        double tolerance = PivotTolerance(system.A);
        var detA = DeterminantLog(system.A, tolerance, token);
        if (detA.Sign == 0) throw SingularException();

        var x = new double[n];
        for (int col = 0; col < n; col++)
        {
            token.ThrowIfCancellationRequested();
            var replacement = (double[,])system.A.Clone();
            for (int row = 0; row < n; row++)
                replacement[row, col] = -system.B[row];
            var det = DeterminantLog(replacement, 0.0, token);
            if (det.Sign == 0) { x[col] = 0; continue; }
            double logRatio = det.LogAbsolute - detA.LogAbsolute;
            if (logRatio > 700) throw new ArithmeticException("Численное переполнение метода Крамера.");
            x[col] = det.Sign * detA.Sign * Math.Exp(logRatio);
        }
        EnsureFinite(x);
        return x;
    }

    private readonly record struct DeterminantData(int Sign, double LogAbsolute);

    private static DeterminantData DeterminantLog(
        double[,] source, double tolerance, CancellationToken token)
    {
        var a = (double[,])source.Clone();
        int n = a.GetLength(0);
        int sign = 1;
        double logAbs = 0;
        for (int k = 0; k < n; k++)
        {
            token.ThrowIfCancellationRequested();
            int pivot = PivotRow(a, k);
            if (Math.Abs(a[pivot, k]) <= tolerance) return new DeterminantData(0, 0);
            if (pivot != k)
            {
                for (int j = 0; j < n; j++)
                    (a[k, j], a[pivot, j]) = (a[pivot, j], a[k, j]);
                sign = -sign;
            }
            double diagonal = a[k, k];
            if (diagonal < 0) sign = -sign;
            logAbs += Math.Log(Math.Abs(diagonal));
            for (int i = k + 1; i < n; i++)
            {
                double factor = a[i, k] / diagonal;
                a[i, k] = 0;
                for (int j = k + 1; j < n; j++)
                    a[i, j] -= factor * a[k, j];
            }
        }
        return new DeterminantData(sign, logAbs);
    }

    private static int PivotRow(double[,] a, int column)
    {
        int result = column;
        double max = Math.Abs(a[column, column]);
        for (int row = column + 1; row < a.GetLength(0); row++)
        {
            double value = Math.Abs(a[row, column]);
            if (value > max) { max = value; result = row; }
        }
        return result;
    }

    private static void SwapRows(double[,] a, double[] rhs, int first, int second)
    {
        if (first == second) return;
        for (int col = 0; col < a.GetLength(1); col++)
            (a[first, col], a[second, col]) = (a[second, col], a[first, col]);
        (rhs[first], rhs[second]) = (rhs[second], rhs[first]);
    }

    private static double PivotTolerance(double[,] a)
    {
        double max = 0;
        foreach (double v in a) max = Math.Max(max, Math.Abs(v));
        return Math.Max(1e-300, max) * RelativePivotTolerance;
    }

    private static InvalidOperationException SingularException() =>
        new("Матрица A вырождена или плохо обусловлена: устойчивое единственное решение не найдено.");

    private static void EnsureFinite(double[] values)
    {
        if (values.Any(v => !double.IsFinite(v)))
            throw new ArithmeticException("Численное переполнение при вычислении решения.");
    }
}
