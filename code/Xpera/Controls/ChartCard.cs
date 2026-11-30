using System.ComponentModel;

namespace Xpera.Controls
{
    // One dashboard graph in its own card: a title, a one-line reading of the graph ("Sales are up 12%"),
    // the graph itself, and an optional link on the right of the title, like "Start a campaign →",
    // which turns what the graph shows into an action (UC-11's "reason from a dashboard graph").
    public class ChartCard : Card
    {
        private readonly Label _title = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 24 };
        private readonly Label _note = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22, Tag = "muted", AutoEllipsis = true };
        private readonly Panel _gap = new Panel { Dock = DockStyle.Top, Height = 10 };
        private readonly LinkLabel _link = new LinkLabel { AutoSize = true, Visible = false, Tag = "keep" };

        public Chart Chart { get; } = new Chart { Dock = DockStyle.Fill };

        public event EventHandler LinkClicked;

        public ChartCard()
        {
            Padding = new Padding(18, 14, 18, 14);
            Controls.Add(Chart);
            Controls.Add(_gap);
            Controls.Add(_note);
            Controls.Add(_title);
            Controls.Add(_link);
            _link.LinkBehavior = LinkBehavior.HoverUnderline;
            _link.LinkClicked += (sender, e) => LinkClicked?.Invoke(this, EventArgs.Empty);
            Resize += (sender, e) => PlaceLink();
            Title = "Graph";
        }

        [DefaultValue("Graph")]
        public string Title
        {
            get { return _title.Text; }
            set { _title.Text = value; }
        }

        [DefaultValue("")]
        public string Note
        {
            get { return _note.Text; }
            set { _note.Text = value; }
        }

        [DefaultValue("")]
        public string LinkText
        {
            get { return _link.Text; }
            set { _link.Text = value; _link.Visible = value != ""; PlaceLink(); }
        }

        // The fonts and colors are set here (not by ApplyTheme's defaults) so every graph card looks the same.
        public void Restyle()
        {
            ApplyColors();
            _title.Font = Typography.CardTitle;
            _note.Font = Typography.Support;
            _link.Font = Typography.Label;
            _title.ForeColor = Ui.Colors.TextPrimary;
            _note.ForeColor = Ui.Colors.TextSecondary;
            _link.LinkColor = Ui.IsDarkMode ? Xpera.Theme.Tints.SignalRed.SoftRose : Xpera.Theme.Shades.SignalRed.Crimson;
            _link.ActiveLinkColor = _link.LinkColor;
            _link.BackColor = BackColor;
            float d = DeviceDpi / 96f;
            _title.Height = (int)(24 * d);
            _note.Height = (int)(22 * d);
            _gap.Height = (int)(10 * d);
            PlaceLink();
            Chart.Invalidate();
        }

        private void PlaceLink()
        {
            _link.Location = new Point(Width - Padding.Right - _link.Width, Padding.Top + 2);
            _link.BringToFront();
        }
    }
}
