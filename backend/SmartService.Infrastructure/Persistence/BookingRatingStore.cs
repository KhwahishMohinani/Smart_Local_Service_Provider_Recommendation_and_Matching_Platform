using Microsoft.EntityFrameworkCore;
using SmartService.Application.Bookings;
using SmartService.Application.Common;
using SmartService.Domain.Entities;

namespace SmartService.Infrastructure.Persistence;

public sealed class BookingRatingStore : IBookingRatingStore
{
    private readonly ApplicationDbContext _dbContext;

    public BookingRatingStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LockAndReloadProviderAsync(ProviderProfile provider, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlAsync(
            $"SELECT Id FROM ProviderProfiles WITH (UPDLOCK, ROWLOCK) WHERE Id = {provider.Id}",
            cancellationToken);
        await _dbContext.Entry(provider).ReloadAsync(cancellationToken);
    }

    public async Task<bool> TryAddAsync(BookingRating rating, CancellationToken cancellationToken)
    {
        await _dbContext.BookingRatings.AddAsync(rating, cancellationToken);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (SqlErrors.IsUniqueViolation(exception))
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<int>> ListStarsByProviderAsync(
        int providerProfileId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.BookingRatings
            .AsNoTracking()
            .Where(rating => rating.ProviderProfileId == providerProfileId)
            .Select(rating => rating.Stars)
            .ToListAsync(cancellationToken);
    }

    public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return EfStoreTransaction.BeginAsync(_dbContext, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
