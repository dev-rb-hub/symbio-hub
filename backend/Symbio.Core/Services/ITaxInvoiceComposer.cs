using Symbio.Core.Models;

namespace Symbio.Core.Services;

public interface ITaxInvoiceComposer
{
    TaxInvoiceDocument Compose(TaxInvoiceComposeRequest request);
}
