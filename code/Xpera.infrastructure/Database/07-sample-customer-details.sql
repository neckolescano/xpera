/*  SAMPLE DATA ONLY. Run on each store database (Xpera_TenantA / B / C) AFTER Update-Database added the
    Lab1Cleanup migration (setup.ps1 runs it by itself after 03 and 04).

    1. Customers made before the new form have no email, birth date, sex, or address yet. This gives the sample
       customers believable ones (Davao addresses, ages 18 to 42, about 7 in 10 with an email).
    2. The migration turned every old cash sale into a Cash payment. Real stores take GCash, Maya, cards, and
       transfers too, so some of those sample payments get another method with a proper reference number.
    Only rows that are still empty / still the plain migrated Cash payment are touched, so it is safe to run again,
    and it never touches a customer or payment you entered yourself in the app.  */

SET NOCOUNT ON;

-- ---------- 1. customer details ----------
DECLARE @female TABLE (Name NVARCHAR(40) PRIMARY KEY);
INSERT INTO @female VALUES (N'Nina'), (N'Ria'), (N'Alyssa'), (N'Bea'), (N'Mika'), (N'Trish'), (N'Lara'), (N'Janine'), (N'Andrea'),
    (N'Sofia'), (N'Hannah'), (N'Patrice'), (N'Camille'), (N'Bianca'), (N'Erika'), (N'Kristine'), (N'Denise'), (N'Faith'),
    (N'Ella'), (N'Jessa'), (N'Maria'), (N'Joy');

DECLARE @places TABLE (k INT PRIMARY KEY, Place NVARCHAR(100));
INSERT INTO @places VALUES (0, N'Poblacion District, Davao City'), (1, N'Matina, Davao City'), (2, N'Buhangin, Davao City'),
    (3, N'Toril, Davao City'), (4, N'Lanang, Davao City'), (5, N'Bajada, Davao City'), (6, N'Agdao, Davao City'),
    (7, N'Talomo, Davao City'), (8, N'Panabo City, Davao del Norte'), (9, N'Tagum City, Davao del Norte');

UPDATE c SET
    Sex = CASE WHEN c.CustomerId % 13 = 0 THEN N'Prefer not to say'
               WHEN EXISTS (SELECT 1 FROM @female f WHERE f.Name = c.FirstName) THEN N'Female' ELSE N'Male' END,
    BirthDate = DATEADD(DAY, -((18 + (c.CustomerId * 7) % 25) * 365 + (c.CustomerId * 37) % 365), CAST(GETDATE() AS DATE)),
    Email = CASE WHEN c.CustomerId % 10 < 7
                 THEN LOWER(REPLACE(REPLACE(c.FirstName, N' ', N''), N'.', N'') + N'.' + REPLACE(c.LastName, N' ', N''))
                      + CASE c.CustomerId % 3 WHEN 0 THEN N'@gmail.com' WHEN 1 THEN N'@yahoo.com' ELSE N'@outlook.com' END
                 END,
    Address = CAST(100 + (c.CustomerId * 17) % 800 AS NVARCHAR(10)) + N' Purok ' + CAST(1 + c.CustomerId % 9 AS NVARCHAR(5)) + N', '
              + (SELECT Place FROM @places WHERE k = c.CustomerId % 10),
    IsSynced = 0
FROM Customers c
WHERE c.BirthDate IS NULL AND c.Sex IS NULL AND c.Address IS NULL;
PRINT CONCAT('Customers given sample details: ', @@ROWCOUNT);

-- ---------- 2. payment methods on the migrated checkout payments ----------
-- About half stay Cash (with a believable amount handed over), the rest are GCash, Maya, bank transfer, or card.
UPDATE p SET
    Method = m.Method,
    AmountReceived = CASE WHEN m.Method = N'Cash' THEN CEILING(p.Amount / 500.0) * 500 END,
    ReferenceNo = CASE m.Method
        WHEN N'GCash' THEN N'10' + RIGHT(N'00000000000' + CAST(p.PaymentId * 7919 % 100000000000 AS NVARCHAR(20)), 11)
        WHEN N'Maya'  THEN N'20' + RIGHT(N'00000000000' + CAST(p.PaymentId * 6271 % 100000000000 AS NVARCHAR(20)), 11)
        WHEN N'Bank transfer' THEN N'TRF' + RIGHT(N'0000000' + CAST(p.PaymentId * 811 % 10000000 AS NVARCHAR(10)), 7)
        WHEN N'Card'  THEN N'A' + RIGHT(N'00000' + CAST(p.PaymentId * 97 % 100000 AS NVARCHAR(10)), 5)
        END,
    PayerName = CASE WHEN m.Method IN (N'GCash', N'Maya', N'Bank transfer') THEN c.FirstName + N' ' + c.LastName END,
    BankName = CASE m.Method WHEN N'Bank transfer' THEN CASE p.PaymentId % 2 WHEN 0 THEN N'BDO' ELSE N'BPI' END
                             WHEN N'Card' THEN CASE p.PaymentId % 2 WHEN 0 THEN N'Visa' ELSE N'Mastercard' END END,
    CardLast4 = CASE WHEN m.Method = N'Card' THEN RIGHT(N'0000' + CAST(p.PaymentId * 37 % 10000 AS NVARCHAR(10)), 4) END,
    IsSynced = 0
FROM Payments p
JOIN Customers c ON c.CustomerId = p.CustomerId
CROSS APPLY (SELECT CASE WHEN p.PaymentId % 20 < 10 THEN N'Cash'
                         WHEN p.PaymentId % 20 < 15 THEN N'GCash'
                         WHEN p.PaymentId % 20 < 17 THEN N'Maya'
                         WHEN p.PaymentId % 20 < 18 THEN N'Bank transfer'
                         ELSE N'Card' END AS Method) m
WHERE p.SaleId IS NOT NULL AND p.Method = N'Cash' AND p.AmountReceived = p.Amount AND p.ReferenceNo IS NULL AND p.IsVoided = 0;
PRINT CONCAT('Checkout payments given a method: ', @@ROWCOUNT);

SELECT Method, COUNT(*) AS Payments FROM Payments GROUP BY Method ORDER BY COUNT(*) DESC;
