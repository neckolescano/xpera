namespace Xpera.domain.entities
{
    // UC-11: one customer a campaign is for (table CampaignTargets). One row per campaign + customer.
    //   Staff tells the customer (Call, Text, or In person) and records the method and the result.
    //   The cashier applies the reward at checkout: RedeemedSaleId = the sale that used it (once only).
    // It has its own IsSynced because Staff changes it on its own (unlike SaleItems, which are saved with their Sale).
    public class CampaignTarget : ISyncTracked
    {
        public int CampaignTargetId { get; set; }
        public int CampaignId { get; set; }
        public int CustomerId { get; set; }
        public DateTime AddedOn { get; set; } = DateTime.Today;
        public string? ContactMethod { get; set; }               // Call, Text, In person (null = not told yet)
        public string? ContactResult { get; set; }               // Choices.ContactResults
        public DateTime? ContactedOn { get; set; }
        public int? ContactedById { get; set; }
        public string? Note { get; set; }
        public int? RedeemedSaleId { get; set; }
        public bool IsSynced { get; set; }                       // false = changed since the last cloud backup
    }
}
