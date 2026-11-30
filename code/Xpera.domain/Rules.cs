using System.Text.RegularExpressions;

namespace Xpera.domain
{
    // The input rules, in one place, so the app's forms and the API check the same things.
    // Each Check... returns the problem as a sentence, or null when the value is fine.
    // The lengths match the table columns (TenantCrmDbContext), so nothing typed is ever too long to save.
    public static class Rules
    {
        // Column sizes
        public const int NameLength = 80;          // Products.Name, Customers.UsuallyBuys
        public const int NamePartLength = 40;      // Users/Customers.FirstName and LastName
        public const int EmailLength = 100;        // Customers.Email
        public const int AddressLength = 150;      // Customers.Address
        public const int MinAge = 13, MaxAge = 110;
        public const int UsernameLength = 40;      // Users.Username
        public const int MobileLength = 11;        // 09XXXXXXXXX
        public const int QuestionLength = 200;     // Inquiries.Question, Complaints.Details
        public const int CommentLength = 300;      // Feedback.Comment
        public const int PasswordMin = 6;
        public const int PasswordMax = 50;
        public const decimal MaxMoney = 99_999_999.99m;   // decimal(10,2)

        // ---------- mobile numbers (Philippines): 11 digits, starts with 09, like 09565634228 ----------

        public static string? CheckMobile(string? text)
        {
            string digits = Digits(text);
            if (digits.Length != MobileLength || !digits.StartsWith("09"))
                return "The mobile number must be 11 digits and start with 09, like 09565634228.";
            return null;
        }

        // Saved the same way as the other customers: 0956 563 4228.
        public static string FormatMobile(string? text)
        {
            string d = Digits(text);
            return d.Length == MobileLength ? d.Substring(0, 4) + " " + d.Substring(4, 3) + " " + d.Substring(7) : (text ?? "").Trim();
        }

        public static string Digits(string? text)
        {
            return new string((text ?? "").Where(char.IsDigit).ToArray());
        }

        // ---------- names: letters, spaces, and . - ' (like Ma. Clara Dela Cruz-Reyes, O'Neil) ----------

        public static string? CheckPersonName(string? text)
        {
            text = (text ?? "").Trim();
            if (text.Length < 2 || !text.Any(char.IsLetter)) return "Type the full name, like Marco Reyes.";
            if (text.Length > NameLength) return "The name can have up to " + NameLength + " characters.";
            if (!text.All(c => char.IsLetter(c) || c == ' ' || c == '.' || c == '-' || c == '\''))
                return "A name can only have letters, spaces, and . - '";
            return null;
        }

        // First name or last name on its own (label = "First name" / "Last name").
        public static string? CheckNamePart(string label, string? text)
        {
            text = (text ?? "").Trim();
            if (text.Length < 2 || !text.Any(char.IsLetter)) return "Type the " + label.ToLower() + ".";
            if (text.Length > NamePartLength) return label + " can have up to " + NamePartLength + " characters.";
            if (!text.All(IsNameChar)) return label + " can only have letters, spaces, and . - '";
            return null;
        }

        // Splits "Ma. Clara Dela Cruz" the same way the migration split old names: the last word is the last name.
        public static (string First, string Last) SplitName(string? full)
        {
            full = (full ?? "").Trim();
            int space = full.LastIndexOf(' ');
            return space < 0 ? (full, "") : (full.Substring(0, space).Trim(), full.Substring(space + 1));
        }

        // ---------- email (optional): one @, a dot after it, no spaces ----------

        public static string? CheckEmail(string? text)
        {
            text = (text ?? "").Trim();
            if (text == "") return null;   // optional
            if (text.Length > EmailLength) return "The email can have up to " + EmailLength + " characters.";
            if (!Regex.IsMatch(text, @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$")) return "That email doesn't look right (like juan@gmail.com).";
            return null;
        }

        // ---------- birth date: a real age, worked out from the date ----------

        public static int Age(DateTime birthDate, DateTime today)
        {
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age)) age--;
            return age;
        }

