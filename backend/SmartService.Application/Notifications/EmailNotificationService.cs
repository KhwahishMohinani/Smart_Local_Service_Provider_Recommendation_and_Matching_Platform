using SmartService.Application.Bookings;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

public sealed class EmailNotificationService : IEmailNotificationService
{
    public static readonly TimeSpan RepeatCooldown = TimeSpan.FromMinutes(1);

    private readonly IEmailOutbox _outbox;
    private readonly EmailSettings _settings;
    private readonly IPlatformClock _clock;

    public EmailNotificationService(IEmailOutbox outbox, EmailSettings settings, IPlatformClock clock)
    {
        _outbox = outbox;
        _settings = settings;
        _clock = clock;
    }

    public async Task PasswordResetRequestedAsync(string userId, CancellationToken cancellationToken)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var latest = await _outbox.FindLatestAsync(EmailNotificationType.PasswordReset, userId, null, cancellationToken);
        if (latest is not null && _clock.UtcNow - latest.CreatedAtUtc < RepeatCooldown)
        {
            return;
        }

        await QueueAsync(EmailNotificationType.PasswordReset, userId, null, cancellationToken);
    }

    public Task PasswordChangedAsync(string userId, CancellationToken cancellationToken) =>
        QueueAsync(EmailNotificationType.PasswordChanged, userId, null, cancellationToken);

    public Task OfferCreatedAsync(RequestOffer offer, string providerUserId, CancellationToken cancellationToken) =>
        QueueAsync(EmailNotificationType.OfferCreated, providerUserId, offer.Id, cancellationToken);

    public Task NoProviderFoundAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken) =>
        QueueAsync(
            EmailNotificationType.NoProviderFound,
            serviceRequest.CustomerUserId,
            serviceRequest.Id,
            cancellationToken);

    public Task BookingConfirmedAsync(Booking booking, CancellationToken cancellationToken) =>
        QueueForCustomerAsync(EmailNotificationType.BookingConfirmed, booking, cancellationToken);

    public async Task BookingStatusChangedAsync(
        Booking booking,
        BookingStatus status,
        BookingActor actor,
        CancellationToken cancellationToken)
    {
        switch (status, actor)
        {
            case (BookingStatus.Cancelled, BookingActor.Customer):
                await QueueForProviderAsync(EmailNotificationType.BookingCancelledByCustomer, booking, cancellationToken);
                break;
            case (BookingStatus.Cancelled, BookingActor.Provider):
                await QueueForCustomerAsync(EmailNotificationType.BookingCancelledByProvider, booking, cancellationToken);
                break;
            case (BookingStatus.Cancelled, BookingActor.System):
                await QueueForCustomerAsync(EmailNotificationType.BookingMissedForCustomer, booking, cancellationToken);
                await QueueForProviderAsync(EmailNotificationType.BookingMissedForProvider, booking, cancellationToken);
                break;
            case (BookingStatus.Completed, _):
                await QueueForCustomerAsync(EmailNotificationType.BookingCompleted, booking, cancellationToken);
                break;
        }
    }

    public Task BookingPaidAsync(Booking booking, CancellationToken cancellationToken) =>
        QueueForCustomerAsync(EmailNotificationType.BookingPaid, booking, cancellationToken);

    public async Task StartCodeIssuedAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var latest = await _outbox.FindLatestAsync(
            EmailNotificationType.StartCodeIssued,
            booking.CustomerUserId,
            booking.Id,
            cancellationToken);

        // A pending email reads the current code when it is sent, so it already covers this one.
        if (latest is { Status: EmailNotificationStatus.Pending })
        {
            return;
        }

        var now = _clock.UtcNow;
        var earliest = latest is { Status: EmailNotificationStatus.Sent, CompletedAtUtc: { } sentAt }
            ? sentAt + RepeatCooldown
            : now;

        await QueueAsync(
            EmailNotificationType.StartCodeIssued,
            booking.CustomerUserId,
            booking.Id,
            cancellationToken,
            earliest > now ? earliest : now);
    }

    private Task QueueForCustomerAsync(
        EmailNotificationType type,
        Booking booking,
        CancellationToken cancellationToken) =>
        QueueAsync(type, booking.CustomerUserId, booking.Id, cancellationToken);

    private async Task QueueForProviderAsync(
        EmailNotificationType type,
        Booking booking,
        CancellationToken cancellationToken)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var providerUserId = booking.ProviderProfile?.UserId
            ?? await _outbox.FindProviderUserIdAsync(booking.ProviderProfileId, cancellationToken);
        if (providerUserId is not null)
        {
            await QueueAsync(type, providerUserId, booking.Id, cancellationToken);
        }
    }

    private async Task QueueAsync(
        EmailNotificationType type,
        string recipientUserId,
        int? referenceId,
        CancellationToken cancellationToken,
        DateTime? sendAtUtc = null)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var now = _clock.UtcNow;
        await _outbox.AddAsync(
            new EmailNotification
            {
                Type = type,
                RecipientUserId = recipientUserId,
                ReferenceId = referenceId,
                Status = EmailNotificationStatus.Pending,
                CreatedAtUtc = now,
                NextAttemptAtUtc = sendAtUtc ?? now
            },
            cancellationToken);
    }
}
