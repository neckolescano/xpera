namespace Xpera.Screens
{
    partial class DashboardScreen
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
            stats = new Xpera.Controls.StatStrip();
            todayLabel = new Label();
            todayStats = new Xpera.Controls.StatStrip();
            graphsLabel = new Label();
            graphsPanel = new TableLayoutPanel();
            salesCard = new Xpera.Controls.ChartCard();
            newReturningCard = new Xpera.Controls.ChartCard();
            topCustomersCard = new Xpera.Controls.ChartCard();
            concernsCard = new Xpera.Controls.ChartCard();
            satisfactionCard = new Xpera.Controls.ChartCard();
            retentionCard = new Xpera.Controls.ChartCard();
            graphsPanel.SuspendLayout();
            SuspendLayout();
            //
            // stats (strategic KPIs)
            //
            stats.Dock = DockStyle.Top;
            stats.Location = new Point(0, 0);
            stats.Name = "stats";
            stats.Size = new Size(984, 110);
            stats.TabIndex = 0;
            //
            // todayLabel
            //
            todayLabel.Dock = DockStyle.Top;
            todayLabel.Font = new Font("Segoe UI Semibold", 11F);
            todayLabel.Location = new Point(0, 110);
            todayLabel.Name = "todayLabel";
            todayLabel.Padding = new Padding(2, 0, 0, 6);
            todayLabel.Size = new Size(984, 32);
            todayLabel.TabIndex = 1;
            todayLabel.Text = "Today at the counter";
            todayLabel.TextAlign = ContentAlignment.BottomLeft;
            //
            // todayStats (operational)
            //
            todayStats.Dock = DockStyle.Top;
            todayStats.Location = new Point(0, 142);
            todayStats.Name = "todayStats";
            todayStats.Size = new Size(984, 110);
            todayStats.TabIndex = 2;
            //
            // graphsLabel
            //
            graphsLabel.Dock = DockStyle.Top;
            graphsLabel.Font = new Font("Segoe UI Semibold", 11F);
            graphsLabel.Location = new Point(0, 252);
            graphsLabel.Name = "graphsLabel";
            graphsLabel.Padding = new Padding(2, 0, 0, 6);
            graphsLabel.Size = new Size(984, 32);
            graphsLabel.TabIndex = 3;
            graphsLabel.Text = "The last 12 months  ·  click a bar, point, or slice for details";
            graphsLabel.TextAlign = ContentAlignment.BottomLeft;
            //
            // graphsPanel: the six graphs, two per row
            //
            graphsPanel.ColumnCount = 2;
            graphsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            graphsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            graphsPanel.Controls.Add(salesCard, 0, 0);
            graphsPanel.Controls.Add(newReturningCard, 1, 0);
            graphsPanel.Controls.Add(retentionCard, 0, 1);
            graphsPanel.Controls.Add(topCustomersCard, 1, 1);
            graphsPanel.Controls.Add(satisfactionCard, 0, 2);
            graphsPanel.Controls.Add(concernsCard, 1, 2);
            graphsPanel.Dock = DockStyle.Top;
            graphsPanel.Location = new Point(0, 284);
            graphsPanel.Name = "graphsPanel";
            graphsPanel.RowCount = 3;
            graphsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            graphsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            graphsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34F));
            graphsPanel.Size = new Size(984, 960);
            graphsPanel.TabIndex = 4;
            //
            // salesCard (graph 1)
            //
            salesCard.Dock = DockStyle.Fill;
            salesCard.Margin = new Padding(0, 0, 7, 14);
            salesCard.Name = "salesCard";
            salesCard.Title = "Monthly sales";
            //
            // newReturningCard (graph 2)
            //
            newReturningCard.Dock = DockStyle.Fill;
            newReturningCard.Margin = new Padding(7, 0, 0, 14);
            newReturningCard.Name = "newReturningCard";
            newReturningCard.Title = "New vs returning customers";
            //
            // retentionCard (graph 6)
            //
            retentionCard.Dock = DockStyle.Fill;
            retentionCard.Margin = new Padding(0, 0, 7, 14);
            retentionCard.Name = "retentionCard";
            retentionCard.Title = "Retention status";
            //
            // topCustomersCard (graph 3)
            //
            topCustomersCard.Dock = DockStyle.Fill;
            topCustomersCard.Margin = new Padding(7, 0, 0, 14);
            topCustomersCard.Name = "topCustomersCard";
            topCustomersCard.Title = "Top customers";
            //
            // satisfactionCard (graph 5)
            //
            satisfactionCard.Dock = DockStyle.Fill;
            satisfactionCard.Margin = new Padding(0, 0, 7, 14);
            satisfactionCard.Name = "satisfactionCard";
            satisfactionCard.Title = "Satisfaction";
            //
            // concernsCard (graph 4)
            //
            concernsCard.Dock = DockStyle.Fill;
            concernsCard.Margin = new Padding(7, 0, 0, 14);
            concernsCard.Name = "concernsCard";
            concernsCard.Title = "Concerns by type";
            //
            // DashboardScreen
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(graphsPanel);
            Controls.Add(graphsLabel);
            Controls.Add(todayStats);
            Controls.Add(todayLabel);
            Controls.Add(stats);
            Name = "DashboardScreen";
            Size = new Size(984, 1244);
            graphsPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Xpera.Controls.StatStrip stats;
        private Label todayLabel;
        private Xpera.Controls.StatStrip todayStats;
        private Label graphsLabel;
        private TableLayoutPanel graphsPanel;
        private Xpera.Controls.ChartCard salesCard;
        private Xpera.Controls.ChartCard newReturningCard;
        private Xpera.Controls.ChartCard topCustomersCard;
        private Xpera.Controls.ChartCard concernsCard;
        private Xpera.Controls.ChartCard satisfactionCard;
        private Xpera.Controls.ChartCard retentionCard;
    }
}
