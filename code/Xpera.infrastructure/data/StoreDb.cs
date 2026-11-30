using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // Who is signed in, and to which store.
    // [ThreadStatic] gives each thread its own copy: the desktop app has one thread, so nothing changes there,
    // while the API serves many people at once and each request sets and clears its own copy.
    public static class Session
    {
        [ThreadStatic] public static StoreInfo Store;
        [ThreadStatic] public static int UserId;
        [ThreadStatic] public static string UserName;
        [ThreadStatic] public static string Role;      // Admin, Cashier, or Staff

        public static void Clear()
        {
            Store = null;
            UserId = 0;
            UserName = null;
            Role = null;
        }
    }

    // Rows of the two views (CustomerSummary, CustomerBalances). A view is a saved SELECT made by the
    // migrations, so these are read with SqlQuery instead of being tables in the DbContext.
    public class CustomerSummaryRow
    {
        public int CustomerId { get; set; }
        public string FullName { get; set; }
        public string MobileNumber { get; set; }
        public string UsuallyBuys { get; set; }
        public decimal Spent { get; set; }
        public DateTime? LastVisit { get; set; }
        public bool IsActive { get; set; }
    }

    public class CustomerBalanceRow
    {
        public int CustomerId { get; set; }
        public string FullName { get; set; }
        public decimal Balance { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsActive { get; set; }
    }

    // Everything the screens do inside one store's database, through TenantCrmDbContext (EF Core).
    // Each method opens the signed-in store's database, does one job, and closes it again.
    // Lists come back as (Id, Cells): the Id is the record's key, the Cells are what the table shows.
    //   StoreDb.cs        = sign-in, Activity log, sidebar red dots, and the C and R of CRUD (add + lists)
    //   StoreDb.Edit.cs   = the U and D of CRUD (edit, deactivate, restore)
    //   StoreDb.Money.cs  = sales, payments, and voids
    // "Deleting" never removes a row: it sets IsActive = false (deactivated), so history stays whole.
    public static partial class StoreDb
    {
        // The signed-in store's database, like Xpera_TenantA.
        private static TenantCrmDbContext Open()
        {
            return DbContexts.Tenant(Session.Store.Database);
        }

        // The first words of a long text, so a log line stays one line.
        private static string Short(string text)
        {
            return text.Length <= 50 ? text : text.Substring(0, 47).TrimEnd() + "…";
        }

        private static string Day(DateTime? date)
        {
            return date == null ? "—" : date.Value.ToString("MMM d");
        }

        private static string Peso(decimal amount)
        {
            return Money.Peso(amount);
        }

        // ---------- Activity log ----------

        // Writes one line to the Activity log, about a record of type T with this ID (like Sales, 412).
        // The table name comes from the model, so it always matches the real table.
        private static void Log<T>(TenantCrmDbContext db, string action, int recordId)
        {
            string table = db.Model.FindEntityType(typeof(T)).GetTableName();
            db.ActivityLogs.Add(new ActivityLog { UserId = Who(), Action = action, TableName = table, RecordId = recordId });
            db.SaveChanges();
        }

        private static int? Who()
        {
            return Session.UserId == 0 ? null : Session.UserId;
        }

        // A line about no record: "Signed in", "Signed out", "Backed up to the cloud".
        public static void LogEvent(string action)
        {
            using TenantCrmDbContext db = Open();
            db.ActivityLogs.Add(new ActivityLog { UserId = Who(), Action = action });
            db.SaveChanges();
        }

        // Every log line, newest first: when, who, what, and whether the record it is about is in the cloud yet.
        // The status is read from the record's own IsSynced (it is not stored in the log), so after a backup
        // every line about a backed-up record turns to "Synced to cloud" by itself.
        public static List<(int Index, object[] Cells)> Activity()
        {
            using TenantCrmDbContext db = Open();
            HashSet<(string Table, int Id)> notSynced = NotSyncedRecords(db);

            var lines = (from l in db.ActivityLogs
                         join u in db.Users on l.UserId equals (int?)u.UserId into doneBy
                         from u in doneBy.DefaultIfEmpty()          // a LEFT JOIN: a line may have no user
                         orderby l.LoggedAt descending, l.ActivityLogId descending
                         select new { l.ActivityLogId, l.LoggedAt, u.FirstName, u.LastName, l.Action, l.TableName, l.RecordId })
                        .ToList();

            return lines.Select(l => (l.ActivityLogId, new object[]
            {
                l.LoggedAt.ToString("MMM d, h:mm tt"), l.FirstName == null ? "—" : l.FirstName + " " + l.LastName, l.Action,
                l.TableName == null ? "—" : notSynced.Contains((l.TableName, l.RecordId ?? 0)) ? "Not yet synced" : "Synced to cloud"
            })).ToList();
        }

        // How many records in each table are not in the cloud yet, like ("Sales", 3), most first. Tables with 0 are left out.
        public static List<(string Table, int Count)> NotSyncedCounts()
        {
            using TenantCrmDbContext db = Open();
            return NotSyncedRecords(db).GroupBy(r => r.Table)
                .Select(g => (g.Key, g.Count())).OrderByDescending(t => t.Item2).ToList();
        }

        // Every record with IsSynced = false, as (table, ID). One line per table that has the flag (see ISyncTracked).
        // A deactivated or voided record is an edit (IsActive / IsVoided changed), so it shows up here until the backup.
        private static HashSet<(string Table, int Id)> NotSyncedRecords(TenantCrmDbContext db)
        {
            HashSet<(string, int)> records = new HashSet<(string, int)>();
            void Add<T>(IQueryable<int> ids)
            {
                string table = db.Model.FindEntityType(typeof(T)).GetTableName();
                foreach (int id in ids) records.Add((table, id));
            }

            Add<User>(db.Users.Where(x => !x.IsSynced).Select(x => x.UserId));
            Add<Product>(db.Products.Where(x => !x.IsSynced).Select(x => x.ProductId));
            Add<Customer>(db.Customers.Where(x => !x.IsSynced).Select(x => x.CustomerId));
            Add<Sale>(db.Sales.Where(x => !x.IsSynced).Select(x => x.SaleId));
            Add<Payment>(db.Payments.Where(x => !x.IsSynced).Select(x => x.PaymentId));
            Add<Inquiry>(db.Inquiries.Where(x => !x.IsSynced).Select(x => x.InquiryId));
            Add<Complaint>(db.Complaints.Where(x => !x.IsSynced).Select(x => x.ComplaintId));
            Add<Feedback>(db.Feedback.Where(x => !x.IsSynced).Select(x => x.FeedbackId));
            Add<Campaign>(db.Campaigns.Where(x => !x.IsSynced).Select(x => x.CampaignId));
            Add<CampaignTarget>(db.CampaignTargets.Where(x => !x.IsSynced).Select(x => x.CampaignTargetId));
            return records;
        }

        // ---------- sidebar red dots: what needs someone's attention in each screen ----------

        // Screen name → how many things wait there. 0 = no dot.
        //   Payments   = overdue balances
        //   Inquiries  = open ones + waiting ones whose product is available again (call them!)
        //   Complaints = open ones (nobody has picked them up yet)
        //   Users      = locked accounts (the Admin should check)
        //   Campaigns  = customers in a running campaign nobody has told yet (Lab 2, the Follow-ups tab)
        //   Activity log = records not backed up to the cloud yet
        public static Dictionary<string, int> Badges()
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            int overdue = db.Database.SqlQuery<CustomerBalanceRow>($"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances")
                .Count(b => b.Balance > 0 && b.DueDate < today);
            int inquiries = db.Inquiries.Count(q => q.IsActive && (q.Status == "Open"
                            || (q.Status == "Waiting for product" && db.Products.Any(p => p.ProductId == q.ProductId && p.IsAvailable))));
            return new Dictionary<string, int>
            {
                ["Payments"] = overdue,
                ["Inquiries"] = inquiries,
                ["Complaints"] = db.Complaints.Count(k => k.IsActive && k.Status == "Open"),
                ["Users"] = db.Users.Count(u => u.IsActive && u.Status == "Locked"),
                ["Campaigns"] = NotToldYet(db),
                ["Activity log"] = NotSyncedRecords(db).Count
            };
        }

        // ---------- sign-in (an account locks after 3 wrong passwords) ----------

        public static SignInResult SignIn(string username, string password)
        {
            username = username.Trim().ToLower();
            using TenantCrmDbContext db = Open();

            db.KeepSyncFlags = true;   // the failed-login counter is not store data, so it doesn't make the account "not yet synced"
            User user = db.Users.SingleOrDefault(u => u.Username == username);
            if (user == null) return SignInResult.WrongPassword;
            if (!user.IsActive) return SignInResult.Inactive;
            if (user.Status == "Locked") return SignInResult.Locked;

            if (!Db.CheckPassword(user.PasswordHash, username, password))
            {
                user.FailedLogins++;
                if (user.FailedLogins >= 3) user.Status = "Locked";
                db.SaveChanges();
                return user.Status == "Locked" ? SignInResult.Locked : SignInResult.WrongPassword;
            }

            user.FailedLogins = 0;
            if (Db.IsOldHash(user.PasswordHash)) user.PasswordHash = Db.HashPassword(password);   // upgrade to the salted hash
            db.SaveChanges();
            Session.UserId = user.UserId;
            Session.UserName = user.FullName;
            Session.Role = user.Role;
            return SignInResult.Ok;
        }

        // ---------- UC-01 staff accounts ----------

        // deactivated = true lists the deactivated accounts instead (to restore one).
        public static List<(int Index, object[] Cells)> Users(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            return db.Users.Where(u => u.IsActive != deactivated).OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ToList()
                .Select(u => (u.UserId, new object[] { u.FullName, u.Username, u.Role, u.IsActive ? u.Status : "Deactivated" })).ToList();
        }

        // Checked in the Add user form, so the problem shows before saving. Usernames are unique in ALL of xpera
        // (people sign in with only a username), so this asks the Master, plus this store in case it is out of step.
        public static bool UsernameTaken(string username)
        {
            username = username.Trim().ToLower();
            if (MasterDb.UsernameTaken(username)) return true;
            using TenantCrmDbContext db = Open();
            return db.Users.Any(u => u.Username == username);
        }

        public static void AddUser(string firstName, string lastName, string username, string role, string password)
        {
            using TenantCrmDbContext db = Open();
            User user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                Username = username.Trim().ToLower(),
                PasswordHash = Db.HashPassword(password),
                Role = role
            };
            // 1. The Master's CompanyUsers first: its unique index makes sure no other store has this username.
            // 2. Then this store's Users table. If that fails, the Master row is taken back out.
            MasterDb.AddUsername(Session.Store.Code, user.Username);
            try
            {
                db.Users.Add(user);
                db.SaveChanges();
            }
            catch
            {
                MasterDb.RemoveUsername(user.Username);
                throw;
            }
            Log<User>(db, "Added " + role + " account " + user.Username, user.UserId);
        }

        // ---------- UC-02 products ----------

        public static List<(int Index, object[] Cells)> Products(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            var products = db.Products
                .Where(p => p.IsActive != deactivated)
                .OrderBy(p => p.Category).ThenBy(p => p.Name)
                .Select(p => new
                {
                    p.ProductId, p.Name, p.Category, p.Price, p.IsAvailable,
                    Waiting = db.Inquiries.Count(q => q.IsActive && q.ProductId == p.ProductId && q.Status == "Waiting for product")
                })
                .ToList();

            return products.Select(p => (p.ProductId, new object[]
            {
                p.Name, p.Category, Peso(p.Price), deactivated ? "Deactivated" : p.IsAvailable ? "Available" : "Not available",
                p.Waiting == 0 ? "—" : p.Waiting + " waiting"
            })).ToList();
        }

        // Products for the checkout and inquiry lists: active ones only.
        public static List<(int Id, string Name, decimal Price, bool Available)> ProductChoices()
        {
            using TenantCrmDbContext db = Open();
            return db.Products.Where(p => p.IsActive).OrderBy(p => p.Category).ThenBy(p => p.Name).ToList()
                .Select(p => (p.ProductId, p.Name, p.Price, p.IsAvailable)).ToList();
        }

        public static bool ProductNameTaken(string name, int exceptProductId = 0)
        {
            name = name.Trim();
            using TenantCrmDbContext db = Open();
            return db.Products.Any(p => p.Name == name && p.ProductId != exceptProductId);
        }

        public static void AddProduct(string name, string category, decimal price)
        {
            using TenantCrmDbContext db = Open();
            Product product = new Product { Name = name, Category = category, Price = price };
            db.Products.Add(product);
            db.SaveChanges();
            Log<Product>(db, "Added product " + name, product.ProductId);
        }

        // Returns how many customers were waiting for it, so the screen can remind staff to call them.
        public static int SetAvailability(int productId, bool available)
        {
            using TenantCrmDbContext db = Open();
            Product product = db.Products.Find(productId);
            if (product != null && product.IsAvailable != available)
            {
                product.IsAvailable = available;
                db.SaveChanges();
                Log<Product>(db, product.Name + " set to " + (available ? "Available" : "Not available"), productId);
            }
            return db.Inquiries.Count(q => q.IsActive && q.ProductId == productId && q.Status == "Waiting for product");
        }

        // ---------- UC-03 customers ----------

        public static List<(int Index, object[] Cells)> Customers(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            bool active = !deactivated;
            return db.Database.SqlQuery<CustomerSummaryRow>(
                    $"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary WHERE IsActive = {active}")
                .OrderBy(c => c.FullName).ToList()
                .Select(c => (c.CustomerId, new object[] { c.FullName, c.MobileNumber, c.UsuallyBuys, Peso(c.Spent), Day(c.LastVisit) })).ToList();
        }

        // Active customers for dropdowns (checkout, inquiries, complaints, feedback).
        public static List<(int Id, string Name)> CustomerChoices()
        {
            using TenantCrmDbContext db = Open();
            return db.Customers.Where(c => c.IsActive).OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
                .Select(c => new { c.CustomerId, c.FirstName, c.LastName }).ToList()
                .Select(c => (c.CustomerId, c.FirstName + " " + c.LastName)).ToList();
        }

        // What the checkout shows about a customer.
        public static (string Name, string UsuallyBuys, decimal Spent, DateTime? LastVisit, decimal Balance) CustomerCard(int customerId)
        {
            using TenantCrmDbContext db = Open();
            CustomerSummaryRow summary = db.Database.SqlQuery<CustomerSummaryRow>(
                $"SELECT CustomerId, FullName, MobileNumber, UsuallyBuys, Spent, LastVisit, IsActive FROM CustomerSummary WHERE CustomerId = {customerId}").ToList()[0];
            CustomerBalanceRow balance = db.Database.SqlQuery<CustomerBalanceRow>(
                $"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances WHERE CustomerId = {customerId}").ToList()[0];
            return (summary.FullName, summary.UsuallyBuys, summary.Spent, summary.LastVisit, balance.Balance);
        }

        // One customer per mobile number. Numbers are saved like 0956 563 4228 (Rules.FormatMobile).
        public static bool ContactTaken(string mobileNumber, int exceptCustomerId = 0)
        {
            mobileNumber = mobileNumber.Trim();
            using TenantCrmDbContext db = Open();
            return db.Customers.Any(c => c.MobileNumber == mobileNumber && c.CustomerId != exceptCustomerId);
        }

        public static void AddCustomer(Customer customer)
        {
            using TenantCrmDbContext db = Open();
            customer.CustomerId = 0;
            customer.CreatedOn = DateTime.Today;
            customer.IsActive = true;
            db.Customers.Add(customer);
            db.SaveChanges();
            Log<Customer>(db, "Added customer " + customer.FullName, customer.CustomerId);
        }

        // ---------- UC-06 inquiries ----------

        public static List<(int Index, object[] Cells)> Inquiries(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            return (from q in db.Inquiries
                    where q.IsActive != deactivated
                    join c in db.Customers on q.CustomerId equals c.CustomerId
                    join p in db.Products on q.ProductId equals (int?)p.ProductId into asked
                    from p in asked.DefaultIfEmpty()          // a LEFT JOIN: not every inquiry is about a product
                    orderby q.InquiryDate descending, q.InquiryId descending
                    select new { q.InquiryId, q.InquiryDate, c.FirstName, c.LastName, q.Question, Product = p == null ? "—" : p.Name, q.Status })
                   .ToList()
                   .Select(q => (q.InquiryId, new object[] { Day(q.InquiryDate), q.FirstName + " " + q.LastName, q.Question, q.Product, q.Status })).ToList();
        }

        // A product that is not available keeps the inquiry waiting.
        public static void AddInquiry(int customerId, string question, int? productId)
        {
            using TenantCrmDbContext db = Open();
            bool waiting = productId != null && db.Products.Any(p => p.ProductId == productId && !p.IsAvailable);
            Inquiry inquiry = new Inquiry
            {
                CustomerId = customerId,
                Question = question,
                ProductId = productId,
                Status = waiting ? "Waiting for product" : "Open"
            };
            db.Inquiries.Add(inquiry);
            db.SaveChanges();
            Log<Inquiry>(db, "Logged inquiry: " + Short(question), inquiry.InquiryId);
        }

        public static void SetInquiryStatus(int inquiryId, string status)
        {
            using TenantCrmDbContext db = Open();
            Inquiry inquiry = db.Inquiries.Find(inquiryId);
            if (inquiry == null || inquiry.Status == status) return;   // nothing changed, nothing to log
            inquiry.Status = status;
            db.SaveChanges();
            Log<Inquiry>(db, "Inquiry set to " + status + ": " + Short(inquiry.Question), inquiryId);
        }

        // ---------- UC-07 complaints ----------

        public static List<(int Index, object[] Cells)> Complaints(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            return (from k in db.Complaints
                    where k.IsActive != deactivated
                    join c in db.Customers on k.CustomerId equals c.CustomerId
                    orderby k.ComplaintDate descending, k.ComplaintId descending
                    select new { k.ComplaintId, k.ComplaintDate, c.FirstName, c.LastName, k.Details, k.Type, k.Status })
                   .ToList()
                   .Select(k => (k.ComplaintId, new object[] { Day(k.ComplaintDate), k.FirstName + " " + k.LastName, k.Details, k.Type, k.Status })).ToList();
        }

        public static void AddComplaint(int customerId, string details, string type)
        {
            using TenantCrmDbContext db = Open();
            Complaint complaint = new Complaint { CustomerId = customerId, Details = details, Type = type };
            db.Complaints.Add(complaint);
            db.SaveChanges();
            Log<Complaint>(db, "Logged " + type.ToLower() + ": " + Short(details), complaint.ComplaintId);
        }

        public static void SetComplaintStatus(int complaintId, string status)
        {
            using TenantCrmDbContext db = Open();
            Complaint complaint = db.Complaints.Find(complaintId);
            if (complaint == null || complaint.Status == status) return;
            complaint.Status = status;
            db.SaveChanges();
            Log<Complaint>(db, complaint.Type + " set to " + status + ": " + Short(complaint.Details), complaintId);
        }

        // ---------- UC-08 feedback ----------

        public static List<(int Index, object[] Cells)> Feedback(bool deactivated = false)
        {
            using TenantCrmDbContext db = Open();
            return (from f in db.Feedback
                    where f.IsActive != deactivated
                    join c in db.Customers on f.CustomerId equals c.CustomerId
                    orderby f.FeedbackDate descending, f.FeedbackId descending
                    select new { f.FeedbackId, f.FeedbackDate, c.FirstName, c.LastName, f.Rating, f.Comment })
                   .ToList()
                   .Select(f => (f.FeedbackId, new object[]
                   {
                       Day(f.FeedbackDate), f.FirstName + " " + f.LastName, new string('★', f.Rating) + new string('☆', 5 - f.Rating), f.Comment
                   })).ToList();
        }

        public static void AddFeedback(int customerId, int rating, string comment)
        {
            using TenantCrmDbContext db = Open();
            Feedback feedback = new Feedback { CustomerId = customerId, Rating = rating, Comment = comment };
            db.Feedback.Add(feedback);
            db.SaveChanges();
            Log<Feedback>(db, "Recorded " + rating + "-star feedback", feedback.FeedbackId);
        }
    }
}
