# Lab 1 cleanup: what changed, how, and why (Nov 30)

Everything your teacher asked for, plus what a real store needs before going live.
Read this top to bottom once; each part says **what you see**, **how it works**, and **what to say**.

---

## Your steps first (about 15 minutes)

1. **Close xpera** and open `code/Xpera.slnx` in Visual Studio. Build (0 errors).
2. The migration file is already made: `Xpera.infrastructure/Migrations/Tenant/20261130041337_Lab1Cleanup.cs`
   (it needed hand-written data steps, explained below, so I wrote it for you). Package Manager Console,
   Default project = `Xpera.infrastructure`, run each line:
   ```
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantA"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantB"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantC"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantA"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantB"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantC"
   ```
   (The cloud ones matter: the backup refuses to run if the cloud is a migration behind.)
3. In SSMS, open `code/Xpera.infrastructure/Database/07-sample-customer-details.sql` on **Xpera_TenantA**, press Execute,
   then the same on **Xpera_TenantB** and **Xpera_TenantC**. (Sample data only: gives your 40 sample customers
   emails, birth dates, sex, addresses, and spreads old payments over Cash/GCash/Maya/Bank/Card.)
4. Run xpera, sign in as `owner`, click around (the checklist at the bottom), then **Back up now** in each store.

Nothing in your data is lost: the migration moves names and numbers into the new columns, and balances stay
exactly the same (I checked: ₱135,515 before and after on a test copy).

---

## 1. "Delete" no longer deletes: Deactivate + Restore (teacher's point)

**What you see:** the ••• menu says **Deactivate** instead of Delete. The record leaves the list. A **Show deactivated**
button (top right of each list) shows the deactivated ones, where ••• → **Restore** brings one back.
Works on Customers, Products, Users, Inquiries, Complaints, Feedback.

**How:** each of those tables has a new column `IsActive` (bit, default 1). Deactivate sets it to 0; Restore sets it to 1.
Lists and dropdowns only show `IsActive = 1`. The row is never removed, so sales, payments, and history stay whole.
Code: `StoreDb.Edit.cs` (`DeactivateCustomer`, `RestoreCustomer`, `SetInquiryActive`, ...).

**Rules kept:** you can't deactivate yourself or the only Admin; a customer who still **owes money** can't be
deactivated (collect it first). A deactivated account can't sign in ("This account is no longer active"),
and its username stays reserved in the Master.

**Say:** "In a real system, nothing is deleted. Deactivating hides the record but keeps its history, and the owner can
restore it. That's what the IsActive column is for."

---

## 2. Void with manager approval (teacher's point)

**What you see:** **Sales history** ••• → **Void sale…**, and **Payments › History** tab ••• → **Void payment…**.
A pop-up asks the **reason**, then the **manager's username and password** (hidden as dots). The record stays,
marked **Voided** (red tag).

**Who can approve:** a **Staff** (your manager role) or the **Admin**. A Cashier can start the void but can't approve it:
"Alyssa Ramos is a Cashier. A Staff (manager) or the Admin has to approve a void." Wrong manager passwords
count toward the 3-try lock, like sign-in.

**How:** `Sales` and `Payments` got `IsVoided`, `VoidedAt`, `VoidedById` (which manager, a foreign key to Users),
`VoidReason`. Voided records don't count in balances or totals (the two views skip them).
Code: `StoreDb.Money.cs` (`VoidSale`, `VoidPayment`, `CheckManager`), pop-up: `ManagerApproval.cs`.

**Rules:** voiding a sale also voids the payment made with it. A checkout payment can't be voided alone
(void its sale, so receipt and payment stay together). A credit sale that already has payments needs those voided first.

**Say:** "Money records are never edited or erased. A mistake is voided by a manager with their own password,
so there's always a reason and a name on it, like a manager override on a real POS."

---

## 3. First name + last name (teacher's point: standard tables)

**What you see:** forms ask **First name** and **Last name** side by side.

**How:** `Users` and `Customers` now have `FirstName` and `LastName` instead of one `FullName`. The migration split
every existing name (the last word is the last name: "Ma. Clara Dela Cruz" → "Ma. Clara Dela" + "Cruz"), then removed
`FullName`. Screens still show "Juan Dela Cruz": that's `FullName` as a **computed** property in C# (not a column,
`entity.Ignore(x => x.FullName)`), so the name is stored once, in two parts.
Also `Contact` was renamed to **`MobileNumber`** (a rename keeps every number).

**Say:** "A person's name is two fields, so I can sort by last name and the data stays clean. The full name is
computed, not stored twice."

---

## 4. Better customer data (your point)

**What you see:** Add customer now asks
| Field | Rule |
|---|---|
| First name, Last name | letters, spaces, `. - '`; 2–40 each |
| Mobile number | 11 digits starting 09; one customer per number |
| Email | optional; must look like an email |
| Birth date | typed as MM/DD/YYYY; age 13–110 (age is **worked out**, never stored) |
| Sex | Male / Female / Prefer not to say; starts empty so nobody saves "Male" by accident |
| Address | street/barangay, city (5–150) |
| Usually buys | 2–80 |

