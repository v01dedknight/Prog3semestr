using Lab0_Task1_Programming.Controls;

int passed = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
void Near(double actual, double expected, double tolerance, string message) =>
    Check(Math.Abs(actual - expected) <= tolerance, $"{message}: {actual:G17} != {expected:G17}");
void Test(string name, Action action)
{
    action(); passed++; Console.WriteLine("OK: " + name);
}
void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}
CoordinateDescentSolver.Result Solve(string formula, double x, double y, double h = 1, double e = .001, int max = 5000)
    => CoordinateDescentSolver.Solve(new CoordinateExpression(formula).Evaluate, x, y, h, e, max);
void Invariants(CoordinateDescentSolver.Result result)
{
    int moves = 0;
    for (int i = 1; i < result.History.Count; i++)
    {
        var a = result.History[i - 1]; var b = result.History[i];
        Check(b.Value <= a.Value, "Function must not increase");
        Check(a.X == b.X || a.Y == b.Y, "Only one coordinate per step");
        Check(b.H <= a.H, "Step must not increase");
        if (b.Action == "h / 2")
        {
            Check(b.X == a.X && b.Y == a.Y && b.H == a.H / 2, "Step reduction without motion");
            Check(i >= 2 && a.Action == "Y: нет" && result.History[i - 2].Action == "X: нет", "Reduction only after unsuccessful cycle");
        }
        if (a.X != b.X || a.Y != b.Y)
        {
            moves++;
            Check(b.Value < a.Value, "Accepted movement must reduce f");
            Near(Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y), b.H, 1e-10, "Step length");
        }
    }
    Check(moves == result.Moves, "Movement count");
}
Test("Quadratic", () => {
    var r = Solve("(x-2)^2+(y+1)^2", 5, 3);
    Check(r.Reason == CoordinateDescentSolver.StopReason.Accuracy, "Accuracy expected");
    Near(r.Last.X, 2, .001, "x"); Near(r.Last.Y, -1, .001, "y"); Near(r.Last.Value, 0, 1e-10, "f");
    Check(r.Moves == 7 && r.Last.H <= .001, "Counts and final step"); Invariants(r);
});
Test("Mixed term", () => {
    var r = Solve("x^2+x*y+y^2", 4, -3);
    Check(r.Reason == CoordinateDescentSolver.StopReason.Accuracy, "Accuracy expected");
    Near(r.Last.X, 0, .002, "x"); Near(r.Last.Y, 0, .002, "y"); Invariants(r);
});
Test("Fractional minimum and decimal comma", () => {
    var r = Solve("f(x,y)=(x-1,3)^2+2*(y+0,7)^2+5", 4, 2);
    Near(r.Last.X, 1.3, .001, "x"); Near(r.Last.Y, -.7, .001, "y"); Near(r.Last.Value, 5, 1e-6, "f"); Invariants(r);
});
Test("Start at minimum", () => {
    var r = Solve("x^2+y^2", 0, 0);
    Check(r.Moves == 0 && r.Reason == CoordinateDescentSolver.StopReason.Accuracy && r.Last.H <= .001, "Stationary start"); Invariants(r);
});
Test("Domain boundary", () => {
    var r = Solve("sqrt(x)+y^2", 2, 1);
    Near(r.Last.X, 0, .001, "x"); Near(r.Last.Y, 0, .001, "y"); Invariants(r);
});
Test("Unbounded function and cycle limit", () => {
    var r = Solve("-x-y", 0, 0, 1, .001, 12);
    Check(r.Reason == CoordinateDescentSolver.StopReason.CycleLimit && r.Cycles == 12, "Cycle limit");
    Near(r.Last.Value, -24, 0, "f"); Invariants(r);
});
Test("Numeric limit", () => {
    var r = Solve("x^2+y^2", 1e20, 1e20, 1, .001);
    Check(r.Reason == CoordinateDescentSolver.StopReason.NumericLimit, "Floating point limit");
});
Test("Bad data", () => {
    Throws<ArgumentException>(() => Solve("x^2+y^2", 0, 0, 0));
    Throws<ArgumentException>(() => Solve("x^2+y^2", 0, 0, 1, 2));
    Throws<ArgumentException>(() => Solve("sqrt(x)+y", -1, 0));
    Throws<FormatException>(() => new CoordinateExpression("x+"));
    Throws<FormatException>(() => new CoordinateExpression("unknown(x)"));
});
Test("Parser precedence, powers and functions", () => {
    Near(new CoordinateExpression("z=-x^2+2^3^2+sin(pi/2)+1,5*y").Evaluate(3, 2), 507, 1e-12, "expression");
    Near(new CoordinateExpression("exp(0)+sqrt(y)+1e-3*x").Evaluate(2, 4), 3.002, 1e-12, "scientific notation");
});
Test("Display precision", () => {
    Check(ResultPrecisionFormatter.GetDecimalPlaces("0,001") == 3, "comma precision");
    Check(ResultPrecisionFormatter.GetDecimalPlaces("1e-4") == 4, "exponent precision");
});
Console.WriteLine($"Passed {passed} tests.");
