# Lab 2: dashboard, reports, retention (what was built, how, and what to say)

Lab 2 = **Tenant B** (small store) = everything in Tenant A **plus** business intelligence and actions:
- **UC-09 View BI Dashboard**: strategic KPIs and 6 graphs (Admin)
- **UC-10 Generate Operational Report**: 7 reports, print or save as PDF (Admin)
- **UC-11 Manage Retention Campaigns**: Admin makes them, Staff tells customers, Cashier applies the reward

They only show for stores on **Plan B or C** (Arcade Supply, Gaming Hub). PixelZone (Plan A) looks exactly like before.
That is the subscription idea in action: same app, more features on a bigger plan.

---

## Your steps first (about 15 minutes)

1. **Close xpera**, open `code/Xpera.slnx` in Visual Studio, **Build** (0 errors).
2. The migration is already made by EF: `Xpera.infrastructure/Migrations/Tenant/20261130065103_AddRetentionCampaigns.cs`
   (2 new tables + a Discount column on Sales). In **Package Manager Console** (Default project = `Xpera.infrastructure`), one line at a time:
   ```
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantA"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantB"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant TenantC"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantA"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantB"
   Update-Database -Context TenantCrmDbContext -StartupProject Xpera.api -Args "--Tenant CloudTenantC"
   ```
   Each one should say `Applying migration '20261130065103_AddRetentionCampaigns'` then `Done.`
3. In SSMS run `code/Xpera.infrastructure/Database/08-sample-campaigns.sql` on **Xpera_TenantB** and **Xpera_TenantC**
   (TenantA too if you like; harmless). It adds about 35 sample ratings (so the Satisfaction graph has data) and 3 sample campaigns.
   Running it twice adds nothing the second time.
4. Run xpera, sign in as **`arcade.owner` / `xpera123`**, try the quick check at the bottom, then **Back up now**.

---

## UC-09 Dashboard (sidebar › Grow › Dashboard, Admin)

**What you see: 8 KPIs and 6 graphs**

**8 KPI tiles** in two rows of 4:

| Row | KPI | What it tells the owner |
|---|---|---|
| Strategic | Sales this month | money so far this month, compared with the **same days** last month (Dec 1–2 vs Nov 1–2, so the 2nd of the month is never "down 100%") |
| Strategic | Returning buyers | % of the last 30 days' buyers who had bought before (are customers coming back?) |
| Strategic | Customers kept | % of customers who bought in the last 60 days, with how many are At risk / Lost |
| Strategic | Satisfaction | average stars from the last 12 months |
| Today | Sales today | money from today's receipts |
| Today | Money in today | every payment received today, any method |
| Today | Overdue | unpaid credit past its due date, and how many customers to call (red when there is any) |
| Today | Campaigns running | running campaigns and how many targeted customers came back |

**6 graphs** (last 12 months), **each a different kind of chart**, picked for the question it answers:

| Graph | Chart type | Why this type | Click a mark to see | Next step it offers |
|---|---|---|---|---|
| Monthly sales | **Line** (dashed into this month, which is not over yet) | a trend over time reads best as a line | that month's receipts | Open the Sales report for that month |
| New vs returning customers | **Stacked columns** + legend | shows the mix inside each month | that month's buyers, each marked New or Returning | Open the Sales report |
| Retention status | **Donut** with the total in the middle + legend | parts of one whole (all customers) | the customers in that status, with mobile and last visit | At risk / Lost / Cooling: Start a campaign for them |
| Top customers | **Sideways bars**, longest first | a ranking | that customer's every purchase, what they owe and spent | Thank top customers with a reward |
| Satisfaction | **Columns** (1★ to 5★) | how often each score happens | the ratings and comments with that score | 1–2 ★: Start a make-it-right campaign |
| Concerns by type | **Lollipop** (a dot on a thin line) | a few categories compared, light on ink | each inquiry, complaint, or warranty claim | Complaints / Warranty: Start a sorry-for-the-trouble campaign |

