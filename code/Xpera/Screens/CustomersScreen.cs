using Xpera.Controls;

namespace Xpera.Screens
{
    // Every customer the store knows. Sales, concerns, and feedback are tied to them.
    public partial class CustomersScreen : UserControl, IHeaderActions
    {
        private readonly PagedList _list;
        private bool _deactivated;      // true = the list shows deactivated customers (to restore one)

        public CustomersScreen()
        {
            InitializeComponent();
            Ui.StyleGrid(grid);
            Ui.StylePrimary(addButton);
            _list = new PagedList(grid, pager, countLabel, "customers", RowsWithStats);
            Ui.AddRowActions(grid, id => _deactivated
                ? new (string, Action)[] { ("Restore customer", () => { StoreDb.RestoreCustomer(id); _list.Refresh(); }) }
                : new (string, Action)[] { ("Edit customer", () => EditCustomer(id)), ("Deactivate", () => DeactivateCustomer(id)) });
            Ui.AddDeactivatedToggle(toolbarPanel, on => { _deactivated = on; _list.Refresh(); });
            Load += (sender, e) => _list.Refresh();
            VisibleChanged += (sender, e) => { if (Visible) _list.Refresh(); };
        }

        // The + Add button goes in the header, on the right of the title.
        public Control[] HeaderActions()
        {
            return new Control[] { addButton };
        }

        // The list asks for its rows each time it refreshes, so the tiles stay up to date too.
        private List<(int Index, object[] Cells)> RowsWithStats()
        {
            List<(int Index, object[] Cells)> rows = Rows();
            ShowStats(rows);
            return rows;
        }

        private void ShowStats(List<(int Index, object[] Cells)> rows)
        {
            decimal Spent((int Index, object[] Cells) r) => Ui.ParsePeso(Convert.ToString(r.Cells[3]));
            decimal total = rows.Sum(Spent);
            var top = rows.OrderByDescending(Spent).FirstOrDefault();
            int never = rows.Count(r => Convert.ToString(r.Cells[4]) == "—");
            stats.SetTiles(
                StatStrip.Make("Customers", rows.Count.ToString(), never == 0 ? "every one has bought" : never + " have not bought yet"),
                StatStrip.Make("Total spent", Ui.Peso(total), "across every sale"),
                StatStrip.Make("Average spend", Ui.Peso(rows.Count == 0 ? 0 : total / rows.Count), "per customer"),
                StatStrip.Make("Top customer", top.Cells == null ? "—" : Convert.ToString(top.Cells[0]), top.Cells == null ? "" : Ui.Peso(Spent(top)) + " spent"));
        }

        // Every record, in order. The list shows one page of these at a time.
        private List<(int Index, object[] Cells)> Rows()
        {
            return StoreDb.Customers(_deactivated);
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            _list.Search(searchBox.Text);
        }

        private void addButton_Click(object sender, EventArgs e)
        {
            EntryForm form = CustomerForm("Add customer", "Every sale, concern, and feedback is saved under their name.", "Add customer", null);
            if (form.ShowModal(this) != DialogResult.OK) return;
            StoreDb.AddCustomer(FromForm(form));
            _list.Refresh();
        }

        // The same form for Add and Edit. Required: names, mobile, birth date, sex, address. Email is optional.
        // existing = the customer being edited (fills the form, and their own number doesn't count as taken).
        private static EntryForm CustomerForm(string title, string description, string saveText, Customer existing)
        {
            EntryForm form = new EntryForm(title, description, saveText);
            form.AddNamePartField("First name", "Like Marco");
            form.AddNamePartField("Last name", "Like Reyes");
            form.SideBySide();
            form.AddPhoneField("Mobile number", "Like 09565634228");
            form.AddEmailField("Email", "Optional");
            form.SideBySide();
            form.AddDateField("Birth date", Rules.CheckBirthDate);
            form.AddChoiceField("Sex", Choices.Sex);
            form.SideBySide();
            form.StartEmpty(5);
            form.AddTextField("Address", "Street / barangay, city", Rules.AddressLength);
            form.AddTextField("Usually buys", "Like GPUs, cooling", Rules.NameLength);
            int exceptId = existing?.CustomerId ?? 0;
            form.Check = values => StoreDb.ContactTaken(Rules.FormatMobile(values[2]), exceptId)
                ? "Another customer already has this mobile number." : null;
            if (existing != null)
            {
                form.SetValue(0, existing.FirstName);
                form.SetValue(1, existing.LastName);
                form.SetValue(2, Rules.Digits(existing.MobileNumber));
                form.SetValue(3, existing.Email);
                form.SetValue(4, existing.BirthDate?.ToString("MM/dd/yyyy"));
                form.SetChoice(5, Array.IndexOf(Choices.Sex, existing.Sex));
                form.SetValue(6, existing.Address);
                form.SetValue(7, existing.UsuallyBuys);
            }
            return form;
        }

        private static Customer FromForm(EntryForm form)
        {
            string[] v = form.Values;
            return new Customer
            {
                FirstName = v[0].Trim(),
                LastName = v[1].Trim(),
                MobileNumber = Rules.FormatMobile(v[2]),
                Email = v[3].Trim() == "" ? null : v[3].Trim(),
                BirthDate = EntryForm.ParseDate(v[4]),
                Sex = v[5],
                Address = v[6].Trim(),
                UsuallyBuys = v[7].Trim()
            };
        }

        // ---------- Update and Deactivate (the U and D of CRUD) ----------

        private void EditCustomer(int id)
        {
            Customer customer = StoreDb.GetCustomer(id);
            if (customer == null) return;
            EntryForm form = CustomerForm("Edit customer", "Changes show everywhere this customer appears.", "Save changes", customer);
            if (form.ShowModal(this) != DialogResult.OK) return;
            StoreDb.UpdateCustomer(id, FromForm(form));
            _list.Refresh();
        }

        // Not erased: the customer is hidden from lists and dropdowns, and every sale and payment stays.
        private void DeactivateCustomer(int id)
        {
            Customer customer = StoreDb.GetCustomer(id);
            if (customer == null) return;
            Ui.ConfirmDeactivate(this, "customer", customer.FullName,
                () => StoreDb.DeactivateCustomer(id, onlyCheck: true), () => StoreDb.DeactivateCustomer(id), _list.Refresh);
        }
    }
}
