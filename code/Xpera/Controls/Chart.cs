using System.ComponentModel;
using System.Drawing.Drawing2D;
using Xpera.Theme;

namespace Xpera.Controls
{
    public enum ChartKind { Columns, StackedColumns, Bars }

    // A graph drawn by hand in code (no chart package), so it uses the brand's colors and follows dark mode.
    //   Columns         = one value per month (Monthly sales, Satisfaction)
    //   StackedColumns  = two values per month stacked (New vs returning: returning at the bottom, new on top)
    //   Bars            = sideways bars with the name on the left (Top customers, Concerns by type, Retention status)
    // Design rules: thin bars with a small rounded end, a 2-px gap between stacked parts, faint grid lines,
    // one value written on the chart (the latest or the biggest), the rest on hover, and a legend when there are two series.
    public class Chart : Control
    {
        private List<ChartPoint> _points = new List<ChartPoint>();
        private int _hover = -1;
        private readonly List<Rectangle> _hits = new List<Rectangle>();

        [DefaultValue(ChartKind.Columns)]
        public ChartKind Kind { get; set; } = ChartKind.Columns;

        // How a value is written: pesos (₱12,500 / ₱12k on the axis) or plain counts.
        [DefaultValue(false)]
        public bool Money { get; set; }

        // Names of the two series in a stacked chart, for the legend.
        [DefaultValue("")]
        public string FirstSeries { get; set; } = "";

        [DefaultValue("")]
        public string SecondSeries { get; set; } = "";

        // Bars: which one to write the value next to always (-1 = all of them, since bar charts have few rows).
        public Chart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 220;
        }

        public void SetPoints(List<ChartPoint> points)
        {
            _points = points ?? new List<ChartPoint>();
            _hover = -1;
            Invalidate();
        }

        private float Dpi { get { return DeviceDpi / 96f; } }
        private int P(float v) => (int)Math.Round(v * Dpi);

        // The brand red for the main series. The second series (New customers) is a lighter red, so the two
        // differ by lightness too (readable for color-blind people); the legend names both.
        private static Color Main => Ui.IsDarkMode ? Shades.SignalRed.Crimson : Shades.SignalRed.DarkCrimson;
        private static Color Light => Tints.SignalRed.RosePink;
        private static Color MainHover => Ui.IsDarkMode ? Tints.SignalRed.LightRose : Shades.SignalRed.DeepBurgundy;

        private string Short(decimal value)
        {
            if (!Money) return value.ToString("N0");
            if (value >= 1_000_000) return "₱" + (value / 1_000_000m).ToString("0.#") + "M";
            if (value >= 1_000) return "₱" + (value / 1_000m).ToString("0.#") + "k";
            return "₱" + value.ToString("N0");
        }

        private string Full(decimal value) => Money ? Xpera.domain.Money.Peso(value) : value.ToString("N0");

        // A neat top for the scale (like 800k or 30), at or above the biggest value, whose half is a round number too.
        private decimal NiceMax(decimal max)
        {
            if (max <= 0) return 4;
            double power = Math.Pow(10, Math.Floor(Math.Log10((double)max)));
            decimal top = max;
            foreach (double step in new[] { 1, 1.2, 1.5, 2, 3, 4, 5, 6, 8, 10 })
                if (step * power >= (double)max) { top = (decimal)(step * power); break; }
            if (!Money) top = Math.Ceiling(top);
            if (!Money && top % 2 != 0) top += 1;     // counts: the middle line is a whole number
            return top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Colors.BackgroundPrimary);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            _hits.Clear();

