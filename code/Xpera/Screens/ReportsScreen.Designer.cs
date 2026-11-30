namespace Xpera.Screens
{
    partial class ReportsScreen
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            card = new Xpera.Controls.Card();
            c0Column = new DataGridViewTextBoxColumn();
            c1Column = new DataGridViewTextBoxColumn();
            c2Column = new DataGridViewTextBoxColumn();
            c3Column = new DataGridViewTextBoxColumn();
            c4Column = new DataGridViewTextBoxColumn();
            c5Column = new DataGridViewTextBoxColumn();
            c6Column = new DataGridViewTextBoxColumn();
            c7Column = new DataGridViewTextBoxColumn();
            grid = new DataGridView();
            pager = new Xpera.Controls.Pager();
            toolbarPanel = new Panel();
            countLabel = new Label();
            searchBox = new Xpera.Controls.SearchBox();
            subLabel = new Label();
            cardTitleLabel = new Label();
            optionsPanel = new Panel();
            reportBox = new Xpera.Controls.ChoiceBox();
            reportLabel = new Label();
            fromLabel = new Label();
            fromDate = new Xpera.Controls.DateField();
            toLabel = new Label();
            toDate = new Xpera.Controls.DateField();
            rangePanel = new FlowLayoutPanel();
            summaryLabel = new Label();
            printButton = new Xpera.Controls.RoundButton();
            pdfButton = new Xpera.Controls.RoundButton();
            card.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            toolbarPanel.SuspendLayout();
            SuspendLayout();
            //
            // card
            //
            card.Controls.Add(grid);
            card.Controls.Add(summaryLabel);
            card.Controls.Add(pager);
            card.Controls.Add(toolbarPanel);
            card.Controls.Add(subLabel);
            card.Controls.Add(cardTitleLabel);
            card.Dock = DockStyle.Fill;
            card.Location = new Point(0, 0);
            card.Name = "card";
            card.Size = new Size(984, 628);
            card.TabIndex = 0;
            //
            // cardTitleLabel
            //
            cardTitleLabel.Dock = DockStyle.Top;
            cardTitleLabel.Font = new Font("Segoe UI Semibold", 11F);
            cardTitleLabel.Location = new Point(18, 16);
            cardTitleLabel.Name = "cardTitleLabel";
            cardTitleLabel.Size = new Size(948, 26);
            cardTitleLabel.TabIndex = 0;
            cardTitleLabel.Text = "Report";
            //
            // subLabel
            //
            subLabel.Dock = DockStyle.Top;
            subLabel.Font = new Font("Segoe UI", 9F);
            subLabel.Location = new Point(18, 42);
            subLabel.Name = "subLabel";
            subLabel.Size = new Size(948, 26);
            subLabel.TabIndex = 1;
            subLabel.Tag = "muted";
            subLabel.Text = "Pick a report and the dates, check it here, then print it or save it as a PDF.";
            //
            // toolbarPanel
            //
            toolbarPanel.Controls.Add(countLabel);
            toolbarPanel.Controls.Add(searchBox);
            toolbarPanel.Dock = DockStyle.Top;
            toolbarPanel.Location = new Point(18, 68);
            toolbarPanel.Name = "toolbarPanel";
            toolbarPanel.Size = new Size(948, 52);
            toolbarPanel.TabIndex = 2;
            //
            // searchBox
            //
            searchBox.Location = new Point(0, 6);
            searchBox.Name = "searchBox";
            searchBox.PlaceholderText = "Search this report";
            searchBox.Size = new Size(300, 36);
            searchBox.TabIndex = 0;
            searchBox.TextChanged += searchBox_TextChanged;
            //
            // countLabel
            //
            countLabel.AutoSize = true;
            countLabel.Font = new Font("Segoe UI", 9F);
            countLabel.Location = new Point(314, 15);
            countLabel.Name = "countLabel";
            countLabel.TabIndex = 1;
            countLabel.Tag = "muted";
            countLabel.Text = "0 rows";
            //
            // optionsPanel: which report and which dates
            //
            optionsPanel.Controls.Add(rangePanel);
            optionsPanel.Controls.Add(toDate);
            optionsPanel.Controls.Add(toLabel);
            optionsPanel.Controls.Add(fromDate);
            optionsPanel.Controls.Add(fromLabel);
            optionsPanel.Controls.Add(reportBox);
            optionsPanel.Controls.Add(reportLabel);
            optionsPanel.Dock = DockStyle.Top;
            optionsPanel.Location = new Point(0, 0);
            optionsPanel.Name = "optionsPanel";
            optionsPanel.Size = new Size(984, 124);
            optionsPanel.TabIndex = 1;
            //
            // reportLabel
            //
            reportLabel.AutoSize = true;
            reportLabel.Font = new Font("Segoe UI Semibold", 9F);
            reportLabel.Location = new Point(0, 0);
            reportLabel.Name = "reportLabel";
            reportLabel.Text = "Report";
            //
            // reportBox
            //
            reportBox.Location = new Point(0, 24);
            reportBox.Name = "reportBox";
            reportBox.Size = new Size(300, 40);
            reportBox.TabIndex = 0;
            reportBox.SelectedIndexChanged += reportBox_SelectedIndexChanged;
            //
            // fromLabel
            //
            fromLabel.AutoSize = true;
            fromLabel.Font = new Font("Segoe UI Semibold", 9F);
            fromLabel.Location = new Point(320, 0);
            fromLabel.Name = "fromLabel";
            fromLabel.Text = "From";
            //
            // fromDate
            //
            fromDate.Location = new Point(320, 24);
            fromDate.Name = "fromDate";
            fromDate.Size = new Size(170, 40);
            fromDate.TabIndex = 1;
            fromDate.ValueChanged += dates_ValueChanged;
            //
            // toLabel
            //
            toLabel.AutoSize = true;
            toLabel.Font = new Font("Segoe UI Semibold", 9F);
            toLabel.Location = new Point(506, 0);
            toLabel.Name = "toLabel";
            toLabel.Text = "To";
            //
            // toDate
            //
            toDate.Location = new Point(506, 24);
            toDate.Name = "toDate";
            toDate.Size = new Size(170, 40);
            toDate.TabIndex = 2;
            toDate.ValueChanged += dates_ValueChanged;
            //
            // rangePanel: quick ranges (Today, This week, ...), filled in code
            //
            rangePanel.Location = new Point(0, 76);
            rangePanel.Name = "rangePanel";
            rangePanel.Size = new Size(900, 40);
            rangePanel.TabIndex = 3;
            rangePanel.WrapContents = false;
            //
            // summaryLabel: the totals under the table
            //
            summaryLabel.Dock = DockStyle.Bottom;
            summaryLabel.Font = new Font("Segoe UI", 9F);
            summaryLabel.Name = "summaryLabel";
            summaryLabel.Padding = new Padding(0, 10, 0, 0);
            summaryLabel.Size = new Size(948, 60);
            summaryLabel.TabIndex = 5;
            summaryLabel.Text = "Totals";
            //
            // printButton (header)
            //
            printButton.Name = "printButton";
            printButton.Size = new Size(120, 40);
            printButton.TabIndex = 6;
            printButton.Text = "Print…";
            printButton.Click += printButton_Click;
            //
            // pdfButton (header)
            //
            pdfButton.Name = "pdfButton";
            pdfButton.Size = new Size(160, 40);
            pdfButton.TabIndex = 7;
            pdfButton.Tag = "primary";
            pdfButton.Text = "Save as PDF";
            pdfButton.Click += pdfButton_Click;
            //
            // pager
            //
            pager.Dock = DockStyle.Bottom;
            pager.Location = new Point(18, 568);
            pager.Name = "pager";
            pager.Size = new Size(948, 44);
            pager.TabIndex = 4;
            //
            // grid
            //
            grid.Columns.AddRange(new DataGridViewColumn[] { c0Column, c1Column, c2Column, c3Column, c4Column, c5Column, c6Column, c7Column });
            grid.Dock = DockStyle.Fill;
            grid.Location = new Point(18, 120);
            grid.Name = "grid";
            grid.Size = new Size(948, 448);
            grid.TabIndex = 3;
            //
            // c0Column
            //
            c0Column.HeaderText = "Column 1";
            c0Column.Name = "c0Column";
            c0Column.ReadOnly = true;
            c0Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c1Column
            //
            c1Column.HeaderText = "Column 2";
            c1Column.Name = "c1Column";
            c1Column.ReadOnly = true;
            c1Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c2Column
            //
            c2Column.HeaderText = "Column 3";
            c2Column.Name = "c2Column";
            c2Column.ReadOnly = true;
            c2Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c3Column
            //
            c3Column.HeaderText = "Column 4";
            c3Column.Name = "c3Column";
            c3Column.ReadOnly = true;
            c3Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c4Column
            //
            c4Column.HeaderText = "Column 5";
            c4Column.Name = "c4Column";
            c4Column.ReadOnly = true;
            c4Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c5Column
            //
            c5Column.HeaderText = "Column 6";
            c5Column.Name = "c5Column";
            c5Column.ReadOnly = true;
            c5Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c6Column
            //
            c6Column.HeaderText = "Column 7";
            c6Column.Name = "c6Column";
            c6Column.ReadOnly = true;
            c6Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // c7Column
            //
            c7Column.HeaderText = "Column 8";
            c7Column.Name = "c7Column";
            c7Column.ReadOnly = true;
            c7Column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // ReportsScreen
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(card);
            Controls.Add(optionsPanel);
            Controls.Add(printButton);
            Controls.Add(pdfButton);
            Name = "ReportsScreen";
            Size = new Size(984, 628);
            card.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            toolbarPanel.ResumeLayout(false);
            toolbarPanel.PerformLayout();
            ResumeLayout(false);
        }

        private DataGridViewTextBoxColumn c0Column;
        private DataGridViewTextBoxColumn c1Column;
        private DataGridViewTextBoxColumn c2Column;
        private DataGridViewTextBoxColumn c3Column;
        private DataGridViewTextBoxColumn c4Column;
        private DataGridViewTextBoxColumn c5Column;
        private DataGridViewTextBoxColumn c6Column;
        private DataGridViewTextBoxColumn c7Column;
        private Xpera.Controls.Card card;
        private DataGridView grid;
        private Xpera.Controls.Pager pager;
        private Panel toolbarPanel;
        private Label countLabel;
        private Xpera.Controls.SearchBox searchBox;
        private Label subLabel;
        private Label cardTitleLabel;
        private Panel optionsPanel;
        private Label reportLabel;
        private Xpera.Controls.ChoiceBox reportBox;
        private Label fromLabel;
        private Xpera.Controls.DateField fromDate;
        private Label toLabel;
        private Xpera.Controls.DateField toDate;
        private FlowLayoutPanel rangePanel;
        private Label summaryLabel;
        private Xpera.Controls.RoundButton printButton;
        private Xpera.Controls.RoundButton pdfButton;
    }
}
