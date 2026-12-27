using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SmartService.Application.Notifications;

namespace SmartService.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly SmtpOptions _options;
    private readonly EmailSettings _settings;

    public SmtpEmailSender(IOptions<SmtpOptions> options, EmailSettings settings)
    {
        _options = options.Value;
        _settings = settings;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var mimeMessage = ToMimeMessage(message);
        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var security = _options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

        await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);
        await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
        await client.SendAsync(mimeMessage, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private MimeMessage ToMimeMessage(EmailMessage message)
    {
        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(new MailboxAddress(_settings.AppName, _options.SenderAddress));
        mimeMessage.To.Add(new MailboxAddress(message.Recipient.Name, message.Recipient.Address));
        mimeMessage.Subject = message.Subject;
        mimeMessage.Body = new BodyBuilder
        {
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody
        }.ToMessageBody();
        return mimeMessage;
    }
}
