using System.Reflection;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.AccountsWallet.Domain.Exceptions;
using Xunit;

namespace PayLink.UnitTests.AccountsWallet;

public sealed class AccountsWalletDomainCoverageTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Account_lifecycle_validates_inputs_and_handles_verify_block_unblock()
    {
        var accountId = Guid.NewGuid();
        var shortAccount = new Account(accountId, "  customer@paylink.local  ", "hashed", AccountRole.Customer, NowUtc);

        Assert.Equal("customer@paylink.local", shortAccount.FullName);
        Assert.Equal("customer@paylink.local", shortAccount.Email);
        Assert.Null(shortAccount.PhoneNumber);
        Assert.Equal(VerificationTier.Basic, shortAccount.VerificationTier);
        Assert.Equal(AccountStatus.Active, shortAccount.Status);
        Assert.Null(shortAccount.UpdatedAtUtc);
        Assert.Null(shortAccount.AgentProfile);
        Assert.Null(shortAccount.Wallet);

        shortAccount.Verify(NowUtc.AddMinutes(1));
        Assert.Equal(VerificationTier.Verified, shortAccount.VerificationTier);
        Assert.Equal(NowUtc.AddMinutes(1), shortAccount.UpdatedAtUtc);

        var blockedUntil = NowUtc.AddHours(24);
        shortAccount.Block(blockedUntil, "  Velocity threshold exceeded  ", NowUtc.AddMinutes(2));
        Assert.Equal(AccountStatus.Blocked, shortAccount.Status);
        Assert.Equal(blockedUntil, shortAccount.BlockedUntilUtc);
        Assert.Equal("Velocity threshold exceeded", shortAccount.BlockReason);

        var blankReasonEx = Assert.Throws<AccountsWalletDomainException>(() => shortAccount.Block(null, "   ", NowUtc));
        Assert.Equal("REQUIRED_VALUE", blankReasonEx.ErrorCode);

        shortAccount.Unblock(NowUtc.AddMinutes(3));
        Assert.Equal(AccountStatus.Active, shortAccount.Status);
        Assert.Null(shortAccount.BlockedUntilUtc);
        Assert.Null(shortAccount.BlockReason);

        // Disabled account cannot be verified
        typeof(Account).GetProperty(nameof(Account.Status))!.SetValue(shortAccount, AccountStatus.Disabled);
        var disabledEx = Assert.Throws<AccountsWalletDomainException>(() => shortAccount.Verify(NowUtc.AddMinutes(4)));
        Assert.Equal("ACCOUNT_DISABLED", disabledEx.ErrorCode);

        // Constructor guards
        Assert.Equal("INVALID_IDENTIFIER", Assert.Throws<AccountsWalletDomainException>(() =>
            new Account(Guid.Empty, "Name", "a@b.com", null, "hash", AccountRole.Customer, NowUtc)).ErrorCode);
        Assert.Equal("REQUIRED_VALUE", Assert.Throws<AccountsWalletDomainException>(() =>
            new Account(Guid.NewGuid(), " ", "a@b.com", null, "hash", AccountRole.Customer, NowUtc)).ErrorCode);
        Assert.Equal("REQUIRED_VALUE", Assert.Throws<AccountsWalletDomainException>(() =>
            new Account(Guid.NewGuid(), "Name", "", null, "hash", AccountRole.Customer, NowUtc)).ErrorCode);
        Assert.Equal("REQUIRED_VALUE", Assert.Throws<AccountsWalletDomainException>(() =>
            new Account(Guid.NewGuid(), "Name", "a@b.com", null, " ", AccountRole.Customer, NowUtc)).ErrorCode);
    }

    [Fact]
    public void AgentProfile_constructors_populate_store_and_commission_metadata()
    {
        var agentId = Guid.NewGuid();
        var quickProfile = new AgentProfile(agentId, "Cairo Corner Shop", 0.015m);

        Assert.Equal(agentId, quickProfile.AccountId);
        Assert.StartsWith("AGT-", quickProfile.AgentCode);
        Assert.Equal("Cairo Corner Shop", quickProfile.BusinessName);
        Assert.Equal("Cairo Corner Shop", quickProfile.StoreName);
        Assert.Null(quickProfile.StoreAddress);
        Assert.Equal(0.015m, quickProfile.CommissionRate);
        Assert.True(quickProfile.CommissionEligible);

        var fullProfile = new AgentProfile(agentId, "AGT-CUSTOM", "Alexandria Kiosk", "14 Corniche Rd", 0.02m, false, NowUtc);
        Assert.Equal("AGT-CUSTOM", fullProfile.AgentCode);
        Assert.Equal("Alexandria Kiosk", fullProfile.BusinessName);
        Assert.Equal("14 Corniche Rd", fullProfile.StoreAddress);
        Assert.Equal(0.02m, fullProfile.CommissionRate);
        Assert.False(fullProfile.CommissionEligible);
        Assert.Equal(NowUtc, fullProfile.CreatedAtUtc);
    }

    [Fact]
    public void Wallet_and_WalletHold_enforce_currency_amount_and_state_transition_invariants()
    {
        var walletId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var wallet = new Wallet(walletId, accountId, NowUtc, " egp ");

        Assert.Equal("EGP", wallet.CurrencyCode);
        Assert.Equal(WalletStatus.Active, wallet.Status);
        Assert.Equal(NowUtc, wallet.CreatedAtUtc);
        Assert.Null(wallet.UpdatedAtUtc);
        Assert.Empty(wallet.LedgerEntries);
        Assert.Empty(wallet.Holds);

        Assert.Equal("INVALID_IDENTIFIER", Assert.Throws<AccountsWalletDomainException>(() =>
            new Wallet(Guid.Empty, accountId, NowUtc)).ErrorCode);
        Assert.Equal("INVALID_IDENTIFIER", Assert.Throws<AccountsWalletDomainException>(() =>
            new Wallet(walletId, Guid.Empty, NowUtc)).ErrorCode);
        Assert.Equal("REQUIRED_VALUE", Assert.Throws<AccountsWalletDomainException>(() =>
            new Wallet(walletId, accountId, NowUtc, "  ")).ErrorCode);

        var holdId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var capturedHold = new WalletHold(holdId, walletId, paymentId, 125.50m, NowUtc, "egp");
        Assert.Equal(WalletHoldStatus.Active, capturedHold.Status);
        Assert.Equal("EGP", capturedHold.CurrencyCode);

        capturedHold.MarkCaptured(NowUtc.AddSeconds(5));
        Assert.Equal(WalletHoldStatus.Captured, capturedHold.Status);
        Assert.Equal(NowUtc.AddSeconds(5), capturedHold.CapturedAtUtc);
        Assert.Equal(NowUtc.AddSeconds(5), capturedHold.ResolvedAtUtc);

        // Cannot capture twice or release after capture
        Assert.Equal("INVALID_HOLD_STATE", Assert.Throws<AccountsWalletDomainException>(() =>
            capturedHold.MarkCaptured(NowUtc.AddSeconds(6))).ErrorCode);
        Assert.Equal("INVALID_HOLD_STATE", Assert.Throws<AccountsWalletDomainException>(() =>
            capturedHold.MarkReleased(NowUtc.AddSeconds(6))).ErrorCode);

        var releasedHold = new WalletHold(Guid.NewGuid(), walletId, Guid.NewGuid(), 50.00m, NowUtc);
        releasedHold.MarkReleased(NowUtc.AddSeconds(10));
        Assert.Equal(WalletHoldStatus.Released, releasedHold.Status);
        Assert.Null(releasedHold.CapturedAtUtc);
        Assert.Equal(NowUtc.AddSeconds(10), releasedHold.ResolvedAtUtc);

        Assert.Equal("INVALID_HOLD_STATE", Assert.Throws<AccountsWalletDomainException>(() =>
            releasedHold.MarkReleased(NowUtc.AddSeconds(11))).ErrorCode);
        Assert.Equal("INVALID_AMOUNT", Assert.Throws<AccountsWalletDomainException>(() =>
            new WalletHold(Guid.NewGuid(), walletId, Guid.NewGuid(), 0m, NowUtc)).ErrorCode);
    }

    [Fact]
    public void LedgerEntry_validates_positive_amounts_non_empty_identifiers_and_optional_metadata()
    {
        var entryId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var holdId = Guid.NewGuid();
        var refundId = Guid.NewGuid();

        var entry = new LedgerEntry(
            entryId,
            walletId,
            LedgerEntryType.RefundCompensation,
            LedgerDirection.Credit,
            75.25m,
            "  REF-001  ",
            NowUtc,
            " egp ",
            null!,
            paymentId,
            holdId,
            refundId);

        Assert.Equal(entryId, entry.LedgerEntryId);
        Assert.Equal(walletId, entry.WalletId);
        Assert.Equal(paymentId, entry.PaymentId);
        Assert.Equal(holdId, entry.WalletHoldId);
        Assert.Equal(refundId, entry.RefundRequestId);
        Assert.Equal("EGP", entry.CurrencyCode);
        Assert.Equal("REF-001", entry.Reference);
        Assert.Equal(string.Empty, entry.Description);
        Assert.Equal(NowUtc, entry.CreatedAtUtc);

        Assert.Equal("INVALID_AMOUNT", Assert.Throws<AccountsWalletDomainException>(() =>
            new LedgerEntry(Guid.NewGuid(), walletId, LedgerEntryType.CardTopUp, LedgerDirection.Credit, -10m, "R1", NowUtc)).ErrorCode);
        Assert.Equal("REQUIRED_VALUE", Assert.Throws<AccountsWalletDomainException>(() =>
            new LedgerEntry(Guid.NewGuid(), walletId, LedgerEntryType.CardTopUp, LedgerDirection.Credit, 10m, "  ", NowUtc)).ErrorCode);
    }
}
