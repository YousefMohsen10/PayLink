using System.Globalization;
using PayLink.BuildingBlocks.Application.Contracts.Events;

namespace PayLink.Modules.Notifications.Application.Templates;

public sealed class NotificationTemplateRenderer(NotificationTemplates templates)
{
    public (string Subject, string Message) Render(PaymentNotificationEvent paymentEvent)
    {
        var failed = paymentEvent.EventType == PaymentNotificationEventType.FailedRefunded;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{PaymentReference}"] = paymentEvent.PaymentReference,
            ["{BillerName}"] = paymentEvent.BillerName,
            ["{BillAmount}"] = paymentEvent.BillAmount.ToString("0.00", CultureInfo.InvariantCulture),
            ["{ServiceFee}"] = paymentEvent.ServiceFee.ToString("0.00", CultureInfo.InvariantCulture),
            ["{TotalAmount}"] = paymentEvent.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture),
            ["{Timestamp}"] = paymentEvent.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture),
            ["{Reason}"] = paymentEvent.Reason ?? "The biller declined the payment",
            ["{FundsStatus}"] = "Held funds were released to your wallet"
        };

        var subject = failed ? templates.PaymentFailedSubject : templates.PaymentCompletedSubject;
        var message = failed ? templates.PaymentFailedMessage : templates.PaymentCompletedMessage;
        foreach (var (token, value) in values)
        {
            subject = subject.Replace(token, value, StringComparison.Ordinal);
            message = message.Replace(token, value, StringComparison.Ordinal);
        }

        return (subject, message);
    }
}
