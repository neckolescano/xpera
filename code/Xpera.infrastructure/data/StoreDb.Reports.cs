using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // A finished report: a title, the period it covers, a table, and the totals under it.
    // The Reports screen shows it, and ReportPrinter prints it or saves it as a PDF. Same data both ways.
    public class ReportTable
    {
        public string Title { get; set; } = "";
        public string Period { get; set; } = "";
        public string About { get; set; } = "";                   // one line under the title: what this report answers
        public string[] Columns { get; set; } = Array.Empty<string>();
        public bool[] RightAligned { get; set; } = Array.Empty<bool>();   // numbers line up on the right
        public float[] Widths { get; set; } = Array.Empty<float>();       // share of the page width per column
        public List<string[]> Rows { get; set; } = new();
        public List<(string Label, string Value)> Summary { get; set; } = new();
    }

    // UC-10 Generate Operational Report. Each report is the day-to-day record an owner checks:
    // what was sold, what came in, who owes, what customers asked or complained about, how happy they are,
    // who is drifting away, and how the campaigns did. Voided records are left out (the Sales report lists them apart).
    public static partial class StoreDb
    {
        public static ReportTable Report(string kind, DateTime start, DateTime end)
        {
            start = start.Date; end = end.Date;
            using TenantCrmDbContext db = Open();
            ReportTable r = kind switch
            {
                "Sales report" => SalesReport(db, start, end),
                "Payments report" => PaymentsReport(db, start, end),
                "Balances report" => BalancesReport(db),
                "Customer concerns report" => ConcernsReport(db, start, end),
                "Feedback report" => FeedbackReport(db, start, end),
                "Retention report" => RetentionReport(db),
                _ => CampaignReport(db, start, end)
            };
            r.Title = kind;
            if (r.Period == "") r.Period = start == end ? start.ToString("MMMM d, yyyy") : start.ToString("MMM d, yyyy") + " – " + end.ToString("MMM d, yyyy");
            return r;
        }

        private static ReportTable SalesReport(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            var sales = (from s in db.Sales
                         join c in db.Customers on s.CustomerId equals c.CustomerId
                         join u in db.Users on s.CashierId equals (int?)u.UserId into cashiers
                         from u in cashiers.DefaultIfEmpty()
                         where s.SaleDate >= start && s.SaleDate <= end
                         orderby s.SaleDate, s.ReceiptNo
                         select new
                         {
                             s.SaleId, s.SaleDate, s.ReceiptNo, c.FirstName, c.LastName, Cashier = u.FirstName, s.PaymentType, s.Discount, s.Total, s.IsVoided,
                             Method = db.Payments.Where(p => p.SaleId == s.SaleId).Select(p => p.Method).FirstOrDefault()
                         }).ToList();
            var kept = sales.Where(s => !s.IsVoided).ToList();
            ReportTable r = new ReportTable
            {
                About = "Every receipt in the period: who bought, who rang it up, how it was paid. Voided receipts are listed but not counted.",
                Columns = new[] { "Date", "Receipt", "Customer", "Cashier", "Paid by", "Discount", "Total" },
                RightAligned = new[] { false, false, false, false, false, true, true },
                Widths = new[] { 0.10f, 0.13f, 0.24f, 0.13f, 0.14f, 0.12f, 0.14f },
                Rows = sales.Select(s => new[]
                {
                    s.SaleDate.ToString("MMM d"), s.ReceiptNo, s.FirstName + " " + s.LastName, s.Cashier ?? "—",
                    s.IsVoided ? "Voided" : s.PaymentType == "Credit" ? "Credit" : s.Method ?? "Cash",
                    s.Discount > 0 ? "−" + Peso(s.Discount) : "—", Peso(s.Total)
                }).ToList()
            };
            r.Summary.Add(("Receipts", kept.Count.ToString("N0") + (sales.Count > kept.Count ? " (+" + (sales.Count - kept.Count) + " voided)" : "")));
            r.Summary.Add(("Paid at checkout", Peso(kept.Where(s => s.PaymentType == "Paid").Sum(s => s.Total))));
            r.Summary.Add(("On credit", Peso(kept.Where(s => s.PaymentType == "Credit").Sum(s => s.Total))));
            if (kept.Any(s => s.Discount > 0)) r.Summary.Add(("Campaign discounts", Peso(kept.Sum(s => s.Discount))));
            r.Summary.Add(("Average sale", kept.Count == 0 ? Peso(0) : Peso(Math.Round(kept.Average(s => s.Total), 2))));
            r.Summary.Add(("Total sales", Peso(kept.Sum(s => s.Total))));
            return r;
        }

        private static ReportTable PaymentsReport(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            var payments = (from p in db.Payments
                            join c in db.Customers on p.CustomerId equals c.CustomerId
                            where !p.IsVoided && p.PaidOn >= start && p.PaidOn <= end
                            orderby p.PaidOn, p.PaymentId
                            select new
                            {
                                p.PaidOn, c.FirstName, c.LastName, p.Method, p.ReferenceNo, p.Amount,
                                Receipt = db.Sales.Where(s => s.SaleId == p.SaleId).Select(s => s.ReceiptNo).FirstOrDefault()
                            }).ToList();
            ReportTable r = new ReportTable
            {
                About = "Every peso received, by method: what should be in the drawer (cash) and in the GCash, Maya, bank, and card accounts.",
                Columns = new[] { "Date", "Customer", "Method", "Reference", "For", "Amount" },
                RightAligned = new[] { false, false, false, false, false, true },
                Widths = new[] { 0.10f, 0.25f, 0.14f, 0.19f, 0.15f, 0.17f },
                Rows = payments.Select(p => new[]
                {
                    p.PaidOn.ToString("MMM d"), p.FirstName + " " + p.LastName, p.Method, p.ReferenceNo ?? "—", p.Receipt ?? "Balance", Peso(p.Amount)
                }).ToList()
            };
            foreach (string method in Choices.PaymentMethods)
            {
                var some = payments.Where(p => p.Method == method).ToList();
                if (some.Count > 0) r.Summary.Add((method + " (" + some.Count + ")", Peso(some.Sum(p => p.Amount))));
            }
            r.Summary.Add(("Total received", Peso(payments.Sum(p => p.Amount))));
            return r;
        }

        private static ReportTable BalancesReport(TenantCrmDbContext db)
        {
            DateTime today = DateTime.Today;
            var owing = db.Database.SqlQuery<CustomerBalanceRow>($"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances")
                .Where(b => b.Balance > 0).OrderBy(b => b.DueDate).ToList();
            Dictionary<int, string> mobiles = db.Customers.ToDictionary(c => c.CustomerId, c => c.MobileNumber);
            ReportTable r = new ReportTable
            {
                Period = "As of " + today.ToString("MMMM d, yyyy"),
                About = "Who still owes from credit sales, oldest due date first. Overdue ones should be called first.",
                Columns = new[] { "Customer", "Mobile", "Due date", "Days overdue", "Status", "Balance" },
                RightAligned = new[] { false, false, false, true, false, true },
                Widths = new[] { 0.26f, 0.17f, 0.13f, 0.13f, 0.13f, 0.18f },
                Rows = owing.Select(b => new[]
                {
                    b.FullName, mobiles.TryGetValue(b.CustomerId, out string m) ? m : "—", Day(b.DueDate),
                    b.DueDate < today ? (today - b.DueDate.Value).Days.ToString() : "—",
                    b.DueDate < today ? "Overdue" : b.DueDate <= today.AddDays(7) ? "Due soon" : "On track", Peso(b.Balance)
                }).ToList()
            };
            var overdue = owing.Where(b => b.DueDate < today).ToList();
            r.Summary.Add(("Customers who owe", owing.Count.ToString()));
            r.Summary.Add(("Overdue (" + overdue.Count + ")", Peso(overdue.Sum(b => b.Balance))));
            r.Summary.Add(("Total owed", Peso(owing.Sum(b => b.Balance))));
            return r;
        }

        private static ReportTable ConcernsReport(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            var inquiries = (from q in db.Inquiries
                             join c in db.Customers on q.CustomerId equals c.CustomerId
                             where q.IsActive && q.InquiryDate >= start && q.InquiryDate <= end
                             select new { Date = q.InquiryDate, c.FirstName, c.LastName, Type = "Inquiry", Text = q.Question, q.Status }).ToList();
            var complaints = (from k in db.Complaints
                              join c in db.Customers on k.CustomerId equals c.CustomerId
                              where k.IsActive && k.ComplaintDate >= start && k.ComplaintDate <= end
                              select new { Date = k.ComplaintDate, c.FirstName, c.LastName, k.Type, Text = k.Details, k.Status }).ToList();
            var all = inquiries.Concat(complaints).OrderBy(x => x.Date).ToList();
            ReportTable r = new ReportTable
            {
                About = "Questions, complaints, and warranty claims in the period, and whether each one is closed.",
                Columns = new[] { "Date", "Customer", "Type", "Details", "Status" },
                RightAligned = new[] { false, false, false, false, false },
                Widths = new[] { 0.10f, 0.20f, 0.15f, 0.38f, 0.17f },
                Rows = all.Select(x => new[] { x.Date.ToString("MMM d"), x.FirstName + " " + x.LastName, x.Type, x.Text, x.Status }).ToList()
            };
            r.Summary.Add(("Inquiries", inquiries.Count.ToString()));
            r.Summary.Add(("Complaints", complaints.Count(c => c.Type == "Complaint").ToString()));
            r.Summary.Add(("Warranty claims", complaints.Count(c => c.Type == "Warranty claim").ToString()));
            r.Summary.Add(("Still open", all.Count(x => x.Status != "Resolved").ToString()));
            r.Summary.Add(("Resolved", all.Count == 0 ? "—" : (100 * all.Count(x => x.Status == "Resolved") / all.Count) + "%"));
            return r;
        }

        private static ReportTable FeedbackReport(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            var feedback = (from f in db.Feedback
                            join c in db.Customers on f.CustomerId equals c.CustomerId
                            where f.IsActive && f.FeedbackDate >= start && f.FeedbackDate <= end
                            orderby f.FeedbackDate
                            select new { f.FeedbackDate, c.FirstName, c.LastName, f.Rating, f.Comment }).ToList();
            ReportTable r = new ReportTable
            {
                About = "How customers rated their visit. Low ratings (1–2 stars) are worth a call back.",
                Columns = new[] { "Date", "Customer", "Rating", "Comment" },
                RightAligned = new[] { false, false, false, false },
                Widths = new[] { 0.10f, 0.22f, 0.14f, 0.54f },
                Rows = feedback.Select(f => new[] { f.FeedbackDate.ToString("MMM d"), f.FirstName + " " + f.LastName,
                    new string('★', f.Rating) + new string('☆', 5 - f.Rating), f.Comment == "" ? "—" : f.Comment }).ToList()
            };
            r.Summary.Add(("Ratings", feedback.Count.ToString()));
            r.Summary.Add(("Average", feedback.Count == 0 ? "—" : feedback.Average(f => f.Rating).ToString("0.0") + " / 5"));
            r.Summary.Add(("Happy (4–5★)", feedback.Count == 0 ? "—" : (100 * feedback.Count(f => f.Rating >= 4) / feedback.Count) + "%"));
            r.Summary.Add(("Unhappy (1–2★)", feedback.Count(f => f.Rating <= 2).ToString()));
            return r;
        }

        private static ReportTable RetentionReport(TenantCrmDbContext db)
        {
            DateTime today = DateTime.Today;
            List<CustomerSummaryRow> customers = db.Database
                .SqlQuery<CustomerSummaryRow>($"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary")
                .Where(c => c.IsActive).ToList();
            int Order(string s) => Array.IndexOf(new[] { "Lost", "At risk", "Cooling", "Active", "No visit" }, s);
            ReportTable r = new ReportTable
            {
                Period = "As of " + today.ToString("MMMM d, yyyy"),
                About = "Every customer by how long since their last visit. Lost and At risk customers are the ones to win back.",
                Columns = new[] { "Customer", "Mobile", "Last visit", "Days", "Status", "Spent" },
                RightAligned = new[] { false, false, false, true, false, true },
                Widths = new[] { 0.25f, 0.17f, 0.13f, 0.09f, 0.15f, 0.21f },
                Rows = customers.OrderBy(c => Order(Retention.Status(c.LastVisit, today))).ThenByDescending(c => c.Spent)
                    .Select(c => new[]
                    {
                        c.FullName, c.MobileNumber, c.LastVisit == null ? "—" : c.LastVisit.Value.ToString("MMM d, yyyy"),
                        c.LastVisit == null ? "—" : (today - c.LastVisit.Value).Days.ToString(), Retention.Status(c.LastVisit, today), Peso(c.Spent)
                    }).ToList()
            };
            foreach (string s in Retention.Statuses)
                r.Summary.Add((s, customers.Count(c => Retention.Status(c.LastVisit, today) == s).ToString()));
            int ever = customers.Count(c => c.LastVisit != null);
            int kept = customers.Count(c => Retention.Status(c.LastVisit, today) is "Active" or "Cooling");
            r.Summary.Add(("Kept (bought in 60 days)", ever == 0 ? "—" : (100 * kept / ever) + "%"));
            return r;
        }

        private static ReportTable CampaignReport(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            List<CampaignResult> results = CampaignResults(db).Where(c => c.Campaign.StartsOn <= end && c.Campaign.EndsOn >= start).ToList();
            ReportTable r = new ReportTable
            {
                About = "Each campaign in the period: who it was for, how many were told, how many came back, and the sales it brought.",
                Columns = new[] { "Campaign", "Reason", "Dates", "Reward", "Told", "Came back", "Used reward", "Sales" },
                RightAligned = new[] { false, false, false, false, true, true, true, true },
                Widths = new[] { 0.19f, 0.14f, 0.14f, 0.10f, 0.09f, 0.12f, 0.09f, 0.13f },
                Rows = results.Select(c => new[]
                {
                    c.Campaign.Name + (c.Status is "Running" or "Upcoming" ? "" : " (" + c.Status.ToLower() + ")"), c.Campaign.Reason,
                    c.Campaign.StartsOn.ToString("MMM d") + " – " + c.Campaign.EndsOn.ToString("MMM d"), c.Campaign.RewardText,
                    c.Contacted + "/" + c.Targets,
                    c.CameBack + (c.Campaign.GoalCount > 0 ? "/" + c.Campaign.GoalCount : ""), c.Redeemed.ToString(), Peso(c.SalesFromTargets)
                }).ToList()
            };
            int targets = results.Sum(c => c.Targets), back = results.Sum(c => c.CameBack);
            r.Summary.Add(("Campaigns", results.Count.ToString()));
            r.Summary.Add(("Customers targeted", targets.ToString()));
            r.Summary.Add(("Told", results.Sum(c => c.Contacted).ToString()));
            r.Summary.Add(("Came back", back + (targets == 0 ? "" : " (" + (100 * back / targets) + "%)")));
            r.Summary.Add(("Discounts given", Peso(results.Sum(c => c.Discounts))));
            r.Summary.Add(("Sales from targeted customers", Peso(results.Sum(c => c.SalesFromTargets))));
            return r;
        }
    }
}