**How:** new columns `Email`, `BirthDate` (date), `Sex` (with a CHECK rule), `Address` on Customers; the rules are in
`Xpera.domain/Rules.cs` (used by the form AND the API). The form puts pairs side by side (`EntryForm.SideBySide`)
so it fits a laptop screen.

**Say:** "I store the birth date, not the age, because age changes every year; storing it would make it wrong
over time. Birth date also lets Lab 2's retention send birthday promos."

---

## 5. Real payment details (your point)

**What you see:** checkout is **Pay now / Credit**. Pay now opens **Take payment** with five buttons:

| Method | It asks | Checked |
|---|---|---|
| Cash | Cash received → shows **Change** (or "Short by") live | must cover the amount |
| GCash / Maya | reference number + sender's name | 13 digits |
| Bank transfer | bank (BDO, BPI, ...) + reference + sender | 6–30 letters/numbers |
| Card | card type + last 4 digits + approval code | 4 digits, 6-character code |

Record payment (Payments screen) uses the same pop-up, plus "Amount paid" (part or all of the balance).

**How (normalized):** `Sales` = what was bought; `Payments` = **every peso received**, with `Method`, `AmountReceived`
(cash), `ReferenceNo`, `PayerName`, `BankName`, `CardLast4`. A paid-now sale gets its own Payment row
(`SaleId` = that sale); paying a balance has `SaleId` empty. Sales `PaymentType` is now **Paid** or **Credit**.
The migration turned your old cash sales into Paid + a Cash payment, so history is complete. Change is computed,
never stored. CHECK rules in the database refuse a cash payment without enough cash, or an e-wallet payment
without a reference.

**Say:** "How they paid is a fact about the payment, not the sale, so it lives in Payments. Every peso has a method
and a reference, which is what an owner checks at the end of the day."

---

## 6. Red dots in the sidebar (your point)

**What you see:** a small red count next to a menu item when something needs attention:
| Menu | Counts |
|---|---|
| Payments | overdue balances |
| Inquiries | open ones + waiting ones whose product is available again (call them!) |
| Complaints | open ones nobody picked up |
| Users | locked accounts |
| Activity log | records not backed up yet (goes to 0 after Back up now) |

**How:** `StoreDb.Badges()` counts these in one trip; `MainForm.RefreshBadges()` runs when the window opens, every
time you open a screen, and every 30 seconds; `MenuButton.Badge` draws the pill.

---

## 7. Ready for real use (deployment)

| What | Why it matters | Where |
|---|---|---|
| **Salted, slow password hashes (PBKDF2, 100,000 rounds)** | the old SHA-256 could be guessed fast if the database leaked; old accounts upgrade by themselves at their next sign-in | `Db.HashPassword` / `CheckPassword` |
| **Receipt numbers safe with 2 cashiers** | if two PCs save at the same moment, the second one retries with the next OR number instead of failing | `StoreDb.SaveSale` |
| **Calm error screen** | a database hiccup shows "please try again" instead of crashing; details go to `%LOCALAPPDATA%\Xpera\errors.log` | `Program.cs` |
| **Indexes** | sales by date, payments by date, customers by name/number, activity by time stay fast as data grows | `TenantCrmDbContext` |
| **Deactivated accounts can't sign in** | someone who left can't come back in | `StoreDb.SignIn`, `LoginForm` |

---

## Files that changed (for "where is it in the code?")
- Entities: `Customer`, `User`, `Sale`, `Payment`, `Product`, `Inquiry`, `Complaint`, `Feedback`, `SignInResult`; `Choices.cs`, `Rules.cs`
- Database: `TenantCrmDbContext.cs`, migration `Lab1Cleanup`, scripts `02/03/04/06` updated, new `07-sample-customer-details.sql`
- Data code: `StoreDb.cs` (adds, lists, sign-in, red dots), `StoreDb.Edit.cs` (edit, deactivate, restore), new `StoreDb.Money.cs` (sales, payments, voids), `Db.cs` (passwords)
- Screens: Customers, Products, Users, Inquiries, Complaints, Feedback, Sales, Payments, new **Payment history**; new `PaymentForm.cs`, `ManagerApproval.cs`; `EntryForm`, `MenuButton`, `MainForm`, `LoginForm`, `Program.cs`, `Ui.cs`
- API: the controllers use the same rules (names, mobile, email, payment details)

## Quick check after migrating (5 minutes)
1. Sign in `owner` → the red dots show.
2. Customers → + Add customer → try a bad email and no sex → errors → fill properly → saved.
3. Sales → add an item → Save sale → Cash, type less than the total ("Short by"), then more ("Change") → Save.
4. Another sale → GCash → 12 digits (refused) → 13 digits → saved, Sales history says GCash.
5. Payments › History tab → ••• → Void payment… → as `cashier01` (refused) → as `staff01` (voided).
6. Customers → ••• → Deactivate → Show deactivated → Restore.
7. Activity log → Back up now → the red dot goes away.
