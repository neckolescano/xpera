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
        public string Key { get; set; } = "";        // what a click opens: a month (2026-11), a status, a customer ID, stars, a type
    }

    // Everything the BI dashboard (UC-09) shows, read in one trip to the database.
    public class DashboardData
    {
        // Strategic KPIs (is the store keeping its customers?)
        public decimal SalesThisMonth { get; set; }
        public decimal SalesLastMonth { get; set; }
        public decimal SalesLastMonthToDate { get; set; }   // last month's sales up to the same day (a fair comparison early in the month)
        public int BuyersThisMonth { get; set; }            // buyers in the last 30 days
        public int ReturningThisMonth { get; set; }         // of them, ones who had bought before those 30 days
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
                    Label = month.ToString("MMM"), Value = total, Key = month.ToString("yyyy-MM"),
                    Detail = month.ToString("MMMM yyyy") + " · " + Peso(total) + " · " + inMonth.Count + (inMonth.Count == 1 ? " sale" : " sales")
                });

                List<int> buyers = inMonth.Select(s => s.CustomerId).Distinct().ToList();
                int isNew = buyers.Count(c => firstBuy[c] >= month);
                d.NewVsReturning.Add(new ChartPoint
                {
                    Label = month.ToString("MMM"), Value = buyers.Count - isNew, Second = isNew, Key = month.ToString("yyyy-MM"),
                    Detail = month.ToString("MMMM yyyy") + " · " + (buyers.Count - isNew) + " returning, " + isNew + " new"
                });
            }

            d.SalesThisMonth = d.MonthlySales[^1].Value;
            d.SalesLastMonth = d.MonthlySales[^2].Value;
            // On Dec 2 "this month" is only 2 days old, so compare it with Nov 1–2, not all of November.
            DateTime lastMonth = thisMonth.AddMonths(-1);
            DateTime sameDay = lastMonth.AddDays(Math.Min(today.Day, DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month)));
            d.SalesLastMonthToDate = sales.Where(s => s.SaleDate >= lastMonth && s.SaleDate < sameDay).Sum(s => s.Total);
            // Returning buyers over the last 30 days (a rolling window, so it means something on the 1st of the month too).
            DateTime window = today.AddDays(-29);
            List<int> recent = sales.Where(s => s.SaleDate >= window).Select(s => s.CustomerId).Distinct().ToList();
            d.BuyersThisMonth = recent.Count;
            d.ReturningThisMonth = recent.Count(c => firstBuy[c] < window);
            d.SalesToday = sales.Where(s => s.SaleDate == today).Sum(s => s.Total);

            // ---------- customers: top spenders and retention status (from the CustomerSummary view) ----------
            List<CustomerSummaryRow> customers = db.Database
                .SqlQuery<CustomerSummaryRow>($"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary")
                .Where(c => c.IsActive).ToList();

            d.TopCustomers = customers.Where(c => c.Spent > 0).OrderByDescending(c => c.Spent).Take(8)
                .Select(c => new ChartPoint
                {
                    Label = c.FullName, Value = c.Spent, Key = c.CustomerId.ToString(),
                    Detail = c.FullName + " · " + Peso(c.Spent) + " · last visit " + Day(c.LastVisit)
                }).ToList();

            Dictionary<string, int> status = customers.GroupBy(c => Retention.Status(c.LastVisit, today)).ToDictionary(g => g.Key, g => g.Count());
            foreach (string s in Retention.Statuses)
            {
                int n = status.TryGetValue(s, out int count) ? count : 0;
                d.RetentionStatus.Add(new ChartPoint { Label = s, Value = n, Key = s, Detail = s + " · " + n + (n == 1 ? " customer" : " customers") + " · " + RetentionMeaning(s) });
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
                d.ConcernsByType.Add(new ChartPoint { Label = label, Value = n, Key = label, Detail = label + " · " + n + " · " + what });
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
                d.Satisfaction.Add(new ChartPoint { Label = stars + "★", Value = n, Key = stars.ToString(), Detail = stars + (stars == 1 ? " star · " : " stars · ") + n + (n == 1 ? " rating" : " ratings") });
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

        // ---------- clicking a graph: the records behind one bar, point, or slice ----------

        // graph = the graph's title, key = the point's Key. Returns a small table (same shape as a report),
        // so the pop-up shows exactly which sales, customers, or concerns made that number.
        public static ReportTable DashboardDetail(string graph, string key)
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            DateTime firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            ReportTable r = new ReportTable();

            if (graph == "Monthly sales" || graph == "New vs returning customers")
            {
                DateTime month = DateTime.ParseExact(key, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
                DateTime next = month.AddMonths(1);
                var sales = (from s in db.Sales
                             join c in db.Customers on s.CustomerId equals c.CustomerId
                             where !s.IsVoided && s.SaleDate >= month && s.SaleDate < next
                             orderby s.SaleDate, s.ReceiptNo
                             select new
                             {
                                 s.CustomerId, s.SaleDate, s.ReceiptNo, c.FirstName, c.LastName, s.PaymentType, s.Total,
                                 Method = db.Payments.Where(p => p.SaleId == s.SaleId).Select(p => p.Method).FirstOrDefault()
                             }).ToList();
                string monthName = month.ToString("MMMM yyyy");    // already in the title, so no separate period line
                if (graph == "Monthly sales")
                {
                    r.Title = "Sales in " + monthName;
                    r.About = "Every receipt that month (voided ones left out).";
                    r.Columns = new[] { "Date", "Receipt", "Customer", "Paid by", "Total" };
                    r.RightAligned = new[] { false, false, false, false, true };
                    r.Widths = new[] { 0.14f, 0.18f, 0.32f, 0.16f, 0.20f };
                    r.Rows = sales.Select(s => new[] { s.SaleDate.ToString("MMM d"), s.ReceiptNo, s.FirstName + " " + s.LastName,
                        s.PaymentType == "Credit" ? "Credit" : s.Method ?? "Cash", Peso(s.Total) }).ToList();
                    r.Summary.Add(("Receipts", sales.Count.ToString()));
                    r.Summary.Add(("Total", Peso(sales.Sum(s => s.Total))));
                }
                else
                {
                    Dictionary<int, DateTime> firstBuy = db.Sales.Where(s => !s.IsVoided)
                        .GroupBy(s => s.CustomerId).Select(g => new { g.Key, First = g.Min(s => s.SaleDate) }).ToDictionary(x => x.Key, x => x.First);
                    var buyers = sales.GroupBy(s => s.CustomerId).Select(g => new
                    {
                        Name = g.First().FirstName + " " + g.First().LastName, First = firstBuy[g.Key], Count = g.Count(), Spent = g.Sum(s => s.Total)
                    }).OrderBy(b => b.First >= month).ThenByDescending(b => b.Spent).ToList();
                    r.Title = "Buyers in " + monthName;
                    r.About = "Returning = bought before this month. New = their first purchase ever was this month.";
                    r.Columns = new[] { "Customer", "First purchase", "Buyer", "Visits", "Spent" };
                    r.RightAligned = new[] { false, false, false, true, true };
                    r.Widths = new[] { 0.30f, 0.20f, 0.18f, 0.12f, 0.20f };
                    r.Rows = buyers.Select(b => new[] { b.Name, b.First.ToString("MMM d, yyyy"), b.First >= month ? "New" : "Returning",
                        b.Count.ToString(), Peso(b.Spent) }).ToList();
                    r.Summary.Add(("Returning", buyers.Count(b => b.First < month).ToString()));
                    r.Summary.Add(("New", buyers.Count(b => b.First >= month).ToString()));
                }
                return r;
            }

            if (graph == "Retention status")
            {
                List<CustomerSummaryRow> customers = db.Database
                    .SqlQuery<CustomerSummaryRow>($"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary")
                    .Where(c => c.IsActive).ToList().Where(c => Retention.Status(c.LastVisit, today) == key)
                    .OrderByDescending(c => c.Spent).ToList();
                r.Title = key + " customers";
                r.Period = "As of " + today.ToString("MMMM d, yyyy");
                r.About = key + " = " + RetentionMeaning(key) + ".";
                r.Columns = new[] { "Customer", "Mobile", "Last visit", "Days", "Usually buys", "Spent" };
                r.RightAligned = new[] { false, false, false, true, false, true };
                r.Widths = new[] { 0.22f, 0.17f, 0.15f, 0.08f, 0.20f, 0.18f };
                r.Rows = customers.Select(c => new[] { c.FullName, c.MobileNumber, c.LastVisit == null ? "—" : c.LastVisit.Value.ToString("MMM d, yyyy"),
                    c.LastVisit == null ? "—" : (today - c.LastVisit.Value).Days.ToString(), c.UsuallyBuys == "" ? "—" : c.UsuallyBuys, Peso(c.Spent) }).ToList();
                r.Summary.Add(("Customers", customers.Count.ToString()));
                r.Summary.Add(("They spent before", Peso(customers.Sum(c => c.Spent))));
                return r;
            }

            if (graph == "Top customers")
            {
                int customerId = int.Parse(key);
                Customer c = db.Customers.Single(x => x.CustomerId == customerId);
                var sales = (from s in db.Sales
                             where s.CustomerId == customerId && !s.IsVoided
                             orderby s.SaleDate descending
                             select new { s.SaleId, s.SaleDate, s.ReceiptNo, s.PaymentType, s.Total }).ToList();
                List<int> saleIds = sales.Select(s => s.SaleId).ToList();
                ILookup<int, string> items = (from i in db.SaleItems
                                              join p in db.Products on i.ProductId equals p.ProductId
                                              where saleIds.Contains(i.SaleId)
                                              select new { i.SaleId, i.Quantity, p.Name }).ToList()
                                             .ToLookup(i => i.SaleId, i => (i.Quantity > 1 ? i.Quantity + " x " : "") + i.Name);
                r.Title = c.FullName;
                r.Period = c.MobileNumber + (c.Email == null ? "" : " · " + c.Email);
                r.About = "Every purchase, newest first. Usually buys: " + (c.UsuallyBuys == "" ? "—" : c.UsuallyBuys) + ".";
                r.Columns = new[] { "Date", "Receipt", "Items", "Type", "Total" };
                r.RightAligned = new[] { false, false, false, false, true };
                r.Widths = new[] { 0.13f, 0.16f, 0.43f, 0.11f, 0.17f };
                r.Rows = sales.Select(s => new[] { s.SaleDate.ToString("MMM d, yy"), s.ReceiptNo, string.Join(", ", items[s.SaleId]),
                    s.PaymentType, Peso(s.Total) }).ToList();
                decimal balance = db.Database.SqlQuery<CustomerBalanceRow>(
                    $"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances WHERE CustomerId = {customerId}").ToList().FirstOrDefault()?.Balance ?? 0;
                r.Summary.Add(("Purchases", sales.Count.ToString()));
                r.Summary.Add(("Owes", Peso(balance)));
                r.Summary.Add(("Spent", Peso(sales.Sum(s => s.Total))));
                return r;
            }

            if (graph == "Satisfaction")
            {
                int stars = int.Parse(key);
                var feedback = (from f in db.Feedback
                                join c in db.Customers on f.CustomerId equals c.CustomerId
                                where f.IsActive && f.Rating == stars && f.FeedbackDate >= firstMonth
                                orderby f.FeedbackDate descending
                                select new { f.FeedbackDate, c.FirstName, c.LastName, c.MobileNumber, f.Comment }).ToList();
                r.Title = stars + "-star ratings";
                r.Period = "Last 12 months";
                r.About = stars <= 2 ? "Unhappy customers: worth a call back, or a Make it right campaign." : "What these customers said about their visit.";
                r.Columns = new[] { "Date", "Customer", "Mobile", "Comment" };
                r.RightAligned = new[] { false, false, false, false };
                r.Widths = new[] { 0.13f, 0.22f, 0.18f, 0.47f };
                r.Rows = feedback.Select(f => new[] { f.FeedbackDate.ToString("MMM d"), f.FirstName + " " + f.LastName, f.MobileNumber,
                    f.Comment == "" ? "—" : f.Comment }).ToList();
                r.Summary.Add(("Ratings", feedback.Count.ToString()));
                return r;
            }

            // Concerns by type: Inquiries, Waiting for product, Complaints, Warranty claims
            List<string[]> rows;
            if (key == "Inquiries" || key == "Waiting for product")
            {
                bool waiting = key == "Waiting for product";
                rows = (from q in db.Inquiries
                        join c in db.Customers on q.CustomerId equals c.CustomerId
                        join p in db.Products on q.ProductId equals (int?)p.ProductId into product
                        from p in product.DefaultIfEmpty()
                        where q.IsActive && q.InquiryDate >= firstMonth && (q.Status == "Waiting for product") == waiting
                        orderby q.InquiryDate descending
                        select new { q.InquiryDate, c.FirstName, c.LastName, q.Question, Product = p.Name, q.Status }).ToList()
                       .Select(q => new[] { q.InquiryDate.ToString("MMM d"), q.FirstName + " " + q.LastName, q.Question, q.Product ?? "—", q.Status }).ToList();
                r.Columns = new[] { "Date", "Customer", "Question", "Product", "Status" };
            }
            else
            {
                string type = key == "Complaints" ? "Complaint" : "Warranty claim";
                rows = (from k in db.Complaints
                        join c in db.Customers on k.CustomerId equals c.CustomerId
                        where k.IsActive && k.ComplaintDate >= firstMonth && k.Type == type
                        orderby k.ComplaintDate descending
                        select new { k.ComplaintDate, c.FirstName, c.LastName, c.MobileNumber, k.Details, k.Status }).ToList()
                       .Select(k => new[] { k.ComplaintDate.ToString("MMM d"), k.FirstName + " " + k.LastName, k.Details, k.MobileNumber, k.Status }).ToList();
                r.Columns = new[] { "Date", "Customer", "Details", "Mobile", "Status" };
            }
            r.Title = key;
            r.Period = "Last 12 months";
            r.About = key == "Waiting for product" ? "Customers asked for a product that is not available. Call them when it is back." : "Each one and whether it is closed.";
            r.RightAligned = new[] { false, false, false, false, false };
            r.Widths = new[] { 0.11f, 0.20f, 0.37f, 0.16f, 0.16f };
            r.Rows = rows;
            r.Summary.Add(("Total", rows.Count.ToString()));
            r.Summary.Add(("Still open", rows.Count(x => x[4] != "Resolved").ToString()));
            return r;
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
