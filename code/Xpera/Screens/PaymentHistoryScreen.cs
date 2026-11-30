using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-05: every payment received, newest first, with how it was paid (Cash, GCash, Maya, Bank transfer, Card)
    // and its reference. A payment is never edited or deleted: a manager voids it, and it stays marked Voided.
    public partial class PaymentHistoryScreen : UserControl, IHeaderActions
    {
        private readonly PagedList _list;

        public PaymentHistoryScreen()
        {
            InitializeComponent();
            Ui.StyleGrid(grid);
            Ui.ShowAsTags(grid, "statusColumn");
            _list = new PagedList(grid, pager, countLabel, "payments", RowsWithStats);
            Ui.AddRowActions(grid, id => new (string, Action)[] { ("Void payment…", () => VoidPayment(id)) });
            Load += (sender, e) => _list.Refresh();
            VisibleChanged += (sender, e) => { if (Visible) _list.Refresh(); };
        }

        public Control[] HeaderActions()
        {
            return new Control[0];
        }

        private List<(int Index, object[] Cells)> RowsWithStats()
        {
            List<(int Index, object[] Cells)> rows = StoreDb.PaymentHistory();
            ShowStats(rows);
            return rows;
        }

        // Tiles: today's money, this month's money, the most used method, and voids (worth a look if there are many).
        private void ShowStats(List<(int Index, object[] Cells)> rows)
        {
            var received = rows.Where(r => Convert.ToString(r.Cells[5]) == "Received").ToList();
            decimal Amount((int Index, object[] Cells) r) => Ui.ParsePeso(Convert.ToString(r.Cells[2]));
            string today = DateTime.Today.ToString("MMM d");
            decimal todayTotal = received.Where(r => Convert.ToString(r.Cells[0]) == today).Sum(Amount);
            string method = received.GroupBy(r => Convert.ToString(r.Cells[3]).Split(" · ")[0])
                .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "—";
            int voided = rows.Count - received.Count;
            stats.SetTiles(
                StatStrip.Make("Received today", Ui.Peso(todayTotal), received.Count(r => Convert.ToString(r.Cells[0]) == today) + " payments"),
                StatStrip.Make("All payments", Ui.Peso(received.Sum(Amount)), received.Count + " received"),
                StatStrip.Make("Most used", method, "payment method"),
                StatStrip.Make("Voided", voided.ToString(), voided == 0 ? "no voids" : "approved by a manager", voided > 0));
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            _list.Search(searchBox.Text);
        }

        private void VoidPayment(int paymentId)
        {
            var approval = ManagerApproval.Ask(this, "Void payment", "The customer will owe this amount again. The payment stays in the list as Voided. A manager has to approve.");
            if (approval == null) return;
            string problem = StoreDb.VoidPayment(paymentId, approval.Value.Reason, approval.Value.Username, approval.Value.Password);
            if (problem != null) Notice.Show(this, "Not voided", problem, NoticeKind.Warning);
            else Notice.Show(this, "Payment voided", "The payment is marked Voided and the balance is back on the customer.", NoticeKind.Success);
            _list.Refresh();
        }
    }
}
