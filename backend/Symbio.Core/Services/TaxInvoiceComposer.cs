using Symbio.Core.Models;

namespace Symbio.Core.Services;

public class TaxInvoiceComposer : ITaxInvoiceComposer
{
    // Australian GST is 10% of the GST-exclusive price, i.e. one-eleventh of a GST-inclusive amount.
    private const decimal GstInclusiveDivisor = 11m;

    public TaxInvoiceDocument Compose(TaxInvoiceComposeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TotalIncludingGst <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Invoice total must be greater than zero.");
        }

        if (request.PlatformFeeAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Platform fee cannot be negative.");
        }

        var total = Math.Round(request.TotalIncludingGst, 2, MidpointRounding.AwayFromZero);
        var supplierAbn = NormaliseAbn(request.Supplier.BusinessIdentifier);
        var recipientAbn = NormaliseAbn(request.Recipient.BusinessIdentifier);
        var isTaxInvoice = supplierAbn != null;
        var gst = isTaxInvoice ? Math.Round(total / GstInclusiveDivisor, 2, MidpointRounding.AwayFromZero) : 0m;

        var notices = new List<string>();
        if (isTaxInvoice)
        {
            notices.Add("GST is calculated at 10% of the GST-inclusive total and assumes the supplier is registered for GST.");
        }
        else
        {
            notices.Add("The supplier's ABN is not recorded, so this document is not a tax invoice and no GST is shown.");
        }

        if (request.PlatformFeeAmount > 0)
        {
            var fee = request.PlatformFeeAmount.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
            notices.Add($"The milestone payment also included a platform processing fee of {request.Currency} {fee}. It is a separate supply by the platform and is not part of this invoice.");
        }

        notices.Add("Generated from sandbox settlement data. Confirm tax invoice requirements with your accountant before relying on this document.");

        var description = string.IsNullOrWhiteSpace(request.ProjectTitle)
            ? $"Milestone {request.MilestoneId} services"
            : $"Milestone {request.MilestoneId} services - {request.ProjectTitle.Trim()}";

        return new TaxInvoiceDocument
        {
            IsTaxInvoice = isTaxInvoice,
            Title = isTaxInvoice ? "Tax invoice" : "Invoice",
            InvoiceNumber = request.InvoiceNumber,
            IssuedAtUtc = request.IssuedAtUtc,
            ProjectId = request.ProjectId,
            MilestoneId = request.MilestoneId,
            Supplier = CopyParty(request.Supplier, supplierAbn),
            Recipient = CopyParty(request.Recipient, recipientAbn),
            Lines = new[] { new TaxInvoiceLine { Description = description, AmountIncludingGst = total } },
            Currency = request.Currency,
            TotalIncludingGst = total,
            GstAmount = gst,
            TotalExcludingGst = total - gst,
            Status = request.Status,
            PaymentProvider = request.PaymentProvider,
            PaymentReference = request.PaymentReference,
            Notices = notices
        };
    }

    // Format-level check only, matching the platform's current business identity checks; no registry lookup.
    public static string? NormaliseAbn(string? businessIdentifier)
    {
        if (string.IsNullOrWhiteSpace(businessIdentifier))
        {
            return null;
        }

        var compact = string.Concat(businessIdentifier.Where(ch => !char.IsWhiteSpace(ch)));
        if (compact.StartsWith("ABN", StringComparison.OrdinalIgnoreCase))
        {
            compact = compact[3..];
        }

        if (compact.Length != 11 || !compact.All(char.IsAsciiDigit))
        {
            return null;
        }

        return $"{compact[..2]} {compact[2..5]} {compact[5..8]} {compact[8..]}";
    }

    private static TaxInvoiceParty CopyParty(TaxInvoiceParty party, string? abn) => new()
    {
        Name = party.Name,
        Email = party.Email,
        BusinessIdentifier = abn
    };
}
