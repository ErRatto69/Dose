using Dose.Domain.Common;
using Dose.Domain.Enums;

namespace Dose.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid RecipientUserId { get; private set; }
    public virtual User RecipientUser { get; private set; } = null!;

    public Guid? ActorUserId { get; private set; }
    public virtual User? ActorUser { get; private set; }

    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string? PayloadJson { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }

    protected Notification() { }

    public Notification(
        Guid recipientUserId,
        NotificationType type,
        string title,
        string body,
        Guid? actorUserId = null,
        string? payloadJson = null)
    {
        if (recipientUserId == Guid.Empty)
            throw new DomainException("Recipient user is required.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Notification title cannot be empty.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Notification body cannot be empty.");

        RecipientUserId = recipientUserId;
        ActorUserId = actorUserId;
        Type = type;
        Title = title.Trim();
        Body = body.Trim();
        PayloadJson = string.IsNullOrWhiteSpace(payloadJson) ? null : payloadJson.Trim();
        IsRead = false;
    }

    public void MarkAsRead(DateTimeOffset now)
    {
        if (IsRead)
            return;

        IsRead = true;
        ReadAtUtc = now;
        UpdateTimestamp();
    }
}
