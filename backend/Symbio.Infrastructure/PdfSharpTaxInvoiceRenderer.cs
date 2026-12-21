using System.Globalization;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using Symbio.Core.Models;
using Symbio.Core.Repositories;

namespace Symbio.Infrastructure;

public sealed class PdfSharpTaxInvoiceRenderer : ITaxInvoiceRenderer
{
    private const double Margin = 50;

    private static readonly XColor Accent = XColor.FromArgb(11, 79, 127);
    private static readonly XColor Muted = XColor.FromArgb(88, 99, 117);
    private static readonly XColor Rule = XColor.FromArgb(221, 227, 238);

    static PdfSharpTaxInvoiceRenderer()
    {
        if (GlobalFontSettings.FontResolver is not EmbeddedFontResolver)
        {
            GlobalFontSettings.FontResolver = new EmbeddedFontResolver();
        }
    }

    public string ContentType => "application/pdf";

    public byte[] Render(TaxInvoiceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        using var pdf = new PdfDocument();
        pdf.Info.Title = $"{document.Title} {document.InvoiceNumber}";
        pdf.Info.Creator = "Symbio Hub";

        var page = pdf.AddPage();
        page.Size = PageSize.A4;

        using (var gfx = XGraphics.FromPdfPage(page))
        {
            Draw(gfx, page.Width.Point, document);
        }

        using var output = new MemoryStream();
        pdf.Save(output, false);
        return output.ToArray();
    }

    private static void Draw(XGraphics gfx, double pageWidth, TaxInvoiceDocument document)
    {
        var titleFont = Font(22, bold: true);
        var headingFont = Font(10, bold: true);
        var bodyFont = Font(10);
        var smallFont = Font(8.5);
        var accentBrush = new XSolidBrush(Accent);
        var mutedBrush = new XSolidBrush(Muted);
        var rulePen = new XPen(Rule, 0.75);
        var contentWidth = pageWidth - (Margin * 2);
        var rightColumnX = Margin + (contentWidth / 2) + 10;
        var columnWidth = (contentWidth / 2) - 10;

        var y = Margin;
        gfx.DrawString(document.Title.ToUpperInvariant(), titleFont, accentBrush, new XRect(Margin, y, columnWidth, 28), XStringFormats.TopLeft);

        var meta = new[]
        {
            ("Invoice number", document.InvoiceNumber),
            ("Issue date", document.IssuedAtUtc.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)),
            ("Status", document.Status)
        };
        var metaY = y;
        foreach (var (label, value) in meta)
        {
            gfx.DrawString(label, smallFont, mutedBrush, new XRect(rightColumnX, metaY, columnWidth, 12), XStringFormats.TopLeft);
            gfx.DrawString(value, bodyFont, XBrushes.Black, new XRect(rightColumnX + 90, metaY, columnWidth - 90, 12), XStringFormats.TopLeft);
            metaY += 15;
        }

        y = Math.Max(y + 40, metaY) + 15;
        gfx.DrawLine(rulePen, Margin, y, pageWidth - Margin, y);
        y += 15;

        var supplierBottom = DrawParty(gfx, "From (supplier)", document.Supplier, Margin, y, columnWidth, headingFont, bodyFont, mutedBrush);
        var recipientBottom = DrawParty(gfx, "Bill to", document.Recipient, rightColumnX, y, columnWidth, headingFont, bodyFont, mutedBrush);
        y = Math.Max(supplierBottom, recipientBottom) + 20;

