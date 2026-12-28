using Microsoft.EntityFrameworkCore;
using SmartService.Application.Notifications;
using SmartService.Domain.Entities;

namespace SmartService.Infrastructure.Persistence;

public sealed class EmailContentStore : IEmailContentStore
{
    private readonly ApplicationDbContext _dbContext;

    public EmailContentStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<EmailRecipient?> FindActiveRecipientAsync(string userId, CancellationToken cancellationToken)
    {
        return _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive && user.Email != null)
            .Select(user => new EmailRecipient(user.Id, user.FullName, user.Email!))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<RequestOffer?> FindOfferAsync(int offerId, CancellationToken cancellationToken)
    {
        return _dbContext.RequestOffers
            .AsNoTracking()
            .Include(offer => offer.ServiceRequest)
            .ThenInclude(request => request.Service)
            .FirstOrDefaultAsync(offer => offer.Id == offerId, cancellationToken);
    }

    public Task<ServiceRequest?> FindServiceRequestAsync(int requestId, CancellationToken cancellationToken)
    {
        return _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(request => request.Service)
            .FirstOrDefaultAsync(request => request.Id == requestId, cancellationToken);
    }

    public Task<Booking?> FindBookingAsync(int bookingId, CancellationToken cancellationToken)
    {
        return _dbContext.Bookings
            .AsNoTracking()
            .Include(booking => booking.Service)
            .Include(booking => booking.ServiceRequest)
            .Include(booking => booking.ProviderProfile)
            .FirstOrDefaultAsync(booking => booking.Id == bookingId, cancellationToken);
    }
}
