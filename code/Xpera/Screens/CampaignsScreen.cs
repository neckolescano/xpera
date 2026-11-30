using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-11 Manage Retention Campaigns, the Admin's side (Staff can look, and tells the customers in Follow-ups).
    // A campaign = a reason from a dashboard graph + a goal + dates + a reward + a target rule.
    // Saving it runs the rule once and puts the campaign under each matching customer's name.
    public partial class CampaignsScreen : UserControl, IHeaderActions
    {
        private readonly PagedList _list;
        private bool _stopped;          // true = the list shows stopped campaigns (to restart one)
        private List<CampaignResult> _results = new List<CampaignResult>();

        // Rewards a store would really offer, as one dropdown (simpler than typing a number and a type).
        private static readonly (string Text, string Type, decimal Value)[] Rewards =
        {
            ("5% off", "Percent off", 5), ("10% off", "Percent off", 10), ("15% off", "Percent off", 15), ("20% off", "Percent off", 20),
            ("₱200 off", "Peso off", 200), ("₱500 off", "Peso off", 500), ("₱1,000 off", "Peso off", 1000)
        };

        // Asks the main window to open Follow-ups showing this campaign's customers.
        public static event Action<string> ShowCustomers;

        private static bool IsAdmin => Session.Role == "Admin";

        public CampaignsScreen()
        {
            InitializeComponent();
            Ui.StyleGrid(grid);
            Ui.StylePrimary(addButton);
            Ui.ShowAsTags(grid, "statusColumn");
            _list = new PagedList(grid, pager, countLabel, "campaigns", RowsWithStats);
            Ui.AddRowActions(grid, id => Actions(id));
            Ui.AddDeactivatedToggle(toolbarPanel, on => { _stopped = on; _list.Refresh(); }, "Show stopped");
            Load += (sender, e) => _list.Refresh();
            VisibleChanged += (sender, e) => { if (Visible) _list.Refresh(); };
        }

        // Only the Admin makes campaigns; Staff sees the list (and works on Follow-ups).
        public Control[] HeaderActions()
        {
            return IsAdmin ? new Control[] { addButton } : new Control[0];
        }

        private (string, Action)[] Actions(int id)
        {
            string name = _results.FirstOrDefault(r => r.Campaign.CampaignId == id)?.Campaign.Name ?? "";
            if (!IsAdmin) return new (string, Action)[] { ("See its customers", () => ShowCustomers?.Invoke(name)) };
            if (_stopped) return new (string, Action)[] { ("Restart campaign", () => { StoreDb.SetCampaignActive(id, true); _list.Refresh(); }) };
            return new (string, Action)[]
            {
                ("See its customers", () => ShowCustomers?.Invoke(name)),
                ("Edit campaign…", () => EditCampaign(id)),
                ("Add new matches", () => AddMatches(id)),
                ("Stop campaign", () => StopCampaign(id, name))
            };
        }

        private List<(int Index, object[] Cells)> RowsWithStats()
        {
            _results = StoreDb.CampaignResults();
            ShowStats();
            return StoreDb.Campaigns(_stopped);
        }

        // Tiles: running campaigns, customers they are for, how many came back (vs the goals), and the sales they brought.
        private void ShowStats()
        {
            List<CampaignResult> running = _results.Where(r => r.Status == "Running").ToList();
            int targets = running.Sum(r => r.Targets), told = running.Sum(r => r.Contacted), back = running.Sum(r => r.CameBack);
            int goal = running.Sum(r => r.Campaign.GoalCount);
            stats.SetTiles(
                StatStrip.Make("Running", running.Count.ToString(), _results.Count(r => r.Status == "Upcoming") + " upcoming · " + _results.Count(r => r.Status == "Ended") + " ended"),
                StatStrip.Make("Customers told", told + " of " + targets, targets - told == 0 ? "everyone has been told" : (targets - told) + " still to tell", targets - told > 0),
                StatStrip.Make("Came back", back.ToString(), goal > 0 ? "goal: " + goal + " (" + (100 * back / goal) + "%)" : "bought while it ran"),
                StatStrip.Make("Sales from them", Ui.Peso(running.Sum(r => r.SalesFromTargets)), "in running campaigns"));
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            _list.Search(searchBox.Text);
        }

        private void addButton_Click(object sender, EventArgs e)
        {
            NewCampaign(null, null, null);
        }

        // From the dashboard: the graph's name is the reason, and its link suggests the target rule and kind.
        public void NewCampaign(string reason, string rule, string kind)
        {
            EntryForm form = CampaignForm("New retention campaign",
                "Why (a dashboard graph), who (a rule picks the customers), what they get, and when. Staff tells them; the cashier applies the reward.",
                "Start campaign", withRule: true);
            if (reason != null) form.SetChoice(2, Array.IndexOf(Choices.CampaignReasons, reason));
            if (rule != null) form.SetChoice(3, Array.IndexOf(Choices.TargetRules, rule));
            if (kind != null) form.SetChoice(1, Array.IndexOf(Choices.CampaignKinds, kind));
            form.SetValue(0, SuggestedName(reason));
            form.SetValue(5, DateTime.Today.ToString("MM/dd/yyyy"));
            form.SetValue(6, DateTime.Today.AddDays(30).ToString("MM/dd/yyyy"));
            if (form.ShowModal(this) != DialogResult.OK) return;

            Campaign campaign = FromForm(form, withRule: true);
            int count = StoreDb.AddCampaign(campaign);
            _list.Refresh();
            Notice.Show(this, "Campaign started", campaign.Name + " is now under " + count + (count == 1 ? " customer's name" : " customers' names") +
                ". Staff will see them in Follow-ups, and the cashier sees the reward at checkout.", NoticeKind.Success);
        }

        private static string SuggestedName(string reason)
        {
            return reason switch
            {
                "Retention status" => "Win-back promo",
                "New vs returning" => "Come back again promo",
                "Top customers" => "Thank-you reward",
                "Satisfaction" => "We'll make it right",
                "Concerns by type" => "Sorry-for-the-trouble promo",
                "Monthly sales" => "Sales boost promo",
                _ => ""
            };
        }

        // Fields: 0 Name, 1 Kind, 2 Reason, [3 Target rule], Reward, Starts, Ends, Goal, Goal count.
        private EntryForm CampaignForm(string title, string description, string saveText, bool withRule)
        {
            EntryForm form = new EntryForm(title, description, saveText);
            form.AddTextField("Campaign name", "Like Holiday win-back", 80);
            form.AddChoiceField("Kind", Choices.CampaignKinds);
            form.AddChoiceField("Reason (dashboard graph)", Choices.CampaignReasons);
            form.SideBySide();
            int offset = 0;
            if (withRule)
            {
                form.AddChoiceField("Who it is for", Choices.TargetRules);
                // The note under the rule says how many customers it picks today, so the owner sees it before saving.
                Dictionary<int, int> counts = new Dictionary<int, int>();
                form.SetNote(3, i =>
                {
                    if (i < 0) return "";
                    if (!counts.ContainsKey(i)) counts[i] = StoreDb.MatchingCustomers(Choices.TargetRules[i], DateTime.Today).Count;
                    return "Picks " + counts[i] + (counts[i] == 1 ? " customer" : " customers") + " today.";
                });
                offset = 1;
            }
            form.AddChoiceField("Reward at checkout", Rewards.Select(r => r.Text).ToArray());
            form.SetChoice(3 + offset, 1);
            form.AddDateField("Starts", d => null);
            form.AddDateField("Ends", d => d == null ? null : d < DateTime.Today && withRule ? "The end date can't be in the past." : null);
            form.SideBySide();
            form.AddTextField("Goal", "Like: get 10 of them to buy again before Christmas", 200);
            form.AddNumberField("How many should come back", "Like 10", 0, 9999);

            form.Check = values =>
            {
                DateTime? starts = EntryForm.ParseDate(values[4 + offset]), ends = EntryForm.ParseDate(values[5 + offset]);
                if (starts != null && ends != null && ends < starts) return "The campaign must end on or after the day it starts.";
                if (starts != null && ends != null && (ends.Value - starts.Value).Days > 366) return "Keep a campaign to a year or less.";
                return null;
            };
            return form;
        }

        private static Campaign FromForm(EntryForm form, bool withRule)
        {
            int offset = withRule ? 1 : 0;
            var reward = Rewards[form.ChoiceIndex(3 + offset)];
            return new Campaign
            {
                Name = form.Values[0].Trim(),
                Kind = Choices.CampaignKinds[form.ChoiceIndex(1)],
                Reason = Choices.CampaignReasons[form.ChoiceIndex(2)],
                TargetRule = withRule ? Choices.TargetRules[form.ChoiceIndex(3)] : "",
                RewardType = reward.Type,
                RewardValue = reward.Value,
                StartsOn = EntryForm.ParseDate(form.Values[4 + offset]).Value,
                EndsOn = EntryForm.ParseDate(form.Values[5 + offset]).Value,
                Goal = form.Values[6 + offset].Trim(),
                GoalCount = int.Parse(form.Values[7 + offset])
            };
        }

        // ---------- edit, add matches, stop ----------

        private void EditCampaign(int id)
        {
            Campaign c = StoreDb.GetCampaign(id);
            EntryForm form = CampaignForm("Edit campaign",
                "Who it is for stays the same (" + c.TargetRule + "), so the results stay fair. Use \"Add new matches\" to add customers who match it now.",
                "Save changes", withRule: false);
            form.SetValue(0, c.Name);
            form.SetChoice(1, Array.IndexOf(Choices.CampaignKinds, c.Kind));
            form.SetChoice(2, Array.IndexOf(Choices.CampaignReasons, c.Reason));
            form.SetChoice(3, Array.FindIndex(Rewards, r => r.Type == c.RewardType && r.Value == c.RewardValue));
            form.SetValue(4, c.StartsOn.ToString("MM/dd/yyyy"));
            form.SetValue(5, c.EndsOn.ToString("MM/dd/yyyy"));
            form.SetValue(6, c.Goal);
            form.SetValue(7, c.GoalCount.ToString());
            if (form.ShowModal(this) != DialogResult.OK) return;
            StoreDb.UpdateCampaign(id, FromForm(form, withRule: false));
            _list.Refresh();
        }

        private void AddMatches(int id)
        {
            int added = StoreDb.AddNewMatches(id);
            Notice.Show(this, added == 0 ? "No one new" : "Customers added",
                added == 0 ? "Everyone who matches the rule today is already in this campaign." : added + " more customers match the rule now. They are in Follow-ups.",
                added == 0 ? NoticeKind.Info : NoticeKind.Success);
            _list.Refresh();
        }

        private void StopCampaign(int id, string name)
        {
            if (!Notice.Confirm(this, "Stop " + name + "?",
                    "The reward can't be used at checkout anymore. The campaign stays in the list and the Campaign report; you can restart it from \"Show stopped\".",
                    "Stop campaign")) return;
            StoreDb.SetCampaignActive(id, false);
            _list.Refresh();
        }
    }
}
