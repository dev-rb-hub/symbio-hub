using Symbio.Core.Models;

namespace Symbio.Core.Repositories;

public interface ITaxInvoiceRenderer
{
    string ContentType { get; }

    byte[] Render(TaxInvoiceDocument document);
}
