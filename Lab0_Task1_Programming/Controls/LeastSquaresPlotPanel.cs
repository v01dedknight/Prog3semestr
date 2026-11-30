using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Lab0_Task1_Programming.Controls
{
    public sealed class LeastSquaresPlotPanel : Panel
    {
        private ApproximationPoint[] points = Array.Empty<ApproximationPoint>();
        private LeastSquaresResult[] fits = Array.Empty<LeastSquaresResult>();
        public LeastSquaresPlotPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.White; }
        internal void SetData(IEnumerable<ApproximationPoint> data, IEnumerable<LeastSquaresResult> models)
        {
            points = data.ToArray(); fits = models.ToArray(); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Width < 220 || Height < 180) return;
            using var font = new Font("Segoe UI", 9);
            using var ink = new SolidBrush(Color.FromArgb(45, 50, 60));
            if (points.Length == 0) { g.DrawString("Введите точки и выполните расчёт.", font, ink, 12, 12); return; }
            var area = new RectangleF(78, 35, Width - 100, Height - 82);
            double xmin = points.Min(p => p.X), xmax = points.Max(p => p.X);
            if (xmin == xmax) { double d = Math.Max(1, Math.Abs(xmin) * 0.1); xmin -= d; xmax += d; }
            double ymin = points.Min(p => p.Y), ymax = points.Max(p => p.Y);
            var curves = new List<(LeastSquaresResult Fit, ApproximationPoint[] Samples)>();
            foreach (var fit in fits)
            {
                var samples = Enumerable.Range(0, 401).Select(i => {
                    double x = xmin + (xmax - xmin) * i / 400.0;
                    return new ApproximationPoint(x, fit.Evaluate(x));
                }).ToArray();
                // Включаем вершину параболы в диапазон оси Y, если она внутри интервала.
                if (fit.Degree == 2 && fit.Coefficients[2] != 0)
                {
                    double vertex = -fit.Coefficients[1] / fit.Coefficients[2] / 2;
                    if (vertex > xmin && vertex < xmax)
                    {
                        double y = fit.Evaluate(vertex);
                        if (double.IsFinite(y)) { ymin = Math.Min(ymin, y); ymax = Math.Max(ymax, y); }
                    }
                }
                foreach (var p in samples) if (double.IsFinite(p.Y)) { ymin = Math.Min(ymin, p.Y); ymax = Math.Max(ymax, p.Y); }
                curves.Add((fit, samples));
            }
            double dx = (xmax - xmin) * .06, dy = (ymax - ymin) * .10;
            if (dy == 0) dy = Math.Max(1, Math.Abs(ymin) * .1);
            xmin -= dx; xmax += dx; ymin -= dy; ymax += dy;
            PointF Map(double x, double y) => new PointF(area.Left + (float)((x - xmin) / (xmax - xmin) * area.Width),
                area.Bottom - (float)((y - ymin) / (ymax - ymin) * area.Height));
            using var grid = new Pen(Color.Gainsboro);
            using var axis = new Pen(Color.Gray, 1.3f);
            using var line = new Pen(Color.RoyalBlue, 2f);
            using var parabola = new Pen(Color.DarkOrange, 2.3f) { DashStyle = DashStyle.Dash };
            using var dots = new SolidBrush(Color.FromArgb(40, 45, 50));
            using var format = new StringFormat { Alignment = StringAlignment.Center };
            for (int i = 0; i <= 5; i++)
            {
                double x = xmin + (xmax - xmin) * i / 5.0, y = ymin + (ymax - ymin) * i / 5.0;
                var p = Map(x, y);
                g.DrawLine(grid, p.X, area.Top, p.X, area.Bottom);
                g.DrawLine(grid, area.Left, p.Y, area.Right, p.Y);
                g.DrawString(x.ToString("G4"), font, ink, p.X, area.Bottom + 5, format);
                g.DrawString(y.ToString("G4"), font, ink, 3, p.Y - 7);
            }
            g.DrawRectangle(axis, area.X, area.Y, area.Width, area.Height);
            if (xmin <= 0 && xmax >= 0) { float x = Map(0, ymin).X; g.DrawLine(axis, x, area.Top, x, area.Bottom); }
            if (ymin <= 0 && ymax >= 0) { float y = Map(xmin, 0).Y; g.DrawLine(axis, area.Left, y, area.Right, y); }
            var state = g.Save(); g.SetClip(area);
            foreach (var curve in curves)
            {
                PointF? prev = null;
                foreach (var p in curve.Samples)
                {
                    if (!double.IsFinite(p.Y)) { prev = null; continue; }
                    PointF cur = Map(p.X, p.Y);
                    if (prev.HasValue) g.DrawLine(curve.Fit.Degree == 1 ? line : parabola, prev.Value, cur);
                    prev = cur;
                }
            }
            foreach (var p in points) { var v = Map(p.X, p.Y); g.FillEllipse(dots, v.X - 3.5f, v.Y - 3.5f, 7, 7); }
            g.Restore(state);
            g.DrawString("y", font, ink, area.Left - 16, area.Top - 18);
            g.DrawString("x", font, ink, area.Right + 4, area.Bottom + 4);
            g.FillEllipse(dots, 8, 12, 7, 7); g.DrawString("Точки", font, ink, 19, 7);
            if (fits.Any(f => f.Degree == 1)) { g.DrawLine(line, 79, 15, 99, 15); g.DrawString("n = 1", font, ink, 103, 7); }
            if (fits.Any(f => f.Degree == 2)) { g.DrawLine(parabola, 160, 15, 180, 15); g.DrawString("n = 2", font, ink, 184, 7); }
        }
    }
}
