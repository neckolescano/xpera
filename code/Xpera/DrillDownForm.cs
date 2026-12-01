using Xpera.Controls;

namespace Xpera
{
    // Opens when a dashboard graph is clicked: the records behind that one bar, point, or slice
    // (the sales of that month, the customers at risk, one customer's purchases, the 2-star ratings, ...).
    // It can offer one next step, like "Start a campaign for them"; choosing it returns OK.
    public class DrillDownForm : ModalForm
    {
        private const int MaxRows = 9;      // more than this scrolls inside the table

        public DrillDownForm(ReportTable report, string actionText = null)
            : base(report.Title, report.Period == "" ? report.About : report.Period + "  ·  " + report.About, 940)
        {
            DataGridView grid = new DataGridView { ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false };
            Ui.StyleGrid(grid);
            for (int i = 0; i < report.Columns.Length; i++)
            {
                DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
                {
                    HeaderText = report.Columns[i], Name = "c" + i, SortMode = DataGridViewColumnSortMode.NotSortable,
                    FillWeight = Math.Max(1, report.Widths.Length > i ? report.Widths[i] * 100 : 100), MinimumWidth = 60
                };
                DataGridViewContentAlignment align = report.RightAligned.Length > i && report.RightAligned[i]
                    ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
                column.DefaultCellStyle.Alignment = align;
                column.HeaderCell.Style.Alignment = align;
                grid.Columns.Add(column);
            }
            foreach (string[] row in report.Rows) grid.Rows.Add(row.Cast<object>().ToArray());
            Ui.ShowAsTags(grid, report.Columns.Select((c, i) => (c, i)).Where(x => x.c is "Status" or "Buyer" or "Paid by").Select(x => "c" + x.i).ToArray());

            int rows = Math.Max(1, Math.Min(MaxRows, report.Rows.Count));
            int height = grid.ColumnHeadersHeight + rows * grid.RowTemplate.Height + 2;
            grid.SetBounds(Side, ContentTop, ContentWidth, height);
            grid.ScrollBars = report.Rows.Count > MaxRows ? ScrollBars.Vertical : ScrollBars.None;
            Controls.Add(grid);
            // Nothing is picked when it opens (Windows selects the first row by itself).
            Shown += (sender, e) => { grid.ClearSelection(); grid.CurrentCell = null; };

            int y = grid.Bottom + 8;
            if (report.Rows.Count == 0)
            {
                Label empty = new Label { Text = "Nothing here yet.", ForeColor = Ui.Colors.TextSecondary, Font = Typography.Support, Tag = "keep", AutoSize = true };
                empty.Location = new Point(Side, y);
                Controls.Add(empty);
                y = empty.Bottom + 4;
            }

            // The totals in one line under the table, like the reports.
            if (report.Summary.Count > 0)
            {
                Label totals = new Label
                {
                    Text = string.Join("      ", report.Summary.Select(s => s.Label + ":  " + s.Value)),
                    ForeColor = Ui.Colors.TextPrimary, Font = Typography.BodyStrong, Tag = "keep", AutoSize = false
                };
                totals.SetBounds(Side, y + 4, ContentWidth, TextRenderer.MeasureText(totals.Text, totals.Font, new Size(ContentWidth, 0), TextFormatFlags.WordBreak).Height + 4);
                Controls.Add(totals);
                y = totals.Bottom;
            }

            RoundButton close = MakeButton("Close", actionText == null);
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            if (actionText == null)
            {
                AcceptButton = close;
                PlaceButtons(y + 12, close);
            }
            else
            {
                RoundButton action = MakeButton(actionText, true);
                action.DialogResult = DialogResult.OK;
                PlaceButtons(y + 12, close, action);
            }
        }
    }
}
