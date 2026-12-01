using System.ComponentModel;
using System.Drawing.Drawing2D;
using Xpera.Theme;

namespace Xpera.Controls
{
    public enum ChartKind { Columns, StackedColumns, Bars, Line, Donut, Lollipop }

    // A graph drawn by hand in code (no chart package), so it uses the brand's colors and follows dark mode.
    // Each dashboard graph uses the kind that fits its question:
    //   Line            = a trend over time            (Monthly sales: is it going up?)
    //   StackedColumns  = a mix that changes over time (New vs returning: who makes up each month's buyers?)
    //   Donut           = parts of one whole           (Retention status: what share of customers is slipping away?)
    //   Bars            = a ranking, longest first     (Top customers: who are the best?)
    //   Columns         = how often each score happens (Satisfaction: how many 1★ … 5★?)
    //   Lollipop        = a few categories compared    (Concerns by type: what do customers bring up most?)
    // Every mark can be clicked: PointClicked says which one, and the dashboard opens the records behind it.
    // Design rules: thin marks, a 2-px gap between touching parts, faint grid lines, one value written on the chart,
    // the rest on hover, and a legend whenever color tells things apart.
    public class Chart : Control
    {
        private List<ChartPoint> _points = new List<ChartPoint>();
        private int _hover = -1;
        private readonly List<GraphicsPath> _hits = new List<GraphicsPath>();

        // Someone clicked a bar, point, or slice: its index in the points list.
        public event Action<int> PointClicked;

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

        // Line: the last point is a month that is not over yet, so the line into it is dashed ("so far").
        [DefaultValue(false)]
        public bool LastIsPartial { get; set; }

        // Donut: the word under the total in the middle, like "customers".
        [DefaultValue("")]
        public string CenterLabel { get; set; } = "";

