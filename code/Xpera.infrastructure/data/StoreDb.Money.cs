using Microsoft.Data.SqlClient;
using Xpera.domain;
using Xpera.domain.entities;

namespace Xpera.infrastructure.data
{
    // UC-04 sales, UC-05 payments, and voids.
    //
    // How money is recorded:
    //   Sales    = what was bought (the receipt). PaymentType "Paid" = paid in full at checkout, "Credit" = pays later.
    //   Payments = every peso received, with how it was paid (Cash, GCash, Maya, Bank transfer, Card) and its details.
    //              A paid sale gets one Payment at checkout (SaleId = that sale); credit is paid off later (SaleId = null).
    //   A balance = credit sales − payments toward them (the CustomerBalances view), voided ones not counted.
    //
    // Money records are never edited or deleted. A mistake is VOIDED: a manager (Staff or Admin) approves it
    // with their own username and password, gives a reason, and the record stays with "Voided" on it.
    public static partial class StoreDb
    {
        // ---------- UC-04 sales ----------

        public static List<(int Index, object[] Cells)> Sales()
        {
            using TenantCrmDbContext db = Open();
            var sales = (from s in db.Sales
                         join c in db.Customers on s.CustomerId equals c.CustomerId
                         orderby s.SaleDate descending, s.SaleId descending
                         select new
                         {
                             s.SaleId, s.ReceiptNo, s.SaleDate, c.FirstName, c.LastName, s.PaymentType, s.Total, s.IsVoided,
                             Method = db.Payments.Where(p => p.SaleId == s.SaleId).Select(p => p.Method).FirstOrDefault()
                         })
                        .ToList();

            // The products in every sale, like "2 x Gaming mouse, Wireless headset".
            ILookup<int, string> items = (from i in db.SaleItems
                                          join p in db.Products on i.ProductId equals p.ProductId
                                          orderby i.SaleItemId
                                          select new { i.SaleId, i.Quantity, p.Name })
                                         .ToList()
                                         .ToLookup(i => i.SaleId, i => (i.Quantity > 1 ? i.Quantity + " x " : "") + i.Name);

            // The type column says how it was paid: Cash, GCash, Credit, ... or Voided.
            return sales.Select(s => (s.SaleId, new object[]
            {
                s.ReceiptNo, Day(s.SaleDate), s.FirstName + " " + s.LastName, string.Join(", ", items[s.SaleId]),
                s.IsVoided ? "Voided" : s.PaymentType == "Credit" ? "Credit" : s.Method ?? "Cash", Peso(s.Total)
            })).ToList();
        }

        public static string NextReceiptNo()
        {
            using TenantCrmDbContext db = Open();
            return NextReceiptNo(db);
        }

        // Receipts look like OR-000483. The numbers have the same width, so the highest text is the highest number.
        private static string NextReceiptNo(TenantCrmDbContext db)
        {
            string last = db.Sales.Max(s => (string)s.ReceiptNo);
            int number = last == null ? 0 : int.Parse(last.Substring(3));
            return "OR-" + (number + 1).ToString("000000");
        }

