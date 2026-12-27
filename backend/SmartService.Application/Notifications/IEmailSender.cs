namespace SmartService.Application.Notifications;

public sealed record EmailRecipient(string UserId, string Name, string Address);

public sealed record EmailMessage(EmailRecipient Recipient, string Subject, string TextBody, string HtmlBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
