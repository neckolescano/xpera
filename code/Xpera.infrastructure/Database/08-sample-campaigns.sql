/*  SAMPLE DATA ONLY (Lab 2). Run on each store database (Xpera_TenantA / B / C) AFTER Update-Database added the
    AddRetentionCampaigns migration (setup.ps1 runs it by itself after 07).
    The Dashboard, Campaigns, and Follow-ups are shown only to Plan B and C stores (Arcade Supply, Gaming Hub),
    but running it on TenantA does no harm.

    First, if the store has fewer than 20 ratings, about 35 sample ratings over the last 12 months (for the Satisfaction graph).
    Then three campaigns, dated around today, made by the store's Admin:
      1. Holiday win-back       (running)  reason: Retention status  → customers At risk (no visit in 60–119 days), 10% off
      2. Thank-you reward       (ended)    reason: Top customers     → the 10 biggest spenders, ₱500 off
      3. Sorry for the trouble  (running)  reason: Concerns by type  → customers with a complaint in the last 180 days, 15% off
    Staff already told some of the customers (Call / Text / In person) so Follow-ups has both told and not-told rows.
    "Came back" is not stored: the app works it out from the sales made while each campaign ran.
    Runs only when the store has no campaigns yet, so it is safe to run again.  */

SET NOCOUNT ON;

-- ---------- 0. more ratings, so the Satisfaction graph has something to show ----------
-- One rating after about 1 in 6 sales of the last 12 months (mostly 4–5 stars, a few low ones), only while the store
-- has fewer than 20 ratings. Each one is dated the day of the sale it was about.
IF (SELECT COUNT(*) FROM Feedback) < 20
BEGIN
    DECLARE @comments TABLE (Stars INT, k INT, Comment NVARCHAR(300));
    INSERT INTO @comments VALUES
        (5, 0, N'Fast service and the build runs great.'), (5, 1, N'Staff explained every part. Will be back.'),
        (5, 2, N'Best price in Davao for this GPU.'), (4, 0, N'Good store, a bit of a wait at the counter.'),
        (4, 1, N'Helpful staff, parking is hard.'), (4, 2, N'Nice selection of peripherals.'),
        (3, 0, N'Okay, but the item I wanted was not available.'), (3, 1, N'Average experience.'), (3, 2, N'Took long to test the parts.'),
        (2, 0, N'Waited a long time for my warranty claim.'), (2, 1, N'Price changed from what was posted online.'), (2, 2, N'Nobody called me back.'),
        (1, 0, N'Item was defective and the exchange took weeks.'), (1, 1, N'Rude at the counter.'), (1, 2, N'Not happy with the service.');

    INSERT INTO Feedback (FeedbackDate, CustomerId, Rating, Comment, IsActive, IsSynced)
    SELECT s.SaleDate, s.CustomerId, r.Stars,
           (SELECT Comment FROM @comments c WHERE c.Stars = r.Stars AND c.k = s.SaleId % 3), 1, 0
    FROM Sales s
    CROSS APPLY (SELECT CASE WHEN s.SaleId % 20 < 9 THEN 5 WHEN s.SaleId % 20 < 15 THEN 4 WHEN s.SaleId % 20 < 18 THEN 3
                             WHEN s.SaleId % 20 < 19 THEN 2 ELSE 1 END AS Stars) r
    WHERE s.IsVoided = 0 AND s.SaleDate >= DATEADD(MONTH, -12, CAST(GETDATE() AS DATE)) AND s.SaleId % 6 = 0
      AND NOT EXISTS (SELECT 1 FROM Feedback f WHERE f.CustomerId = s.CustomerId AND f.FeedbackDate = s.SaleDate);
    PRINT CONCAT('Sample ratings added: ', @@ROWCOUNT);
END

IF EXISTS (SELECT 1 FROM Campaigns)
BEGIN
    PRINT 'This store already has campaigns. Nothing added.';
    RETURN;
END

DECLARE @today DATE = CAST(GETDATE() AS DATE);
DECLARE @admin INT = (SELECT TOP 1 UserId FROM Users WHERE Role = N'Admin' ORDER BY UserId);
DECLARE @staff INT = ISNULL((SELECT TOP 1 UserId FROM Users WHERE Role = N'Staff' ORDER BY UserId), @admin);