        var amountX = pageWidth - Margin - 150;
        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(244, 247, 251)), Margin, y, contentWidth, 22);
        gfx.DrawString("Description", headingFont, accentBrush, new XRect(Margin + 8, y + 5, amountX - Margin - 16, 14), XStringFormats.TopLeft);
        gfx.DrawString(document.IsTaxInvoice ? "Amount (incl. GST)" : "Amount", headingFont, accentBrush, new XRect(amountX, y + 5, 142, 14), XStringFormats.TopRight);
        y += 28;

        foreach (var line in document.Lines)
        {
            var formatter = new XTextFormatter(gfx);
            formatter.DrawString(line.Description, bodyFont, XBrushes.Black, new XRect(Margin + 8, y, amountX - Margin - 24, 28), XStringFormats.TopLeft);
            gfx.DrawString(Money(document.Currency, line.AmountIncludingGst), bodyFont, XBrushes.Black, new XRect(amountX, y, 142, 14), XStringFormats.TopRight);
            y += 30;
            gfx.DrawLine(rulePen, Margin, y, pageWidth - Margin, y);
            y += 8;
        }

        var totals = document.IsTaxInvoice
            ? new[]
            {
                ("Subtotal (excl. GST)", document.TotalExcludingGst, false),
                ("GST", document.GstAmount, false),
                ("Total (incl. GST)", document.TotalIncludingGst, true)
            }
            : new[] { ("Total", document.TotalIncludingGst, true) };

        foreach (var (label, amount, emphasise) in totals)
        {
            var font = emphasise ? headingFont : bodyFont;
            gfx.DrawString(label, font, emphasise ? accentBrush : mutedBrush, new XRect(amountX - 150, y, 150, 14), XStringFormats.TopRight);
            gfx.DrawString(Money(document.Currency, amount), font, XBrushes.Black, new XRect(amountX, y, 142, 14), XStringFormats.TopRight);
            y += 17;
        }

        y += 18;
        gfx.DrawString("Payment", headingFont, accentBrush, new XRect(Margin, y, contentWidth, 14), XStringFormats.TopLeft);
        y += 16;
        gfx.DrawString($"Project {document.ProjectId}, milestone {document.MilestoneId}", bodyFont, XBrushes.Black, new XRect(Margin, y, contentWidth, 14), XStringFormats.TopLeft);
        y += 14;
        gfx.DrawString($"Settled via {document.PaymentProvider}, reference {document.PaymentReference}", bodyFont, XBrushes.Black, new XRect(Margin, y, contentWidth, 14), XStringFormats.TopLeft);
        y += 28;

        var noticeFormatter = new XTextFormatter(gfx);
        var noticeLineHeight = smallFont.GetHeight();
        foreach (var notice in document.Notices)
        {
            var lineCount = Math.Max(1, (int)Math.Ceiling(gfx.MeasureString(notice, smallFont).Width / (contentWidth - 20)));
            var noticeHeight = lineCount * noticeLineHeight;
            noticeFormatter.DrawString(notice, smallFont, mutedBrush, new XRect(Margin, y, contentWidth, noticeHeight + 2), XStringFormats.TopLeft);
            y += noticeHeight + 10;
        }
    }

    private static double DrawParty(XGraphics gfx, string heading, TaxInvoiceParty party, double x, double y, double width, XFont headingFont, XFont bodyFont, XBrush mutedBrush)
    {
        gfx.DrawString(heading, headingFont, new XSolidBrush(Accent), new XRect(x, y, width, 14), XStringFormats.TopLeft);
        y += 17;

        var rows = new List<(string Text, XBrush Brush)>
        {
            (string.IsNullOrWhiteSpace(party.Name) ? "Name not recorded" : party.Name, XBrushes.Black),
            (party.BusinessIdentifier is null ? "ABN not recorded" : $"ABN {party.BusinessIdentifier}", party.BusinessIdentifier is null ? mutedBrush : XBrushes.Black)
        };

        if (!string.IsNullOrWhiteSpace(party.Email))
        {
            rows.Add((party.Email, mutedBrush));
        }

        foreach (var (text, brush) in rows)
        {
            gfx.DrawString(text, bodyFont, brush, new XRect(x, y, width, 14), XStringFormats.TopLeft);
            y += 14;
        }

        return y;
    }

    private static XFont Font(double size, bool bold = false)
        => new(EmbeddedFontResolver.FamilyName, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    private static string Money(string currency, decimal amount)
        => $"{currency} {amount.ToString("N2", CultureInfo.InvariantCulture)}";
}
