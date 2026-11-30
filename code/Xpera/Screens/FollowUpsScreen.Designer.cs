namespace Xpera.Screens
{
    partial class FollowUpsScreen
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
            customerColumn = new DataGridViewTextBoxColumn();
            mobileColumn = new DataGridViewTextBoxColumn();
            campaignColumn = new DataGridViewTextBoxColumn();
            rewardColumn = new DataGridViewTextBoxColumn();
            toldColumn = new DataGridViewTextBoxColumn();
            resultColumn = new DataGridViewTextBoxColumn();
            endsColumn = new DataGridViewTextBoxColumn();
            actionsColumn = new DataGridViewTextBoxColumn();
            grid = new DataGridView();
            pager = new Xpera.Controls.Pager();
            toolbarPanel = new Panel();
            countLabel = new Label();
            searchBox = new Xpera.Controls.SearchBox();
            subLabel = new Label();
            cardTitleLabel = new Label();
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
            cardTitleLabel.Text = "Customers to tell";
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
            subLabel.Text = "Call, text, or tell them in person, then record how it went. Nothing is sent automatically.";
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
            searchBox.PlaceholderText = "Search by customer or campaign";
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
            countLabel.Text = "0 customers";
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
            grid.Columns.AddRange(new DataGridViewColumn[] { customerColumn, mobileColumn, campaignColumn, rewardColumn, toldColumn, resultColumn, endsColumn, actionsColumn });
            grid.Dock = DockStyle.Fill;
            grid.Location = new Point(18, 120);
            grid.Name = "grid";
            grid.Size = new Size(948, 448);
            grid.TabIndex = 3;
            //
            // customerColumn
            //
            customerColumn.HeaderText = "Customer";
            customerColumn.FillWeight = 130F;
            customerColumn.Name = "customerColumn";
            customerColumn.ReadOnly = true;
            customerColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // mobileColumn
            //
            mobileColumn.HeaderText = "Mobile";
            mobileColumn.Name = "mobileColumn";
            mobileColumn.ReadOnly = true;
            mobileColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // campaignColumn
            //
            campaignColumn.HeaderText = "Campaign";
            campaignColumn.FillWeight = 130F;
            campaignColumn.Name = "campaignColumn";
            campaignColumn.ReadOnly = true;
            campaignColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // rewardColumn
            //
            rewardColumn.HeaderText = "Reward";
            rewardColumn.FillWeight = 80F;
            rewardColumn.Name = "rewardColumn";
            rewardColumn.ReadOnly = true;
            rewardColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // toldColumn
            //
            toldColumn.HeaderText = "Told by";
            toldColumn.Name = "toldColumn";
            toldColumn.ReadOnly = true;
            toldColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // resultColumn
            //
            resultColumn.HeaderText = "Result";
            resultColumn.Name = "resultColumn";
            resultColumn.ReadOnly = true;
            resultColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // endsColumn
            //
            endsColumn.HeaderText = "Ends";
            endsColumn.FillWeight = 60F;
            endsColumn.Name = "endsColumn";
            endsColumn.ReadOnly = true;
            endsColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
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
            // FollowUpsScreen
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(card);
            Controls.Add(stats);
            Name = "FollowUpsScreen";
            Size = new Size(984, 628);
            card.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            toolbarPanel.ResumeLayout(false);
            toolbarPanel.PerformLayout();
            ResumeLayout(false);
        }

        private Xpera.Controls.StatStrip stats;
        private DataGridViewTextBoxColumn customerColumn;
        private DataGridViewTextBoxColumn mobileColumn;
        private DataGridViewTextBoxColumn campaignColumn;
        private DataGridViewTextBoxColumn rewardColumn;
        private DataGridViewTextBoxColumn toldColumn;
        private DataGridViewTextBoxColumn resultColumn;
        private DataGridViewTextBoxColumn endsColumn;
        private DataGridViewTextBoxColumn actionsColumn;
        private Xpera.Controls.Card card;
        private DataGridView grid;
        private Xpera.Controls.Pager pager;
        private Panel toolbarPanel;
        private Label countLabel;
        private Xpera.Controls.SearchBox searchBox;
        private Label subLabel;
        private Label cardTitleLabel;
    }
}
