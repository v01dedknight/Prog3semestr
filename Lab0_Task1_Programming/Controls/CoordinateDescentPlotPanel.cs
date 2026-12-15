using System.Drawing.Drawing2D;
using System.Globalization;

namespace Lab0_Task1_Programming.Controls
{
    // Карта высот f(x,y) (вид сверху) и траектория принятия шагов.
    public sealed partial class CoordinateDescentPlotPanel : Panel
    {
        private Bitmap? _map;
        private IReadOnlyList<CoordinateDescentSolver.Step> _history = Array.Empty<CoordinateDescentSolver.Step>();
        private int _step;
        private double _left, _right, _bottom, _top;
        private double _low, _high;
        public CoordinateDescentPlotPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;
        }
        internal void Display(Func<double, double, double> function,
            IReadOnlyList<CoordinateDescentSolver.Step> history, double h, int step)
        {
            _curveSamples = null;
            _history = history;
            _step = Math.Clamp(step, 0, history.Count - 1);
            double xmin = history.Min(p => p.X), xmax = history.Max(p => p.X);
            double ymin = history.Min(p => p.Y), ymax = history.Max(p => p.Y);
            double cx = xmin + (xmax - xmin) / 2, cy = ymin + (ymax - ymin) / 2;
            double scale = Math.Max(Math.Max(Math.Abs(cx), Math.Abs(cy)) * 1e-14, 1e-15);
            double radius = Math.Max(Math.Max(xmax - xmin, ymax - ymin) * .65, Math.Max(h * 2, scale));
            _left = cx - radius; _right = cx + radius;
            _bottom = cy - radius; _top = cy + radius;
            const int n = 100;
            var samples = new double[n, n];
            var finite = new List<double>(n * n);
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double value = CoordinateDescentSolver.SafeValue(function,
                        _left + (_right - _left) * (i + .5) / n,
                        _top - (_top - _bottom) * (j + .5) / n);
                    samples[i, j] = value;
                    if (double.IsFinite(value)) finite.Add(value);
                }
            finite.Sort();
            _low = finite.Count == 0 ? double.NaN : finite[0];
            _high = finite.Count == 0 ? double.NaN : finite[(int)((finite.Count - 1) * .95)];
            _map?.Dispose();
            _map = new Bitmap(n, n);
            double divisor = Math.Max(Math.Abs(_low), Math.Abs(_high));
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double v = samples[i, j];
                    if (!double.IsFinite(v)) { _map.SetPixel(i, j, Color.LightGray); continue; }
                    double t = divisor == 0 || _low == _high ? 0 :
                        Math.Clamp((v / divisor - _low / divisor) / (_high / divisor - _low / divisor), 0, 1);
                    if (!double.IsFinite(t)) t = v >= _high ? 1 : 0;
                    // Холодные цвета — низкие значения, тёплые — высокие.
                    _map.SetPixel(i, j, Color.FromArgb((int)(52 + 195 * t), (int)(126 + 65 * t), (int)(207 - 140 * t)));
                }
            Invalidate();
        }
        internal void ShowStep(int step)
        {
            _step = Math.Clamp(step, 0, Math.Max(0, _history.Count - 1));
            Invalidate();
        }
        internal void ClearPlot()
        {
            _map?.Dispose(); _map = null;
            _curveSamples = null;
            _history = Array.Empty<CoordinateDescentSolver.Step>(); _step = 0;
            Invalidate();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _map?.Dispose();
            base.Dispose(disposing);
        }
        private static string Number(double v) => v.ToString("G4", CultureInfo.CurrentCulture);
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var font = new Font("Segoe UI", 8F);
            if (_curveSamples != null)
            {
                PaintCurve(g, font);
                return;
            }
            if (_map == null)
            {
                TextRenderer.DrawText(g, "Постройте график или запустите расчёт", font, ClientRectangle,
                    Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            int side = Math.Min(ClientSize.Width - 100, ClientSize.Height - 72);
            if (side < 65)
            {
                TextRenderer.DrawText(g, "Увеличьте окно или откройте увеличенный график в меню «Расчёт».", font, ClientRectangle,
                    Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            var plot = new Rectangle(64 + (ClientSize.Width - 100 - side) / 2, 12, side, side);
            PointF Point(double x, double y) => new(
                plot.Left + (float)((x - _left) / (_right - _left) * plot.Width),
                plot.Bottom - (float)((y - _bottom) / (_top - _bottom) * plot.Height));
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(_map, plot);
            using var gridPen = new Pen(Color.FromArgb(95, Color.White));
            for (int i = 0; i <= 4; i++)
            {
                float px = plot.Left + plot.Width * i / 4f, py = plot.Bottom - plot.Height * i / 4f;
                g.DrawLine(gridPen, px, plot.Top, px, plot.Bottom);
                g.DrawLine(gridPen, plot.Left, py, plot.Right, py);
                string tx = Number(_left + (_right - _left) * i / 4), ty = Number(_bottom + (_top - _bottom) * i / 4);
                g.DrawString(tx, font, Brushes.Black, px - g.MeasureString(tx, font).Width / 2, plot.Bottom + 3);
                g.DrawString(ty, font, Brushes.Black, plot.Left - g.MeasureString(ty, font).Width - 4, py - 7);
            }
            if (_left < 0 && _right > 0) g.DrawLine(Pens.DimGray, Point(0, _bottom), Point(0, _top));
            if (_bottom < 0 && _top > 0) g.DrawLine(Pens.DimGray, Point(_left, 0), Point(_right, 0));
            g.DrawRectangle(Pens.DimGray, plot);
            g.DrawString("X", font, Brushes.Black, plot.Right + 9, plot.Bottom + 2);
            g.DrawString("Y", font, Brushes.Black, plot.Left - 15, 0);
            using var outline = new Pen(Color.White, 4);
            using var route = new Pen(Color.FromArgb(38, 40, 48), 2);
            for (int i = 1; i <= _step; i++)
            {
                var a = _history[i - 1]; var b = _history[i];
                if (a.X == b.X && a.Y == b.Y) continue;
                g.DrawLine(outline, Point(a.X, a.Y), Point(b.X, b.Y));
                g.DrawLine(route, Point(a.X, a.Y), Point(b.X, b.Y));
            }
            void Mark(CoordinateDescentSolver.Step s, Brush brush, int size)
            {
                var p = Point(s.X, s.Y);
                g.FillEllipse(Brushes.White, p.X - size / 2f - 1, p.Y - size / 2f - 1, size + 2, size + 2);
                g.FillEllipse(brush, p.X - size / 2f, p.Y - size / 2f, size, size);
            }
            Mark(_history[0], Brushes.DarkRed, 10);
            Mark(_history[_step], Brushes.DarkGreen, 7);
            g.DrawString("Красный — старт; зелёный — текущая точка", font, Brushes.Black, 5, plot.Bottom + 22);
            g.DrawString($"Синий: f ≈ {Number(_low)}; оранжевый: f ≥ {Number(_high)}; серый: нет f", font,
                Brushes.DimGray, new RectangleF(5, plot.Bottom + 38, ClientSize.Width - 10, 30));
        }
    }
}
