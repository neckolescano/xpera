using System.Text.Json.Serialization;

namespace Xpera.domain.entities
{
    // UC-01: a staff account in one store (table Users).
    // An account is never deleted: IsActive = false means the person left; their sales keep their name.
    public class User : ISyncTracked
    {
        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;   // stored in lowercase
        public string Role { get; set; } = string.Empty;       // Admin, Cashier, or Staff (Staff can approve as manager)
        public string Status { get; set; } = "Active";         // Active or Locked (3 wrong passwords, or locked by the Admin)
        public int FailedLogins { get; set; }                  // the account locks after 3 wrong passwords
        public bool IsActive { get; set; } = true;             // false = deactivated (soft delete): can't sign in

        // A salted, slow hash (PBKDF2), never the password itself. [JsonIgnore] keeps it out of API answers.
        [JsonIgnore]
        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
        public bool IsSynced { get; set; }                     // false = changed since the last cloud backup

        public string FullName => (FirstName + " " + LastName).Trim();
    }
}
