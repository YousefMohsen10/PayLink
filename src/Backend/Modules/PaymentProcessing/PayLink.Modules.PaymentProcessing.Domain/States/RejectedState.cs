using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

/// <summary>Terminal state: zero outgoing transitions permitted (§2.5).</summary>
public sealed class RejectedState : PaymentStateBase
{
    public static readonly RejectedState Instance = new();

    private RejectedState()
    {
    }

    public override PaymentState State => PaymentState.Rejected;
    public override bool IsTerminal => true;
    public override bool CanTransitionTo(PaymentState targetState) => false;
}
