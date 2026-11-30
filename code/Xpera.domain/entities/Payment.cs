namespace Xpera.domain.entities
{
    // UC-05: money a customer pays (table Payments).
    // Every peso the store receives is a Payment: paid in full at checkout (SaleId = that sale),
    // or paid later toward a credit balance (SaleId = null). How it was paid has its own details:
    //   Cash          → AmountReceived (the change is worked out, not stored)
    //   GCash / Maya  → ReferenceNo (13 digits) + PayerName
    //   Bank transfer → BankName + ReferenceNo + PayerName
    //   Card          → BankName (card type) + CardLast4 + ReferenceNo (approval code)
    public class Payment : ISyncTracked
    {
        public int PaymentId { get; set; }
        public int CustomerId { get; set; }
        public int? SaleId { get; set; }                       // the sale it paid at checkout, or null
        public decimal Amount { get; set; }
        public DateTime PaidOn { get; set; } = DateTime.Today;
        public int? CashierId { get; set; }
        public string Method { get; set; } = "Cash";           // see Choices.PaymentMethods
        public decimal? AmountReceived { get; set; }           // cash only
        public string? ReferenceNo { get; set; }
        public string? PayerName { get; set; }
        public string? BankName { get; set; }
        public string? CardLast4 { get; set; }

        // Voided by a manager (Staff or Admin): kept for the record, no longer counted.
        public bool IsVoided { get; set; }
        public DateTime? VoidedAt { get; set; }
        public int? VoidedById { get; set; }
        public string? VoidReason { get; set; }
        public bool IsSynced { get; set; }                     // false = changed since the last cloud backup
    }
}