- **Hover** any bar, point, or slice: a small tip shows its exact numbers and says "click for details". The pointer turns into a hand.
- **Click** it: a pop-up lists the records behind that number (`DrillDownForm`), with its totals and, when it makes sense,
  a red button for the next step. "Start a campaign for them" opens the New campaign form with the reason and the matching
  target rule already picked. "Open the Sales report" jumps to Reports with that month's dates.
- Retention colors say how worried to be: Active and Cooling in calm grays, At risk light red, Lost full red. The legend lists
  every slice with its count and %, so color is never the only clue.
- Each graph still has its red link on the right, like **"Win them back →"**, to start a campaign about the whole graph.

**How it works**
- `StoreDb.Dashboard()` (`Xpera.infrastructure/data/StoreDb.Insights.cs`) reads everything in one trip and adds it up in C#.
  Voided sales never count.
- **Retention status** comes from `Xpera.domain/Retention.cs`, the only place the rule lives:
  Active ≤ 30 days since the last visit · Cooling 31–59 · At risk 60–119 · Lost 120+ · No visit = never bought.
  The graph, the campaign rules, and the Retention report all use it, so they always agree.
- **New vs returning**: a buyer is "new" in the month of their very first purchase, "returning" after that.
- The graphs are drawn by hand in code (`Controls/Chart.cs`, kinds Line, StackedColumns, Donut, Bars, Columns, Lollipop), with no chart package,
  so they use the brand reds and follow dark mode. Each mark remembers its area on screen; a click on it raises `PointClicked`,
  and `StoreDb.DashboardDetail(graph, key)` reads the records behind it (a month like 2026-11, a status, a customer ID, the stars, or a type).
  The second series in "New vs returning" is a lighter red, so the two differ by lightness too (readable for color-blind people), and the legend names them.

**Say:** "Eight KPIs tell the owner if the store is healthy today and this month. Six graphs show why, each with the chart
that fits its question. Click any part of a graph and you see the actual customers or sales behind it, and you can act on them
right there, like starting a win-back campaign for exactly those at-risk customers."

---

## UC-11 Retention campaigns (sidebar › Grow › Campaigns)

The Campaigns item has two tabs in the header: **Campaigns | Follow-ups**.

### Admin: make a campaign (+ New campaign, or a graph's link)
| Field | Meaning |
|---|---|
| Campaign name | like "Holiday win-back" |
| Kind | Promo or Loyalty reward |
| Reason (dashboard graph) | which of the 6 graphs showed the problem |
| Who it is for | the **target rule**; the note under it says how many customers it picks today |
| Reward at checkout | 5/10/15/20% off or ₱200/₱500/₱1,000 off |
| Starts, Ends | dates (MM/DD/YYYY) |
| Goal + How many should come back | like "Get 5 at-risk customers to buy again before Christmas", 5 |

Target rules: At risk, Lost, Cooling, Top 10 customers, Bought only once, Birthday this month, Gave a low rating,
Had a complaint, Every customer.

**Saving** runs the rule once and puts the campaign **under each matching customer's name**: one `CampaignTargets` row per customer.
The list then shows: Told (x of y), Came back (vs the goal), Sales from them, and the Status (Upcoming / Running / Ended / Stopped).
••• menu: See its customers · Edit campaign · Add new matches · Stop campaign (soft delete; restart from "Show stopped").

### Staff: Follow-ups tab
Every customer of a running campaign. "Not told yet" ones come first, and the **red dot** on Campaigns counts them.
••• → **Record how it went…**: **How** (Call / Text / In person) + **What they said** (Will visit, Interested, Not interested, No answer, Wrong number) + a note.
Nothing is sent automatically (no SMS or email, as in the scope): people talk to people.

### Cashier: the reward at checkout (Sales)
When the cashier picks a customer who is in a running campaign, a dashed button shows in the Payment card:
**"Use reward: 10% off · Holiday win-back"**. Clicking it shows the Reward line (−₱4,899) and the new total.
The reward works once; voiding that sale makes the reward usable again.

