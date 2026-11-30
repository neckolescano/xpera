using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-11, the Staff's side: every customer a running campaign is for. Staff tells them by Call, Text,
    // or In person (no automatic SMS or email), then records the method and what the customer said.
    // The red dot on the menu counts customers nobody has told yet.
    public partial class FollowUpsScreen : UserControl, IHeaderActions
    {
        private readonly PagedList _list;
        private bool _all;              // true = also campaigns that already ended

        public FollowUpsScreen()
        {
            InitializeComponent();
            Ui.StyleGrid(grid);
            Ui.ShowAsTags(grid, "resultColumn");
            _list = new PagedList(grid, pager, countLabel, "customers", RowsWithStats);
            Ui.AddRowActions(grid, id => new (string, Action)[] { ("Record how it went…", () => RecordContact(id)) });
            Ui.AddDeactivatedToggle(toolbarPanel, on => { _all = on; _list.Refresh(); }, "Show ended too");
            Load += (sender, e) => _list.Refresh();
            VisibleChanged += (sender, e) => { if (Visible) _list.Refresh(); };
        }

        public Control[] HeaderActions()
        {
            return new Control[0];
        }

        // From Campaigns › See its customers: the list shows only that campaign.
        public void ShowCampaign(string name)
        {
            searchBox.Text = name;
        }

        private List<(int Index, object[] Cells)> RowsWithStats()
        {
            List<(int Index, object[] Cells)> rows = StoreDb.FollowUps(_all);
            string Result((int Index, object[] Cells) r) => Convert.ToString(r.Cells[5]);
            int notTold = rows.Count(r => Result(r) == "Not told yet");
            int coming = rows.Count(r => Result(r) is "Will visit" or "Interested");
            int used = rows.Count(r => Result(r) == "Used reward");
            stats.SetTiles(
                StatStrip.Make("To tell", notTold.ToString(), notTold == 0 ? "everyone has been told" : "call, text, or tell them in person", notTold > 0),
                StatStrip.Make("Told", (rows.Count - notTold).ToString(), "of " + rows.Count + " customers"),
                StatStrip.Make("Coming back", coming.ToString(), "said they'll visit or are interested"),
                StatStrip.Make("Used the reward", used.ToString(), "at the counter"));
            return rows;
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            _list.Search(searchBox.Text);
        }

        private void RecordContact(int targetId)
        {
            CampaignTarget target = StoreDb.GetTarget(targetId);
            if (target.RedeemedSaleId != null)
            {
                Notice.Show(this, "Already used", "This customer already used the reward at checkout. Nothing more to do.", NoticeKind.Info);
                return;
            }
            EntryForm form = new EntryForm("Record how it went", "How you told the customer about the campaign, and what they said.", "Save");
            form.AddChoiceField("How", Choices.ContactMethods);
            form.AddChoiceField("What they said", Choices.ContactResults);
            form.SideBySide();
            form.AddOptionalTextField("Note", "Like: will drop by on Saturday (optional)", 150);
            if (target.ContactMethod != null)
            {
                form.SetChoice(0, Array.IndexOf(Choices.ContactMethods, target.ContactMethod));
                form.SetChoice(1, Array.IndexOf(Choices.ContactResults, target.ContactResult));
                form.SetValue(2, target.Note);
            }
            if (form.ShowModal(this) != DialogResult.OK) return;
            StoreDb.RecordContact(targetId, Choices.ContactMethods[form.ChoiceIndex(0)], Choices.ContactResults[form.ChoiceIndex(1)], form.Values[2]);
            _list.Refresh();
            (FindForm() as MainForm)?.RefreshBadges();
        }
    }
}
