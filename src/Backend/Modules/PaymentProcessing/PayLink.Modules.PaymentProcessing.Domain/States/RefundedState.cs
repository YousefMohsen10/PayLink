using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

/// <summary>Terminal state: zero outgoing transitions permitted (§2.5).</summary>
public sealed class RefundedState : PaymentStateBase
{
    public static readonly RefundedState Instance = new();

    private RefundedState()
    {
    }

    public override PaymentState State => PaymentState.Refunded;
    public override bool IsTerminal => true;
    public override bool CanTransitionTo(PaymentState targetState) => false;
}
