using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

/// <summary>
/// Stores emails in the caller's database transaction, so an email is only sent once the
/// change it describes has been committed.
/// </summary>
public interface IEmailOutbox
{
    Task AddAsync(EmailNotification notification, CancellationToken cancellationToken);

    Task<EmailNotification?> FindLatestAsync(
        EmailNotificationType type,
        string recipientUserId,
        int? referenceId,
        CancellationToken cancellationToken);

    Task<bool> TryEnqueuePasswordResetAsync(
        string recipientUserId,
        DateTime nowUtc,
        TimeSpan cooldown,
        int maxPerHour,
        int maxPerDay,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmailNotification>> ListDueAsync(DateTime nowUtc, int limit, CancellationToken cancellationToken);

    Task<bool> TryClaimAsync(
        int notificationId,
        DateTime nowUtc,
        DateTime leaseEndsAtUtc,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        int notificationId,
        EmailNotificationStatus status,
        DateTime nowUtc,
        string? error,
        CancellationToken cancellationToken);

    Task RetryAsync(int notificationId, DateTime nextAttemptAtUtc, string error, CancellationToken cancellationToken);

    Task DeleteCompletedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken);
}
