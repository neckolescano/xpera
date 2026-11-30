namespace Xpera.domain
{
    // The fixed options in dropdowns. They match the CHECK rules in the database tables.
    public static class Choices
    {
        public static readonly string[] Roles = { "Admin", "Cashier", "Staff" };
        public static readonly string[] Categories = { "Graphics cards", "Processors", "Memory", "Storage", "Monitors", "Peripherals" };
        public static readonly string[] Availability = { "Available", "Not available" };
        public static readonly string[] InquiryStatus = { "Open", "In progress", "Waiting for product", "Resolved" };
        public static readonly string[] ComplaintStatus = { "Open", "In progress", "Resolved" };
        public static readonly string[] ComplaintTypes = { "Complaint", "Warranty claim" };
        public static readonly string[] Sex = { "Male", "Female", "Prefer not to say" };
        public static readonly string[] PaymentMethods = { "Cash", "GCash", "Maya", "Bank transfer", "Card" };
        public static readonly string[] Banks = { "BDO", "BPI", "Metrobank", "Landbank", "UnionBank", "Security Bank", "PNB", "RCBC", "China Bank", "Other" };
        // ---------- Lab 2: retention campaigns (UC-11) ----------
        public static readonly string[] CampaignKinds = { "Promo", "Loyalty reward" };
        public static readonly string[] RewardTypes = { "Percent off", "Peso off" };
        // The reason = the dashboard graph that showed the problem (UC-09's six graphs).
        public static readonly string[] CampaignReasons = { "Retention status", "New vs returning", "Monthly sales", "Top customers", "Concerns by type", "Satisfaction" };
        // Who a campaign is for. The rule picks the customers when the campaign is saved.
        public static readonly string[] TargetRules =
        {
            "At risk (no visit in 60–119 days)", "Lost (no visit in 120+ days)", "Cooling (no visit in 31–59 days)",
            "Top 10 customers (by spending)", "Bought only once", "Birthday this month", "Gave a low rating (1–2 stars)",
            "Had a complaint", "Every customer"
        };
        public static readonly string[] ContactMethods = { "Call", "Text", "In person" };
        public static readonly string[] ContactResults = { "Will visit", "Interested", "Not interested", "No answer", "Wrong number" };
        public static readonly string[] Reports =
        {
            "Sales report", "Payments report", "Balances report", "Customer concerns report", "Feedback report", "Retention report", "Campaign report"
        };

        public static readonly string[] CardTypes = { "Visa", "Mastercard", "JCB", "American Express" };
    }
}
