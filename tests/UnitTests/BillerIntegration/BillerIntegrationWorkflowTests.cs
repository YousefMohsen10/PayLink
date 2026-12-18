using System.Security.Cryptography;
using System.Text;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.DTOs;
using PayLink.Modules.BillerIntegration.Application.Services;
using PayLink.Modules.BillerIntegration.Domain.Entities;
using PayLink.Modules.BillerIntegration.Infrastructure.Adapters;
using Xunit;

namespace PayLink.UnitTests.BillerIntegration;

public sealed class BillerIntegrationWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Unknown_gateway_outcome_schedules_exactly_three_status_requeries_HC2()
    {
        var repository = new InMemoryRepository();
        var gateway = new BillerGatewayService([new FakeAdapter(BillerPaymentStatus.Unknown)], repository, new FixedClock());

        var result = await gateway.PayAsync(new BillerPaymentRequest("ELECTROCO", "ELEC-BILL", "PLK-UNKNOWN", 350m, new Dictionary<string, string>()));

        Assert.True(result.Succeeded);
        var transaction = Assert.Single(repository.Transactions);
        Assert.Equal(BillerTransactionStatus.Unknown, transaction.Status);
        Assert.Equal([1, 2, 3], transaction.RetrySchedules.Select(schedule => schedule.AttemptNumber).ToArray());
        Assert.Equal([1d, 5d, 15d], transaction.RetrySchedules.Select(schedule => (schedule.ScheduledAtUtc - Now.UtcDateTime).TotalMinutes).ToArray());
    }

    [Fact]
    public async Task Duplicate_signed_TopUpNet_callback_is_logged_once_and_marked_duplicate_HC6()
    {
        const string secret = "unit-test-secret";
        const string payload = "{\"status\":\"success\"}";
        var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload)));
        var repository = new InMemoryRepository();
        var service = new TopUpNetCallbackService(repository, new FixedClock(), new TopUpNetCallbackOptions { SigningSecret = secret });
        var command = new TopUpNetCallbackCommand("PLK-CB", "callback-1", "success", "TOP-1", null, payload, signature);

        var first = await service.ProcessAsync(command);
        var duplicate = await service.ProcessAsync(command);

        Assert.True(first.Accepted);
        Assert.False(first.IsDuplicate);
        Assert.True(duplicate.Accepted);
        Assert.True(duplicate.IsDuplicate);
        Assert.Single(repository.Callbacks);
    }

    [Fact]
    public async Task ElectroCo_v2_uses_renamed_fields_piasters_and_hmac_signature_HC8()
    {
        var handler = new RecordingHandler("{\"status\":\"completed\",\"reference\":\"EC2-1\"}");
        var adapter = new ElectroCoV2Adapter(new HttpClient(handler) { BaseAddress = new Uri("https://electroco.test") }, "v2-secret");

        var result = await adapter.PayAsync(new BillerPaymentRequest("ELECTROCO", "ELEC-BILL", "PLK-V2", 12.34m, new Dictionary<string, string> { ["meterNumber"] = "123456" }));

        Assert.Equal(BillerPaymentStatus.Completed, result.Status);
        Assert.Contains("amount_piasters\":1234", handler.Body);
        Assert.Contains("meter_id\":\"123456", handler.Body);
        Assert.True(handler.Request!.Headers.Contains("X-ElectroCo-Signature"));
    }

    [Fact]
    public async Task AquaCo_soap_refusal_maps_to_definitive_failed_outcome_HC3()
    {
        const string soap = "<Envelope><Body><PayResponse><Status>rejected</Status><Reference>AQ-9</Reference><Message>Overpayment</Message></PayResponse></Body></Envelope>";
        var adapter = new AquaCoAdapter(new HttpClient(new RecordingHandler(soap)) { BaseAddress = new Uri("https://aquaco.test") });

        var result = await adapter.PayAsync(new BillerPaymentRequest("AQUACO", "WATER-BILL", "PLK-AQ", 120m, new Dictionary<string, string> { ["accountNumber"] = "ACC-1" }));

        Assert.Equal(BillerPaymentStatus.Failed, result.Status);
        Assert.Equal("AQ-9", result.BillerReference);
    }

    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => Now;
    }

    private sealed class FakeAdapter(BillerPaymentStatus outcome) : IBillerAdapter
    {
        public string BillerCode => "ELECTROCO";
        public Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default) => Task.FromResult(new BillerPaymentResult(outcome, null, "test"));
        public Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default) => Task.FromResult(outcome);
    }

    private sealed class InMemoryRepository : IBillerIntegrationRepository
    {
        public List<BillerTransaction> Transactions { get; } = [];
        public List<BillerCallbackLog> Callbacks { get; } = [];

        public Task<BillerTransaction?> GetTransactionAsync(string paymentReference, CancellationToken cancellationToken = default) => Task.FromResult(Transactions.FirstOrDefault(transaction => transaction.PaymentReference == paymentReference));
        public Task<BillerCallbackLog?> GetCallbackAsync(string billerCode, string paymentReference, string externalCallbackId, CancellationToken cancellationToken = default) => Task.FromResult(Callbacks.FirstOrDefault(callback => callback.BillerCode == billerCode && callback.PaymentReference == paymentReference && callback.ExternalCallbackId == externalCallbackId));
        public Task<IReadOnlyList<BillerRetrySchedule>> GetDueRetriesAsync(DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BillerRetrySchedule>>([]);
        public Task AddTransactionAsync(BillerTransaction transaction, CancellationToken cancellationToken = default) { Transactions.Add(transaction); return Task.CompletedTask; }
        public Task AddCallbackAsync(BillerCallbackLog callback, CancellationToken cancellationToken = default) { Callbacks.Add(callback); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RecordingHandler(string responseJson) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(responseJson, Encoding.UTF8, "application/json") };
        }
    }
}
