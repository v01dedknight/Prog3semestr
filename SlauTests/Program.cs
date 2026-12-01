using SlauLab6.Models;
using SlauLab6.Services;

var failures = new List<string>();

void Check(string testName, Action action)
{
    try { action(); Console.WriteLine("OK: " + testName); }
    catch (Exception ex) { failures.Add(testName + " — " + ex.Message); Console.WriteLine("FAIL: " + testName); }
}

Check("Контрольная система 3x3 → X=(1,2,3), все методы", () =>
{
    var s = LinearSystem.Example();
    double[] expected = { 1, 2, 3 };
    foreach (SolutionMethod method in Enum.GetValues<SolutionMethod>())
    {
        double[] x = method switch
        {
            SolutionMethod.Gauss => SlauSolver.Gauss(s),
            SolutionMethod.GaussJordan => SlauSolver.GaussJordan(s),
            _ => SlauSolver.Cramer(s)
        };
        for (int i = 0; i < expected.Length; i++)
            if (Math.Abs(x[i] - expected[i]) > 1e-9)
                throw new Exception($"Метод {method}, x{i + 1} = {x[i]}, ожидалось {expected[i]}");
        if (s.MaxResidual(x) > 1e-9) throw new Exception($"Метод {method}: высокая невязка");
    }
});

Check("Невырожденная система 2x2", () =>
{
    var s = new LinearSystem(new double[,] { { 2, 1 }, { 1, -1 } }, new double[] { -5, -1 });
    // 2*x1 + x2 = 5; x1 - x2 = 1; x=(2,1).
    foreach (var x in new[] { SlauSolver.Gauss(s), SlauSolver.GaussJordan(s), SlauSolver.Cramer(s) })
        if (Math.Abs(x[0] - 2) > 1e-9 || Math.Abs(x[1] - 1) > 1e-9)
            throw new Exception("Неверное решение 2x2");
});

Check("Вырожденная матрица 2x2 — отказ во всех методах", () =>
{
    var s = new LinearSystem(new double[,] { { 1, 2 }, { 2, 4 } }, new double[] { -3, -6 });
    foreach (Func<double[]> solver in new Func<double[]>[]
        { () => SlauSolver.Gauss(s), () => SlauSolver.GaussJordan(s), () => SlauSolver.Cramer(s) })
    {
        try { _ = solver(); throw new Exception("Вырожденная матрица не обнаружена"); }
        catch (InvalidOperationException) { /* Ожидаемая ошибка */ }
    }
});

Check("Случайная диагонально преобладающая матрица 50x50", () =>
{
    var s = LinearSystem.RandomStable(50);
    foreach (var x in new[] { SlauSolver.Gauss(s), SlauSolver.GaussJordan(s), SlauSolver.Cramer(s) })
        if (s.MaxResidual(x) > 1e-5) throw new Exception("Невязка больше 1e-5");
});

Check("Табличный формат: экспорт → импорт A/B", () =>
{
    var original = LinearSystem.Example();
    var rows = TabularData.Serialize(original, new Dictionary<SolutionMethod, SolveResult>());
    var restored = TabularData.Parse(rows);
    for (int i = 0; i < original.Size; i++)
    {
        if (original.B[i] != restored.B[i]) throw new Exception("B изменён");
        for (int j = 0; j < original.Size; j++)
            if (original.A[i, j] != restored.A[i, j]) throw new Exception("A изменена");
    }
});

Check("Проверка некорректного значения", () =>
{
    if (TabularData.TryNumber("abc", out _)) throw new Exception("Текст принят за число");
    if (!TabularData.TryNumber("1,5", out double val) || Math.Abs(val - 1.5) > 1e-12)
        throw new Exception("Десятичная запятая не обрабатывается");
});

Console.WriteLine($"\nТестов: {6}, ошибок: {failures.Count}");
foreach (string fail in failures) Console.Error.WriteLine(fail);
return failures.Count == 0 ? 0 : 1;
