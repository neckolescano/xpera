using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // How one campaign is doing (for the Campaigns list, the dashboard, and the Campaign report).
    public class CampaignResult
    {
        public Campaign Campaign { get; set; }
        public string Status { get; set; } = "";
        public int Targets { get; set; }
        public int Contacted { get; set; }
        public int CameBack { get; set; }
        public int Redeemed { get; set; }
        public decimal SalesFromTargets { get; set; }
        public decimal Discounts { get; set; }
    }

    // UC-11 Manage Retention Campaigns.
    //   Admin:   makes a campaign (reason from a dashboard graph, goal, dates, reward, target rule). Saving it runs the
    //            rule once and puts the campaign under each matching customer's name (CampaignTargets).
    //   Staff:   Follow-ups: tells each customer by Call / Text / In person and records the method and the result.
    //   Cashier: at checkout the customer's reward shows up; applying it takes the discount off and marks it used.
    // Results are worked out from the sales, not typed in: "came back" = bought between the start and end dates.
    // Nothing is sent automatically (no SMS/email): people talk to people.
    public static partial class StoreDb
    {
        // ---------- target rules: which customers a campaign is for ----------

        // The customers a rule picks right now (active customers only). Used to preview the count and to save the targets.
        public static List<int> MatchingCustomers(string rule, DateTime startsOn)
        {
            using TenantCrmDbContext db = Open();
            return MatchingCustomers(db, rule, startsOn);
        }

        private static List<int> MatchingCustomers(TenantCrmDbContext db, string rule, DateTime startsOn)
        {
            DateTime today = DateTime.Today;
            List<CustomerSummaryRow> customers = db.Database
                .SqlQuery<CustomerSummaryRow>($"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary")
                .Where(c => c.IsActive).ToList();
            DateTime halfYear = today.AddDays(-180);

            IEnumerable<int> ids = rule switch
            {
                _ when rule.StartsWith("At risk") => customers.Where(c => Retention.Status(c.LastVisit, today) == "At risk").Select(c => c.CustomerId),
                _ when rule.StartsWith("Lost") => customers.Where(c => Retention.Status(c.LastVisit, today) == "Lost").Select(c => c.CustomerId),
                _ when rule.StartsWith("Cooling") => customers.Where(c => Retention.Status(c.LastVisit, today) == "Cooling").Select(c => c.CustomerId),
                _ when rule.StartsWith("Top 10") => customers.Where(c => c.Spent > 0).OrderByDescending(c => c.Spent).Take(10).Select(c => c.CustomerId),
                _ when rule.StartsWith("Bought only once") => db.Sales.Where(s => !s.IsVoided).GroupBy(s => s.CustomerId)
                    .Where(g => g.Count() == 1).Select(g => g.Key).ToList().Where(id => customers.Any(c => c.CustomerId == id)),
                _ when rule.StartsWith("Birthday") => db.Customers.Where(c => c.IsActive && c.BirthDate != null && c.BirthDate.Value.Month == startsOn.Month)
                    .Select(c => c.CustomerId).ToList(),
                _ when rule.StartsWith("Gave a low rating") => db.Feedback.Where(f => f.IsActive && f.Rating <= 2 && f.FeedbackDate >= halfYear)
                    .Select(f => f.CustomerId).Distinct().ToList().Where(id => customers.Any(c => c.CustomerId == id)),
                _ when rule.StartsWith("Had a complaint") => db.Complaints.Where(k => k.IsActive && k.ComplaintDate >= halfYear)
                    .Select(k => k.CustomerId).Distinct().ToList().Where(id => customers.Any(c => c.CustomerId == id)),
                _ => customers.Select(c => c.CustomerId)
            };
            return ids.Distinct().ToList();
        }

        // ---------- Admin: campaigns ----------

        // Saves the campaign and puts it under the names of the customers its rule picks. Returns how many.
        public static int AddCampaign(Campaign campaign)
        {
            using TenantCrmDbContext db = Open();
            using var transaction = db.Database.BeginTransaction();
            campaign.CampaignId = 0;
            campaign.CreatedById = Who();
            campaign.CreatedOn = DateTime.Today;
            campaign.IsActive = true;
            db.Campaigns.Add(campaign);
            db.SaveChanges();

            List<int> customers = MatchingCustomers(db, campaign.TargetRule, campaign.StartsOn);
            foreach (int id in customers)
                db.CampaignTargets.Add(new CampaignTarget { CampaignId = campaign.CampaignId, CustomerId = id });
            db.SaveChanges();
            Log<Campaign>(db, "Started campaign " + Short(campaign.Name) + " · " + customers.Count + " customers", campaign.CampaignId);
            transaction.Commit();
            return customers.Count;
        }

        public static Campaign GetCampaign(int campaignId)
        {
            using TenantCrmDbContext db = Open();
            return db.Campaigns.Single(c => c.CampaignId == campaignId);
        }

        // Edit what the campaign says (name, goal, dates, reward). The customers stay the ones picked when it started,
        // so the results stay fair; "Add new matches" adds customers who match the rule now.
        public static void UpdateCampaign(int campaignId, Campaign changes)
        {
            using TenantCrmDbContext db = Open();
            Campaign c = db.Campaigns.Single(x => x.CampaignId == campaignId);
            c.Name = changes.Name; c.Kind = changes.Kind; c.Reason = changes.Reason; c.Goal = changes.Goal; c.GoalCount = changes.GoalCount;
            c.RewardType = changes.RewardType; c.RewardValue = changes.RewardValue; c.StartsOn = changes.StartsOn; c.EndsOn = changes.EndsOn;
            if (!db.ChangeTracker.HasChanges()) return;
            db.SaveChanges();
            Log<Campaign>(db, "Edited campaign " + Short(c.Name), c.CampaignId);
        }

        public static int AddNewMatches(int campaignId)
        {
            using TenantCrmDbContext db = Open();
            Campaign c = db.Campaigns.Single(x => x.CampaignId == campaignId);
            HashSet<int> already = db.CampaignTargets.Where(t => t.CampaignId == campaignId).Select(t => t.CustomerId).ToHashSet();
            List<int> added = MatchingCustomers(db, c.TargetRule, c.StartsOn).Where(id => !already.Contains(id)).ToList();
            foreach (int id in added) db.CampaignTargets.Add(new CampaignTarget { CampaignId = campaignId, CustomerId = id });
            if (added.Count == 0) return 0;
            db.SaveChanges();
            Log<Campaign>(db, "Added " + added.Count + " customers to campaign " + Short(c.Name), c.CampaignId);
            return added.Count;
        }

        // Stop = the soft delete of a campaign: it ends early, its reward can't be used anymore, and it stays in the report.
        public static void SetCampaignActive(int campaignId, bool active)
        {
            using TenantCrmDbContext db = Open();
            Campaign c = db.Campaigns.Single(x => x.CampaignId == campaignId);
            if (c.IsActive == active) return;
            c.IsActive = active;
            db.SaveChanges();
            Log<Campaign>(db, (active ? "Restarted campaign " : "Stopped campaign ") + Short(c.Name), c.CampaignId);
        }

        // Every campaign with its results, newest first.
        public static List<CampaignResult> CampaignResults()
        {
            using TenantCrmDbContext db = Open();
            return CampaignResults(db);
        }

        private static List<CampaignResult> CampaignResults(TenantCrmDbContext db)
        {
            DateTime today = DateTime.Today;
            List<Campaign> campaigns = db.Campaigns.OrderByDescending(c => c.StartsOn).ThenByDescending(c => c.CampaignId).ToList();
            var targets = db.CampaignTargets.Select(t => new { t.CampaignId, t.CustomerId, t.ContactMethod, t.RedeemedSaleId }).ToList();
            DateTime oldest = campaigns.Count == 0 ? today : campaigns.Min(c => c.StartsOn);
            var sales = db.Sales.Where(s => !s.IsVoided && s.SaleDate >= oldest)
                .Select(s => new { s.SaleId, s.CustomerId, s.SaleDate, s.Total, s.Discount }).ToList();

            return campaigns.Select(c =>
            {
                var mine = targets.Where(t => t.CampaignId == c.CampaignId).ToList();
                HashSet<int> who = mine.Select(t => t.CustomerId).ToHashSet();
                // Only sales from the start up to today (or the end date), by the customers it was for.
                DateTime until = c.IsActive ? c.EndsOn : (c.EndsOn < today ? c.EndsOn : today);
                var during = sales.Where(s => who.Contains(s.CustomerId) && s.SaleDate >= c.StartsOn && s.SaleDate <= until).ToList();
                HashSet<int> redeemed = mine.Where(t => t.RedeemedSaleId != null).Select(t => t.RedeemedSaleId.Value).ToHashSet();
                return new CampaignResult
                {
                    Campaign = c,
                    Status = c.StatusOn(today),
                    Targets = mine.Count,
                    Contacted = mine.Count(t => t.ContactMethod != null),
                    CameBack = during.Select(s => s.CustomerId).Distinct().Count(),
                    Redeemed = during.Count(s => redeemed.Contains(s.SaleId)),
                    SalesFromTargets = during.Sum(s => s.Total),
                    Discounts = during.Where(s => redeemed.Contains(s.SaleId)).Sum(s => s.Discount)
                };
            }).ToList();
        }

        // The Campaigns list. stopped = true shows the stopped ones (to restart one).
        public static List<(int Index, object[] Cells)> Campaigns(bool stopped = false)
        {
            return CampaignResults().Where(r => r.Campaign.IsActive != stopped).Select(r => (r.Campaign.CampaignId, new object[]
            {
                r.Campaign.Name, r.Campaign.RewardText, r.Campaign.TargetRule.Split(" (")[0],
                r.Campaign.StartsOn.ToString("MMM d") + " – " + r.Campaign.EndsOn.ToString("MMM d"),
                r.Contacted + " of " + r.Targets,
                r.CameBack + (r.Campaign.GoalCount > 0 ? " of " + r.Campaign.GoalCount + " goal" : ""),
                Peso(r.SalesFromTargets),
                r.Status
            })).ToList();
        }

        // ---------- Staff: follow-ups ----------

        // Customers to tell about a running or upcoming campaign: not told yet first, then by campaign end date.
        // allCampaigns = true also lists ended ones (to look back).
        public static List<(int Index, object[] Cells)> FollowUps(bool allCampaigns = false)
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            var rows = (from t in db.CampaignTargets
                        join c in db.Campaigns on t.CampaignId equals c.CampaignId
                        join k in db.Customers on t.CustomerId equals k.CustomerId
                        where allCampaigns || (c.IsActive && c.EndsOn >= today)
                        select new
                        {
                            t.CampaignTargetId, k.FirstName, k.LastName, k.MobileNumber, c.Name, c.RewardType, c.RewardValue,
                            c.EndsOn, c.StartsOn, c.IsActive, t.ContactMethod, t.ContactResult, t.ContactedOn, t.RedeemedSaleId
                        }).ToList();

            return rows.OrderBy(r => r.ContactMethod != null).ThenBy(r => r.EndsOn).ThenBy(r => r.LastName)
                .Select(r => (r.CampaignTargetId, new object[]
                {
                    r.FirstName + " " + r.LastName, r.MobileNumber, r.Name,
                    new Campaign { RewardType = r.RewardType, RewardValue = r.RewardValue }.RewardText,
                    r.ContactMethod == null ? "—" : r.ContactMethod + " · " + Day(r.ContactedOn),
                    r.RedeemedSaleId != null ? "Used reward" : r.ContactResult ?? "Not told yet",
                    Day(r.EndsOn)
                })).ToList();
        }

        public static CampaignTarget GetTarget(int targetId)
        {
            using TenantCrmDbContext db = Open();
            return db.CampaignTargets.Single(t => t.CampaignTargetId == targetId);
        }

        // Staff told the customer: how (Call, Text, In person) and what they said.
        public static void RecordContact(int targetId, string method, string result, string note)
        {
            using TenantCrmDbContext db = Open();
            CampaignTarget t = db.CampaignTargets.Single(x => x.CampaignTargetId == targetId);
            t.ContactMethod = method;
            t.ContactResult = result;
            t.Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            t.ContactedOn = DateTime.Today;
            t.ContactedById = Who();
            db.SaveChanges();
            string customer = db.Customers.Where(c => c.CustomerId == t.CustomerId).Select(c => c.FirstName + " " + c.LastName).Single();
            Log<CampaignTarget>(db, "Told " + customer + " about a campaign · " + method + " · " + result, t.CampaignTargetId);
        }

        // ---------- Cashier: the reward at checkout ----------

        // The reward this customer can use today: a running campaign they are in and haven't used yet.
        // If they are in two, the bigger discount on this cart wins.
        public static (int TargetId, Campaign Campaign)? RewardFor(int customerId, decimal cartTotal)
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            var offers = (from t in db.CampaignTargets
                          join c in db.Campaigns on t.CampaignId equals c.CampaignId
                          where t.CustomerId == customerId && t.RedeemedSaleId == null && c.IsActive && c.StartsOn <= today && c.EndsOn >= today
                          select new { t.CampaignTargetId, Campaign = c }).ToList();
            var best = offers.OrderByDescending(o => o.Campaign.DiscountOn(cartTotal <= 0 ? 1000 : cartTotal)).FirstOrDefault();
            return best == null ? null : (best.CampaignTargetId, best.Campaign);
        }

        // Badge for the Follow-ups menu item: customers in running campaigns nobody has told yet.
        private static int NotToldYet(TenantCrmDbContext db)
        {
            DateTime today = DateTime.Today;
            return (from t in db.CampaignTargets
                    join c in db.Campaigns on t.CampaignId equals c.CampaignId
                    where c.IsActive && c.StartsOn <= today && c.EndsOn >= today && t.ContactMethod == null && t.RedeemedSaleId == null
                    select t).Count();
        }
    }
}
