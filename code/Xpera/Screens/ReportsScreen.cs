using Xpera.Controls;

namespace Xpera.Screens
{
    // UC-10 Generate Operational Report (Admin, Tenant B and C).
    // Pick a report and the dates, check it on screen (search works too), then Print… (with a preview)
    // or Save as PDF. The screen and the paper show the same ReportTable, so what you see is what prints.
    public partial class ReportsScreen : UserControl, IHeaderActions, IThemeAware
    {
        private readonly PagedList _list;
        private ReportTable _report = new ReportTable();
        private bool _loading;
        private readonly List<RoundButton> _ranges = new List<RoundButton>();
        private int _range = 2;          // This month

        // Reports about "right now" (no dates): who owes today, and each customer's status today.
        private static readonly string[] NoDates = { "Balances report", "Retention report" };

        private static readonly Dictionary<string, string> About = new Dictionary<string, string>
        {
            ["Sales report"] = "Every receipt, by cashier and payment method",
            ["Payments report"] = "Money received, by method (end of day)",
            ["Balances report"] = "Who owes, overdue first",
            ["Customer concerns report"] = "Inquiries, complaints, warranty claims",
            ["Feedback report"] = "Ratings and comments",
            ["Retention report"] = "Every customer by last visit",
            ["Campaign report"] = "How each campaign did"
        };

        public ReportsScreen()
        {
            InitializeComponent();
            Ui.StyleGrid(grid);
            Ui.StylePrimary(pdfButton);
            Ui.StyleSecondary(printButton);
            _loading = true;          // adding the first choice selects it; don't load a report before the list exists
            foreach (string report in Choices.Reports) reportBox.AddChoice(report, About[report]);
            _loading = false;
            reportBox.Searchable = false;
            _list = new PagedList(grid, pager, countLabel, "rows", () => _report.Rows.Select((row, i) => (i, row.Cast<object>().ToArray())).ToList());

            // Quick ranges, so the usual reports are one click: today's sales, this month's payments, ...
            (string Text, Func<(DateTime, DateTime)> Range)[] ranges =
            {
                ("Today", () => (DateTime.Today, DateTime.Today)),
                ("This week", () => (DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7)), DateTime.Today)),
                ("This month", () => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today)),
                ("Last month", () => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1), new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddDays(-1))),
                ("Last 12 months", () => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11), DateTime.Today))
            };
            for (int i = 0; i < ranges.Length; i++)
            {
                int index = i;
                var range = ranges[i];
                RoundButton button = new RoundButton { Text = range.Text, Margin = new Padding(0, 0, 8, 0) };
                button.Size = new Size(TextRenderer.MeasureText(range.Text, Typography.Button).Width + 34, 34);
                button.Click += (sender, e) =>
                {
                    _range = index;
                    (DateTime start, DateTime end) = range.Range();
                    _loading = true;
                    fromDate.Value = start;
                    toDate.Value = end;
                    _loading = false;
                    ThemeChanged();
                    Reload();
                };
                _ranges.Add(button);
                rangePanel.Controls.Add(button);
            }

            _loading = true;
            reportBox.SelectedIndex = 0;
            fromDate.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            toDate.Value = DateTime.Today;
            _loading = false;
            Load += (sender, e) => { ThemeChanged(); Reload(); };
            VisibleChanged += (sender, e) => { if (Visible && Session.Store != null) Reload(); };
        }

        public Control[] HeaderActions()
        {
            return new Control[] { printButton, pdfButton };
        }

        public void ThemeChanged()
        {
            for (int i = 0; i < _ranges.Count; i++) Ui.StyleChoice(_ranges[i], i == _range);
            reportLabel.ForeColor = fromLabel.ForeColor = toLabel.ForeColor = Ui.Colors.TextPrimary;
            summaryLabel.ForeColor = Ui.Colors.TextPrimary;
        }

        private string Kind => Choices.Reports[Math.Max(0, reportBox.SelectedIndex)];

        private void reportBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_loading) Reload();
        }

        private void dates_ValueChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            _range = -1;           // typed dates: no quick range is chosen
            ThemeChanged();
            Reload();
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            _list.Search(searchBox.Text);
        }

        // From the dashboard (a click on a month): open this report for these dates.
        public void ShowReport(string kind, DateTime start, DateTime end)
        {
            _loading = true;
            reportBox.SelectedIndex = Math.Max(0, Array.IndexOf(Choices.Reports, kind));
            fromDate.Value = start;
            toDate.Value = end;
            _range = -1;
            _loading = false;
            searchBox.Text = "";
            ThemeChanged();
            Reload();
        }

        public void Reload()
        {
            if (Session.Store == null) return;
            bool dated = !NoDates.Contains(Kind);
            fromDate.Enabled = toDate.Enabled = rangePanel.Enabled = dated;
            DateTime start = fromDate.Value.Date, end = toDate.Value.Date;
            if (end < start) (start, end) = (end, start);
            _report = StoreDb.Report(Kind, start, end);

            // Show as many columns as the report has, with its names; numbers line up on the right.
            for (int i = 0; i < grid.Columns.Count; i++)
            {
                DataGridViewColumn column = grid.Columns[i];
                bool used = i < _report.Columns.Length;
                column.Visible = used;
                if (!used) continue;
                column.HeaderText = _report.Columns[i];
                column.FillWeight = Math.Max(1, _report.Widths[i] * 100);
                DataGridViewContentAlignment align = _report.RightAligned[i] ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
                column.DefaultCellStyle.Alignment = align;
                column.HeaderCell.Style.Alignment = align;
            }
            cardTitleLabel.Text = _report.Title + "  ·  " + _report.Period;
            subLabel.Text = _report.About;
            summaryLabel.Text = string.Join("      ", _report.Summary.Select(s => s.Label + ":  " + s.Value));
            summaryLabel.Height = summaryLabel.GetPreferredSize(new Size(summaryLabel.Width, 0)).Height + 14;
            _list.Search(searchBox.Text);
        }

        // ---------- print / PDF ----------

        private void printButton_Click(object sender, EventArgs e)
        {
            if (ReportPrinter.Print(this, _report))
                StoreDb.LogEvent("Printed " + _report.Title.ToLower() + " (" + _report.Period + ")");
        }

        private void pdfButton_Click(object sender, EventArgs e)
        {
            using SaveFileDialog save = new SaveFileDialog
            {
                Filter = "PDF file (*.pdf)|*.pdf",
                FileName = Session.Store.Name + " - " + _report.Title + " - " + DateTime.Today.ToString("yyyy-MM-dd") + ".pdf",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            if (save.ShowDialog(this) != DialogResult.OK) return;
            string problem = ReportPrinter.SavePdf(_report, save.FileName);
            if (problem != null) { Notice.Show(this, "PDF not saved", problem, NoticeKind.Warning); return; }
            StoreDb.LogEvent("Saved " + _report.Title.ToLower() + " as PDF (" + _report.Period + ")");
            // Open it right away, so the owner sees exactly what was saved.
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(save.FileName) { UseShellExecute = true }); }
            catch (Exception) { Notice.Show(this, "PDF saved", Path.GetFileName(save.FileName) + " is in " + Path.GetDirectoryName(save.FileName) + ".", NoticeKind.Success); }
        }
    }
}
