using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Symbio.API.Data;
using Symbio.API.Models;
using Symbio.Core.Models;
using Symbio.Core.Repositories;
using Symbio.Core.Services;
using Symbio.Infrastructure;
using Xunit;

namespace Symbio.API.Tests;

public class AccountingInvoiceFlowTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;

    public AccountingInvoiceFlowTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Sme_Invoices_Returns_Accounting_Feed()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SymbioDbContext>();
            db.AccountingInvoices.Add(new AccountingInvoiceRecord
            {
                ProjectId = "demo-project-epic9-1",
                MilestoneId = "M-1",
                ClientEmail = "sme@example.com",
                Provider = "Pinch",
                ProviderInvoiceId = "inv_test_001",
                InvoiceNumber = "SMB-20260725-00001",
                Status = "Issued",
                TotalAmount = 7500m,
                Currency = "AUD",
                LedgerPayloadJson = "{}",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
            db.ProjectPaymentStateRecords.Add(new ProjectPaymentStateRecord
            {
                ProjectId = "demo-project-epic9-1",
                State = "EscrowLocked",
                GrossAmount = 7500m,
                PlatformFeeAmount = 750m,
                ContractorAmount = 6750m,
                Currency = "AUD",
                UpdatedAtUtc = DateTime.UtcNow
            });
            db.SaveChanges();
        }

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Email", "sme@example.com");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SME");

        var response = await client.GetAsync("/api/payments/sme/invoices");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("count").GetInt32() >= 1);
    }

    [Fact]
    public async Task Accounting_Webhook_Paid_Updates_Invoice_And_Payment_State()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SymbioDbContext>();
            db.AccountingInvoices.Add(new AccountingInvoiceRecord
            {
                ProjectId = "demo-project-epic9-2",
                MilestoneId = "M-2",
                ClientEmail = "sme@example.com",
                Provider = "Pinch",
                ProviderInvoiceId = "inv_paid_002",
                InvoiceNumber = "SMB-20260725-00002",
                Status = "Issued",
                TotalAmount = 9200m,
                Currency = "AUD",
                LedgerPayloadJson = "{}",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
            db.ProjectPaymentStateRecords.Add(new ProjectPaymentStateRecord
            {
                ProjectId = "demo-project-epic9-2",
                State = "EscrowLocked",
                GrossAmount = 9200m,
                PlatformFeeAmount = 920m,
                ContractorAmount = 8280m,
                Currency = "AUD",
                UpdatedAtUtc = DateTime.UtcNow
            });
            db.SaveChanges();
        }

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/webhooks/accounting-invoices", new
        {
            provider = "Xero",
            providerInvoiceId = "inv_paid_002",
            status = "Paid"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scopeAssert = _factory.Services.CreateScope();
        var dbAssert = scopeAssert.ServiceProvider.GetRequiredService<SymbioDbContext>();
        var invoice = dbAssert.AccountingInvoices.First(item => item.ProviderInvoiceId == "inv_paid_002");
        var state = dbAssert.ProjectPaymentStateRecords.First(item => item.ProjectId == "demo-project-epic9-2");

        Assert.Equal("Paid", invoice.Status);
        Assert.Equal("Paid", state.State);
    }

    [Theory]
    [InlineData(7500, 681.82, 6818.18)]
    [InlineData(1100, 100, 1000)]
    [InlineData(0.05, 0, 0.05)]
    [InlineData(333.33, 30.30, 303.03)]
    public void Composer_Calculates_Gst_From_Inclusive_Total(decimal total, decimal expectedGst, decimal expectedExcl)
    {
        var document = new TaxInvoiceComposer().Compose(ComposeRequest(total, "ABN 51 824 753 556"));

        Assert.True(document.IsTaxInvoice);
        Assert.Equal("Tax invoice", document.Title);
        Assert.Equal(expectedGst, document.GstAmount);
        Assert.Equal(expectedExcl, document.TotalExcludingGst);
        Assert.Equal(total, document.GstAmount + document.TotalExcludingGst);
        Assert.Equal(total, Assert.Single(document.Lines).AmountIncludingGst);
        Assert.Equal("51 824 753 556", document.Supplier.BusinessIdentifier);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABN 1234")]
    [InlineData("51824753556X")]
    public void Composer_Without_Valid_Supplier_Abn_Issues_Plain_Invoice_Without_Gst(string? supplierAbn)
    {
        var document = new TaxInvoiceComposer().Compose(ComposeRequest(7500m, supplierAbn));

        Assert.False(document.IsTaxInvoice);
        Assert.Equal("Invoice", document.Title);
        Assert.Equal(0m, document.GstAmount);
        Assert.Equal(7500m, document.TotalExcludingGst);
        Assert.Null(document.Supplier.BusinessIdentifier);
        Assert.Contains(document.Notices, notice => notice.Contains("not a tax invoice", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Composer_Rejects_Non_Positive_Totals(decimal total)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TaxInvoiceComposer().Compose(ComposeRequest(total, "51824753556")));
    }

    [Fact]
    public void Renderer_Produces_Pdf_For_Tax_Invoice()
    {
        var document = new TaxInvoiceComposer().Compose(ComposeRequest(7500m, "51824753556"));

        var bytes = new PdfSharpTaxInvoiceRenderer().Render(document);

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task Sme_Downloads_Pdf_For_Own_Settled_Invoice()
    {
        SeedInvoice("demo-project-pdf-1", "inv_pdf_001", "SMB-PDF-00001", "sme@example.com", "Issued");

        using var client = CreateSmeClient(_factory, "sme@example.com");
        var response = await client.GetAsync("/api/payments/sme/invoices/inv_pdf_001/pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("SMB-PDF-00001.pdf", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task Sme_Cannot_Download_Another_Smes_Invoice()
    {
        SeedInvoice("demo-project-pdf-2", "inv_pdf_002", "SMB-PDF-00002", "sme@example.com", "Issued");

        using var client = CreateSmeClient(_factory, "sme-two@example.com");
        var response = await client.GetAsync("/api/payments/sme/invoices/inv_pdf_002/pdf");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unsettled_Invoice_Has_No_Tax_Invoice()
    {
        SeedInvoice("demo-project-pdf-3", "inv_pdf_003", "SMB-PDF-00003", "sme@example.com", "Voided");

        using var client = CreateSmeClient(_factory, "sme@example.com");
        var response = await client.GetAsync("/api/payments/sme/invoices/inv_pdf_003/pdf");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Tax_Invoice_Uses_Agreement_Expert_As_Supplier_And_Excludes_Bank_Details()
    {
        const string projectId = "demo-project-pdf-4";
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SymbioDbContext>();
            var supplier = new User
            {
                Email = "abn-expert@example.com",
                Role = "Expert",
                CompanyName = "Ridge Line Software",
                BusinessIdentifier = "ABN 51 824 753 556",
                IsActive = true
            };
            db.Users.Add(supplier);
            db.SaveChanges();

            db.Agreements.Add(new AgreementRecord
            {
                ProjectId = projectId,
                ProjectTitle = "Booking portal",
                MilestoneId = "M-4",
                SmeEmail = "sme@example.com",
                ExpertUserId = supplier.Id,
                ExpertEmail = supplier.Email,
                Amount = 2200m,
                Status = "Active"
            });
            db.PaymentPreApprovals.Add(new PaymentPreApprovalRecord
            {
                ProjectId = projectId,
                MilestoneId = "M-4",
                ClientEmail = "sme@example.com",
                Amount = 2200m,
                BsbMasked = "062-***",
                AccountNumberMasked = "*****678",
                ProviderPreApprovalId = "pa_pdf_004",
                Status = "Approved"
            });
            db.SaveChanges();
        }

        SeedInvoice(projectId, "inv_pdf_004", "SMB-PDF-00004", "sme@example.com", "Paid", totalAmount: 2200m, milestoneId: "M-4");

        var renderer = new CapturingTaxInvoiceRenderer();
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITaxInvoiceRenderer>();
            services.AddSingleton<ITaxInvoiceRenderer>(renderer);
        }));

        using var client = CreateSmeClient(factory, "sme@example.com");
        var response = await client.GetAsync("/api/payments/sme/invoices/inv_pdf_004/pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = Assert.IsType<TaxInvoiceDocument>(renderer.LastDocument);
        Assert.True(document.IsTaxInvoice);
        Assert.Equal("Ridge Line Software", document.Supplier.Name);
        Assert.Equal("51 824 753 556", document.Supplier.BusinessIdentifier);
        Assert.Equal(1980m, document.TotalIncludingGst);
        Assert.Equal(180m, document.GstAmount);
        Assert.Contains("Booking portal", Assert.Single(document.Lines).Description);
        Assert.Contains(document.Notices, notice => notice.Contains("platform processing fee of AUD 220.00", StringComparison.Ordinal));

        var serialized = JsonSerializer.Serialize(document);
        Assert.DoesNotContain("062-***", serialized);
        Assert.DoesNotContain("*****678", serialized);
        Assert.DoesNotContain("pa_pdf_004", serialized);
    }

    private static TaxInvoiceComposeRequest ComposeRequest(decimal total, string? supplierAbn) => new()
    {
        InvoiceNumber = "SMB-TEST-1",
        IssuedAtUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        ProjectId = "project-1",
        ProjectTitle = "Website refresh",
        MilestoneId = "M-1",
        Supplier = new TaxInvoiceParty { Name = "Expert Pty Ltd", Email = "expert@example.com", BusinessIdentifier = supplierAbn },
        Recipient = new TaxInvoiceParty { Name = "SME Pty Ltd", Email = "sme@example.com" },
        TotalIncludingGst = total,
        Currency = "AUD",
        Status = "Paid",
        PaymentProvider = "Pinch",
        PaymentReference = "inv_test"
    };

    private void SeedInvoice(string projectId, string providerInvoiceId, string invoiceNumber, string clientEmail, string status, decimal totalAmount = 7500m, string milestoneId = "M-1")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SymbioDbContext>();
        db.AccountingInvoices.Add(new AccountingInvoiceRecord
        {
            ProjectId = projectId,
            MilestoneId = milestoneId,
            ClientEmail = clientEmail,
            Provider = "Pinch",
            ProviderInvoiceId = providerInvoiceId,
            InvoiceNumber = invoiceNumber,
            Status = status,
            TotalAmount = totalAmount,
            Currency = "AUD",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        db.SaveChanges();
    }

    private static HttpClient CreateSmeClient(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, string email)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        client.DefaultRequestHeaders.Add("X-Test-Role", "SME");
        return client;
    }

    private sealed class CapturingTaxInvoiceRenderer : ITaxInvoiceRenderer
    {
        public TaxInvoiceDocument? LastDocument { get; private set; }

        public string ContentType => "application/pdf";

        public byte[] Render(TaxInvoiceDocument document)
        {
            LastDocument = document;
            return Encoding.ASCII.GetBytes("%PDF-test");
        }
    }
}
