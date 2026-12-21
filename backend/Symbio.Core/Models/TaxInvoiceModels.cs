namespace Symbio.Core.Models;

public sealed class TaxInvoiceParty
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? BusinessIdentifier { get; set; }
}

public sealed class TaxInvoiceComposeRequest
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
    public string ProjectId { get; set; } = string.Empty;
    public string ProjectTitle { get; set; } = string.Empty;
    public string MilestoneId { get; set; } = string.Empty;
    public TaxInvoiceParty Supplier { get; set; } = new();
    public TaxInvoiceParty Recipient { get; set; } = new();
    public decimal TotalIncludingGst { get; set; }
    public decimal PlatformFeeAmount { get; set; }
    public string Currency { get; set; } = "AUD";
    public string Status { get; set; } = string.Empty;
    public string PaymentProvider { get; set; } = string.Empty;
    public string PaymentReference { get; set; } = string.Empty;
}

public sealed class TaxInvoiceLine
{
    public string Description { get; set; } = string.Empty;
    public decimal AmountIncludingGst { get; set; }
}

// Deliberately carries only tokenised payment references; bank account details have no place in this model.
public sealed class TaxInvoiceDocument
{
    public bool IsTaxInvoice { get; set; }
    public string Title { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
    public string ProjectId { get; set; } = string.Empty;
    public string MilestoneId { get; set; } = string.Empty;
    public TaxInvoiceParty Supplier { get; set; } = new();
    public TaxInvoiceParty Recipient { get; set; } = new();
    public IReadOnlyList<TaxInvoiceLine> Lines { get; set; } = Array.Empty<TaxInvoiceLine>();
    public string Currency { get; set; } = "AUD";
    public decimal TotalIncludingGst { get; set; }
    public decimal GstAmount { get; set; }
    public decimal TotalExcludingGst { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentProvider { get; set; } = string.Empty;
    public string PaymentReference { get; set; } = string.Empty;
    public IReadOnlyList<string> Notices { get; set; } = Array.Empty<string>();
}