        // Donut: the color of each slice (by its index). Without it, slices use shades of red.
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<int, Color> SliceColor { get; set; }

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
        private Color Surface => Parent != null ? Parent.BackColor : Ui.Colors.BackgroundPrimary;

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
            g.Clear(Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            foreach (GraphicsPath old in _hits) old.Dispose();
            _hits.Clear();

            List<ChartPoint> points = _points.Count > 0 || !DesignMode ? _points
                : Enumerable.Range(1, 6).Select(n => new ChartPoint { Label = "M" + n, Value = n * 10, Second = 5 }).ToList();
            if (points.Count == 0 || points.All(p => p.Value + p.Second == 0))
            {
                TextRenderer.DrawText(g, "No data yet", Typography.Support, ClientRectangle, Ui.Colors.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            switch (Kind)
            {
                case ChartKind.Bars: PaintBars(g, points, lollipop: false); break;
                case ChartKind.Lollipop: PaintBars(g, points, lollipop: true); break;
                case ChartKind.Donut: PaintDonut(g, points); break;
                default: PaintColumns(g, points); break;    // Columns, StackedColumns, Line
            }

            if (_hover >= 0 && _hover < points.Count && _hover < _hits.Count)
                PaintTip(g, points[_hover], Rectangle.Round(_hits[_hover].GetBounds()));
        }

        // ---------- time charts: columns, stacked columns, line (one slot per month) ----------
        private void PaintColumns(Graphics g, List<ChartPoint> points)
        {
            bool stacked = Kind == ChartKind.StackedColumns;
            bool line = Kind == ChartKind.Line;
            Font small = Typography.Meta;
            Color muted = Ui.Colors.TextSecondary;

            int legend = stacked ? P(24) : 0;
            int axis = P(Money ? 52 : 30);              // room for the numbers on the left
            int bottom = P(22);                         // room for the month names
            int head = P(20);                           // room above the tallest mark for its value
            Rectangle plot = new Rectangle(axis, legend + head, Width - axis - P(10), Height - legend - head - bottom);
            if (plot.Width < 20 || plot.Height < 20) return;

            if (stacked) PaintLegend(g, new Point(axis, 0), new[] { (FirstSeries, Main), (SecondSeries, Light) });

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
            int Y(decimal v) => plot.Bottom - (int)Math.Round(plot.Height * (double)(v / max));

            if (line) PaintLine(g, points, plot, slot, Y);

            for (int i = 0; i < points.Count; i++)
            {
                ChartPoint point = points[i];
                int cx = plot.Left + (int)(slot * i + slot / 2);
                bool hover = i == _hover;

                if (!line)
                {
                    int x = cx - barWidth / 2;
                    int h1 = plot.Bottom - Y(point.Value);
                    int h2 = stacked ? plot.Bottom - Y(point.Second) : 0;
                    // Bottom part (or the only part): flat on the baseline, round on top unless something sits on it.
                    if (h1 > 0) Fill(g, new Rectangle(x, plot.Bottom - h1, barWidth, h1), hover ? MainHover : Main, h2 > 0 ? 0 : r, sideways: false);
                    if (h2 > 0)
                    {
                        int gap = h1 > 0 ? P(2) : 0;
                        Fill(g, new Rectangle(x, plot.Bottom - h1 - gap - h2, barWidth, h2), hover ? Tints.SignalRed.SoftRose : Light, r, sideways: false);
                    }
                }

                // The whole month's slot is the click/hover target (bigger than the mark, easy to hit).
                GraphicsPath hit = new GraphicsPath();
                hit.AddRectangle(new Rectangle(plot.Left + (int)(slot * i), plot.Top, (int)Math.Ceiling(slot), plot.Height));
                _hits.Add(hit);

                if (i % labelEvery == (points.Count - 1) % labelEvery)
                    TextRenderer.DrawText(g, point.Label, small, new Rectangle(cx - (int)slot / 2 - P(10), plot.Bottom + P(4), (int)slot + P(20), P(16)),
                        i == points.Count - 1 || hover ? Ui.Colors.TextPrimary : muted, TextFormatFlags.HorizontalCenter);
            }

            // One number on the chart: the highest value, above its mark (nothing taller next to it to collide with).
            if (_hover < 0)
            {
                int peak = 0;
                for (int i = 1; i < points.Count; i++)
                    if (points[i].Value + points[i].Second >= points[peak].Value + points[peak].Second) peak = i;
                ChartPoint top = points[peak];
                decimal value = top.Value + (stacked ? top.Second : 0);
                int y = Y(value) - (stacked && top.Value > 0 && top.Second > 0 ? P(2) : 0) - (line ? P(6) : 0);
                int cx = plot.Left + (int)(slot * peak + slot / 2);
                int lx = Math.Max(plot.Left, Math.Min(Width - P(80), cx - P(40)));
                TextRenderer.DrawText(g, Short(value), Typography.Tag, new Rectangle(lx, y - P(18), P(80), P(16)),
                    Ui.Colors.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
            }
        }

        // A 2-px line through every month with a soft area under it and a dot on each month.
        // Hovering a month draws a thin guide line down to its name.
        private void PaintLine(Graphics g, List<ChartPoint> points, Rectangle plot, float slot, Func<decimal, int> Y)
        {
            PointF[] at = points.Select((p, i) => new PointF(plot.Left + slot * i + slot / 2, Y(p.Value))).ToArray();
            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLine(at[0].X, plot.Bottom, at[0].X, at[0].Y);
                area.AddLines(at);
                area.AddLine(at[^1].X, at[^1].Y, at[^1].X, plot.Bottom);
                area.CloseFigure();
                using SolidBrush soft = new SolidBrush(Color.FromArgb(Ui.IsDarkMode ? 46 : 30, Main));
                g.FillPath(soft, area);
            }
            if (_hover >= 0 && _hover < at.Length)
                using (Pen guide = new Pen(Ui.Colors.BorderPrimary) { DashStyle = DashStyle.Dash })
                    g.DrawLine(guide, at[_hover].X, plot.Top, at[_hover].X, plot.Bottom);
            using (Pen pen = new Pen(Main, P(2)) { LineJoin = LineJoin.Round })
            {
                if (LastIsPartial && at.Length > 2)
                {
                    g.DrawLines(pen, at.Take(at.Length - 1).ToArray());
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawLine(pen, at[^2], at[^1]);
                }
                else g.DrawLines(pen, at);
            }
            int dot = P(8);
            using SolidBrush fill = new SolidBrush(Main), ring = new SolidBrush(Surface);
            for (int i = 0; i < at.Length; i++)
            {
                int size = i == _hover ? dot + P(4) : dot;
                // A ring in the card's color around each dot keeps it clear of the line.
                g.FillEllipse(ring, at[i].X - size / 2f - P(2), at[i].Y - size / 2f - P(2), size + P(4), size + P(4));
                using SolidBrush b = new SolidBrush(i == _hover ? MainHover : Main);
                g.FillEllipse(b, at[i].X - size / 2f, at[i].Y - size / 2f, size, size);
            }
        }

        // ---------- sideways bars and lollipops (a name per row) ----------
        private void PaintBars(Graphics g, List<ChartPoint> points, bool lollipop)
        {
            Font font = Typography.Meta;
            int labelWidth = Math.Min(P(150), Math.Max(P(70), points.Max(p => TextRenderer.MeasureText(p.Label, font).Width) + P(10)));
            int valueWidth = P(Money ? 78 : 40);
            int row = Math.Max(P(18), Math.Min(P(lollipop ? 40 : 30), (Height - P(4)) / points.Count));
            int barHeight = Math.Max(P(8), Math.Min(P(14), row - P(10)));
            int left = labelWidth, room = Width - labelWidth - valueWidth;
            if (room < 20) return;
            decimal max = Math.Max(1, points.Max(p => p.Value));
            int top = Math.Max(0, (Height - row * points.Count) / 2);

            for (int i = 0; i < points.Count; i++)
            {
                ChartPoint point = points[i];
                int y = top + row * i, mid = y + row / 2;
                bool hover = i == _hover;
                TextRenderer.DrawText(g, point.Label, font, new Rectangle(0, y, labelWidth - P(8), row),
                    hover ? Ui.Colors.TextPrimary : Ui.Colors.TextSecondary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                int w = (int)Math.Round(room * (double)(point.Value / max));
                if (lollipop)
                {
                    // A thin stem from zero and a round head at the value: the head's position is what you read.
                    using (Pen stem = new Pen(Ui.Colors.BorderPrimary, P(2)))
                        g.DrawLine(stem, left, mid, left + room, mid);
                    using (Pen value = new Pen(hover ? MainHover : Main, P(2)))
                        g.DrawLine(value, left, mid, left + w, mid);
                    int head = hover ? P(16) : P(12);
                    using SolidBrush ring = new SolidBrush(Surface), dot = new SolidBrush(hover ? MainHover : Main);
                    g.FillEllipse(ring, left + w - head / 2 - P(2), mid - head / 2 - P(2), head + P(4), head + P(4));
                    g.FillEllipse(dot, left + w - head / 2, mid - head / 2, head, head);
                }
                else
                {
                    // A faint track shows where 100% would be, so short bars still read as bars.
                    Rectangle track = new Rectangle(left, mid - barHeight / 2, room, barHeight);
                    using (SolidBrush trackBrush = new SolidBrush(Ui.IsDarkMode ? Tones.Carbon.DarkOnyx : Ui.PageBackground))
                    using (GraphicsPath path = Ui.Rounded(track, P(4)))
                        g.FillPath(trackBrush, path);
                    if (w > 0) Fill(g, new Rectangle(left, track.Top, Math.Max(w, P(4)), barHeight), hover ? MainHover : Main, P(4), sideways: true);
                }
                TextRenderer.DrawText(g, Short(point.Value), font, new Rectangle(left + room + P(10), y, valueWidth - P(10), row),
                    Ui.Colors.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                GraphicsPath hit = new GraphicsPath();
                hit.AddRectangle(new Rectangle(0, y, Width, row));
                _hits.Add(hit);
            }
        }

        // ---------- donut (parts of one whole) ----------
        // The ring is on the left with the total in the middle; the legend on the right names every slice
        // with its count and share, so nothing depends on color alone.
        private void PaintDonut(Graphics g, List<ChartPoint> points)
        {
            decimal total = points.Sum(p => p.Value);
            int size = Math.Min(Height - P(16), Width / 2 - P(10));
            if (size < 40) return;
            Rectangle ring = new Rectangle(P(8), (Height - size) / 2, size, size);
            int thickness = Math.Max(P(14), size / 6);
            Color SliceOf(int i) => SliceColor?.Invoke(i) ?? (i % 2 == 0 ? Main : Light);

            float start = -90;
            for (int i = 0; i < points.Count; i++)
            {
                float sweep = total == 0 ? 0 : (float)(points[i].Value / total) * 360f;
                bool hover = i == _hover;
                GraphicsPath slice = new GraphicsPath();
                if (sweep > 0)
                {
                    Rectangle outer = hover ? Rectangle.Inflate(ring, P(4), P(4)) : ring;   // the hovered slice grows a little
                    Rectangle inner = Rectangle.Inflate(ring, -thickness, -thickness);
                    slice.AddArc(outer, start, sweep);
                    slice.AddArc(inner, start + sweep, -sweep);
                    slice.CloseFigure();
                    using SolidBrush brush = new SolidBrush(SliceOf(i));
                    g.FillPath(brush, slice);
                    // A 2-px gap in the card's color between slices.
                    using Pen gap = new Pen(Surface, P(2));
                    g.DrawPath(gap, slice);
                }
                start += sweep;
                _hits.Add(slice);       // added for every point (empty ones too), so indexes match
            }

            // The total in the middle.
            Rectangle middle = Rectangle.Inflate(ring, -thickness, -thickness);
            TextRenderer.DrawText(g, Short(total), Typography.Number, new Rectangle(middle.X, middle.Y + middle.Height / 2 - P(24), middle.Width, P(28)),
                Ui.Colors.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
            TextRenderer.DrawText(g, CenterLabel, Typography.Meta, new Rectangle(middle.X, middle.Y + middle.Height / 2 + P(4), middle.Width, P(18)),
                Ui.Colors.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

            // The legend: one row per slice, clickable like the slice itself.
            int lx = ring.Right + P(26), rowH = Math.Min(P(30), (Height - P(8)) / points.Count);
            int ly = (Height - rowH * points.Count) / 2;
            for (int i = 0; i < points.Count; i++)
            {
                int y = ly + rowH * i;
                bool hover = i == _hover;
                using (SolidBrush b = new SolidBrush(SliceOf(i)))
                using (GraphicsPath dot = Ui.Rounded(new Rectangle(lx, y + rowH / 2 - P(5), P(10), P(10)), P(3)))
                    g.FillPath(b, dot);
                string share = total == 0 ? "0%" : Math.Round(points[i].Value * 100 / total) + "%";
                TextRenderer.DrawText(g, points[i].Label, Typography.Meta, new Rectangle(lx + P(18), y, P(90), rowH),
                    hover ? Ui.Colors.TextPrimary : Ui.Colors.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, Short(points[i].Value) + "  ·  " + share, Typography.Meta, new Rectangle(lx + P(108), y, Width - lx - P(108), rowH),
                    Ui.Colors.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                _hits[i].AddRectangle(new Rectangle(lx, y, Width - lx, rowH));
            }
        }

        private void PaintLegend(Graphics g, Point at, (string Name, Color Color)[] series)
        {
            int x = at.X;
            foreach ((string name, Color color) in series)
            {
                using (SolidBrush b = new SolidBrush(color))
                using (GraphicsPath dot = Ui.Rounded(new Rectangle(x, at.Y + P(5), P(10), P(10)), P(3)))
                    g.FillPath(b, dot);
                Size size = TextRenderer.MeasureText(name, Typography.Meta);
                TextRenderer.DrawText(g, name, Typography.Meta, new Point(x + P(15), at.Y + P(2)), Ui.Colors.TextSecondary);
                x += P(15) + size.Width + P(14);
            }
        }

        // The hover tip: the point's details in a small dark box near the mark, and "Click to see them".
        private void PaintTip(Graphics g, ChartPoint point, Rectangle mark)
        {
            string text = (point.Detail != "" ? point.Detail : point.Label + " · " + Full(point.Value)) + (PointClicked != null ? "  ·  click for details" : "");
            Font font = Typography.Meta;
            Size size = TextRenderer.MeasureText(text, font);
            int w = Math.Min(Width - 4, size.Width + P(16)), h = size.Height + P(10);
            Point m = PointToClient(Cursor.Position);
            int x, y;
            if (Kind == ChartKind.Bars || Kind == ChartKind.Lollipop)
            {
                x = Math.Min(Width - w - 2, Math.Max(2, m.X - w / 2));
                y = mark.Top - h - 2 >= 0 ? mark.Top - h - 2 : mark.Bottom + 2;
            }
            else if (Kind == ChartKind.Donut)
            {
                x = Math.Min(Width - w - 2, Math.Max(2, m.X - w / 2));
                y = Math.Max(2, m.Y - h - P(12));
            }
            else
            {
                x = Math.Min(Width - w - 2, Math.Max(2, mark.Left + mark.Width / 2 - w / 2));
                y = P(2);
            }
            Rectangle box = new Rectangle(x, y, w, h);
            using (SolidBrush fill = new SolidBrush(Ui.IsDarkMode ? Tints.Carbon.White : Ui.SidebarBackground))
            using (GraphicsPath path = Ui.Rounded(box, P(6)))
                g.FillPath(fill, path);
            TextRenderer.DrawText(g, text, font, box, Ui.IsDarkMode ? Ui.SidebarBackground : Tints.Carbon.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // A bar with only its far end rounded (the end that shows the value); the end on the baseline stays flat.
        private static void Fill(Graphics g, Rectangle bar, Color color, int radius, bool sideways)
        {
            using SolidBrush brush = new SolidBrush(color);
            if (radius <= 0 || bar.Width < radius * 2 || bar.Height < radius * 2) { g.FillRectangle(brush, bar); return; }
            using GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (sideways)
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

        // ---------- hover and click ----------
        private int HitAt(Point p)
        {
            for (int i = 0; i < _hits.Count; i++)
                if (_hits[i].IsVisible(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitAt(e.Location);
            Cursor = hit >= 0 && PointClicked != null ? Cursors.Hand : Cursors.Default;
            if (hit != _hover) { _hover = hit; Invalidate(); }
            else if (hit >= 0 && Kind == ChartKind.Donut) Invalidate();   // the donut's tip follows the pointer
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = HitAt(e.Location);
            if (hit >= 0 && hit < _points.Count) PointClicked?.Invoke(hit);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) foreach (GraphicsPath path in _hits) path.Dispose();
            base.Dispose(disposing);
        }
    }
}
