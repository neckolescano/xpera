using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // The U and D of CRUD: editing, deactivating, and restoring records (StoreDb.cs has the C and R).
    //
    // "Delete" never removes a row. It sets IsActive = false (a soft delete):
    //   - the record disappears from the lists and dropdowns, but its history (sales, payments, concerns) stays whole;
    //   - "Show deactivated" in each list finds it again, and Restore brings it back;
    //   - a deactivated account can't sign in, and its username stays taken so nobody else gets it.
    // Every edit, deactivate, and restore:
    //   - goes through TenantCrmDbContext.SaveChanges, so the record becomes "Not yet synced";
    //   - writes a line to the Activity log, and reaches the cloud at the next backup.
    public static partial class StoreDb
    {
        // Sets IsActive and logs it. Returns false when it was already like that.
        private static bool SetActive<T>(TenantCrmDbContext db, T record, Func<T, bool> get, Action<T, bool> set, bool active, string what, int id)
        {
            if (record == null || get(record) == active) return false;
            set(record, active);
            db.SaveChanges();
            Log<T>(db, (active ? "Restored " : "Deactivated ") + what, id);
            return true;
        }

        // ---------- UC-03 customers ----------

        public static Customer GetCustomer(int customerId)
        {
            using TenantCrmDbContext db = Open();
            return db.Customers.Find(customerId);
        }

        public static void UpdateCustomer(int customerId, Customer changes)
        {
            using TenantCrmDbContext db = Open();
            Customer customer = db.Customers.Find(customerId);
            if (customer == null) return;
            customer.FirstName = changes.FirstName;
            customer.LastName = changes.LastName;
            customer.MobileNumber = changes.MobileNumber;
            customer.Email = changes.Email;
            customer.BirthDate = changes.BirthDate;
            customer.Sex = changes.Sex;
            customer.Address = changes.Address;
            customer.UsuallyBuys = changes.UsuallyBuys;
            if (!db.ChangeTracker.HasChanges()) return;     // nothing changed, nothing to log
            db.SaveChanges();
            Log<Customer>(db, "Edited customer " + customer.FullName, customerId);
        }

        // A deactivated customer keeps every sale and payment; they just stop showing in lists and dropdowns.
        // Someone who still owes money stays active, so the balance isn't forgotten.
        public static string DeactivateCustomer(int customerId, bool onlyCheck = false)
        {
            using TenantCrmDbContext db = Open();
            Customer customer = db.Customers.Find(customerId);
            if (customer == null) return null;
            decimal balance = db.Database.SqlQuery<CustomerBalanceRow>(
                $"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances WHERE CustomerId = {customerId}").ToList()[0].Balance;
            if (balance > 0)
                return customer.FullName + " still owes " + Peso(balance) + ". Collect it (or void the credit sale) before deactivating.";
            if (onlyCheck) return null;
            SetActive(db, customer, c => c.IsActive, (c, v) => c.IsActive = v, false, "customer " + customer.FullName, customerId);
            return null;
        }

        public static void RestoreCustomer(int customerId)
        {
            using TenantCrmDbContext db = Open();
            Customer customer = db.Customers.Find(customerId);
            SetActive(db, customer, c => c.IsActive, (c, v) => c.IsActive = v, true, "customer " + customer?.FullName, customerId);
        }

        // ---------- UC-02 products ----------

        public static Product GetProduct(int productId)
        {
            using TenantCrmDbContext db = Open();
            return db.Products.Find(productId);
        }

        public static void UpdateProduct(int productId, string name, string category, decimal price)
        {
            using TenantCrmDbContext db = Open();
            Product product = db.Products.Find(productId);
            if (product == null) return;
            product.Name = name;
            product.Category = category;
            product.Price = price;
            if (!db.ChangeTracker.HasChanges()) return;
            db.SaveChanges();
            Log<Product>(db, "Edited product " + name + " · " + Money.Peso(price), productId);
        }

        // A product the store stopped selling: old sales still show it, new sales and inquiries can't pick it.
        public static void DeactivateProduct(int productId)
        {
            using TenantCrmDbContext db = Open();
            Product product = db.Products.Find(productId);
            SetActive(db, product, p => p.IsActive, (p, v) => p.IsActive = v, false, "product " + product?.Name, productId);
        }

        public static void RestoreProduct(int productId)
        {
            using TenantCrmDbContext db = Open();
            Product product = db.Products.Find(productId);
            SetActive(db, product, p => p.IsActive, (p, v) => p.IsActive = v, true, "product " + product?.Name, productId);
        }

        // ---------- UC-01 staff accounts ----------

        public static User GetUser(int userId)
        {
            using TenantCrmDbContext db = Open();
            return db.Users.Find(userId);
        }

        // The last Admin must stay an Admin, or nobody could manage the store.
        public static string UpdateUser(int userId, string firstName, string lastName, string role)
        {
            using TenantCrmDbContext db = Open();
            User user = db.Users.Find(userId);
            if (user == null) return null;
            if (user.Role == "Admin" && role != "Admin" && db.Users.Count(u => u.Role == "Admin" && u.IsActive) == 1)
                return user.FullName + " is the only Admin, so the role has to stay Admin.";
            user.FirstName = firstName;
            user.LastName = lastName;
            user.Role = role;
            if (!db.ChangeTracker.HasChanges()) return null;
            db.SaveChanges();
            Log<User>(db, "Edited account " + user.Username + " (" + role + ")", userId);
            return null;
        }

        // Locked after 3 wrong passwords, or locked by the Admin. Unlocking also resets the wrong-password count.
        public static string SetUserLocked(int userId, bool locked)
        {
            using TenantCrmDbContext db = Open();
            User user = db.Users.Find(userId);
            if (user == null) return null;
            if (locked && userId == Session.UserId) return "You can't lock your own account.";
            if (locked && user.Role == "Admin" && db.Users.Count(u => u.Role == "Admin" && u.Status == "Active" && u.IsActive) == 1)
                return user.FullName + " is the only active Admin, so the account can't be locked.";
            user.Status = locked ? "Locked" : "Active";
            user.FailedLogins = 0;
            db.SaveChanges();
            Log<User>(db, (locked ? "Locked" : "Unlocked") + " account " + user.Username, userId);
            return null;
        }

        public static void ResetPassword(int userId, string newPassword)
        {
            using TenantCrmDbContext db = Open();
            User user = db.Users.Find(userId);
            if (user == null) return;
            user.PasswordHash = Db.HashPassword(newPassword);
            user.FailedLogins = 0;
            db.SaveChanges();
            Log<User>(db, "Reset the password of " + user.Username, userId);
        }

        // Someone who left the store: they can't sign in anymore, but every sale they made keeps their name,
        // and their username stays taken in the Master (so it can't be given to someone else by mistake).
        public static string DeactivateUser(int userId, bool onlyCheck = false)
        {
            using TenantCrmDbContext db = Open();
            User user = db.Users.Find(userId);
            if (user == null) return null;
            if (userId == Session.UserId) return "You can't deactivate your own account.";
            if (user.Role == "Admin" && db.Users.Count(u => u.Role == "Admin" && u.IsActive) == 1)
                return user.FullName + " is the only Admin, so the account can't be deactivated.";
            if (onlyCheck) return null;
            SetActive(db, user, u => u.IsActive, (u, v) => u.IsActive = v, false, "account " + user.Username, userId);
            return null;
        }

        public static void RestoreUser(int userId)
        {
            using TenantCrmDbContext db = Open();
            User user = db.Users.Find(userId);
            SetActive(db, user, u => u.IsActive, (u, v) => u.IsActive = v, true, "account " + user?.Username, userId);
        }

        // ---------- UC-06 inquiries ----------

        public static Inquiry GetInquiry(int inquiryId)
        {
            using TenantCrmDbContext db = Open();
            return db.Inquiries.Find(inquiryId);
        }

        public static void UpdateInquiry(int inquiryId, int customerId, string question, int? productId)
        {
            using TenantCrmDbContext db = Open();
            Inquiry inquiry = db.Inquiries.Find(inquiryId);
            if (inquiry == null) return;
            inquiry.CustomerId = customerId;
            inquiry.Question = question;
            inquiry.ProductId = productId;
            if (!db.ChangeTracker.HasChanges()) return;
            db.SaveChanges();
            Log<Inquiry>(db, "Edited inquiry: " + Short(question), inquiryId);
        }

        public static void SetInquiryActive(int inquiryId, bool active)
        {
            using TenantCrmDbContext db = Open();
            Inquiry inquiry = db.Inquiries.Find(inquiryId);
            SetActive(db, inquiry, q => q.IsActive, (q, v) => q.IsActive = v, active, "inquiry: " + Short(inquiry?.Question ?? ""), inquiryId);
        }

        // ---------- UC-07 complaints ----------

        public static Complaint GetComplaint(int complaintId)
        {
            using TenantCrmDbContext db = Open();
            return db.Complaints.Find(complaintId);
        }

        public static void UpdateComplaint(int complaintId, int customerId, string details, string type)
        {
            using TenantCrmDbContext db = Open();
            Complaint complaint = db.Complaints.Find(complaintId);
            if (complaint == null) return;
            complaint.CustomerId = customerId;
            complaint.Details = details;
            complaint.Type = type;
            if (!db.ChangeTracker.HasChanges()) return;
            db.SaveChanges();
            Log<Complaint>(db, "Edited " + type.ToLower() + ": " + Short(details), complaintId);
        }

        public static void SetComplaintActive(int complaintId, bool active)
        {
            using TenantCrmDbContext db = Open();
            Complaint complaint = db.Complaints.Find(complaintId);
            SetActive(db, complaint, k => k.IsActive, (k, v) => k.IsActive = v, active,
                (complaint?.Type ?? "complaint").ToLower() + ": " + Short(complaint?.Details ?? ""), complaintId);
        }

        // ---------- UC-08 feedback ----------

        public static Feedback GetFeedback(int feedbackId)
        {
            using TenantCrmDbContext db = Open();
            return db.Feedback.Find(feedbackId);
        }

        public static void UpdateFeedback(int feedbackId, int customerId, int rating, string comment)
        {
            using TenantCrmDbContext db = Open();
            Feedback feedback = db.Feedback.Find(feedbackId);
            if (feedback == null) return;
            feedback.CustomerId = customerId;
            feedback.Rating = rating;
            feedback.Comment = comment;
            if (!db.ChangeTracker.HasChanges()) return;
            db.SaveChanges();
            Log<Feedback>(db, "Edited feedback (" + rating + " stars)", feedbackId);
        }

        public static void SetFeedbackActive(int feedbackId, bool active)
        {
            using TenantCrmDbContext db = Open();
            Feedback feedback = db.Feedback.Find(feedbackId);
            SetActive(db, feedback, f => f.IsActive, (f, v) => f.IsActive = v, active, (feedback?.Rating ?? 0) + "-star feedback", feedbackId);
        }
    }
}
