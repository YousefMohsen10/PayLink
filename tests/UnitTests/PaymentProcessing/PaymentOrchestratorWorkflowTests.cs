using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using Xunit;
using Harness = PayLink.UnitTests.PaymentProcessing.PaymentStateMachineAndIdempotencyTests.OrchestratorTestHarness;

namespace PayLink.UnitTests.PaymentProcessing;

public sealed class PaymentOrchestratorWorkflowTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Bill_inquiry_returns_fee_and_promo_preview_without_placing_wallet_hold()
    {
        var harness = new Harness(NowUtc);
        harness.Fees.Quote = new FeeQuote(0.00m, 2.50m, 0.00m);

        var preview = await harness.Orchestrator.InquireBillAsync(new BillInquiryCommand(
            "ELECTROCO",
            "ELEC-BILL",
            new Dictionary<string, string> { ["meterNumber"] = "MTR-77" }));

        Assert.Equal(350.00m, preview.BillAmount);
        Assert.Equal(0.00m, preview.ServiceFee);
        Assert.Equal(2.50m, preview.PromoDiscount);
        Assert.True(preview.PromotionApplied);
        Assert.Equal(350.00m, preview.TotalAmount);
        Assert.Equal(1, harness.BillerGateway.InquireCalls);
        Assert.Equal(0, harness.Wallet.PlaceHoldCalls);
    }

    [Fact]
    public async Task User_entered_amount_inquiry_skips_external_biller_inquiry_call()
    {
        var harness = new Harness(NowUtc);
        harness.Fees.Quote = new FeeQuote(1.50m, 0.00m, 0.60m);

        var preview = await harness.Orchestrator.InquireBillAsync(new BillInquiryCommand(
            "TOPUPNET",
            "MOBILE-TOPUP",
            new Dictionary<string, string> { ["mobileNumber"] = "01012345678" },
            BillAmount: 100.00m));

        Assert.Equal(100.00m, preview.BillAmount);
        Assert.Equal(1.50m, preview.ServiceFee);
        Assert.Equal(101.50m, preview.TotalAmount);
        Assert.Equal(0, harness.BillerGateway.InquireCalls);
    }

    [Fact]
    public async Task Fraud_or_insufficient_funds_rejects_payment_with_zero_biller_calls()
    {
        var fraudHarness = new Harness(NowUtc);
        fraudHarness.Fraud.NextResult = new FraudAssessmentResult(false, "ACCOUNT_BLOCKED", "Account is blocked.");

        var blocked = await fraudHarness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M1" }),
            Guid.NewGuid(),
            "Customer",
            "key-blocked-1");

        Assert.Equal(403, blocked.HttpStatusCode);
        Assert.Equal("Rejected", blocked.Payment!.State);
        Assert.Equal(0, fraudHarness.Wallet.PlaceHoldCalls);
        Assert.Equal(0, fraudHarness.BillerGateway.PayCalls);

        var fundsHarness = new Harness(NowUtc);
        fundsHarness.Wallet.HoldSucceeds = false;

        var insufficient = await fundsHarness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M1" }),
            Guid.NewGuid(),
            "Customer",
            "key-funds-1");

        Assert.Equal(422, insufficient.HttpStatusCode);
        Assert.Equal("Rejected", insufficient.Payment!.State);
        Assert.Equal(1, fundsHarness.Wallet.PlaceHoldCalls);
        Assert.Equal(0, fundsHarness.BillerGateway.PayCalls);
    }

    [Fact]
    public async Task Biller_refusal_transitions_failed_to_refunded_releases_hold_and_publishes_failure_event()
    {
        var harness = new Harness(NowUtc);
        harness.BillerGateway.NextPayment = OperationResult<BillerPaymentResult>.Success(
            new BillerPaymentResult(BillerPaymentStatus.Failed, null, "AQUA_ERR_OVERPAY"));

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("AQUACO", "WATER-BILL", 120.00m, new Dictionary<string, string> { ["accountNumber"] = "W100" }),
            Guid.NewGuid(),
            "Customer",
            "key-hc3-1");

        Assert.Equal(422, result.HttpStatusCode);
        Assert.Equal("Refunded", result.Payment!.State);
        Assert.Equal(1, harness.Wallet.PlaceHoldCalls);
        Assert.Equal(1, harness.Wallet.ReleaseHoldCalls);
        Assert.Equal(0, harness.Wallet.CaptureHoldCalls);

        var evt = Assert.IsType<PaymentNotificationEvent>(Assert.Single(harness.Events.Events));
        Assert.Equal(PaymentNotificationEventType.FailedRefunded, evt.EventType);
        Assert.Equal("AQUA_ERR_OVERPAY", evt.Reason);
    }

    [Fact]
    public async Task Biller_timeout_moves_payment_to_Unknown_and_keeps_funds_held()
    {
        var harness = new Harness(NowUtc);
        harness.BillerGateway.NextPayment = OperationResult<BillerPaymentResult>.Success(
            new BillerPaymentResult(BillerPaymentStatus.Unknown, null, "Timeout after 10s"));

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M9" }),
            Guid.NewGuid(),
            "Customer",
            "key-hc2-1");

        Assert.Equal(202, result.HttpStatusCode);
        Assert.Equal("Unknown", result.Payment!.State);
        Assert.Equal(1, harness.Wallet.PlaceHoldCalls);
        Assert.Equal(0, harness.Wallet.ReleaseHoldCalls);
        Assert.Equal(0, harness.Wallet.CaptureHoldCalls);
        Assert.Empty(harness.Events.Events);
    }

    [Fact]
    public async Task TopUpNet_async_accepted_stays_SentToBiller_and_duplicate_success_callback_is_idempotent()
    {
        var harness = new Harness(NowUtc);
        harness.BillerGateway.NextPayment = OperationResult<BillerPaymentResult>.Success(
            new BillerPaymentResult(BillerPaymentStatus.Accepted, "TOPUP-REQ-42", "Accepted"));

        var submitted = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("TOPUPNET", "MOBILE-TOPUP", 100.00m, new Dictionary<string, string> { ["mobileNumber"] = "01012345678" }),
            Guid.NewGuid(),
            "Agent",
            "key-hc6-1");

        Assert.Equal(202, submitted.HttpStatusCode);
        Assert.Equal("SentToBiller", submitted.Payment!.State);
        Assert.True(submitted.Payment.ExternalAckReceived);
        Assert.Equal(1.00m, submitted.Payment.AgentCommission); // Agent payer earns commission on completion

        // First callback completes payment and captures hold once
        var completed = await harness.Orchestrator.ResolveAsyncOutcomeAsync(
            submitted.Payment.PaymentReference,
            BillerPaymentStatus.Completed,
            "TOPUP-FINAL-42",
            "Success callback",
            "Webhook");

        // Duplicate callback (HC-6) is ignored without capturing hold twice or publishing duplicate event
        var duplicate = await harness.Orchestrator.ResolveAsyncOutcomeAsync(
            submitted.Payment.PaymentReference,
            BillerPaymentStatus.Completed,
            "TOPUP-FINAL-42",
            "Duplicate callback",
            "Webhook");

        Assert.Equal("Completed", completed.State);
        Assert.Equal("Completed", duplicate.State);
        Assert.Equal(1, harness.Wallet.CaptureHoldCalls);
        Assert.Single(harness.Events.Events);
    }

    [Fact]
    public async Task Notification_outage_never_reverts_completed_payment()
    {
        var harness = new Harness(NowUtc);
        harness.Events.ThrowOnPublish = true;

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M5" }),
            Guid.NewGuid(),
            "Customer",
            "key-hc5-1");

        Assert.Equal(200, result.HttpStatusCode);
        Assert.Equal("Completed", result.Payment!.State);
        Assert.Equal(1, harness.Wallet.CaptureHoldCalls);
    }

    [Fact]
    public async Task Failed_hold_release_keeps_payment_in_Failed_without_premature_Refunded_state()
    {
        var harness = new Harness(NowUtc);
        harness.Wallet.ReleaseSucceeds = false;
        harness.BillerGateway.NextPayment = OperationResult<BillerPaymentResult>.Success(
            new BillerPaymentResult(BillerPaymentStatus.Failed, null, "Biller refused"));

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("AQUACO", "WATER-BILL", 120.00m, new Dictionary<string, string> { ["accountNumber"] = "W9" }),
            Guid.NewGuid(),
            "Customer",
            "key-hold-release-fail");

        Assert.Equal(422, result.HttpStatusCode);
        Assert.Equal("Failed", result.Payment!.State);
        Assert.Equal(1, harness.Wallet.ReleaseHoldCalls);
        Assert.Empty(harness.Events.Events);
    }

    [Fact]
    public async Task AquaCo_overpayment_above_expected_bill_amount_is_rejected_upfront()
    {
        var harness = new Harness(NowUtc);

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("AQUACO", "WATER-BILL", 150.00m, new Dictionary<string, string> { ["accountNumber"] = "W2" }, ExpectedBillAmount: 120.00m),
            Guid.NewGuid(),
            "Customer",
            "key-overpay-1");

        Assert.Equal(422, result.HttpStatusCode);
        Assert.Equal("OVERPAYMENT_NOT_ALLOWED", result.ErrorCode);
        Assert.Equal(0, harness.Wallet.PlaceHoldCalls);
        Assert.Equal(0, harness.BillerGateway.PayCalls);
    }
}
