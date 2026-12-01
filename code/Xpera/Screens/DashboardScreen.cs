using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-09 View BI Dashboard (Admin, Tenant B and C).
    //   Top row      = strategic KPIs: is the store growing and keeping its customers?
    //   Second row   = today at the counter (operational): sales, money in, overdue, open concerns.
    //   Six graphs   = monthly sales, new vs returning, retention status, top customers, satisfaction, concerns by type.
    // Each graph has one line that says what it means, and a link that starts a campaign about it (UC-11),
    // so the dashboard is the "reason" behind every campaign.
    // Each graph uses the chart type that fits its question (line = trend, stacked = mix over time, donut = share of a whole,
    // bars = ranking, columns = how often each score happens, lollipop = a few categories compared).
    // Every bar, point, and slice can be clicked: a pop-up lists the records behind it, with a next step when there is one.
    public partial class DashboardScreen : UserControl, IThemeAware
    {
        // Asks the main window to open Campaigns with a new campaign about this graph (reason, suggested target rule, kind).
        public static event Action<string, string, string> StartCampaign;

        // Asks the main window to open Reports with this report and dates (from a click on a month).
        public static event Action<string, DateTime, DateTime> OpenReport;

        private DashboardData _data = new DashboardData();

        public DashboardScreen()
        {
            InitializeComponent();
            // One chart type per question.
            salesCard.Chart.Kind = ChartKind.Line;                  // a trend over time
            salesCard.Chart.LastIsPartial = true;                   // this month is not over: the line into it is dashed
            salesCard.Chart.Money = true;
            newReturningCard.Chart.Kind = ChartKind.StackedColumns; // the mix of each month's buyers
            newReturningCard.Chart.FirstSeries = "Returning";
            newReturningCard.Chart.SecondSeries = "New";
            retentionCard.Chart.Kind = ChartKind.Donut;             // shares of all customers
            retentionCard.Chart.CenterLabel = "customers";
            retentionCard.Chart.SliceColor = RetentionColor;
            topCustomersCard.Chart.Kind = ChartKind.Bars;           // a ranking, best first
            topCustomersCard.Chart.Money = true;
            satisfactionCard.Chart.Kind = ChartKind.Columns;        // how many of each score (1 to 5 stars)
            concernsCard.Chart.Kind = ChartKind.Lollipop;           // a few categories compared

            // Clicking a mark opens the records behind it.
            salesCard.Chart.PointClicked += i => Drill(salesCard, _data.MonthlySales, i);
            newReturningCard.Chart.PointClicked += i => Drill(newReturningCard, _data.NewVsReturning, i);
            retentionCard.Chart.PointClicked += i => Drill(retentionCard, _data.RetentionStatus, i);
            topCustomersCard.Chart.PointClicked += i => Drill(topCustomersCard, _data.TopCustomers, i);
            satisfactionCard.Chart.PointClicked += i => Drill(satisfactionCard, _data.Satisfaction, i);
            concernsCard.Chart.PointClicked += i => Drill(concernsCard, _data.ConcernsByType, i);

            Link(retentionCard, "Win them back →", "Retention status", Choices.TargetRules[0], "Promo");
            Link(newReturningCard, "Bring first-timers back →", "New vs returning", "Bought only once", "Promo");
            Link(topCustomersCard, "Reward them →", "Top customers", "Top 10 customers (by spending)", "Loyalty reward");
            Link(satisfactionCard, "Make it right →", "Satisfaction", "Gave a low rating (1–2 stars)", "Promo");
            Link(concernsCard, "Follow up →", "Concerns by type", "Had a complaint", "Promo");
            Link(salesCard, "Boost sales →", "Monthly sales", "Every customer", "Promo");

            Load += (sender, e) => Reload();
            VisibleChanged += (sender, e) => { if (Visible) Reload(); };
        }

        private static void Link(ChartCard card, string text, string reason, string rule, string kind)
        {
            card.LinkText = text;
            card.LinkClicked += (sender, e) => StartCampaign?.Invoke(reason, rule, kind);
        }

        // Retention status colors say how worried to be: healthy ones in calm grays, slipping ones in red
        // (At risk light red, Lost full red). The legend names every slice, so color is never the only clue.
        private static Color RetentionColor(int index)
        {
            bool dark = Ui.IsDarkMode;
            return index switch
            {
                0 => dark ? Xpera.Theme.Tints.Carbon.LightGray : Xpera.Theme.Tints.Carbon.DimGray,          // Active
                1 => dark ? Xpera.Theme.Tones.Carbon.SteelGray : Xpera.Theme.Tints.Carbon.MediumGray,      // Cooling
                2 => Xpera.Theme.Tints.SignalRed.RosePink,                                                  // At risk
                3 => dark ? Xpera.Theme.Shades.SignalRed.Crimson : Xpera.Theme.Shades.SignalRed.DarkCrimson, // Lost
                _ => dark ? Xpera.Theme.Tones.Carbon.Charcoal : Xpera.Theme.Tints.Carbon.LightGray          // No visit
            };
        }

        // ---------- clicking a graph ----------

        // Opens the pop-up with the records behind one mark. Some marks offer a next step:
        //   a month → the full Sales report for it; At risk / Lost / Cooling → a win-back campaign for exactly them;
        //   a top customer → a thank-you reward; 1–2 stars → a "make it right" campaign; complaints → a sorry campaign.
        private void Drill(ChartCard card, List<ChartPoint> points, int index)
        {
            if (index < 0 || index >= points.Count) return;
            ChartPoint point = points[index];
            string graph = card.Title;
            ReportTable detail = StoreDb.DashboardDetail(graph, point.Key);

            string action = null;
            Action next = null;
            switch (graph)
            {
                case "Monthly sales":
                case "New vs returning customers":
                    DateTime month = DateTime.ParseExact(point.Key, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
                    DateTime end = month.AddMonths(1).AddDays(-1);
                    action = "Open the Sales report";
                    next = () => OpenReport?.Invoke("Sales report", month, end > DateTime.Today ? DateTime.Today : end);
                    break;
                case "Retention status":
                    string rule = Choices.TargetRules.FirstOrDefault(r => r.StartsWith(point.Key + " ("));
                    if (rule != null && detail.Rows.Count > 0)
                    {
                        action = "Start a campaign for them";
                        next = () => StartCampaign?.Invoke("Retention status", rule, "Promo");
                    }
                    break;
                case "Top customers":
                    action = "Thank top customers with a reward";
                    next = () => StartCampaign?.Invoke("Top customers", "Top 10 customers (by spending)", "Loyalty reward");
                    break;
                case "Satisfaction":
                    if (point.Key is "1" or "2" && detail.Rows.Count > 0)
                    {
                        action = "Start a make-it-right campaign";
                        next = () => StartCampaign?.Invoke("Satisfaction", "Gave a low rating (1–2 stars)", "Promo");
                    }
                    break;
                case "Concerns by type":
                    if (point.Key is "Complaints" or "Warranty claims" && detail.Rows.Count > 0)
                    {
                        action = "Start a sorry-for-the-trouble campaign";
                        next = () => StartCampaign?.Invoke("Concerns by type", "Had a complaint", "Promo");
                    }
                    break;
            }

            using DrillDownForm form = new DrillDownForm(detail, action);
            if (form.ShowModal(this) == DialogResult.OK) next?.Invoke();
        }

        public void ThemeChanged()
        {
            foreach (ChartCard card in new[] { salesCard, newReturningCard, retentionCard, topCustomersCard, satisfactionCard, concernsCard })
                card.Restyle();
            todayLabel.Font = graphsLabel.Font = Typography.CardTitle;
        }

        public void Reload()
        {
            if (Session.Store == null) return;
            DashboardData d = StoreDb.Dashboard();
            _data = d;

            // ---------- strategic KPIs ----------
            // Month so far vs the same days last month (Dec 1–2 vs Nov 1–2), so the 2nd of the month isn't "down 100%".
            DateTime today = DateTime.Today;
            string sameDays = "by " + today.AddMonths(-1).ToString("MMM") + " " + Math.Min(today.Day, DateTime.DaysInMonth(today.AddMonths(-1).Year, today.AddMonths(-1).Month));
            string change = d.SalesLastMonthToDate == 0 ? "nothing " + sameDays + " last month"
                : (d.SalesThisMonth >= d.SalesLastMonthToDate ? "up " : "down ") + Math.Abs(Math.Round((d.SalesThisMonth - d.SalesLastMonthToDate) * 100 / d.SalesLastMonthToDate))
                  + "% vs " + Ui.Peso(d.SalesLastMonthToDate) + " " + sameDays;
            int returningRate = d.BuyersThisMonth == 0 ? 0 : 100 * d.ReturningThisMonth / d.BuyersThisMonth;
            int keptRate = d.CustomersEver == 0 ? 0 : 100 * d.KeptCustomers / d.CustomersEver;
            stats.SetTiles(
                StatStrip.Make("Sales this month", Ui.Peso(d.SalesThisMonth), change, today.Day > 7 && d.SalesThisMonth < d.SalesLastMonthToDate * 0.8m),
                StatStrip.Make("Returning buyers", d.BuyersThisMonth == 0 ? "—" : returningRate + "%", d.ReturningThisMonth + " of " + d.BuyersThisMonth + " buyers in 30 days"),
                StatStrip.Make("Customers kept", d.CustomersEver == 0 ? "—" : keptRate + "%", d.AtRisk + " at risk · " + d.Lost + " lost", keptRate < 50),
                StatStrip.Make("Satisfaction", d.Ratings == 0 ? "—" : d.AverageRating.ToString("0.0") + " / 5", "from " + d.Ratings + " ratings", d.Ratings > 0 && d.AverageRating < 3.5));

            todayStats.SetTiles(
                StatStrip.Make("Sales today", Ui.Peso(d.SalesToday), DateTime.Today.ToString("dddd, MMM d")),
                StatStrip.Make("Money in today", Ui.Peso(d.CollectedToday), "every payment method"),
                StatStrip.Make("Overdue", Ui.Peso(d.Overdue), d.OverdueCustomers + (d.OverdueCustomers == 1 ? " customer" : " customers") + " to call", d.OverdueCustomers > 0),
                StatStrip.Make("Campaigns running", d.RunningCampaigns.ToString(), d.RunningCampaigns == 0 ? "start one from a graph below" : d.Comebacks + " customers came back"));

            // ---------- the six graphs ----------
            salesCard.Chart.SetPoints(d.MonthlySales);
            ChartPoint best = d.MonthlySales.OrderByDescending(p => p.Value).First();
            salesCard.Note = Ui.Peso(d.SalesThisMonth) + " so far this month, " + change.Split(" vs ")[0] + " vs the same days last month. Best: " + best.Label + ".";

            newReturningCard.Chart.SetPoints(d.NewVsReturning);
            newReturningCard.Note = d.BuyersThisMonth == 0 ? "No buyers in the last 30 days."
                : returningRate + "% of the last 30 days' buyers came back; " + (d.BuyersThisMonth - d.ReturningThisMonth) + " are new.";

            retentionCard.Chart.SetPoints(d.RetentionStatus);
            retentionCard.Note = d.AtRisk + d.Lost == 0 ? "Everyone has been back lately. Nice."
                : d.AtRisk + " at risk and " + d.Lost + " lost. Win them back before they forget the store.";

            topCustomersCard.Chart.SetPoints(d.TopCustomers);
            topCustomersCard.Note = d.TopCustomers.Count == 0 ? "No sales yet."
                : "Your best customer is " + d.TopCustomers[0].Label + " (" + Ui.Peso(d.TopCustomers[0].Value) + "). Keep them close.";

            satisfactionCard.Chart.SetPoints(d.Satisfaction);
            int unhappy = (int)(d.Satisfaction[0].Value + d.Satisfaction[1].Value);
            satisfactionCard.Note = d.Ratings == 0 ? "No ratings yet."
                : "Average " + d.AverageRating.ToString("0.0") + " / 5. " + (unhappy == 0 ? "No low ratings." : unhappy + " gave 1–2 stars: call them back.");

            concernsCard.Chart.SetPoints(d.ConcernsByType);
            ChartPoint most = d.ConcernsByType.OrderByDescending(p => p.Value).First();
            concernsCard.Note = most.Value == 0 ? "No concerns logged." : "Most common: " + most.Label.ToLower() + " (" + most.Value + "). " + d.OpenConcerns + " still open.";

            ThemeChanged();
        }
    }
}
