using Lab0_Task1_Programming.Controls;

// Самостоятельная проверка исходных C#-вычислений без WinForms.
var tests = new (string Formula, double A, double B, bool Minimum, double? X0, double? Expected)[]
{
    ("x^2-4*x+5", -2, 6, true, null, 2),
    ("-(x-2)^2+5", -2, 6, false, null, 2),
    ("(x-0.123)^4", -2, 6, true, null, 0.123),
    ("sin(x)", 0, 10, true, null, 1.5*Math.PI),
    ("sin(x)", 0, 10, false, 7, 2.5*Math.PI),
    ("x^3", -2, 6, true, null, null),
    ("1/(x-0.123)^2", -2, 6, false, null, null),
    ("(27-18*x+2*x^2)*exp(-x/3)", 0, 8, true, null, (30-Math.Sqrt(252))/4),
    ("exp(x)-3*x", -2, 6, true, null, Math.Log(3)),
    ("(x-2)^2+1e15", -2, 6, true, null, 2),
    ("ln(x)^2", 0.1, 10, true, null, 1),
    ("x", -2, 6, true, null, null),
    ("sqrt(x)", 0, 8, true, null, null),
    ("(x-2)^2+3", -2, 6, false, null, null),
    ("abs(x)", -2, 6, true, null, null),
    ("7", -2, 6, true, null, null),
};
int failed = 0;
foreach (var t in tests)
{
    var f = new MathExpression(t.Formula);
    var d = new NewtonDerivativeExpression(f);
    var r = NewtonExtremumSolver.Find(f.Evaluate, d.Derivatives, t.A, t.B, 1e-8, t.Minimum, t.X0, out var diagnostic);
    bool ok = t.Expected.HasValue ? r != null && Math.Abs(r.X - t.Expected.Value) <= 1e-8 : r == null;
    if (!ok) failed++;
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {t.Formula}: {(r == null ? "нет подтверждённого экстремума" : $"x={r.X:G17}, f={r.Y:G17}")} | {diagnostic}");
}
Console.WriteLine($"{tests.Length - failed}/{tests.Length}");
return failed == 0 ? 0 : 1;
