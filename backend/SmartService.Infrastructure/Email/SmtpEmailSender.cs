using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SmartService.Application.Notifications;

namespace SmartService.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly SmtpOptions _options;
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<SmtpOptions> options,
        EmailSettings settings,
        ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _settings = settings;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var mimeMessage = ToMimeMessage(message);
        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var security = _options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

        await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);
        await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
        await client.SendAsync(mimeMessage, cancellationToken);
        try
        {
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (exception is SmtpCommandException or SmtpProtocolException or IOException or OperationCanceledException)
        {
            _logger.LogWarning(
                exception,
                "SMTP disconnect failed after the message was accepted for {Recipient}.",
                message.Recipient.Address);
        }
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
