using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-09 View BI Dashboard (Admin, Tenant B and C).
    //   Top row      = strategic KPIs: is the store growing and keeping its customers?
    //   Second row   = today at the counter (operational): sales, money in, overdue, open concerns.
    //   Six graphs   = monthly sales, new vs returning, retention status, top customers, satisfaction, concerns by type.
    // Each graph has one line that says what it means, and a link that starts a campaign about it (UC-11),
    // so the dashboard is the "reason" behind every campaign. Hover a bar to see its exact numbers.
    public partial class DashboardScreen : UserControl, IThemeAware
    {
        // Asks the main window to open Campaigns with a new campaign about this graph (reason, suggested target rule, kind).
        public static event Action<string, string, string> StartCampaign;

        public DashboardScreen()
        {
            InitializeComponent();
            salesCard.Chart.Money = true;
            newReturningCard.Chart.Kind = ChartKind.StackedColumns;
            newReturningCard.Chart.FirstSeries = "Returning";
            newReturningCard.Chart.SecondSeries = "New";
            retentionCard.Chart.Kind = ChartKind.Bars;
            topCustomersCard.Chart.Kind = ChartKind.Bars;
            topCustomersCard.Chart.Money = true;
            concernsCard.Chart.Kind = ChartKind.Bars;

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

            // ---------- strategic KPIs ----------
            string change = d.SalesLastMonth == 0 ? "first month with sales"
                : (d.SalesThisMonth >= d.SalesLastMonth ? "up " : "down ") + Math.Abs(Math.Round((d.SalesThisMonth - d.SalesLastMonth) * 100 / d.SalesLastMonth)) + "% from last month";
            int returningRate = d.BuyersThisMonth == 0 ? 0 : 100 * d.ReturningThisMonth / d.BuyersThisMonth;
            int keptRate = d.CustomersEver == 0 ? 0 : 100 * d.KeptCustomers / d.CustomersEver;
            stats.SetTiles(
                StatStrip.Make("Sales this month", Ui.Peso(d.SalesThisMonth), change, d.SalesThisMonth < d.SalesLastMonth && DateTime.Today.Day > 20),
                StatStrip.Make("Returning buyers", d.BuyersThisMonth == 0 ? "—" : returningRate + "%", d.ReturningThisMonth + " of " + d.BuyersThisMonth + " buyers this month"),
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
            salesCard.Note = Ui.Peso(d.SalesThisMonth) + " this month (" + change.Replace(" from last month", "") + "). Best: " + best.Label + ".";

            newReturningCard.Chart.SetPoints(d.NewVsReturning);
            newReturningCard.Note = d.BuyersThisMonth == 0 ? "No buyers yet this month."
                : returningRate + "% of this month's buyers came back; " + (d.BuyersThisMonth - d.ReturningThisMonth) + " are new.";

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