        // Saves the sale, its items, and (when paid now) its payment together: all of it or nothing.
        // pay = how it was paid (null for credit). Two cashiers saving at the same moment could pick the same receipt
        // number; the unique index on ReceiptNo refuses the second one, so it simply tries again with the next number.
        // rewardTargetId = the campaign reward the cashier applied (Lab 2), or null. The discount is worked out here from
        // the campaign in the database, never taken from the screen, and the reward is marked used by this sale.
        public static string SaveSale(int customerId, List<(int ProductId, int Quantity, decimal Price)> items, bool credit, DateTime? dueDate, Payment pay,
            int? rewardTargetId = null)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return SaveSaleOnce(customerId, items, credit, dueDate, pay, rewardTargetId);
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateException ex) when (attempt < 3 && IsDuplicateKey(ex))
                {
                    // another PC took this receipt number a moment ago: try the next one
                }
            }
        }

        private static bool IsDuplicateKey(Exception ex)
        {
            return ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);
        }

        private static string SaveSaleOnce(int customerId, List<(int ProductId, int Quantity, decimal Price)> items, bool credit, DateTime? dueDate, Payment pay,
            int? rewardTargetId)
        {
            using TenantCrmDbContext db = Open();
            using var transaction = db.Database.BeginTransaction();

            // The reward must still be good: this customer's, not used yet, and its campaign running today.
            decimal subtotal = items.Sum(i => i.Quantity * i.Price);
            CampaignTarget reward = null;
            decimal discount = 0;
            if (rewardTargetId != null)
            {
                DateTime today = DateTime.Today;
                reward = db.CampaignTargets.SingleOrDefault(t => t.CampaignTargetId == rewardTargetId && t.CustomerId == customerId && t.RedeemedSaleId == null);
                Campaign campaign = reward == null ? null
                    : db.Campaigns.SingleOrDefault(c => c.CampaignId == reward.CampaignId && c.IsActive && c.StartsOn <= today && c.EndsOn >= today);
                if (campaign == null) throw new InvalidOperationException("That reward can't be used anymore. Remove it and save again.");
                discount = campaign.DiscountOn(subtotal);
            }

            string receipt = NextReceiptNo(db);
            Sale sale = new Sale
            {
                ReceiptNo = receipt,
                CustomerId = customerId,
                CashierId = Session.UserId,
                PaymentType = credit ? "Credit" : "Paid",
                Total = subtotal - discount,
                Discount = discount,
                DueDate = credit ? dueDate : null,
                Items = items.Select(i => new SaleItem { ProductId = i.ProductId, Quantity = i.Quantity, UnitPrice = i.Price }).ToList()
            };
            db.Sales.Add(sale);         // EF saves the sale first, then its items with the new SaleId
            db.SaveChanges();

            if (reward != null)
            {
                reward.RedeemedSaleId = sale.SaleId;
                db.SaveChanges();
            }

            if (!credit)
            {
                Payment payment = CleanPayment(pay, customerId, sale.Total);
                payment.SaleId = sale.SaleId;
                db.Payments.Add(payment);
                db.SaveChanges();
            }
            Log<Sale>(db, "Recorded " + (credit ? "credit" : pay.Method) + " sale " + receipt + " · " + Peso(sale.Total)
                + (discount > 0 ? " (campaign reward −" + Peso(discount) + ")" : ""), sale.SaleId);

            transaction.Commit();
            return receipt;
        }

        // A new Payment row from what the payment form filled in. Only the details that belong to the method are kept.
        private static Payment CleanPayment(Payment pay, int customerId, decimal amount)
        {
            string method = pay.Method;
            return new Payment
            {
                CustomerId = customerId,
                Amount = amount,
                PaidOn = DateTime.Today,
                CashierId = Session.UserId,
                Method = method,
                AmountReceived = method == "Cash" ? pay.AmountReceived : null,
                ReferenceNo = method == "Cash" ? null : pay.ReferenceNo?.Trim(),
                PayerName = method is "GCash" or "Maya" or "Bank transfer" ? pay.PayerName?.Trim() : null,
                BankName = method is "Bank transfer" or "Card" ? pay.BankName : null,
                CardLast4 = method == "Card" ? pay.CardLast4?.Trim() : null
            };
        }

        // ---------- UC-05 payments ----------

        // Customers who still owe something. Overdue ones come first.
        public static List<(int Index, object[] Cells)> Balances()
        {
            using TenantCrmDbContext db = Open();
            DateTime today = DateTime.Today;
            return db.Database.SqlQuery<CustomerBalanceRow>($"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances")
                .Where(b => b.Balance > 0).OrderBy(b => b.DueDate).ToList()
                .Select(b => (b.CustomerId, new object[]
                {
                    b.FullName, Peso(b.Balance), Day(b.DueDate),
                    b.DueDate < today ? "Overdue" : b.DueDate <= today.AddDays(7) ? "Due soon" : "On track"
                })).ToList();
        }

        // Every payment received, newest first: date, customer, amount, method + its reference, what it paid, status.
        public static List<(int Index, object[] Cells)> PaymentHistory()
        {
            using TenantCrmDbContext db = Open();
            var payments = (from p in db.Payments
                            join c in db.Customers on p.CustomerId equals c.CustomerId
                            join s in db.Sales on p.SaleId equals (int?)s.SaleId into forSale
                            from s in forSale.DefaultIfEmpty()
                            orderby p.PaidOn descending, p.PaymentId descending
                            select new
                            {
                                p.PaymentId, p.PaidOn, c.FirstName, c.LastName, p.Amount, p.Method, p.ReferenceNo, p.CardLast4,
                                Receipt = s == null ? null : s.ReceiptNo, p.IsVoided
                            })
                           .ToList();
            return payments.Select(p => (p.PaymentId, new object[]
            {
                Day(p.PaidOn), p.FirstName + " " + p.LastName, Peso(p.Amount),
                p.Method + (p.ReferenceNo != null ? " · " + p.ReferenceNo : p.CardLast4 != null ? " · ****" + p.CardLast4 : ""),
                p.Receipt ?? "Balance", p.IsVoided ? "Voided" : "Received"
            })).ToList();
        }

        // A payment toward a credit balance (SaleId = null).
        public static void RecordPayment(int customerId, Payment pay)
        {
            using TenantCrmDbContext db = Open();
            Payment payment = CleanPayment(pay, customerId, pay.Amount);
            db.Payments.Add(payment);
            db.SaveChanges();
            Customer customer = db.Customers.Find(customerId);
            Log<Payment>(db, "Recorded " + payment.Method + " payment " + Peso(payment.Amount) + " from " + customer?.FullName, payment.PaymentId);
        }

        // ---------- voids (a manager approves) ----------

        // Checks the manager's sign-in: an active Staff or Admin of THIS store, not locked, right password.
        // A wrong password counts toward the 3-try lock, like signing in. Returns the manager, or the problem.
        // No username given = the signed-in user approves it themselves, which only an Admin or Staff may do
        // (the role comes from the session, never from the screen).
        private static (User Manager, string Problem) CheckManager(TenantCrmDbContext db, string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                if (Session.Role != "Admin" && Session.Role != "Staff") return (null, "A Staff (manager) or the Admin has to approve a void.");
                User self = db.Users.Find(Session.UserId);
                if (self == null || !self.IsActive || self.Status == "Locked") return (null, "Your account can't approve voids right now.");
                return (self, null);
            }
            username = (username ?? "").Trim().ToLower();
            User manager = db.Users.SingleOrDefault(u => u.Username == username);
            if (manager == null || !manager.IsActive) return (null, "Wrong manager username or password.");
            if (manager.Role != "Admin" && manager.Role != "Staff") return (null, manager.FullName + " is a " + manager.Role + ". A Staff (manager) or the Admin has to approve a void.");
            if (manager.Status == "Locked") return (null, manager.FullName + "'s account is locked.");
            if (!Db.CheckPassword(manager.PasswordHash, username, password))
            {
                db.KeepSyncFlags = true;
                manager.FailedLogins++;
                if (manager.FailedLogins >= 3) manager.Status = "Locked";
                db.SaveChanges();
                db.KeepSyncFlags = false;
                return (null, manager.Status == "Locked" ? "Too many wrong passwords. " + manager.FullName + "'s account is now locked." : "Wrong manager username or password.");
            }
            return (manager, null);
        }

        // Voids a sale and the payment made with it. A credit sale can only be voided while the customer
        // still owes at least its total (otherwise payments toward it would hang in the air: void those first).
        public static string VoidSale(int saleId, string reason, string managerUsername, string managerPassword)
        {
            using TenantCrmDbContext db = Open();
            Sale sale = db.Sales.Find(saleId);
            if (sale == null) return "That sale is gone.";
            if (sale.IsVoided) return sale.ReceiptNo + " is already voided.";
            if (sale.PaymentType == "Credit")
            {
                decimal balance = db.Database.SqlQuery<CustomerBalanceRow>(
                    $"SELECT CustomerId, FullName, Balance, DueDate, IsActive FROM CustomerBalances WHERE CustomerId = {sale.CustomerId}").ToList()[0].Balance;
                if (balance < sale.Total)
                    return "Payments were already made toward this credit sale. Void those payments first, then the sale.";
            }

            (User manager, string problem) = CheckManager(db, managerUsername, managerPassword);
            if (manager == null) return problem;

            using var transaction = db.Database.BeginTransaction();
            DateTime now = DateTime.Now;
            sale.IsVoided = true;
            sale.VoidedAt = now;
            sale.VoidedById = manager.UserId;
            sale.VoidReason = reason.Trim();
            foreach (Payment payment in db.Payments.Where(p => p.SaleId == saleId && !p.IsVoided))
            {
                payment.IsVoided = true;
                payment.VoidedAt = now;
                payment.VoidedById = manager.UserId;
                payment.VoidReason = "Sale " + sale.ReceiptNo + " voided: " + reason.Trim();
            }
            // A campaign reward used on this sale can be used again.
            foreach (CampaignTarget used in db.CampaignTargets.Where(t => t.RedeemedSaleId == saleId))
                used.RedeemedSaleId = null;
            db.SaveChanges();
            Log<Sale>(db, "Voided sale " + sale.ReceiptNo + " · " + Peso(sale.Total) + " (approved by " + manager.FullName + "): " + Short(reason), saleId);
            transaction.Commit();
            return null;
        }

        // Voids a payment toward a balance; the customer owes that amount again.
        public static string VoidPayment(int paymentId, string reason, string managerUsername, string managerPassword)
        {
            using TenantCrmDbContext db = Open();
            Payment payment = db.Payments.Find(paymentId);
            if (payment == null) return "That payment is gone.";
            if (payment.IsVoided) return "This payment is already voided.";
            if (payment.SaleId != null)
                return "This payment was made at checkout. Void its sale in Sales history instead, so the receipt and payment stay together.";

            (User manager, string problem) = CheckManager(db, managerUsername, managerPassword);
            if (manager == null) return problem;

            payment.IsVoided = true;
            payment.VoidedAt = DateTime.Now;
            payment.VoidedById = manager.UserId;
            payment.VoidReason = reason.Trim();
            db.SaveChanges();
            Log<Payment>(db, "Voided " + payment.Method + " payment " + Peso(payment.Amount) + " (approved by " + manager.FullName + "): " + Short(reason), paymentId);
            return null;
        }
    }
}
