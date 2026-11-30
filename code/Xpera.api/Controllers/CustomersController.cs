using Microsoft.AspNetCore.Mvc;
using Xpera.domain;
using Xpera.domain.entities;
using Xpera.infrastructure.data;

namespace Xpera.api.Controllers
{
    // UC-03 Manage Customer Records.
    [Route("api/customers")]
    public class CustomersController : StoreControllerBase
    {
        [HttpGet]
        public IActionResult List() => InStore(() => StoreRecords.Customers());

        // What the checkout shows: spent, last visit, balance.
        [HttpGet("{id}/card")]
        public IActionResult Card(int id) => InStore(() =>
        {
            Require(StoreDb.CustomerChoices().Any(c => c.Id == id), "No customer has that ID.");
            var card = StoreDb.CustomerCard(id);
            return new { card.Name, card.UsuallyBuys, card.Spent, card.LastVisit, card.Balance };
        });

        [HttpPost]
        public IActionResult Add(Customer customer) => InStore(() =>
        {
            // The same rules as the app's Add customer form (Xpera.domain/Rules.cs).
            string? problem = Rules.CheckNamePart("First name", customer.FirstName) ?? Rules.CheckNamePart("Last name", customer.LastName)
                ?? Rules.CheckMobile(customer.MobileNumber) ?? Rules.CheckEmail(customer.Email) ?? Rules.CheckBirthDate(customer.BirthDate)
                ?? (Choices.Sex.Contains(customer.Sex) ? null : "Sex must be " + string.Join(", ", Choices.Sex) + ".")
                ?? Rules.CheckText("The address", customer.Address, Rules.AddressLength, 5);
            Require(problem == null, problem);
            customer.MobileNumber = Rules.FormatMobile(customer.MobileNumber);
            Require(!StoreDb.ContactTaken(customer.MobileNumber), "A customer already has this mobile number.");
            customer.FirstName = customer.FirstName.Trim();
            customer.LastName = customer.LastName.Trim();
            customer.Email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim();
            customer.Address = customer.Address?.Trim();
            customer.UsuallyBuys = (customer.UsuallyBuys ?? "").Trim();
            StoreDb.AddCustomer(customer);
            return null;
        });
    }
}
