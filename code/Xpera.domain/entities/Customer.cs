namespace Xpera.domain.entities
{
    // UC-03: a customer the store remembers (table Customers).
    // A customer is never deleted: IsActive = false hides them, and their sales and history stay.
    public class Customer : ISyncTracked
    {
        public int CustomerId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;   // saved like 0956 563 4228
        public string? Email { get; set; }                         // optional
        public DateTime? BirthDate { get; set; }                   // age is worked out from this, never stored
        public string? Sex { get; set; }                           // see Choices.Sex
        public string? Address { get; set; }                       // street/barangay, city
        public string UsuallyBuys { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; } = DateTime.Today;
        public bool IsActive { get; set; } = true;                 // false = deactivated (soft delete)
        public bool IsSynced { get; set; }                         // false = changed since the last cloud backup

        // Not a column: the two names together, for screens and receipts.
        public string FullName => (FirstName + " " + LastName).Trim();
    }
}
