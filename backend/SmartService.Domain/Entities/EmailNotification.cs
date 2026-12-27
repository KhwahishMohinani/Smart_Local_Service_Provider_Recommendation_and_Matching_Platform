using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

/// <summary>
/// An email waiting to be sent. Only the event and its reference are stored; the message
/// itself is built when it is sent, so reset tokens and start codes never sit in this table.
/// </summary>
public sealed class EmailNotification
{
    public const int LastErrorMaxLength = 200;

    public int Id { get; set; }

    public EmailNotificationType Type { get; set; }

    public string RecipientUserId { get; set; } = string.Empty;

    /// <summary>
    /// The offer, service request or booking this email is about, depending on <see cref="Type"/>.
    /// </summary>
    public int? ReferenceId { get; set; }

    public EmailNotificationStatus Status { get; set; } = EmailNotificationStatus.Pending;

    public int Attempts { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// When a pending email may be sent, or when an interrupted send may be picked up again.
    /// </summary>
    public DateTime NextAttemptAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public string? LastError { get; set; }
}
