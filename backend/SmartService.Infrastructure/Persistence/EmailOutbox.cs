using Microsoft.EntityFrameworkCore;
using SmartService.Application.Notifications;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class EmailOutbox : IEmailOutbox
{
    private readonly ApplicationDbContext _dbContext;

    public EmailOutbox(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(EmailNotification notification, CancellationToken cancellationToken)
    {
        var entry = await _dbContext.EmailNotifications.AddAsync(notification, cancellationToken);
        // Saved straight away because matching clears the change tracker later in the same transaction.
        await _dbContext.SaveChangesOrConflictAsync(cancellationToken);
        entry.State = EntityState.Detached;
    }

    public Task<EmailNotification?> FindLatestAsync(
        EmailNotificationType type,
        string recipientUserId,
        int? referenceId,
        CancellationToken cancellationToken)
    {
        return _dbContext.EmailNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.Type == type
                && notification.RecipientUserId == recipientUserId
                && notification.ReferenceId == referenceId)
            .OrderByDescending(notification => notification.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<string?> FindProviderUserIdAsync(int providerProfileId, CancellationToken cancellationToken)
    {
        return _dbContext.ProviderProfiles
            .AsNoTracking()
            .Where(profile => profile.Id == providerProfileId)
            .Select(profile => profile.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EmailNotification>> ListDueAsync(
        DateTime nowUtc,
        int limit,
        CancellationToken cancellationToken)
    {
        return await QueryDue(nowUtc)
            .AsNoTracking()
            .OrderBy(notification => notification.NextAttemptAtUtc)
            .ThenBy(notification => notification.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryClaimAsync(
        int notificationId,
        DateTime nowUtc,
        DateTime leaseEndsAtUtc,
        CancellationToken cancellationToken)
    {
        var updatedRows = await QueryDue(nowUtc)
            .Where(notification => notification.Id == notificationId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(notification => notification.Status, EmailNotificationStatus.Sending)
                    .SetProperty(notification => notification.Attempts, notification => notification.Attempts + 1)
                    .SetProperty(notification => notification.NextAttemptAtUtc, leaseEndsAtUtc),
                cancellationToken);
        return updatedRows == 1;
    }

    public Task CompleteAsync(
        int notificationId,
        EmailNotificationStatus status,
        DateTime nowUtc,
        string? error,
        CancellationToken cancellationToken)
    {
        return _dbContext.EmailNotifications
            .Where(notification => notification.Id == notificationId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(notification => notification.Status, status)
                    .SetProperty(notification => notification.CompletedAtUtc, nowUtc)
                    .SetProperty(notification => notification.LastError, error),
                cancellationToken);
    }

    public Task RetryAsync(
        int notificationId,
        DateTime nextAttemptAtUtc,
        string error,
        CancellationToken cancellationToken)
    {
        return _dbContext.EmailNotifications
            .Where(notification => notification.Id == notificationId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(notification => notification.Status, EmailNotificationStatus.Pending)
                    .SetProperty(notification => notification.NextAttemptAtUtc, nextAttemptAtUtc)
                    .SetProperty(notification => notification.LastError, error),
                cancellationToken);
    }

    public Task DeleteCompletedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken)
    {
        return _dbContext.EmailNotifications
            .Where(notification => notification.CompletedAtUtc < cutoffUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<EmailNotification> QueryDue(DateTime nowUtc)
    {
        return _dbContext.EmailNotifications.Where(notification =>
            (notification.Status == EmailNotificationStatus.Pending
                || notification.Status == EmailNotificationStatus.Sending)
            && notification.NextAttemptAtUtc <= nowUtc);
    }
}
