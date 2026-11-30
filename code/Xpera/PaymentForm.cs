using Xpera.Controls;
using Xpera.Theme;

namespace Xpera
{
    // How the customer paid, asked the way a real cashier asks:
    //   Cash          → "How much did they give?" and the change is shown right away
    //   GCash / Maya  → the 13-digit reference number on their phone receipt + the sender's name
    //   Bank transfer → which bank, the transfer reference number, and the sender's name
    //   Card          → card type, last 4 digits, and the approval code printed by the card terminal
    // Used at checkout (the amount is the sale total) and for paying a balance (the cashier types how much).
    // The same Rules.CheckPayment runs here and in the API, so both refuse the same mistakes.
    public class PaymentForm : ModalForm
    {
        private readonly decimal _fixedAmount;      // the sale total at checkout; 0 = the cashier types the amount
        private readonly decimal _maxAmount;        // for a balance: at most what they owe
        private readonly string _saveText;
        private string _method = "Cash";

        private readonly List<RoundButton> _methodButtons = new List<RoundButton>();
        private readonly List<Control> _fieldControls = new List<Control>();
        private InputBox _amount, _received, _reference, _payer, _last4;
        private ChoiceBox _bank;
        private Label _change;
        private readonly Label _problem = new Label();
        private RoundButton _cancel, _save;

        // The finished payment (Method + its details, Amount). Null when cancelled.
        public Payment Result { get; private set; }

        // fixedAmount > 0: checkout (amount can't change). Otherwise maxAmount = the balance they owe.
        public PaymentForm(string title, string description, decimal fixedAmount, decimal maxAmount, string saveText)
            : base(title, description, 520)
        {
            _fixedAmount = fixedAmount;
            _maxAmount = maxAmount;
            _saveText = saveText;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _cancel = MakeButton("Cancel", false);
            _cancel.DialogResult = DialogResult.Cancel;
            _save = MakeButton(_saveText, true);
            _save.Click += (sender, args) => Save();
            AcceptButton = _save;
            CancelButton = _cancel;
            BuildFields(firstTime: true);
        }

        private int Row(string text, int y)
        {
            Label caption = new Label { Text = text, Font = Ui.UiFont(9F, true), AutoSize = false };
            caption.SetBounds(Side, y, ContentWidth, 20);
            Controls.Add(caption);
            _fieldControls.Add(caption);
            return y + 23;
        }

        private InputBox Box(string hint, InputKind kind, int maxLength, string prefix, ref int y)
        {
            InputBox box = new InputBox { PlaceholderText = hint, Kind = kind, MaxLength = maxLength, Prefix = prefix };
            box.Font = Ui.UiFont(10F, false);
            box.Padding = new Padding(box.Padding.Left, 11, 12, 6);
            box.SetBounds(Side, y, ContentWidth, Sizes.Field);
            Controls.Add(box);
            _fieldControls.Add(box);
            y += Sizes.Field + 14;
            return box;
        }

