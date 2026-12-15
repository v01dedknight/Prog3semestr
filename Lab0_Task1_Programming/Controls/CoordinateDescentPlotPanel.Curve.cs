using System.Drawing.Drawing2D;

namespace Lab0_Task1_Programming.Controls
{
    public sealed partial class CoordinateDescentPlotPanel
    {
        private (double X, double Y)[]? _curveSamples;
        private double _curveScale, _curveMin, _curveMax;

        internal void DisplayCurve(Func<double, double> function,
            IReadOnlyList<CoordinateDescentSolver.Step> history, double h, int step)
        {
            _map?.Dispose(); _map = null;
            _history = history;
            _step = Math.Clamp(step, 0, history.Count - 1);
            double minX = history.Min(p => p.X), maxX = history.Max(p => p.X);
            double center = minX + (maxX - minX) / 2;
            double radius = Math.Max((maxX - minX) * .65,
                Math.Max(h * 2, Math.Max(Math.Abs(center) * 1e-14, 1e-15)));
            _left = center - radius;
            _right = center + radius;
            const int count = 1001;
            var samples = new (double X, double Y)[count];
            // Масштаб Y включает всю историю; нормализация предотвращает переполнение.
            double minY = history.Min(p => p.Value), maxY = history.Max(p => p.Value);
            for (int i = 0; i < count; i++)
            {
                double x = _left + (_right - _left) * i / (count - 1);
                double y = CoordinateDescentSolver.SafeValue((px, _) => function(px), x, 0);
                samples[i] = (x, y);
                if (double.IsFinite(y)) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            }
            _curveScale = Math.Max(Math.Abs(minY), Math.Abs(maxY));
            if (_curveScale == 0) _curveScale = 1;
            _curveMin = minY / _curveScale;
            _curveMax = maxY / _curveScale;
            double pad = Math.Max((_curveMax - _curveMin) * .08, 1e-14);
            if (_curveMin == _curveMax) pad = Math.Max(pad, .1);
            _curveMin -= pad; _curveMax += pad;
            _curveSamples = samples;
            Invalidate();
        }

        private void PaintCurve(Graphics g, Font font)
        {
            var plot = new Rectangle(78, 14, ClientSize.Width - 100, ClientSize.Height - 66);
            if (plot.Width < 80 || plot.Height < 65)
            {
                TextRenderer.DrawText(g, "Увеличьте окно или откройте увеличенный график.", font, ClientRectangle,
                    Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            float PX(double x) => plot.Left + (float)((x - _left) / (_right - _left) * plot.Width);
            float PY(double y) => plot.Bottom - (float)((y / _curveScale - _curveMin) / (_curveMax - _curveMin) * plot.Height);
            PointF Point(double x, double y) => new(PX(x), PY(y));
            using var gridPen = new Pen(Color.Gainsboro);
            for (int i = 0; i <= 4; i++)
            {
                float px = plot.Left + plot.Width * i / 4f;
                float py = plot.Bottom - plot.Height * i / 4f;
                g.DrawLine(gridPen, px, plot.Top, px, plot.Bottom);
                g.DrawLine(gridPen, plot.Left, py, plot.Right, py);
                string tx = Number(_left + (_right - _left) * i / 4);
                double tick = (_curveMin + (_curveMax - _curveMin) * i / 4) * _curveScale;
                string ty = double.IsFinite(tick) ? Number(tick) : "";
                g.DrawString(tx, font, Brushes.Black, px - g.MeasureString(tx, font).Width / 2, plot.Bottom + 3);
                g.DrawString(ty, font, Brushes.Black, plot.Left - g.MeasureString(ty, font).Width - 4, py - 7);
            }
            var state = g.Save();
            g.SetClip(plot);
            if (_left < 0 && _right > 0) g.DrawLine(Pens.DimGray, PX(0), plot.Top, PX(0), plot.Bottom);
            if (_curveMin < 0 && _curveMax > 0) g.DrawLine(Pens.DimGray, plot.Left, PY(0), plot.Right, PY(0));
            using var curvePen = new Pen(Color.RoyalBlue, 2);
            var samples = _curveSamples!;
            for (int i = 1; i < samples.Length; i++)
            {
                var a = samples[i - 1]; var b = samples[i];
                if (double.IsFinite(a.Y) && double.IsFinite(b.Y))
                    g.DrawLine(curvePen, Point(a.X, a.Y), Point(b.X, b.Y));
            }
            using var route = new Pen(Color.DarkGreen, 1.5f) { DashStyle = DashStyle.Dash };
            for (int i = 1; i <= _step; i++)
            {
                var a = _history[i - 1]; var b = _history[i];
                if (a.X == b.X) continue;
                g.DrawLine(route, Point(a.X, a.Value), Point(b.X, b.Value));
                var pt = Point(b.X, b.Value);
                g.FillEllipse(Brushes.DarkGreen, pt.X - 2, pt.Y - 2, 4, 4);
            }
            void Mark(CoordinateDescentSolver.Step s, Brush brush, int size)
            {
                var pt = Point(s.X, s.Value);
                g.FillEllipse(Brushes.White, pt.X - size / 2f - 1, pt.Y - size / 2f - 1, size + 2, size + 2);
                g.FillEllipse(brush, pt.X - size / 2f, pt.Y - size / 2f, size, size);
            }
            Mark(_history[0], Brushes.DarkRed, 10);
            Mark(_history[_step], Brushes.DarkGreen, 7);
            g.Restore(state);
            g.DrawRectangle(Pens.DimGray, plot);
            g.DrawString("X", font, Brushes.Black, plot.Right + 7, plot.Bottom + 2);
            g.DrawString("Y=f(x)", font, Brushes.Black, 5, 0);
            g.DrawString("Синий — функция; красный — старт; зелёный — текущая точка", font, Brushes.Black,
                new RectangleF(5, plot.Bottom + 21, ClientSize.Width - 10, 30));
            g.DrawString("Пунктир — последовательность принятых шагов", font, Brushes.DimGray, 5, plot.Bottom + 36);
        }
    }
}
