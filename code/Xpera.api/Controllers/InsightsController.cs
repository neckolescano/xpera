using Microsoft.AspNetCore.Mvc;
using Xpera.domain;
using Xpera.domain.entities;
using Xpera.infrastructure.data;

namespace Xpera.api.Controllers
{
    // Lab 2 (Plan B and C only): UC-09 dashboard, UC-10 reports, UC-11 retention campaigns.
    // Same rules as the desktop app: the Admin sees the dashboard and reports and makes campaigns;
    // Staff sees the campaigns and records how they told each customer.
    [Route("api")]
    public class InsightsController : StoreControllerBase
    {
        private static void RequirePlan() =>
            Require(Session.Store.HasInsights, "The dashboard, reports, and campaigns come with Plan B and C. This store is on Plan " + Session.Store.Plan + ".");

        // UC-09: KPIs and the six graphs' numbers.
        [HttpGet("dashboard")]
        public IActionResult Dashboard() => InStore(() => { RequirePlan(); return StoreDb.Dashboard(); }, "Admin");

        // UC-10: GET api/reports/Sales report?from=2026-11-01&to=2026-11-30
        [HttpGet("reports/{kind}")]
        public IActionResult Report(string kind, DateTime? from, DateTime? to) => InStore(() =>
        {
            RequirePlan();
            Require(Choices.Reports.Contains(kind), "Reports: " + string.Join(", ", Choices.Reports) + ".");
            DateTime end = to ?? DateTime.Today, start = from ?? new DateTime(end.Year, end.Month, 1);
            Require(start <= end, "From must be on or before To.");
            return StoreDb.Report(kind, start, end);
        }, "Admin");

        // UC-11: every campaign with its results.
        [HttpGet("campaigns")]
        public IActionResult Campaigns() => InStore(() =>
        {
            RequirePlan();
            return StoreDb.CampaignResults().Select(r => new
            {
                r.Campaign.CampaignId, r.Campaign.Name, r.Campaign.Kind, r.Campaign.Reason, r.Campaign.Goal, r.Campaign.GoalCount,
                r.Campaign.TargetRule, Reward = r.Campaign.RewardText, r.Campaign.StartsOn, r.Campaign.EndsOn, r.Status,
                r.Targets, r.Contacted, r.CameBack, r.Redeemed, r.SalesFromTargets
            });
        }, "Admin", "Staff");

        // UC-11: start a campaign (the target rule puts it under the matching customers' names).
        [HttpPost("campaigns")]
        public IActionResult StartCampaign(Campaign campaign) => InStore(() =>
        {
            RequirePlan();
            Require(Rules.CheckText("Campaign name", campaign.Name, 80) == null, Rules.CheckText("Campaign name", campaign.Name, 80));
            Require(Choices.CampaignKinds.Contains(campaign.Kind), "Kind: " + string.Join(" or ", Choices.CampaignKinds) + ".");
            Require(Choices.CampaignReasons.Contains(campaign.Reason), "Reason (a dashboard graph): " + string.Join(", ", Choices.CampaignReasons) + ".");
            Require(Choices.TargetRules.Contains(campaign.TargetRule), "Target rule: " + string.Join(", ", Choices.TargetRules) + ".");
            Require(Choices.RewardTypes.Contains(campaign.RewardType), "Reward type: Percent off or Peso off.");
            Require(campaign.RewardValue > 0 && (campaign.RewardType != "Percent off" || campaign.RewardValue <= 50), "The reward must be more than 0 (at most 50% off).");
            Require(campaign.EndsOn >= campaign.StartsOn && campaign.EndsOn >= DateTime.Today, "The end date must be today or later, and not before the start.");
            Require(Rules.CheckText("Goal", campaign.Goal, 200) == null, Rules.CheckText("Goal", campaign.Goal, 200));
            int customers = StoreDb.AddCampaign(campaign);
            return new { message = "Campaign started for " + customers + " customers." };
        }, "Admin");

        // UC-11: the customers to tell (the Staff list).
        [HttpGet("follow-ups")]
        public IActionResult FollowUps() => InStore(() =>
        {
            RequirePlan();
            return StoreDb.FollowUps().Select(f => new
            {
                CampaignTargetId = f.Index, Customer = f.Cells[0], Mobile = f.Cells[1], Campaign = f.Cells[2], Reward = f.Cells[3],
                Told = f.Cells[4], Result = f.Cells[5], Ends = f.Cells[6]
            });
        }, "Admin", "Staff");

        // UC-11: record how a customer was told, like { "method": "Call", "result": "Will visit", "note": "Saturday" }.
        [HttpPost("follow-ups/{id:int}/contact")]
        public IActionResult RecordContact(int id, ContactNote body) => InStore(() =>
        {
            RequirePlan();
            Require(StoreDb.FollowUps(true).Any(f => f.Index == id), "No follow-up has that ID.");
            Require(Choices.ContactMethods.Contains(body.Method), "Method: Call, Text, or In person.");
            Require(Choices.ContactResults.Contains(body.Result), "Result: " + string.Join(", ", Choices.ContactResults) + ".");
            Require(body.Note == null || body.Note.Length <= 150, "The note can have up to 150 characters.");
            StoreDb.RecordContact(id, body.Method, body.Result, body.Note ?? "");
            return null;
        }, "Admin", "Staff");
    }

    public record ContactNote(string Method, string Result, string? Note);
}