### How the results are worked out (not typed in)
- **Came back** = the customer bought something between the start and end dates (from the Sales table).
- **Used reward** = a sale has that reward (`CampaignTargets.RedeemedSaleId`).
- **Sales from them** = their sales during the campaign.

**How (database, normalized)**
- `Campaigns`: CampaignId, Name, Kind, Reason, Goal, GoalCount, TargetRule, RewardType, RewardValue, StartsOn, EndsOn,
  CreatedById (FK Users), CreatedOn, IsActive (stopped = 0), IsSynced. CHECK rules: kind, reward type, reward > 0 and at most 50%, EndsOn ≥ StartsOn.
- `CampaignTargets`: CampaignTargetId, CampaignId (FK), CustomerId (FK), AddedOn, ContactMethod, ContactResult, ContactedOn,
  ContactedById (FK Users), Note, RedeemedSaleId (FK Sales, unique), IsSynced. A customer is in a campaign once (unique CampaignId + CustomerId).
- `Sales.Discount`: the reward taken off. `Total` is already after the discount. The discount is worked out by the database code from the
  campaign, never taken from the screen.
- Status and results are **not stored** (worked out from dates and sales), so they can never disagree.
- Both new tables have **IsSynced**: they change on their own (Staff records a contact), so the cloud backup needs to know. The backup finds
  them by itself (it copies every table in the model).

**Say:** "The dashboard shows the problem, the campaign names the customers, Staff talks to them, and the cashier gives the reward.
Then the results come from real sales, so the owner sees if it worked."

---

## UC-10 Reports (sidebar › Grow › Reports, Admin)

Pick a report, pick dates (or a quick range: Today, This week, This month, Last month, Last 12 months), check it on screen
(search works), then **Print…** (Windows print window) or **Save as PDF** (saves and opens it).

| Report | What it lists | Totals |
|---|---|---|
| Sales report | every receipt: date, OR no., customer, cashier, paid by, discount, total (voided ones listed but not counted) | receipts, paid, credit, discounts, average, total |
| Payments report | every peso received: method, reference, for (receipt or balance) | per method (the end-of-day count), total |
| Balances report | who owes, overdue first, days overdue (as of today) | overdue, total owed |
| Customer concerns report | inquiries, complaints, warranty claims and their status | counts, still open, % resolved |
| Feedback report | ratings and comments | average, % happy, unhappy |
| Retention report | every customer by last visit and status (as of today) | count per status, % kept |
| Campaign report | each campaign: reason, dates, reward, told, came back, used reward, sales | totals |

**How:** `StoreDb.Report(kind, from, to)` (`StoreDb.Reports.cs`) builds a `ReportTable` (title, period, columns, rows, totals).
The screen shows it, and `ReportPrinter.cs` draws the same table on A4 paper: brand bar, store, who made it and when,
the table, "Page 1 of 3", and the totals at the end. Wide reports print sideways. The PDF uses Windows' built-in
**Microsoft Print to PDF** printer, so no PDF package is needed. Saving or printing writes a line in the Activity log.

**Say:** "Operational reports are the records an owner checks every day or month. They print on paper or save as PDF,
with the store and the period on every page."

---

## Also changed (so the menu fits a laptop)

- **Payments** now has two tabs: **Balances | History** (Payment history moved into it, both UC-05).
- **Campaigns** has two tabs: **Campaigns | Follow-ups** (both UC-11).
- Group headings are a little shorter. A Plan B owner has 12 menu items, and they fit a 1920×1080 screen at 125% without scrolling.
- Fixed: the sidebar could be sized for the wrong height before the window first showed (the menu could slide under "Back up now").
- Fixed: pop-ups now open in the middle of the window.
- Plan A (PixelZone) has no Grow group; everything else is as before.

