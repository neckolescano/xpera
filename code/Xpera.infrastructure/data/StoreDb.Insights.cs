using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // One point on a graph: a label ("Nov") and its value(s).
    public class ChartPoint
    {
        public string Label { get; set; } = "";
        public decimal Value { get; set; }
        public decimal Second { get; set; }          // a second series (New vs returning: Value = returning, Second = new)
        public string Detail { get; set; } = "";     // extra text for the hover tip, like "₱12,500 · 8 sales"
    }

    // Everything the BI dashboard (UC-09) shows, read in one trip to the database.
    public class DashboardData
    {
        // Strategic KPIs (is the store keeping its customers?)
        public decimal SalesThisMonth { get; set; }
        public decimal SalesLastMonth { get; set; }
        public int BuyersThisMonth { get; set; }
        public int ReturningThisMonth { get; set; }
        public double AverageRating { get; set; }
        public int Ratings { get; set; }
        public int CustomersEver { get; set; }
        public int KeptCustomers { get; set; }
        public int AtRisk { get; set; }
        public int Lost { get; set; }

        // Today at the counter (operational)
        public decimal SalesToday { get; set; }
        public decimal CollectedToday { get; set; }
        public decimal Overdue { get; set; }
        public int OverdueCustomers { get; set; }
        public int OpenConcerns { get; set; }
        public int RunningCampaigns { get; set; }
        public int Comebacks { get; set; }

        // The six graphs
        public List<ChartPoint> MonthlySales { get; set; } = new();
        public List<ChartPoint> NewVsReturning { get; set; } = new();
        public List<ChartPoint> TopCustomers { get; set; } = new();
        public List<ChartPoint> ConcernsByType { get; set; } = new();
        public List<ChartPoint> Satisfaction { get; set; } = new();
        public List<ChartPoint> RetentionStatus { get; set; } = new();
    }

    // UC-09 View BI Dashboard. Voided sales and payments never count. Deactivated customers are left out
    // of retention (they are no longer the store's customers), but their past sales still count as sales.
    public static partial class StoreDb
    {
        public static DashboardData Dashboard()
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            DateTime thisMonth = new DateTime(today.Year, today.Month, 1);
            DateTime firstMonth = thisMonth.AddMonths(-11);     // the last 12 months, this one included
            DashboardData d = new DashboardData();

            // ---------- sales of the last 12 months (a few thousand rows at most, so they are added up here) ----------
            var sales = db.Sales.Where(s => !s.IsVoided && s.SaleDate >= firstMonth)
                .Select(s => new { s.SaleDate, s.CustomerId, s.Total }).ToList();
            // Each customer's first purchase ever: a buyer is "new" in the month of their first purchase.
            Dictionary<int, DateTime> firstBuy = db.Sales.Where(s => !s.IsVoided)
                .GroupBy(s => s.CustomerId).Select(g => new { g.Key, First = g.Min(s => s.SaleDate) })
                .ToDictionary(x => x.Key, x => x.First);

            for (DateTime month = firstMonth; month <= thisMonth; month = month.AddMonths(1))
            {
                DateTime next = month.AddMonths(1);
                var inMonth = sales.Where(s => s.SaleDate >= month && s.SaleDate < next).ToList();
                decimal total = inMonth.Sum(s => s.Total);
                d.MonthlySales.Add(new ChartPoint
                {
                    Label = month.ToString("MMM"), Value = total,
                    Detail = month.ToString("MMMM yyyy") + " · " + Peso(total) + " · " + inMonth.Count + (inMonth.Count == 1 ? " sale" : " sales")
                });

                List<int> buyers = inMonth.Select(s => s.CustomerId).Distinct().ToList();
                int isNew = buyers.Count(c => firstBuy[c] >= month);
                d.NewVsReturning.Add(new ChartPoint
                {
                    Label = month.ToString("MMM"), Value = buyers.Count - isNew, Second = isNew,
                    Detail = month.ToString("MMMM yyyy") + " · " + (buyers.Count - isNew) + " returning, " + isNew + " new"
                });
            }

            d.SalesThisMonth = d.MonthlySales[^1].Value;
            d.SalesLastMonth = d.MonthlySales[^2].Value;
            d.BuyersThisMonth = (int)(d.NewVsReturning[^1].Value + d.NewVsReturning[^1].Second);
            d.ReturningThisMonth = (int)d.NewVsReturning[^1].Value;
            d.SalesToday = sales.Where(s => s.SaleDate == today).Sum(s => s.Total);

            // ---------- customers: top spenders and retention status (from the CustomerSummary view) ----------
            List<CustomerSummaryRow> customers = db.Database
                .SqlQuery<CustomerSummaryRow>($"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary")
                .Where(c => c.IsActive).ToList();

            d.TopCustomers = customers.Where(c => c.Spent > 0).OrderByDescending(c => c.Spent).Take(8)
                .Select(c => new ChartPoint
                {
                    Label = c.FullName, Value = c.Spent,
                    Detail = c.FullName + " · " + Peso(c.Spent) + " · last visit " + Day(c.LastVisit)
                }).ToList();

            Dictionary<string, int> status = customers.GroupBy(c => Retention.Status(c.LastVisit, today)).ToDictionary(g => g.Key, g => g.Count());
            foreach (string s in Retention.Statuses)
            {
                int n = status.TryGetValue(s, out int count) ? count : 0;
                d.RetentionStatus.Add(new ChartPoint { Label = s, Value = n, Detail = s + " · " + n + (n == 1 ? " customer" : " customers") + " · " + RetentionMeaning(s) });
            }
            d.CustomersEver = customers.Count(c => c.LastVisit != null);
            d.KeptCustomers = (status.TryGetValue("Active", out int a) ? a : 0) + (status.TryGetValue("Cooling", out int k) ? k : 0);
            d.AtRisk = status.TryGetValue("At risk", out int r) ? r : 0;
            d.Lost = status.TryGetValue("Lost", out int l) ? l : 0;

            // ---------- concerns by type (last 12 months) ----------
            int inquiries = db.Inquiries.Count(q => q.IsActive && q.InquiryDate >= firstMonth && q.Status != "Waiting for product");
            int waiting = db.Inquiries.Count(q => q.IsActive && q.InquiryDate >= firstMonth && q.Status == "Waiting for product");
            int complaints = db.Complaints.Count(c => c.IsActive && c.ComplaintDate >= firstMonth && c.Type == "Complaint");
            int warranty = db.Complaints.Count(c => c.IsActive && c.ComplaintDate >= firstMonth && c.Type == "Warranty claim");
            void Concern(string label, int n, string what) =>
                d.ConcernsByType.Add(new ChartPoint { Label = label, Value = n, Detail = label + " · " + n + " · " + what });
            Concern("Inquiries", inquiries, "questions about products");
            Concern("Waiting for product", waiting, "asked for a product that is not available");
            Concern("Complaints", complaints, "service or product complaints");
            Concern("Warranty claims", warranty, "items brought back under warranty");
            d.OpenConcerns = db.Inquiries.Count(q => q.IsActive && q.Status == "Open") + db.Complaints.Count(c => c.IsActive && c.Status != "Resolved");

            // ---------- satisfaction (ratings of the last 12 months) ----------
            List<int> ratings = db.Feedback.Where(f => f.IsActive && f.FeedbackDate >= firstMonth).Select(f => f.Rating).ToList();
            for (int stars = 1; stars <= 5; stars++)
            {
                int n = ratings.Count(x => x == stars);
                d.Satisfaction.Add(new ChartPoint { Label = stars + "★", Value = n, Detail = stars + (stars == 1 ? " star · " : " stars · ") + n + (n == 1 ? " rating" : " ratings") });
            }
            d.Ratings = ratings.Count;
            d.AverageRating = ratings.Count == 0 ? 0 : ratings.Average();

            // ---------- today at the counter ----------
            d.CollectedToday = db.Payments.Where(p => !p.IsVoided && p.PaidOn == today).Sum(p => (decimal?)p.Amount) ?? 0;
            var owing = db.Database.SqlQuery<CustomerBalanceRow>($"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances")
                .Where(b => b.Balance > 0 && b.DueDate < today).ToList();
            d.Overdue = owing.Sum(b => b.Balance);
            d.OverdueCustomers = owing.Count;
            d.RunningCampaigns = db.Campaigns.Count(c => c.IsActive && c.StartsOn <= today && c.EndsOn >= today);
            d.Comebacks = CampaignResults(db).Where(c => c.Status == "Running").Sum(c => c.CameBack);
            return d;
        }

        public static string RetentionMeaning(string status)
        {
            return status switch
            {
                "Active" => "bought in the last 30 days",
                "Cooling" => "no visit in 31–59 days",
                "At risk" => "no visit in 60–119 days",
                "Lost" => "no visit in 120+ days",
                _ => "registered, never bought"
            };
        }
    }
}
