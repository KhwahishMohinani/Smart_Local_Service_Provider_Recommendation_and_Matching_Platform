using Microsoft.EntityFrameworkCore;
using SmartService.Application.Common;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class ServiceRequestStore : IServiceRequestStore
{
    private readonly ApplicationDbContext _dbContext;

    public ServiceRequestStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ServiceRequest>> ListByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        return await QueryRequests()
            .Where(serviceRequest => serviceRequest.CustomerUserId == customerUserId)
            .OrderByDescending(serviceRequest => serviceRequest.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<ServiceRequest?> FindByIdForCustomerAsync(
        int requestId,
        string customerUserId,
        CancellationToken cancellationToken)
    {
        return QueryRequests().FirstOrDefaultAsync(
            serviceRequest => serviceRequest.Id == requestId && serviceRequest.CustomerUserId == customerUserId,
            cancellationToken);
    }

    public async Task AddAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        await _dbContext.ServiceRequests.AddAsync(serviceRequest, cancellationToken);
    }

    public async Task<ServiceRequestStatus?> GetStatusAsync(int requestId, CancellationToken cancellationToken)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(serviceRequest => serviceRequest.Id == requestId)
            .Select(serviceRequest => (ServiceRequestStatus?)serviceRequest.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task SaveChangeAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        _dbContext.MarkRequestChanged(serviceRequest);
        return _dbContext.SaveChangesOrConflictAsync(cancellationToken);
    }

    public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return EfStoreTransaction.BeginAsync(_dbContext, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesOrConflictAsync(cancellationToken);
    }

    private IQueryable<ServiceRequest> QueryRequests()
    {
        return _dbContext.ServiceRequests
            .Include(serviceRequest => serviceRequest.Service)
            .ThenInclude(service => service.Category)
            .Include(serviceRequest => serviceRequest.Bookings)
            .ThenInclude(booking => booking.ProviderProfile)
            .Include(serviceRequest => serviceRequest.Bookings)
            .ThenInclude(booking => booking.StatusChanges)
            .Include(serviceRequest => serviceRequest.Bookings)
            .ThenInclude(booking => booking.Rating)
            .AsSplitQuery();
    }
}
