namespace Xpera.domain.entities
{
    // UC-11: a retention campaign (table Campaigns), made by the Admin from something the dashboard showed.
    //   Reason      = which dashboard graph made the owner act (like "Retention status")
    //   Goal        = what the owner wants, in words, and GoalCount = how many customers should come back
    //   TargetRule  = which customers it is for (Choices.TargetRules); the rule puts it under their names (CampaignTargets)
    //   Reward      = what they get at the counter: RewardType "Percent off" or "Peso off", and RewardValue
    // Status is not stored: it comes from the dates (Upcoming, Running, Ended) or IsActive (Stopped).
    public class Campaign : ISyncTracked
    {
        public int CampaignId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Kind { get; set; } = "Promo";              // Promo or Loyalty reward
        public string Reason { get; set; } = string.Empty;
        public string Goal { get; set; } = string.Empty;
        public int GoalCount { get; set; }
        public string TargetRule { get; set; } = string.Empty;
        public string RewardType { get; set; } = "Percent off";  // Percent off or Peso off
        public decimal RewardValue { get; set; }
        public DateTime StartsOn { get; set; } = DateTime.Today;
        public DateTime EndsOn { get; set; } = DateTime.Today.AddDays(30);
        public int? CreatedById { get; set; }
        public DateTime CreatedOn { get; set; } = DateTime.Today;
        public bool IsActive { get; set; } = true;               // false = stopped early (kept for the report)
        public bool IsSynced { get; set; }                       // false = changed since the last cloud backup

        // "10% off" or "₱500 off"
        public string RewardText => RewardType == "Percent off" ? RewardValue.ToString("0.##") + "% off" : Money.Peso(RewardValue) + " off";

        public string StatusOn(DateTime today)
        {
            if (!IsActive) return "Stopped";
            if (today < StartsOn) return "Upcoming";
            return today > EndsOn ? "Ended" : "Running";
        }

        // The discount on a cart of this total (never more than the total).
        public decimal DiscountOn(decimal total)
        {
            // Percent rewards round to the whole peso, like a real store (10% of ₱48,985 = ₱4,899 off).
            decimal off = RewardType == "Percent off" ? Math.Round(total * RewardValue / 100m, 0, MidpointRounding.AwayFromZero) : RewardValue;
            return Math.Min(off, total);
        }
    }
}
