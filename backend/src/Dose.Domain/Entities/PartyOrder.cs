using Dose.Domain.Common;
using Dose.Domain.Enums;

namespace Dose.Domain.Entities;

public class PartyOrder : BaseEntity
{
    public Guid PartyId { get; private set; }
    public virtual Party Party { get; private set; } = null!;

    public Guid GuestUserId { get; private set; }
    public virtual User GuestUser { get; private set; } = null!;

    public Guid? DrinkId { get; private set; }
    public virtual Drink? Drink { get; private set; }

    public string DrinkNameSnapshot { get; private set; } = null!;
    public string? DrinkImageUrlSnapshot { get; private set; }
    public string? Notes { get; private set; }

    public PartyOrderStatus Status { get; private set; }
    public Guid? AssignedBartenderUserId { get; private set; }
    public DateTimeOffset? ServedAtUtc { get; private set; }

    public Guid? AutoLoggedDrinkLogId { get; private set; }
    public virtual DrinkLog? AutoLoggedDrinkLog { get; private set; }

    protected PartyOrder() { }

    public PartyOrder(
        Guid partyId,
        Guid guestUserId,
        Guid? drinkId,
        string drinkNameSnapshot,
        string? drinkImageUrlSnapshot = null,
        string? notes = null)
    {
        if (partyId == Guid.Empty || guestUserId == Guid.Empty)
            throw new DomainException("Party and guest identifiers are required.");
        if (string.IsNullOrWhiteSpace(drinkNameSnapshot))
            throw new DomainException("Drink name snapshot cannot be empty.");

        PartyId = partyId;
        GuestUserId = guestUserId;
        DrinkId = drinkId;
        DrinkNameSnapshot = drinkNameSnapshot.Trim();
        DrinkImageUrlSnapshot = string.IsNullOrWhiteSpace(drinkImageUrlSnapshot) ? null : drinkImageUrlSnapshot.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        Status = PartyOrderStatus.Pending;
    }

    public void StartPreparing(Guid bartenderUserId)
    {
        if (Status != PartyOrderStatus.Pending)
            throw new DomainException("Only pending orders can be marked as preparing.");

        Status = PartyOrderStatus.Preparing;
        AssignedBartenderUserId = bartenderUserId;
        UpdateTimestamp();
    }

    public void MarkReady(Guid bartenderUserId)
    {
        if (Status is not (PartyOrderStatus.Pending or PartyOrderStatus.Preparing))
            throw new DomainException("Only pending or preparing orders can be marked as ready.");

        Status = PartyOrderStatus.Ready;
        AssignedBartenderUserId = bartenderUserId;
        UpdateTimestamp();
    }

    public void MarkServed(Guid bartenderUserId, Guid drinkLogId, DateTimeOffset now)
    {
        if (Status == PartyOrderStatus.Served || AutoLoggedDrinkLogId.HasValue)
            throw new DomainException("This order has already been served and logged.");
        if (Status == PartyOrderStatus.Cancelled)
            throw new DomainException("Cancelled orders cannot be marked as served.");

        Status = PartyOrderStatus.Served;
        AssignedBartenderUserId = bartenderUserId;
        AutoLoggedDrinkLogId = drinkLogId;
        ServedAtUtc = now;
        UpdateTimestamp();
    }

    public void Cancel()
    {
        if (Status == PartyOrderStatus.Served)
            throw new DomainException("Served orders cannot be cancelled.");
        if (Status == PartyOrderStatus.Cancelled)
            return;

        Status = PartyOrderStatus.Cancelled;
        UpdateTimestamp();
    }
}
