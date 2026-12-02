namespace Xpera
{
    // A void needs a manager: the cashier types why, then a Staff (manager) or the Admin types THEIR OWN
    // username and password to approve it, like a manager override on a real POS. StoreDb checks the role and the
    // password (wrong tries count toward the 3-try lock) and saves who approved it.
    // When the one signed in is already a manager (Admin or Staff), only the reason is asked: they approve it
    // themselves (Username/Password come back null and StoreDb uses the signed-in account).
    public static class ManagerApproval
    {
        public static (string Reason, string Username, string Password)? Ask(Control owner, string title, string description)
        {
            if (Session.Role is "Admin" or "Staff")
            {
                EntryForm own = new EntryForm(title, description.Replace(" A manager has to approve.", "") + " You approve it as " + Session.UserName + ".", "Void it");
                own.AddTextField("Reason", "Like: wrong item rung up, customer changed mind", 200);
                own.Check = values => values[0].Trim().Length < 5 ? "Give a short reason (at least 5 characters)." : null;
                if (own.ShowModal(owner) != DialogResult.OK) return null;
                return (own.Values[0], null, null);
            }

            EntryForm form = new EntryForm(title, description, "Approve void");
            form.AddTextField("Reason", "Like: wrong item rung up, customer changed mind", 200);
            form.AddUsernameField("Manager's username (Staff or Admin)", "The manager types this, not the cashier");
            form.AddPasswordField("Manager's password", "", hidden: true);
            form.Check = values => values[0].Trim().Length < 5 ? "Give a short reason (at least 5 characters)." : null;
            if (form.ShowModal(owner) != DialogResult.OK) return null;
            return (form.Values[0], form.Values[1], form.Values[2]);
        }
    }
}
