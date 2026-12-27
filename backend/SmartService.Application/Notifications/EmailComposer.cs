using SmartService.Application.Auth;
using SmartService.Application.Bookings;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

public interface IEmailComposer
{
    /// <summary>
    /// Returns null when the email should not be sent, for example because the event is out of date.
    /// </summary>
    Task<EmailMessage?> ComposeAsync(EmailNotification notification, CancellationToken cancellationToken);
}

internal sealed class EmailComposer : IEmailComposer
{
    private readonly IEmailContentStore _contentStore;
    private readonly IPasswordResetStore _passwordResetStore;
    private readonly EmailTemplates _templates;
    private readonly EmailSettings _settings;
    private readonly IPlatformClock _clock;

    public EmailComposer(
        IEmailContentStore contentStore,
        IPasswordResetStore passwordResetStore,
        EmailTemplates templates,
        EmailSettings settings,
        IPlatformClock clock)
    {
        _contentStore = contentStore;
        _passwordResetStore = passwordResetStore;
        _templates = templates;
        _settings = settings;
        _clock = clock;
    }

    public async Task<EmailMessage?> ComposeAsync(EmailNotification notification, CancellationToken cancellationToken)
    {
        var recipient = await _contentStore.FindActiveRecipientAsync(notification.RecipientUserId, cancellationToken);
        if (recipient is null || !_settings.CanSendTo(recipient.Address))
        {
            return null;
        }

        var content = await BuildContentAsync(notification, cancellationToken);
        return content is null ? null : EmailRenderer.Render(recipient, content, _settings.AppName);
    }

    private async Task<EmailContent?> BuildContentAsync(
        EmailNotification notification,
        CancellationToken cancellationToken)
    {
        switch (notification.Type)
        {
            case EmailNotificationType.PasswordReset:
                var token = await _passwordResetStore.CreateTokenAsync(notification.RecipientUserId, cancellationToken);
                return token is null ? null : _templates.PasswordReset(notification.RecipientUserId, token);
            case EmailNotificationType.PasswordChanged:
                return _templates.PasswordChanged();
        }

        if (notification.ReferenceId is not { } referenceId)
        {
            return null;
        }

        return notification.Type switch
        {
            EmailNotificationType.OfferCreated => await ComposeOfferAsync(referenceId, cancellationToken),
            EmailNotificationType.NoProviderFound => await ComposeNoProviderFoundAsync(referenceId, cancellationToken),
            _ => await ComposeBookingAsync(notification, referenceId, cancellationToken)
        };
    }

    private async Task<EmailContent?> ComposeOfferAsync(int offerId, CancellationToken cancellationToken)
    {
        var offer = await _contentStore.FindOfferAsync(offerId, cancellationToken);
        if (offer is not { Status: RequestOfferStatus.Offered } || offer.ExpiresAtUtc <= _clock.UtcNow)
        {
            return null;
        }

        return _templates.OfferCreated(offer, _clock.ToLocal(offer.ExpiresAtUtc));
    }

    private async Task<EmailContent?> ComposeNoProviderFoundAsync(int requestId, CancellationToken cancellationToken)
    {
        var request = await _contentStore.FindServiceRequestAsync(requestId, cancellationToken);
        return request is { Status: ServiceRequestStatus.NoProviderFound }
            ? _templates.NoProviderFound(request)
            : null;
    }

    private async Task<EmailContent?> ComposeBookingAsync(
        EmailNotification notification,
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _contentStore.FindBookingAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        return notification.Type switch
        {
            EmailNotificationType.BookingConfirmed when booking.Status != BookingStatus.Cancelled =>
                _templates.BookingConfirmed(booking),
            EmailNotificationType.BookingCancelledByCustomer => _templates.BookingCancelledByCustomer(booking),
            EmailNotificationType.BookingCancelledByProvider => _templates.BookingCancelledByProvider(booking),
            EmailNotificationType.BookingMissedForCustomer => _templates.BookingMissedForCustomer(booking),
            EmailNotificationType.BookingMissedForProvider => _templates.BookingMissedForProvider(booking),
            EmailNotificationType.BookingCompleted when BookingPaymentRules.IsUnpaid(booking) =>
                _templates.BookingCompleted(booking),
            EmailNotificationType.BookingPaid => _templates.BookingPaid(booking),
            EmailNotificationType.StartCodeIssued => ComposeStartCode(notification, booking),
            _ => null
        };
    }

    private EmailContent? ComposeStartCode(EmailNotification notification, Booking booking)
    {
        var canShare = notification.RecipientUserId == booking.CustomerUserId
            && booking.Status == BookingStatus.Accepted
            && BookingStartRules.IsWindowOpen(_clock.LocalNow, booking.SlotStart, booking.SlotEnd);

        return canShare && booking.StartOtp is { Length: > 0 } code
            ? _templates.StartCode(booking, code)
            : null;
    }
}
