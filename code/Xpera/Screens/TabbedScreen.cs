using Xpera.Controls;

namespace Xpera.Screens
{
    // Two screens of the same use case under one menu item, switched by tabs in the header
    // (the same look as Sales' "Checkout | Sales history"):
    //   Payments  = Balances | History            (UC-05)
    //   Campaigns = Campaigns | Follow-ups        (UC-11)
    // This keeps the sidebar short enough for a laptop even with the Lab 2 items.
    public class TabbedScreen : UserControl, IHeaderActions, IContentHeight, IThemeAware
    {
        private readonly List<(string Name, string Subtitle, UserControl Screen)> _tabs = new List<(string, string, UserControl)>();
        private readonly List<RoundButton> _buttons = new List<RoundButton>();
        private readonly Card _tabsPanel = new Card { Padding = new Padding(4), Radius = 12, Margin = new Padding(0, 0, 8, 0) };
        private int _active;

        // The header (buttons, subtitle) and the page height must be redone when the tab changes.
        public event Action TabChanged;

        public TabbedScreen()
        {
            _tabsPanel.Tag = "keep";
        }

        public string Subtitle => _tabs.Count == 0 ? "" : _tabs[_active].Subtitle;
        public string ActiveTab => _tabs.Count == 0 ? "" : _tabs[_active].Name;
        public int Count => _tabs.Count;

        public void AddTab(string name, string subtitle, UserControl screen)
        {
            screen.Dock = DockStyle.Top;
            screen.Visible = _tabs.Count == 0;
            Controls.Add(screen);
            _tabs.Add((name, subtitle, screen));

            int index = _buttons.Count;
            RoundButton button = new RoundButton { Text = name, Dock = DockStyle.Left };
            button.Click += (sender, e) => Show(index);
            _buttons.Add(button);
            _tabsPanel.Controls.Add(button);
            button.BringToFront();      // docked Left in the order they were added
            Restyle();
        }

        public T Screen<T>() where T : UserControl => _tabs.Select(t => t.Screen).OfType<T>().FirstOrDefault();

        public void Show(string name)
        {
            int index = _tabs.FindIndex(t => t.Name == name);
            if (index >= 0) Show(index);
        }

        private void Show(int index)
        {
            if (index == _active && _tabs[index].Screen.Visible) return;
            _active = index;
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].Screen.Visible = i == index;
            Restyle();
            TabChanged?.Invoke();
        }

        public Control[] HeaderActions()
        {
            List<Control> actions = new List<Control>();
            if (_tabs.Count > 1) actions.Add(_tabsPanel);
            if (_tabs.Count > 0 && _tabs[_active].Screen is IHeaderActions header) actions.AddRange(header.HeaderActions());
            return actions.ToArray();
        }

        // As tall as the open tab's content (its own parts docked at the top, or what it says it needs).
        public int ContentHeight
        {
            get
            {
                if (_tabs.Count == 0) return 0;
                UserControl screen = _tabs[_active].Screen;
                int need = screen is IContentHeight sized ? sized.ContentHeight
                    : screen.Controls.Cast<Control>().Where(c => c.Visible && c.Dock == DockStyle.Top).Sum(c => c.Height);
                if (screen.Height != need) screen.Height = need;
                return need;
            }
        }

        public void ThemeChanged()
        {
            Restyle();
            foreach (var tab in _tabs) if (tab.Screen is IThemeAware aware) aware.ThemeChanged();
        }

        // The chosen tab is filled; the rounded box around them is a card, like Sales.
        private void Restyle()
        {
            float d = DeviceDpi / 96f;
            int pad = (int)(4 * d);
            int width = pad * 2;
            for (int i = 0; i < _buttons.Count; i++)
            {
                RoundButton button = _buttons[i];
                button.Font = Typography.Button;
                button.Size = new Size(TextRenderer.MeasureText(button.Text, Typography.Button).Width + (int)(30 * d), (int)(36 * d));
                Ui.StyleChoice(button, i == _active);
                width += button.Width;
            }
            _tabsPanel.ApplyColors();
            _tabsPanel.Padding = new Padding(pad);
            _tabsPanel.Size = new Size(width, (int)(44 * d));
        }
    }
}