        public static string? CheckBirthDate(DateTime? birthDate)
        {
            if (birthDate == null) return "Pick the birth date.";
            int age = Age(birthDate.Value, DateTime.Today);
            if (age < MinAge || age > MaxAge) return "The customer must be " + MinAge + " to " + MaxAge + " years old (age " + age + " from this date).";
            return null;
        }

        // ---------- payment details (real-life formats) ----------

        // GCash and Maya reference numbers are 13 digits.
        public static string? CheckEWalletReference(string? text)
        {
            return Digits(text).Length == 13 ? null : "A GCash/Maya reference number has 13 digits.";
        }

        // Bank transfers: 6 to 30 letters or numbers.
        public static string? CheckBankReference(string? text)
        {
            text = (text ?? "").Trim();
            return Regex.IsMatch(text, "^[A-Za-z0-9-]{6,30}$") ? null : "Type the transfer reference number (6 to 30 letters or numbers).";
        }

        public static string? CheckCardLast4(string? text)
        {
            return Regex.IsMatch((text ?? "").Trim(), "^[0-9]{4}$") ? null : "Type the last 4 digits of the card.";
        }

        // The approval code printed on the card terminal's slip: 6 letters or numbers.
        public static string? CheckApprovalCode(string? text)
        {
            return Regex.IsMatch((text ?? "").Trim(), "^[A-Za-z0-9]{6}$") ? null : "Type the 6-character approval code from the card terminal slip.";
        }

        // One check for a whole payment, used by the payment form and the API.
        // amountDue = what this payment must cover (the sale total at checkout, or the amount paid toward a balance).
        public static string? CheckPayment(Xpera.domain.entities.Payment p, decimal amountDue)
        {
            if (!Choices.PaymentMethods.Contains(p.Method)) return "Pick how the customer paid.";
            switch (p.Method)
            {
                case "Cash":
                    if (p.AmountReceived == null || p.AmountReceived < amountDue)
                        return "Cash received must be at least " + Money.Peso(amountDue) + ".";
                    if (p.AmountReceived > MaxMoney) return "That amount received is too big.";
                    return null;
                case "GCash":
                case "Maya":
                    return CheckEWalletReference(p.ReferenceNo) ?? CheckPersonName(p.PayerName);
                case "Bank transfer":
                    if (string.IsNullOrWhiteSpace(p.BankName)) return "Pick the bank.";
                    return CheckBankReference(p.ReferenceNo) ?? CheckPersonName(p.PayerName);
                case "Card":
                    if (!Choices.CardTypes.Contains(p.BankName)) return "Pick the card type.";
                    return CheckCardLast4(p.CardLast4) ?? CheckApprovalCode(p.ReferenceNo);
            }
            return null;
        }

        public static bool IsNameChar(char c)
        {
            return char.IsLetter(c) || c == ' ' || c == '.' || c == '-' || c == '\'';
        }

        // ---------- usernames: 3 to 40 lowercase letters, numbers, . or _, starting with a letter ----------

        public static string? CheckUsername(string? text)
        {
            text = (text ?? "").Trim();
            if (!Regex.IsMatch(text, "^[a-z][a-z0-9._]{2,39}$"))
                return "A username has 3 to 40 small letters, numbers, . or _ and starts with a letter.";
            return null;
        }

        public static bool IsUsernameChar(char c)
        {
            return (c >= 'a' && c <= 'z') || char.IsDigit(c) || c == '.' || c == '_';
        }

        public static string? CheckPassword(string? text)
        {
            if ((text ?? "").Length < PasswordMin) return "The password needs at least " + PasswordMin + " characters.";
            if (text!.Length > PasswordMax) return "The password can have up to " + PasswordMax + " characters.";
            return null;
        }

        // ---------- free text, like a question, a complaint, or a product name ----------

        public static string? CheckText(string label, string? text, int max, int min = 2)
        {
            text = (text ?? "").Trim();
            if (text.Length < min) return label + " needs at least " + min + " characters.";
            if (text.Length > max) return label + " can have up to " + max + " characters.";
            return null;
        }

        // ---------- money: more than ₱0, up to what the database column holds ----------

        public static string? CheckMoney(string label, decimal amount)
        {
            if (amount <= 0) return label + " must be more than ₱0.";
            if (amount > MaxMoney) return label + " is too big.";
            return null;
        }
    }
}
