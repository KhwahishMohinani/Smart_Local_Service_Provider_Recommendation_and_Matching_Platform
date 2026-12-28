using System.Collections.Concurrent;
using SmartService.Application.Notifications;

namespace SmartService.Tests.Notifications;

public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public bool ShouldFail { get; set; }

    public IReadOnlyList<EmailMessage> Sent => _sent.ToArray();

    public IReadOnlyList<EmailMessage> SentTo(string address) =>
        _sent.Where(message => message.Recipient.Address == address).ToArray();

    public void Clear() => _sent.Clear();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (ShouldFail)
        {
            throw new IOException("The mail server is unavailable.");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
