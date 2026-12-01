using Dose.Domain.Common;
using Dose.Domain.Enums;

namespace Dose.Domain.Entities;

public class Friendship : BaseEntity
{
    public Guid UserLowId { get; private set; }
    public virtual User UserLow { get; private set; } = null!;

    public Guid UserHighId { get; private set; }
    public virtual User UserHigh { get; private set; } = null!;

    public Guid RequesterId { get; private set; }
    public virtual User Requester { get; private set; } = null!;

    public Guid AddresseeId { get; private set; }
    public virtual User Addressee { get; private set; } = null!;

    public FriendshipStatus Status { get; private set; }
    public Guid? BlockedByUserId { get; private set; }
    public DateTimeOffset? RespondedAtUtc { get; private set; }

    protected Friendship() { }

    public Friendship(Guid requesterId, Guid addresseeId)
    {
        if (requesterId == Guid.Empty || addresseeId == Guid.Empty)
            throw new DomainException("Both user identifiers must be valid.");
        if (requesterId == addresseeId)
            throw new DomainException("You cannot send a friend request to yourself.");

        (UserLowId, UserHighId) = GetCanonicalPair(requesterId, addresseeId);
        RequesterId = requesterId;
        AddresseeId = addresseeId;
        Status = FriendshipStatus.Pending;
    }

    public static (Guid LowId, Guid HighId) GetCanonicalPair(Guid userA, Guid userB)
    {
        return userA.CompareTo(userB) < 0 ? (userA, userB) : (userB, userA);
    }

    public bool InvolvesUser(Guid userId) => UserLowId == userId || UserHighId == userId;

    public Guid GetOtherUserId(Guid userId)
    {
        if (UserLowId == userId) return UserHighId;
        if (UserHighId == userId) return UserLowId;
        throw new DomainException("User is not part of this friendship.");
    }

    public void Accept(Guid actingUserId, DateTimeOffset now)
    {
        if (Status != FriendshipStatus.Pending)
            throw new DomainException("Only pending friend requests can be accepted.");
        if (AddresseeId != actingUserId)
            throw new DomainException("Only the recipient can accept a friend request.");

        Status = FriendshipStatus.Accepted;
        RespondedAtUtc = now;
        UpdateTimestamp();
    }

    public void Decline(Guid actingUserId, DateTimeOffset now)
    {
        if (Status != FriendshipStatus.Pending)
            throw new DomainException("Only pending friend requests can be declined.");
        if (AddresseeId != actingUserId)
            throw new DomainException("Only the recipient can decline a friend request.");

        Status = FriendshipStatus.Declined;
        RespondedAtUtc = now;
        UpdateTimestamp();
    }

    public void ResendRequest(Guid actingUserId, DateTimeOffset now)
    {
        if (!InvolvesUser(actingUserId))
            throw new DomainException("User is not part of this friendship.");
        if (Status == FriendshipStatus.Blocked)
            throw new DomainException("Unable to send a friend request.");
        if (Status == FriendshipStatus.Accepted)
            throw new DomainException("You are already friends.");
        if (Status == FriendshipStatus.Pending)
            throw new DomainException("A friend request is already pending.");

        RequesterId = actingUserId;
        AddresseeId = GetOtherUserId(actingUserId);
        Status = FriendshipStatus.Pending;
        RespondedAtUtc = null;
        UpdateTimestamp();
    }

    public void Block(Guid actingUserId, DateTimeOffset now)
    {
        if (!InvolvesUser(actingUserId))
            throw new DomainException("User is not part of this friendship.");

        Status = FriendshipStatus.Blocked;
        BlockedByUserId = actingUserId;
        RespondedAtUtc = now;
        UpdateTimestamp();
    }
}
