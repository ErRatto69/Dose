using Dose.Domain.Common;
using Dose.Domain.Enums;

namespace Dose.Domain.Entities;

public class Party : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }

    public Guid HostUserId { get; private set; }
    public virtual User HostUser { get; private set; } = null!;

    public PartyStatus Status { get; private set; }
    public string InviteCode { get; private set; } = null!;

    public DateTimeOffset? ScheduledStartUtc { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public DateTimeOffset LastActivityAtUtc { get; private set; }
    public int MaxParticipants { get; private set; }

    public virtual ICollection<PartyParticipant> Participants { get; private set; } = new List<PartyParticipant>();
    public virtual ICollection<PartyFeaturedDrink> FeaturedDrinks { get; private set; } = new List<PartyFeaturedDrink>();
    public virtual ICollection<Drink> PartyDrinks { get; private set; } = new List<Drink>();

    protected Party() { }

    public Party(
        string name,
        Guid hostUserId,
        int maxParticipants,
        DateTimeOffset now,
        DateTimeOffset? scheduledStartUtc = null,
        string? description = null,
        string? inviteCode = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Party name cannot be empty.");
        if (hostUserId == Guid.Empty)
            throw new DomainException("Host user is required.");
        if (maxParticipants < 2)
            throw new DomainException("Party must allow at least 2 participants.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        HostUserId = hostUserId;
        MaxParticipants = maxParticipants;
        InviteCode = string.IsNullOrWhiteSpace(inviteCode) ? FriendCodeGenerator.Generate() : inviteCode;

        if (scheduledStartUtc.HasValue)
        {
            Status = PartyStatus.Scheduled;
            ScheduledStartUtc = scheduledStartUtc.Value;
            LastActivityAtUtc = now;
        }
        else
        {
            Status = PartyStatus.Active;
            StartedAtUtc = now;
            LastActivityAtUtc = now;
        }
    }

    public void Activate(DateTimeOffset now)
    {
        if (Status == PartyStatus.Closed)
            throw new DomainException("Closed parties cannot be activated.");
        if (Status == PartyStatus.Active)
            return;

        Status = PartyStatus.Active;
        StartedAtUtc ??= now;
        LastActivityAtUtc = now;
        UpdateTimestamp();
    }

    public void Close(DateTimeOffset now)
    {
        if (Status == PartyStatus.Closed)
            return;

        Status = PartyStatus.Closed;
        ClosedAtUtc = now;
        UpdateTimestamp();
    }

    public void RecordActivity(DateTimeOffset now)
    {
        if (Status == PartyStatus.Active && now > LastActivityAtUtc)
        {
            LastActivityAtUtc = now;
            UpdateTimestamp();
        }
    }

    public void RegenerateInviteCode(string newCode, DateTimeOffset now)
    {
        string? normalized = FriendCodeGenerator.NormalizeAndFormat(newCode);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new DomainException("Invite code format is invalid.");

        InviteCode = normalized;
        RecordActivity(now);
        UpdateTimestamp();
    }

    public void UpdateDetails(string name, string? description, DateTimeOffset now)
    {
        if (Status == PartyStatus.Closed)
            throw new DomainException("Closed parties cannot be edited.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Party name cannot be empty.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        RecordActivity(now);
        UpdateTimestamp();
    }
}