        // Builds the form for the chosen method. Switching method rebuilds only the fields under the buttons.
        private void BuildFields(bool firstTime)
        {
            SuspendLayout();
            foreach (Control c in _fieldControls) { Controls.Remove(c); c.Dispose(); }
            _fieldControls.Clear();
            int y = ContentTop;

            // 1. How much
            if (_fixedAmount > 0)
            {
                Label due = new Label { Text = "Amount due   " + Ui.Peso(_fixedAmount), Font = Ui.UiFont(13F, true), AutoSize = false };
                due.SetBounds(Side, y, ContentWidth, 30);
                Controls.Add(due);
                _fieldControls.Add(due);
                y += 40;
            }
            else
            {
                string kept = _amount?.Text ?? _maxAmount.ToString("0.##");
                y = Row("Amount paid (owes " + Ui.Peso(_maxAmount) + ")", y);
                _amount = Box("Part or all of the balance", InputKind.Money, 11, "₱", ref y);
                _amount.Text = kept;
                _amount.TextChanged += (s, a) => ShowChange();
            }

            // 2. How they paid: one button per method
            y = Row("How did they pay?", y);
            if (firstTime)
            {
                foreach (string method in Choices.PaymentMethods)
                {
                    RoundButton b = new RoundButton { Text = method == "Bank transfer" ? "Bank" : method, AccessibleName = method, Height = Sizes.Button };
                    b.Font = Ui.UiFont(9.5F, true);
                    b.Click += (s, a) => { _method = ((Control)s).AccessibleName; BuildFields(false); };
                    _methodButtons.Add(b);
                    Controls.Add(b);
                }
            }
            int gap = 6, w = (ContentWidth - gap * 4) / 5;
            for (int i = 0; i < _methodButtons.Count; i++)
            {
                _methodButtons[i].SetBounds(Side + i * (w + gap), y, w, Sizes.Button);
                StyleMethod(_methodButtons[i]);
            }
            y += Sizes.Button + 18;

            // 3. The details that method needs
            _received = _reference = _payer = _last4 = null;
            _bank = null;
            _change = null;
            switch (_method)
            {
                case "Cash":
                    y = Row("Cash received", y);
                    _received = Box("How much did they hand over?", InputKind.Money, 11, "₱", ref y);
                    _received.TextChanged += (s, a) => ShowChange();
                    _change = new Label { Font = Ui.UiFont(11F, true), AutoSize = false };
                    _change.SetBounds(Side, y - 8, ContentWidth, 26);
                    Controls.Add(_change);
                    _fieldControls.Add(_change);
                    y += 22;
                    break;
                case "GCash":
                case "Maya":
                    y = Row(_method + " reference number", y);
                    _reference = Box("13 digits, on the customer's " + _method + " receipt", InputKind.Digits, 13, "", ref y);
                    y = Row("Sender's name", y);
                    _payer = Box("Name on the " + _method + " account", InputKind.Name, Rules.NameLength, "", ref y);
                    break;
                case "Bank transfer":
                    y = Row("Bank", y);
                    _bank = Choice(Choices.Banks, ref y);
                    y = Row("Transfer reference number", y);
                    _reference = Box("From the bank's confirmation", InputKind.Any, 30, "", ref y);
                    y = Row("Sender's name", y);
                    _payer = Box("Account holder", InputKind.Name, Rules.NameLength, "", ref y);
                    break;
                case "Card":
                    y = Row("Card type", y);
                    _bank = Choice(Choices.CardTypes, ref y);
                    y = Row("Last 4 digits of the card", y);
                    _last4 = Box("Like 4821", InputKind.Digits, 4, "", ref y);
                    y = Row("Approval code", y);
                    _reference = Box("6 characters on the terminal slip", InputKind.Any, 6, "", ref y);
                    _reference.CharacterCasing = CharacterCasing.Upper;
                    break;
            }

            // 4. Problem line + buttons
            _problem.Font = Ui.UiFont(9F, true);
            _problem.Tag = "keep";
            _problem.ForeColor = Ui.IsDarkMode ? Tints.SignalRed.SoftRose : Shades.SignalRed.Crimson;
            _problem.Text = "";
            _problem.SetBounds(Side, y - 4, ContentWidth, 38);
            if (!Controls.Contains(_problem)) Controls.Add(_problem);
            y += 34;
            PlaceButtons(y, _cancel, _save);
            ResumeLayout();
            Ui.ApplyTheme(this);
            foreach (RoundButton b in _methodButtons) StyleMethod(b);
            ShowChange();
            Invalidate();
            ((Control)_received ?? (Control)_reference ?? _amount)?.Focus();
            if (_received != null) _received.FocusInput(); else if (_reference != null) _reference.FocusInput();
        }

        // The picked method is Carbon (like Pay now / Credit); the others are soft gray buttons.
        private void StyleMethod(RoundButton b)
        {
            bool chosen = b.AccessibleName == _method;
            Ui.StyleChoice(b, chosen);
            if (!chosen) b.BackColor = Ui.Colors.BackgroundSecondary;
            b.Invalidate();
        }

        // The cursor starts in the first box to type in (the amount received, or the reference number).
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_amount != null) _amount.FocusInput(); else if (_received != null) _received.FocusInput(); else _reference?.FocusInput();
        }

        private ChoiceBox Choice(string[] options, ref int y)
        {
            ChoiceBox box = new ChoiceBox { Searchable = options.Length > 7 };
            foreach (string o in options) box.AddChoice(o);
            box.SetBounds(Side, y, ContentWidth, Sizes.Field);
            Controls.Add(box);
            _fieldControls.Add(box);
            y += Sizes.Field + 14;
            return box;
        }

        private decimal Amount => _fixedAmount > 0 ? _fixedAmount : Money.ParsePeso(_amount?.Text ?? "0");

        // Cash: the change (or how much is still short), worked out as the cashier types.
        private void ShowChange()
        {
            if (_change == null) return;
            decimal received = Money.ParsePeso(_received.Text);
            if (_received.Text.Trim() == "") { _change.Text = ""; return; }
            decimal change = received - Amount;
            _change.Text = change >= 0 ? "Change   " + Ui.Peso(change) : "Short by   " + Ui.Peso(-change);
            _change.ForeColor = change >= 0 ? Ui.Colors.TextPrimary : (Ui.IsDarkMode ? Tints.SignalRed.SoftRose : Shades.SignalRed.Crimson);
        }

        private void Save()
        {
            decimal amount = Amount;
            if (_fixedAmount == 0)
            {
                string wrong = Rules.CheckMoney("The amount paid", amount);
                if (wrong == null && amount > _maxAmount) wrong = "They only owe " + Ui.Peso(_maxAmount) + ".";
                if (wrong != null) { _problem.Text = wrong; _amount.FocusInput(); return; }
            }
            Payment payment = new Payment
            {
                Method = _method,
                Amount = amount,
                AmountReceived = _received == null ? null : Money.ParsePeso(_received.Text),
                ReferenceNo = _reference?.Text.Trim(),
                PayerName = _payer?.Text.Trim(),
                BankName = _bank == null || _bank.SelectedIndex < 0 ? null : _bank.Text,
                CardLast4 = _last4?.Text.Trim()
            };
            string problem = Rules.CheckPayment(payment, amount);
            if (problem != null)
            {
                _problem.Text = problem;
                return;
            }
            Result = payment;
            DialogResult = DialogResult.OK;
        }
    }
}
