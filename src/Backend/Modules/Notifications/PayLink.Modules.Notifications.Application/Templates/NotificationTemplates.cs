namespace PayLink.Modules.Notifications.Application.Templates;

public sealed record NotificationTemplates(
    string PaymentCompletedSubject,
    string PaymentCompletedMessage,
    string PaymentFailedSubject,
    string PaymentFailedMessage)
{
    public static NotificationTemplates Default { get; } = new(
        "Payment {PaymentReference} completed",
        "Payment {PaymentReference} to {BillerName} completed. Bill: {BillAmount} EGP; fee: {ServiceFee} EGP; charged: {TotalAmount} EGP at {Timestamp}.",
        "Payment {PaymentReference} failed",
        "Payment {PaymentReference} to {BillerName} failed: {Reason}. The held funds were released to your wallet.");
}
