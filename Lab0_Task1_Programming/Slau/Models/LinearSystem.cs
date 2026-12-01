namespace SlauLab6.Models;

/// <summary>
/// Исходная СЛАУ имеет вид A * X + B = 0, поэтому правая часть равна -B.
/// </summary>
public sealed class LinearSystem
{
    public int Size => B.Length;
    public double[,] A { get; }
    public double[] B { get; }

    public LinearSystem(double[,] a, double[] b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (b.Length < 2 || b.Length > 50 ||
            a.GetLength(0) != b.Length || a.GetLength(1) != b.Length)
        {
            throw new ArgumentException("Размер A должен быть N×N, B — длины N, 2 ≤ N ≤ 50.");
        }

        A = (double[,])a.Clone();
        B = (double[])b.Clone();

        foreach (var value in A)
            if (!double.IsFinite(value))
                throw new ArgumentException("A содержит NaN или бесконечность.");

        foreach (var value in B)
            if (!double.IsFinite(value))
                throw new ArgumentException("B содержит NaN или бесконечность.");
    }

    /// <summary>Максимальная абсолютная невязка |A*X+B|.</summary>
    public double MaxResidual(IReadOnlyList<double> x)
    {
        if (x.Count != Size) throw new ArgumentException("Размер X не совпадает с N.");
        double result = 0;
        for (int i = 0; i < Size; i++)
        {
            double value = B[i];
            for (int j = 0; j < Size; j++) value += A[i, j] * x[j];
            result = Math.Max(result, Math.Abs(value));
        }
        return result;
    }

    public static LinearSystem Example()
    {
        return new LinearSystem(
            new double[,] { { 3, 1, -1 }, { 2, 4, 1 }, { -1, 2, 5 } },
            new double[] { -2, -13, -18 });
        // Точный вектор решения: (1, 2, 3).
    }

    public static LinearSystem RandomStable(int n)
    {
        if (n < 2 || n > 50) throw new ArgumentOutOfRangeException(nameof(n));
        var a = new double[n, n];
        var b = new double[n];
        for (int i = 0; i < n; i++)
        {
            double sum = 0;
            for (int j = 0; j < n; j++)
            {
                if (i == j) continue;
                a[i, j] = Random.Shared.Next(-9, 10);
                sum += Math.Abs(a[i, j]);
            }
            a[i, i] = (Random.Shared.Next(2) == 0 ? -1 : 1)
                * (sum + Random.Shared.Next(2, 12));
            b[i] = Random.Shared.Next(-30, 31);
        }
        return new LinearSystem(a, b);
    }
}
