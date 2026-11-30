namespace Xpera.domain
{
    // How long since a customer's last visit decides their retention status. Used by the dashboard graph,
    // the Customers tag, the campaign target rules, and the Retention report, so they always agree.
    //   Active   = bought in the last 30 days
    //   Cooling  = 31 to 59 days
    //   At risk  = 60 to 119 days  (time to remind them)
    //   Lost     = 120 days or more (a comeback promo)
    //   No visit = registered but never bought
    public static class Retention
    {
        public const int CoolingAfter = 31, AtRiskAfter = 60, LostAfter = 120;
        public static readonly string[] Statuses = { "Active", "Cooling", "At risk", "Lost", "No visit" };

        public static string Status(DateTime? lastVisit, DateTime today)
        {
            if (lastVisit == null) return "No visit";
            int days = (today.Date - lastVisit.Value.Date).Days;
            if (days >= LostAfter) return "Lost";
            if (days >= AtRiskAfter) return "At risk";
            if (days >= CoolingAfter) return "Cooling";
            return "Active";
        }
    }
}
