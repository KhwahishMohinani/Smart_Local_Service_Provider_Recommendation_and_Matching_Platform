using SmartService.Application.Bookings;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

/// <summary>
/// Queues emails for platform events. Call these inside the transaction that makes the change.
/// </summary>
public interface IEmailNotificationService
{
    Task PasswordResetRequestedAsync(string userId, CancellationToken cancellationToken);

    Task PasswordChangedAsync(string userId, CancellationToken cancellationToken);

    Task OfferCreatedAsync(RequestOffer offer, string providerUserId, CancellationToken cancellationToken);

    Task NoProviderFoundAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken);

    Task BookingConfirmedAsync(Booking booking, CancellationToken cancellationToken);

    Task BookingStatusChangedAsync(
        Booking booking,
        BookingStatus status,
        BookingActor actor,
        CancellationToken cancellationToken);

    Task BookingPaidAsync(Booking booking, CancellationToken cancellationToken);

    Task StartCodeIssuedAsync(Booking booking, CancellationToken cancellationToken);
}
