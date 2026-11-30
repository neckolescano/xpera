using System.Drawing.Printing;
using Xpera.Theme;

namespace Xpera
{
    // Prints a report (UC-10) on A4, or saves it as a PDF through Windows' own "Microsoft Print to PDF" printer,
    // so no PDF package is needed. Every page has the store, the report name and period, the table,
    // and "Page 1 of 3"; the totals come after the last row.
    // Units: printing draws in 1/100 of an inch (A4 = 827 × 1169).
    public static class ReportPrinter
    {
        private const string PdfPrinter = "Microsoft Print to PDF";

        // Opens Windows' print window (pick the printer, copies, pages), then prints. True if it printed.
        public static bool Print(Control owner, ReportTable report)
        {
            using PrintDocument document = Make(report);
            using PrintDialog dialog = new PrintDialog { Document = document, UseEXDialog = true, AllowSomePages = false };
            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
            document.Print();
            return true;
        }

        // Prints straight into a PDF file. Returns the problem, or null when it worked.
        public static string SavePdf(ReportTable report, string path)
        {
            if (!PrinterSettings.InstalledPrinters.Cast<string>().Contains(PdfPrinter))
                return "Windows' \"Microsoft Print to PDF\" is not turned on on this PC. Use Print… instead, or turn it on in Windows Features.";
            try
            {
                if (File.Exists(path)) File.Delete(path);
                using PrintDocument document = Make(report);
                document.PrinterSettings.PrinterName = PdfPrinter;
                document.PrinterSettings.PrintToFile = true;
                document.PrinterSettings.PrintFileName = path;
                document.PrintController = new StandardPrintController();   // no "Printing page 1…" box
                document.Print();
                return File.Exists(path) ? null : "The PDF was not made. Try Print… and pick Microsoft Print to PDF.";
            }
            catch (Exception ex)
            {
                return "The PDF could not be saved: " + ex.Message;
            }
        }

        private static PrintDocument Make(ReportTable report)
        {
            PrintDocument document = new PrintDocument { DocumentName = (Session.Store?.Name ?? "xpera") + " - " + report.Title };
            document.DefaultPageSettings.PaperSize = new PaperSize("A4", 827, 1169);
            document.DefaultPageSettings.Landscape = report.Columns.Length > 6;     // wide tables print sideways
            document.DefaultPageSettings.Margins = new Margins(50, 50, 50, 50);
            Layout layout = null;
            int page = 0;
            document.BeginPrint += (sender, e) => { page = 0; layout = null; };
            document.PrintPage += (sender, e) =>
            {
                layout ??= Plan(report, e.MarginBounds);
                DrawPage(e.Graphics, report, e.MarginBounds, layout, page);
                page++;
                e.HasMorePages = page < layout.Pages.Count;
            };
            return document;
        }

        // ---------- page plan: which rows go on which page ----------

        private const float RowHeight = 20, HeaderRowHeight = 24, FirstTop = 118, NextTop = 44, SummaryLine = 18, Footer = 26;

        private class Layout
        {
            public List<(int First, int Count)> Pages = new List<(int, int)>();
            public bool SummaryOnNewPage;
        }

        private static Layout Plan(ReportTable report, Rectangle area)
        {
            Layout layout = new Layout();
            int row = 0;
            bool first = true;
            do
            {
                float room = area.Height - (first ? FirstTop : NextTop) - HeaderRowHeight - Footer;
                int fits = Math.Max(1, (int)(room / RowHeight));
                int count = Math.Min(fits, report.Rows.Count - row);
                layout.Pages.Add((row, count));
                row += count;
                first = false;
            } while (row < report.Rows.Count);

            // The totals go under the last row if they fit, or on one more page.
            var last = layout.Pages[^1];
            float used = (layout.Pages.Count == 1 ? FirstTop : NextTop) + HeaderRowHeight + last.Count * RowHeight;
            float summary = 16 + report.Summary.Count * SummaryLine;
            if (used + summary > area.Height - Footer)
            {
                layout.Pages.Add((report.Rows.Count, 0));
                layout.SummaryOnNewPage = true;
            }
            return layout;
        }

        // ---------- drawing one page ----------

        private static void DrawPage(Graphics g, ReportTable report, Rectangle area, Layout layout, int page)
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Color ink = Color.FromArgb(18, 18, 18), muted = Color.FromArgb(113, 113, 113), line = Color.FromArgb(208, 208, 208);
            Color red = ColorTranslator.FromHtml("#F43F5E");
            Font title = Typography.Get(15f, Weight.SemiBold);
            Font body = Typography.Get(8.5f, Weight.Regular);
            Font bold = Typography.Get(8.5f, Weight.SemiBold);
            Font small = Typography.Get(7.5f, Weight.Regular);
            using SolidBrush inkBrush = new SolidBrush(ink), mutedBrush = new SolidBrush(muted), redBrush = new SolidBrush(red);
            using Pen linePen = new Pen(line, 1);
            StringFormat left = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
            StringFormat right = new StringFormat(left) { Alignment = StringAlignment.Far };

