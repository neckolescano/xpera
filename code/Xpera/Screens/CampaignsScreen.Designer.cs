namespace Xpera.Screens
{
    partial class CampaignsScreen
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
            stats = new Xpera.Controls.StatStrip();
            nameColumn = new DataGridViewTextBoxColumn();
            rewardColumn = new DataGridViewTextBoxColumn();
            forColumn = new DataGridViewTextBoxColumn();
            datesColumn = new DataGridViewTextBoxColumn();
            toldColumn = new DataGridViewTextBoxColumn();
            backColumn = new DataGridViewTextBoxColumn();
            salesColumn = new DataGridViewTextBoxColumn();
            statusColumn = new DataGridViewTextBoxColumn();
            actionsColumn = new DataGridViewTextBoxColumn();
            grid = new DataGridView();
            pager = new Xpera.Controls.Pager();
            toolbarPanel = new Panel();
            countLabel = new Label();
            searchBox = new Xpera.Controls.SearchBox();
            subLabel = new Label();
            cardTitleLabel = new Label();
            addButton = new Xpera.Controls.RoundButton();
            card.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            toolbarPanel.SuspendLayout();
            SuspendLayout();
            //
            // card
            //
            card.Controls.Add(grid);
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
            cardTitleLabel.Text = "Retention campaigns";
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
            subLabel.Text = "Each campaign is for the customers its rule picked. Results come from their sales: who came back while it ran.";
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
            searchBox.PlaceholderText = "Search campaigns";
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
            countLabel.Text = "0 campaigns";
            //
            // addButton (moved to the header by IHeaderActions)
            //
            addButton.Name = "addButton";
            addButton.Size = new Size(190, 40);
            addButton.TabIndex = 5;
            addButton.Tag = "primary";
            addButton.Text = "+ New campaign";
            addButton.Click += addButton_Click;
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
            grid.Columns.AddRange(new DataGridViewColumn[] { nameColumn, rewardColumn, forColumn, datesColumn, toldColumn, backColumn, salesColumn, statusColumn, actionsColumn });
            grid.Dock = DockStyle.Fill;
            grid.Location = new Point(18, 120);
            grid.Name = "grid";
            grid.Size = new Size(948, 448);
            grid.TabIndex = 3;
            //
            // nameColumn
            //
            nameColumn.HeaderText = "Campaign";
            nameColumn.FillWeight = 150F;
            nameColumn.Name = "nameColumn";
            nameColumn.ReadOnly = true;
            nameColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // rewardColumn
            //
            rewardColumn.HeaderText = "Reward";
            rewardColumn.FillWeight = 80F;
            rewardColumn.Name = "rewardColumn";
            rewardColumn.ReadOnly = true;
            rewardColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // forColumn
            //
            forColumn.HeaderText = "For";
            forColumn.FillWeight = 120F;
            forColumn.Name = "forColumn";
            forColumn.ReadOnly = true;
            forColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // datesColumn
            //
            datesColumn.HeaderText = "Dates";
            datesColumn.Name = "datesColumn";
            datesColumn.ReadOnly = true;
            datesColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // toldColumn
            //
            toldColumn.HeaderText = "Told";
            toldColumn.FillWeight = 70F;
            toldColumn.Name = "toldColumn";
            toldColumn.ReadOnly = true;
            toldColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // backColumn
            //
            backColumn.HeaderText = "Came back";
            backColumn.FillWeight = 90F;
            backColumn.Name = "backColumn";
            backColumn.ReadOnly = true;
            backColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // salesColumn
            //
            salesColumn.HeaderText = "Sales";
            salesColumn.FillWeight = 90F;
            salesColumn.Name = "salesColumn";
            salesColumn.ReadOnly = true;
            salesColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // statusColumn
            //
            statusColumn.HeaderText = "Status";
            statusColumn.FillWeight = 80F;
            statusColumn.Name = "statusColumn";
            statusColumn.ReadOnly = true;
            statusColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // actionsColumn
            //
            actionsColumn.HeaderText = "";
            actionsColumn.Name = "actionsColumn";
            actionsColumn.ReadOnly = true;
            actionsColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // stats
            //
            stats.Dock = DockStyle.Top;
            stats.Location = new Point(0, 0);
            stats.Name = "stats";
            stats.Size = new Size(984, 110);
            stats.TabIndex = 1;
            //
            // CampaignsScreen
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(card);
            Controls.Add(addButton);
            Controls.Add(stats);
            Name = "CampaignsScreen";
            Size = new Size(984, 628);
            card.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            toolbarPanel.ResumeLayout(false);
            toolbarPanel.PerformLayout();
            ResumeLayout(false);
        }

        private Xpera.Controls.StatStrip stats;
        private DataGridViewTextBoxColumn nameColumn;
        private DataGridViewTextBoxColumn rewardColumn;
        private DataGridViewTextBoxColumn forColumn;
        private DataGridViewTextBoxColumn datesColumn;
        private DataGridViewTextBoxColumn toldColumn;
        private DataGridViewTextBoxColumn backColumn;
        private DataGridViewTextBoxColumn salesColumn;
        private DataGridViewTextBoxColumn statusColumn;
        private DataGridViewTextBoxColumn actionsColumn;
        private Xpera.Controls.Card card;
        private DataGridView grid;
        private Xpera.Controls.Pager pager;
        private Panel toolbarPanel;
        private Label countLabel;
        private Xpera.Controls.SearchBox searchBox;
        private Label subLabel;
        private Label cardTitleLabel;
        private Xpera.Controls.RoundButton addButton;
    }
}