            List<ChartPoint> points = _points.Count > 0 || !DesignMode ? _points
                : Enumerable.Range(1, 6).Select(n => new ChartPoint { Label = "M" + n, Value = n * 10, Second = 5 }).ToList();
            if (points.Count == 0 || points.All(p => p.Value + p.Second == 0))
            {
                TextRenderer.DrawText(g, "No data yet", Typography.Support, ClientRectangle, Ui.Colors.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            if (Kind == ChartKind.Bars) PaintBars(g, points);
            else PaintColumns(g, points);

            if (_hover >= 0 && _hover < points.Count && _hover < _hits.Count) PaintTip(g, points[_hover], _hits[_hover]);
        }

        // ---------- columns (one per month) ----------
        private void PaintColumns(Graphics g, List<ChartPoint> points)
        {
            bool stacked = Kind == ChartKind.StackedColumns;
            Font small = Typography.Meta;
            Color muted = Ui.Colors.TextSecondary;

            int legend = stacked ? P(24) : 0;
            int axis = P(Money ? 52 : 30);              // room for the numbers on the left
            int bottom = P(22);                         // room for the month names
            int head = P(20);                           // room above the tallest column for its value
            Rectangle plot = new Rectangle(axis, legend + head, Width - axis - P(4), Height - legend - head - bottom);
            if (plot.Width < 20 || plot.Height < 20) return;

            if (stacked) PaintLegend(g, new Point(axis, 0));

            decimal max = NiceMax(points.Max(p => p.Value + (stacked ? p.Second : 0)));
            // Faint grid lines at 0, ½, and the top (few lines = calm chart).
            using (Pen grid = new Pen(Ui.Colors.BorderSecondary))
            {
                for (int i = 0; i <= 2; i++)
                {
                    int y = plot.Bottom - (int)(plot.Height * i / 2f);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    TextRenderer.DrawText(g, Short(max * i / 2m), small, new Rectangle(0, y - P(9), axis - P(6), P(18)), muted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }

            float slot = plot.Width / (float)points.Count;
            int barWidth = Math.Max(P(6), Math.Min(P(28), (int)(slot * 0.55f)));
            int labelEvery = slot < P(30) ? 2 : 1;      // narrow: every other month name
            int r = P(4);
            for (int i = 0; i < points.Count; i++)
            {
                ChartPoint point = points[i];
                int x = plot.Left + (int)(slot * i + (slot - barWidth) / 2);
                int h1 = (int)Math.Round(plot.Height * (double)(point.Value / max));
                int h2 = stacked ? (int)Math.Round(plot.Height * (double)(point.Second / max)) : 0;
                bool hover = i == _hover;

                // Bottom part (or the only part): flat on the baseline, round on top unless something sits on it.
                if (h1 > 0)
                {
                    Rectangle bar = new Rectangle(x, plot.Bottom - h1, barWidth, h1);
                    Fill(g, bar, hover ? MainHover : Main, h2 > 0 ? 0 : r);
                }
                if (h2 > 0)
                {
                    int gap = h1 > 0 ? P(2) : 0;
                    Rectangle top = new Rectangle(x, plot.Bottom - h1 - gap - h2, barWidth, h2);
                    Fill(g, top, hover ? Tints.SignalRed.SoftRose : Light, r);
                }
                _hits.Add(new Rectangle(plot.Left + (int)(slot * i), plot.Top, (int)Math.Ceiling(slot), plot.Height + bottom));

                if (i % labelEvery == (points.Count - 1) % labelEvery)
                    TextRenderer.DrawText(g, point.Label, small, new Rectangle((int)(plot.Left + slot * i) - P(10), plot.Bottom + P(4), (int)slot + P(20), P(16)),
                        i == points.Count - 1 ? Ui.Colors.TextPrimary : muted, TextFormatFlags.HorizontalCenter);
            }

            // One number on the chart: the highest column's value above it (nothing taller next to it to collide with).
            if (_hover < 0)
            {
                int peak = 0;
                for (int i = 1; i < points.Count; i++)
                    if (points[i].Value + points[i].Second >= points[peak].Value + points[peak].Second) peak = i;
                ChartPoint top = points[peak];
                decimal value = top.Value + (stacked ? top.Second : 0);
                int h = (int)Math.Round(plot.Height * (double)(value / max)) + (stacked && top.Value > 0 && top.Second > 0 ? P(2) : 0);
                int cx = plot.Left + (int)(slot * peak + slot / 2);
                int lx = Math.Max(plot.Left, Math.Min(Width - P(80), cx - P(40)));
                TextRenderer.DrawText(g, Short(value), Typography.Tag, new Rectangle(lx, plot.Bottom - h - P(18), P(80), P(16)),
                    Ui.Colors.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
            }
        }

        // ---------- sideways bars (a name per row) ----------
        private void PaintBars(Graphics g, List<ChartPoint> points)
        {
            Font font = Typography.Meta;
            int labelWidth = Math.Min(P(150), Math.Max(P(70), points.Max(p => TextRenderer.MeasureText(p.Label, font).Width) + P(10)));
            int valueWidth = P(Money ? 78 : 40);
            int row = Math.Max(P(18), Math.Min(P(30), (Height - P(4)) / points.Count));
            int barHeight = Math.Max(P(8), Math.Min(P(14), row - P(10)));
            int left = labelWidth, room = Width - labelWidth - valueWidth;
            if (room < 20) return;
            decimal max = Math.Max(1, points.Max(p => p.Value));
            int top = Math.Max(0, (Height - row * points.Count) / 2);

            for (int i = 0; i < points.Count; i++)
            {
                ChartPoint point = points[i];
                int y = top + row * i;
                bool hover = i == _hover;
                TextRenderer.DrawText(g, point.Label, font, new Rectangle(0, y, labelWidth - P(8), row),
                    hover ? Ui.Colors.TextPrimary : Ui.Colors.TextSecondary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                // A faint track shows where 100% would be, so short bars still read as bars.
                Rectangle track = new Rectangle(left, y + (row - barHeight) / 2, room, barHeight);
                using (SolidBrush trackBrush = new SolidBrush(Ui.IsDarkMode ? Tones.Carbon.DarkOnyx : Ui.PageBackground))
                using (GraphicsPath path = Ui.Rounded(track, P(4)))
                    g.FillPath(trackBrush, path);

                int w = (int)Math.Round(room * (double)(point.Value / max));
                if (w > 0) Fill(g, new Rectangle(left, track.Top, Math.Max(w, P(4)), barHeight), hover ? MainHover : Main, P(4));
                TextRenderer.DrawText(g, Short(point.Value), font, new Rectangle(left + room + P(6), y, valueWidth - P(6), row),
                    Ui.Colors.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                _hits.Add(new Rectangle(0, y, Width, row));
            }
        }

        private void PaintLegend(Graphics g, Point at)
        {
            int x = at.X;
            foreach ((string name, Color color) in new[] { (FirstSeries, Main), (SecondSeries, Light) })
            {
                using (SolidBrush b = new SolidBrush(color))
                using (GraphicsPath dot = Ui.Rounded(new Rectangle(x, at.Y + P(5), P(10), P(10)), P(3)))
                    g.FillPath(b, dot);
                Size size = TextRenderer.MeasureText(name, Typography.Meta);
                TextRenderer.DrawText(g, name, Typography.Meta, new Point(x + P(15), at.Y + P(2)), Ui.Colors.TextSecondary);
                x += P(15) + size.Width + P(14);
            }
        }

        // The hover tip: the point's full details in a small dark box next to the mark.
        private void PaintTip(Graphics g, ChartPoint point, Rectangle mark)
        {
            string text = point.Detail != "" ? point.Detail : point.Label + " · " + Full(point.Value);
            Font font = Typography.Meta;
            Size size = TextRenderer.MeasureText(text, font);
            int w = size.Width + P(16), h = size.Height + P(10);
            int x = Kind == ChartKind.Bars ? Math.Min(Width - w - 2, Math.Max(2, mark.Left + P(80)))
                                           : Math.Min(Width - w - 2, Math.Max(2, mark.Left + mark.Width / 2 - w / 2));
            int y = Kind == ChartKind.Bars ? (mark.Top - h - 2 >= 0 ? mark.Top - h - 2 : mark.Bottom + 2) : P(2);
            Rectangle box = new Rectangle(x, y, w, h);
            using (SolidBrush fill = new SolidBrush(Ui.IsDarkMode ? Tints.Carbon.White : Ui.SidebarBackground))
            using (GraphicsPath path = Ui.Rounded(box, P(6)))
                g.FillPath(fill, path);
            TextRenderer.DrawText(g, text, font, box, Ui.IsDarkMode ? Ui.SidebarBackground : Tints.Carbon.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // A bar with only its far end rounded (the end that shows the value); the end on the baseline stays flat.
        private void Fill(Graphics g, Rectangle bar, Color color, int radius)
        {
            using SolidBrush brush = new SolidBrush(color);
            if (radius <= 0 || bar.Width < radius * 2 || bar.Height < radius * 2) { g.FillRectangle(brush, bar); return; }
            using GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (Kind == ChartKind.Bars)
            {
                path.AddLine(bar.Left, bar.Top, bar.Right - radius, bar.Top);
                path.AddArc(bar.Right - d, bar.Top, d, d, 270, 90);
                path.AddArc(bar.Right - d, bar.Bottom - d, d, d, 0, 90);
                path.AddLine(bar.Right - radius, bar.Bottom, bar.Left, bar.Bottom);
            }
            else
            {
                path.AddLine(bar.Left, bar.Bottom, bar.Left, bar.Top + radius);
                path.AddArc(bar.Left, bar.Top, d, d, 180, 90);
                path.AddArc(bar.Right - d, bar.Top, d, d, 270, 90);
                path.AddLine(bar.Right, bar.Top + radius, bar.Right, bar.Bottom);
            }
            path.CloseFigure();
            g.FillPath(brush, path);
        }

        // ---------- hover ----------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = _hits.FindIndex(r => r.Contains(e.Location));
            if (hit != _hover) { _hover = hit; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }
    }
}
