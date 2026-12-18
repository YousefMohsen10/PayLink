using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

/// <summary>Terminal state: zero outgoing transitions permitted (§2.5).</summary>
public sealed class CompletedState : PaymentStateBase
{
    public static readonly CompletedState Instance = new();

    private CompletedState()
    {
    }

    public override PaymentState State => PaymentState.Completed;
    public override bool IsTerminal => true;
    public override bool CanTransitionTo(PaymentState targetState) => false;
}