            float y = area.Top;
            string store = Session.Store == null ? "xpera" : Session.Store.Name + " · " + Session.Store.Branch;

            if (page == 0)
            {
                // The brand: a red bar and the wordmark, then the store, the report, the period, who made it.
                g.FillRectangle(redBrush, area.Left, y, 6, 40);
                g.DrawString("xpera", Typography.Get(11f, Weight.SemiBold), inkBrush, area.Left + 14, y - 2);
                g.DrawString(store, small, mutedBrush, area.Left + 14, y + 20);
                g.DrawString("Made " + DateTime.Now.ToString("MMM d, yyyy h:mm tt") + " by " + (Session.UserName ?? "—"), small, mutedBrush,
                    new RectangleF(area.Left, y + 20, area.Width, 16), new StringFormat { Alignment = StringAlignment.Far });
                y += 50;
                g.DrawString(report.Title, title, inkBrush, area.Left, y);
                g.DrawString(report.Period, bold, mutedBrush, new RectangleF(area.Left, y + 6, area.Width, 20), new StringFormat { Alignment = StringAlignment.Far });
                y += 30;
                g.DrawString(report.About, small, mutedBrush, new RectangleF(area.Left, y, area.Width, 30));
                y = area.Top + FirstTop;
            }
            else
            {
                g.DrawString(report.Title + " · " + report.Period, bold, inkBrush, area.Left, y);
                g.DrawString(store, small, mutedBrush, new RectangleF(area.Left, y, area.Width, 16), new StringFormat { Alignment = StringAlignment.Far });
                y = area.Top + NextTop;
            }

            // Column positions from the report's widths.
            float[] widths = report.Widths.Length == report.Columns.Length ? report.Widths : report.Columns.Select(_ => 1f / report.Columns.Length).ToArray();
            float total = widths.Sum();
            float[] x = new float[widths.Length + 1];
            x[0] = area.Left;
            for (int i = 0; i < widths.Length; i++) x[i + 1] = x[i] + area.Width * widths[i] / total;

            var (firstRow, count) = layout.Pages[page];
            if (count > 0 || (page == 0 && report.Rows.Count == 0))
            {
                // Table header: bold names, a line under them.
                for (int i = 0; i < report.Columns.Length; i++)
                    g.DrawString(report.Columns[i], bold, mutedBrush, new RectangleF(x[i] + 4, y, x[i + 1] - x[i] - 8, HeaderRowHeight), report.RightAligned[i] ? right : left);
                y += HeaderRowHeight;
                g.DrawLine(new Pen(ink, 1.2f), area.Left, y, area.Right, y);

                if (report.Rows.Count == 0)
                {
                    g.DrawString("Nothing in this period.", body, mutedBrush, area.Left + 4, y + 6);
                    y += RowHeight;
                }
                for (int r = firstRow; r < firstRow + count; r++)
                {
                    string[] row = report.Rows[r];
                    bool voided = row.Contains("Voided");
                    for (int i = 0; i < row.Length && i < report.Columns.Length; i++)
                        g.DrawString(row[i], body, voided ? mutedBrush : inkBrush, new RectangleF(x[i] + 4, y, x[i + 1] - x[i] - 8, RowHeight), report.RightAligned[i] ? right : left);
                    y += RowHeight;
                    g.DrawLine(linePen, area.Left, y, area.Right, y);
                }
            }

            // The totals after the last row, right-aligned like a receipt.
            if (page == layout.Pages.Count - 1)
            {
                y += 16;
                float labelLeft = area.Right - 330;
                foreach ((string label, string value) in report.Summary)
                {
                    bool last = label == report.Summary[^1].Label;
                    g.DrawString(label, last ? bold : body, last ? inkBrush : mutedBrush, new RectangleF(labelLeft, y, 200, SummaryLine), left);
                    g.DrawString(value, last ? bold : body, inkBrush, new RectangleF(labelLeft + 200, y, 130, SummaryLine), right);
                    y += SummaryLine;
                }
            }

            // Footer on every page.
            float footer = area.Bottom - 14;
            g.DrawLine(linePen, area.Left, footer - 4, area.Right, footer - 4);
            g.DrawString("xpera CRM · " + store, small, mutedBrush, area.Left, footer);
            g.DrawString("Page " + (page + 1) + " of " + layout.Pages.Count, small, mutedBrush,
                new RectangleF(area.Left, footer, area.Width, 14), new StringFormat { Alignment = StringAlignment.Far });
        }
    }
}