-- ---------- 1. Holiday win-back (running) ----------
INSERT INTO Campaigns (Name, Kind, Reason, Goal, GoalCount, TargetRule, RewardType, RewardValue, StartsOn, EndsOn, CreatedById, CreatedOn)
VALUES (N'Holiday win-back', N'Promo', N'Retention status', N'Get 5 at-risk customers to buy again before Christmas', 5,
        N'At risk (no visit in 60–119 days)', N'Percent off', 10, DATEADD(DAY, -12, @today), DATEADD(DAY, 18, @today), @admin, DATEADD(DAY, -12, @today));
DECLARE @c1 INT = SCOPE_IDENTITY();

INSERT INTO CampaignTargets (CampaignId, CustomerId, AddedOn)
SELECT @c1, CustomerId, DATEADD(DAY, -12, @today)
FROM CustomerSummary
WHERE IsActive = 1 AND LastVisit IS NOT NULL
  AND DATEDIFF(DAY, LastVisit, DATEADD(DAY, -12, @today)) BETWEEN 60 AND 119;

-- ---------- 2. Thank-you reward (ended last week) ----------
INSERT INTO Campaigns (Name, Kind, Reason, Goal, GoalCount, TargetRule, RewardType, RewardValue, StartsOn, EndsOn, CreatedById, CreatedOn)
VALUES (N'Thank-you reward', N'Loyalty reward', N'Top customers', N'Thank our 10 best customers so they keep coming back', 6,
        N'Top 10 customers (by spending)', N'Peso off', 500, DATEADD(DAY, -45, @today), DATEADD(DAY, -8, @today), @admin, DATEADD(DAY, -45, @today));
DECLARE @c2 INT = SCOPE_IDENTITY();

INSERT INTO CampaignTargets (CampaignId, CustomerId, AddedOn)
SELECT TOP 10 @c2, CustomerId, DATEADD(DAY, -45, @today)
FROM CustomerSummary
WHERE IsActive = 1 AND Spent > 0
ORDER BY Spent DESC;

-- ---------- 3. Sorry for the trouble (running) ----------
INSERT INTO Campaigns (Name, Kind, Reason, Goal, GoalCount, TargetRule, RewardType, RewardValue, StartsOn, EndsOn, CreatedById, CreatedOn)
VALUES (N'Sorry for the trouble', N'Promo', N'Concerns by type', N'Win back customers who had a complaint or warranty claim', 3,
        N'Had a complaint', N'Percent off', 15, DATEADD(DAY, -5, @today), DATEADD(DAY, 25, @today), @admin, DATEADD(DAY, -5, @today));
DECLARE @c3 INT = SCOPE_IDENTITY();

INSERT INTO CampaignTargets (CampaignId, CustomerId, AddedOn)
SELECT DISTINCT @c3, k.CustomerId, DATEADD(DAY, -5, @today)
FROM Complaints k
JOIN Customers c ON c.CustomerId = k.CustomerId
WHERE k.IsActive = 1 AND c.IsActive = 1 AND k.ComplaintDate >= DATEADD(DAY, -180, @today);

-- ---------- Staff already told some of them ----------
-- Everyone in the ended campaign was told; about 2 in 3 of the running ones. Method and result vary.
UPDATE t SET
    ContactMethod = CASE t.CampaignTargetId % 3 WHEN 0 THEN N'Call' WHEN 1 THEN N'Text' ELSE N'In person' END,
    ContactResult = CASE t.CampaignTargetId % 5 WHEN 0 THEN N'No answer' WHEN 1 THEN N'Not interested' WHEN 2 THEN N'Interested' ELSE N'Will visit' END,
    ContactedOn = DATEADD(DAY, 1 + t.CampaignTargetId % 4, c.StartsOn),
    ContactedById = @staff
FROM CampaignTargets t
JOIN Campaigns c ON c.CampaignId = t.CampaignId
WHERE c.CampaignId = @c2 OR t.CampaignTargetId % 3 <> 0;

SELECT c.Name, c.StartsOn, c.EndsOn, COUNT(t.CampaignTargetId) AS Customers, SUM(CASE WHEN t.ContactMethod IS NULL THEN 0 ELSE 1 END) AS Told
FROM Campaigns c LEFT JOIN CampaignTargets t ON t.CampaignId = c.CampaignId
GROUP BY c.CampaignId, c.Name, c.StartsOn, c.EndsOn
ORDER BY c.CampaignId;