## The API (for the teacher's lab format)
`Xpera.api/Controllers/InsightsController.cs`, same sign-in headers as the others; sample calls at the bottom of `Xpera.api.http`:
`GET api/dashboard` (Admin) · `GET api/reports/{kind}?from=&to=` (Admin) · `GET/POST api/campaigns` (POST Admin) ·
`GET api/follow-ups` · `POST api/follow-ups/{id}/contact` (Admin, Staff). A Plan A store gets "comes with Plan B and C".

## Files (for "where is it in the code?")
- Domain: `entities/Campaign.cs`, `entities/CampaignTarget.cs`, `Retention.cs`, `Sale.Discount`, `StoreInfo.HasInsights`, `Choices.cs` (rules, rewards, reports)
- Database: `TenantCrmDbContext.cs`, migration `AddRetentionCampaigns`, `02` regenerated, new `08-sample-campaigns.sql`, `06` checks Lab 2, `setup.ps1` runs 08
- Data code: `StoreDb.Insights.cs` (dashboard), `StoreDb.Campaigns.cs` (campaigns, follow-ups, reward), `StoreDb.Reports.cs` (7 reports), `StoreDb.Money.cs` (reward at checkout, void frees it)
- UI: `Controls/Chart.cs`, `Controls/ChartCard.cs`, `Screens/DashboardScreen`, `CampaignsScreen`, `FollowUpsScreen`, `ReportsScreen`, `TabbedScreen.cs`, `ReportPrinter.cs`, Sales (reward button), `MainForm` (Grow menu, tabs)

## Quick check (5 minutes, signed in as `arcade.owner`)
1. You land on the **Dashboard**: 8 tiles and 6 graphs (line, stacked columns, donut, bars, columns, lollipop). Hover a mark to see its numbers. Switch dark mode.
1b. **Click** the "At risk" slice of the donut: the at-risk customers open in a pop-up. Click a month on the line: that month's receipts, with "Open the Sales report".
2. Retention status → **Win them back →** → the form opens with Reason = Retention status and "At risk" picked (note: "Picks 8 customers today") → Start campaign.
3. Campaigns › **Follow-ups** tab → ••• on a "Not told yet" row → Call · Will visit → the red dot goes down.
4. **Sales** → pick that customer → add an item → **Use reward** → total goes down → Save sale (Cash).
5. Campaigns tab: that campaign now shows "Came back 1" and sales.
6. **Reports** → Sales report → This month → the sale shows the discount → **Save as PDF** → it opens.
7. Sign in as `arcade.staff01`: Campaigns only (no Dashboard/Reports). Sign in as `arcade.cashier01`: no Grow group, but the reward shows at checkout.
8. Sign in as `owner` (PixelZone, Plan A): no Grow group at all.

## Likely questions
- **How many KPIs and graphs?** 8 KPIs (4 strategic + 4 for today) and 6 graphs, each a different chart type.
- **Why different chart types?** Each one fits its question: line for a trend, stacked columns for a mix over time, donut for shares of all customers, bars for a ranking, columns for how often each score happens, lollipop for comparing a few categories.
- **What happens when I click a graph?** It opens the records behind that number (drill-down), so the owner can see who and act on them.
- **Why are status and results not saved in the table?** They come from dates and sales. Storing them would mean two places saying the same thing, and they could disagree (not normalized).
- **Why does the reward work only once?** A coupon you can use forever is a discount, not a campaign. `RedeemedSaleId` is unique, so the database itself refuses a second use.
- **What if the customer is in two campaigns?** The checkout offers the one that saves them the most on that cart.
- **Why no SMS/email?** Out of scope (and costs money per message). Staff calls or texts from the store phone and records it, so the owner still sees who was told.
- **Why only Admin for dashboard and reports?** They show the whole store's money; cashiers and staff don't need it (UC-09/10 = Admin only).
- **How is the PDF made without a library?** Windows has a built-in printer called Microsoft Print to PDF; xpera prints the report to it into a file.
