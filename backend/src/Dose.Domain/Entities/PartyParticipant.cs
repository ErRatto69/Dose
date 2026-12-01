using Dose.Domain.Common;
using Dose.Domain.Enums;

namespace Dose.Domain.Entities;

public class PartyParticipant : BaseEntity
{
    public Guid PartyId { get; private set; }
    public virtual Party Party { get; private set; } = null!;

    public Guid UserId { get; private set; }
    public virtual User User { get; private set; } = null!;

    public PartyRole Role { get; private set; }
    public PartyParticipantStatus Status { get; private set; }
    public bool ShareSafetyStatusWithBartender { get; private set; } = true;

    public DateTimeOffset? JoinedAtUtc { get; private set; }
    public DateTimeOffset? LeftAtUtc { get; private set; }

    protected PartyParticipant() { }

    public PartyParticipant(
        Guid partyId,
        Guid userId,
        PartyRole role,
        PartyParticipantStatus status,
        bool shareSafetyStatusWithBartender,
        DateTimeOffset now)
    {
        if (partyId == Guid.Empty || userId == Guid.Empty)
            throw new DomainException("Party and user identifiers must be valid.");

        PartyId = partyId;
        UserId = userId;
        Role = role;
        Status = status;
        ShareSafetyStatusWithBartender = shareSafetyStatusWithBartender;
        if (status == PartyParticipantStatus.Joined)
        {
            JoinedAtUtc = now;
        }
    }

    public void Join(bool shareSafetyStatusWithBartender, DateTimeOffset now)
    {
        if (Status == PartyParticipantStatus.Removed)
            throw new DomainException("You were removed from this party.");

        Status = PartyParticipantStatus.Joined;
        ShareSafetyStatusWithBartender = shareSafetyStatusWithBartender;
        JoinedAtUtc ??= now;
        LeftAtUtc = null;
        UpdateTimestamp();
    }

    public void ReInvite()
    {
        if (Status == PartyParticipantStatus.Joined)
            return;

        Status = PartyParticipantStatus.Invited;
        LeftAtUtc = null;
        UpdateTimestamp();
    }

    public void Leave(DateTimeOffset now)
    {
        if (Role == PartyRole.Host)
            throw new DomainException("The host cannot leave the party; close it instead.");

        Status = PartyParticipantStatus.Left;
        Role = PartyRole.Guest;
        LeftAtUtc = now;
        UpdateTimestamp();
    }

    public void Remove(DateTimeOffset now)
    {
        if (Role == PartyRole.Host)
            throw new DomainException("Cannot remove the party host.");

        Status = PartyParticipantStatus.Removed;
        Role = PartyRole.Guest;
        LeftAtUtc = now;
        UpdateTimestamp();
    }

    public void SetRole(PartyRole role)
    {
        if (Role == PartyRole.Host)
            throw new DomainException("Cannot change the host's role.");
        if (role == PartyRole.Host)
            throw new DomainException("Cannot assign the host role.");
        if (Status != PartyParticipantStatus.Joined)
            throw new DomainException("Only joined participants can be assigned roles.");

        Role = role;
        UpdateTimestamp();
    }

    public void SetSafetySharing(bool shareSafety)
    {
        ShareSafetyStatusWithBartender = shareSafety;
        UpdateTimestamp();
    }
}
