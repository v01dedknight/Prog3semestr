using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab0_Task1_Programming.Controls
{
    internal readonly record struct ApproximationPoint(double X, double Y);

    internal sealed class LeastSquaresResult
    {
        public int Degree { get; }
        public double[] Coefficients { get; }
        public double Sse { get; }
        public double Rmse { get; }
        private readonly double[] normalized;
        private readonly double center, scale, yScale;

        public LeastSquaresResult(int degree, double[] coefficients, double[] normalized,
            double center, double scale, double yScale, double sse, double rmse)
        {
            Degree = degree; Coefficients = coefficients; this.normalized = normalized;
            this.center = center; this.scale = scale; this.yScale = yScale;
            Sse = sse; Rmse = rmse;
        }

        public double Evaluate(double x)
        {
            double t = (x - center) / scale;
            double value = 0;
            for (int j = Degree; j >= 0; j--) value = value * t + normalized[j];
            return value * yScale;
        }
    }

    internal static class LeastSquaresSolver
    {
        // Минимизируем сумму (y_i - f(x_i))^2. Решаем задачу МНК через QR,
        // не образуя A^T A: это уменьшает потерю точности.
        public static LeastSquaresResult Fit(IReadOnlyList<ApproximationPoint> points, int degree)
        {
            if (degree != 1 && degree != 2) throw new ArgumentOutOfRangeException(nameof(degree));
            int m = points.Count, k = degree + 1;
            if (m < k || points.Select(p => p.X).Distinct().Count() < k)
                throw new ArgumentException($"Для степени {degree} необходимо минимум {k} различных x.");
            if (points.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
                throw new ArgumentException("Все координаты должны быть конечными числами.");
            double min = points.Min(p => p.X), max = points.Max(p => p.X);
            double center = min / 2 + max / 2;
            double scale = Math.Max(Math.Abs(max - center), Math.Abs(min - center));
            double yScale = points.Max(p => Math.Abs(p.Y));
            if (yScale == 0) yScale = 1;
            if (scale == 0 || !double.IsFinite(scale)) throw new ArithmeticException("Недопустимый диапазон x.");
            var q = new double[k][];
            var r = new double[k, k];
            var rhs = new double[m];
            for (int i = 0; i < m; i++) rhs[i] = points[i].Y / yScale;
            for (int j = 0; j < k; j++)
            {
                var v = new double[m];
                for (int i = 0; i < m; i++)
                {
                    double t = (points[i].X - center) / scale;
                    v[i] = j == 0 ? 1 : j == 1 ? t : t * t;
                }
                // Модифицированный Грам — Шмидт с повторной ортогонализацией.
                for (int pass = 0; pass < 2; pass++)
                    for (int p = 0; p < j; p++)
                    {
                        double projection = Dot(q[p], v);
                        r[p, j] += projection;
                        for (int i = 0; i < m; i++) v[i] -= projection * q[p][i];
                    }
                double norm = Math.Sqrt(Dot(v, v));
                if (norm <= 1e-12 * Math.Sqrt(m))
                    throw new ArithmeticException("Точки слишком близки по x: коэффициенты не определяются устойчиво.");
                r[j, j] = norm;
                for (int i = 0; i < m; i++) v[i] /= norm;
                q[j] = v;
            }
            // Обратный ход для R*b = Q^T*y.
            var b = new double[k];
            for (int j = k - 1; j >= 0; j--)
            {
                double sum = Dot(q[j], rhs);
                for (int p = j + 1; p < k; p++) sum -= r[j, p] * b[p];
                b[j] = sum / r[j, j];
            }
            // Из t=(x-center)/scale возвращаемся к степеням x.
            double shift = center / scale;
            double b2 = degree == 2 ? b[2] : 0;
            var a = new double[k];
            a[0] = (b[0] + shift * (shift * b2 - b[1])) * yScale;
            a[1] = ((b[1] - 2 * shift * b2) / scale) * yScale;
            if (degree == 2) a[2] = ((b2 / scale) / scale) * yScale;
            double sumSquares = 0;
            for (int i = 0; i < m; i++)
            {
                double t = (points[i].X - center) / scale;
                double residual = rhs[i] - (b[0] + t * (b[1] + t * b2));
                sumSquares += residual * residual;
            }
            double rmse = Math.Sqrt(sumSquares / m) * yScale;
            double normResidual = Math.Sqrt(sumSquares) * yScale;
            double sse = normResidual * normResidual;
            if (a.Any(v => !double.IsFinite(v)) || !double.IsFinite(sse) || !double.IsFinite(rmse))
                throw new ArithmeticException("Слишком большой масштаб координат. Уменьшите значения x и y.");
            return new LeastSquaresResult(degree, a, b, center, scale, yScale, sse, rmse);
        }

        private static double Dot(double[] a, double[] b)
        {
            double sum = 0, correction = 0;
            for (int i = 0; i < a.Length; i++)
            {
                double term = a[i] * b[i] - correction;
                double next = sum + term;
                correction = (next - sum) - term;
                sum = next;
            }
            return sum;
        }
    }
}
