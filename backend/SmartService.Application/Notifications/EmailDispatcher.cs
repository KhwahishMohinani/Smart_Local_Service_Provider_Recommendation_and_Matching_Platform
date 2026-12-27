using Microsoft.Extensions.Logging;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

public interface IEmailDispatcher
{
    Task DispatchDueAsync(CancellationToken cancellationToken);
}

public sealed class EmailDispatcher : IEmailDispatcher
{
    public const int MaxAttempts = 5;
    private const int BatchSize = 20;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    private readonly IEmailOutbox _outbox;
    private readonly IEmailComposer _composer;
    private readonly IEmailSender _sender;
    private readonly EmailSettings _settings;
    private readonly IPlatformClock _clock;
    private readonly ILogger<EmailDispatcher> _logger;

    public EmailDispatcher(
        IEmailOutbox outbox,
        IEmailComposer composer,
        IEmailSender sender,
        EmailSettings settings,
        IPlatformClock clock,
        ILogger<EmailDispatcher> logger)
    {
        _outbox = outbox;
        _composer = composer;
        _sender = sender;
        _settings = settings;
        _clock = clock;
        _logger = logger;
    }

    public async Task DispatchDueAsync(CancellationToken cancellationToken)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var due = await _outbox.ListDueAsync(_clock.UtcNow, BatchSize, cancellationToken);
        foreach (var notification in due)
        {
            var now = _clock.UtcNow;
            if (await _outbox.TryClaimAsync(notification.Id, now, now + LeaseDuration, cancellationToken))
            {
                await DispatchAsync(notification, cancellationToken);
            }
        }

        await _outbox.DeleteCompletedBeforeAsync(_clock.UtcNow - Retention, cancellationToken);
    }

    private async Task DispatchAsync(EmailNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            var message = await _composer.ComposeAsync(notification, cancellationToken);
            if (message is null)
            {
                await CompleteAsync(notification, EmailNotificationStatus.Skipped, null, cancellationToken);
                return;
            }

            await _sender.SendAsync(message, cancellationToken);
            await CompleteAsync(notification, EmailNotificationStatus.Sent, null, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            await HandleFailureAsync(notification, exception, cancellationToken);
        }
    }

    private async Task HandleFailureAsync(
        EmailNotification notification,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var attempt = notification.Attempts + 1;
        var error = exception.GetType().Name;
        _logger.LogWarning(
            exception,
            "Could not send {Type} email {NotificationId} (attempt {Attempt} of {MaxAttempts})",
            notification.Type,
            notification.Id,
            attempt,
            MaxAttempts);

        if (attempt >= MaxAttempts)
        {
            await CompleteAsync(notification, EmailNotificationStatus.Failed, error, cancellationToken);
            return;
        }

        var delay = TimeSpan.FromSeconds(30 * Math.Pow(2, attempt - 1));
        await _outbox.RetryAsync(notification.Id, _clock.UtcNow + delay, error, cancellationToken);
    }

    private Task CompleteAsync(
        EmailNotification notification,
        EmailNotificationStatus status,
        string? error,
        CancellationToken cancellationToken) =>
        _outbox.CompleteAsync(notification.Id, status, _clock.UtcNow, error, cancellationToken);
}
