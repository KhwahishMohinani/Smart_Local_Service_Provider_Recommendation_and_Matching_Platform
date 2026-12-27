using SmartService.Domain.Entities;

namespace SmartService.Application.Notifications;

/// <summary>
/// Read-only lookups used to build an email at the moment it is sent.
/// </summary>
public interface IEmailContentStore
{
    Task<EmailRecipient?> FindActiveRecipientAsync(string userId, CancellationToken cancellationToken);

    Task<RequestOffer?> FindOfferAsync(int offerId, CancellationToken cancellationToken);

    Task<ServiceRequest?> FindServiceRequestAsync(int requestId, CancellationToken cancellationToken);

    Task<Booking?> FindBookingAsync(int bookingId, CancellationToken cancellationToken);
}
