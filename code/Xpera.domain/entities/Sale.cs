namespace Xpera.domain.entities
{
    // UC-04: one checkout (table Sales). Its products are in Items.
    public class Sale : ISyncTracked
    {
        public int SaleId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;  // like OR-000483
        public DateTime SaleDate { get; set; } = DateTime.Today;
        public int CustomerId { get; set; }
        public int? CashierId { get; set; }
        public string PaymentType { get; set; } = "Paid";      // Paid (paid in full at checkout) or Credit (pays later)
        public decimal Total { get; set; }                    // what the customer pays (after the discount)
        public decimal Discount { get; set; }                 // a campaign reward taken off at checkout (0 = none)
        public DateTime? DueDate { get; set; }                 // only for credit sales
        // Voided by a manager (Staff or Admin): the sale stays for the record but doesn't count anymore.
        public bool IsVoided { get; set; }
        public DateTime? VoidedAt { get; set; }
        public int? VoidedById { get; set; }
        public string? VoidReason { get; set; }
        public List<SaleItem> Items { get; set; } = new List<SaleItem>();
        public bool IsSynced { get; set; }                     // false = changed since the last cloud backup
    }
}
