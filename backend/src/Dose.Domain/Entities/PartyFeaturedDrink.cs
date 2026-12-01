using Dose.Domain.Common;

namespace Dose.Domain.Entities;

public class PartyFeaturedDrink : BaseEntity
{
    public Guid PartyId { get; private set; }
    public virtual Party Party { get; private set; } = null!;

    public Guid DrinkId { get; private set; }
    public virtual Drink Drink { get; private set; } = null!;

    public short DisplayOrder { get; private set; }
    public string? CuratedNote { get; private set; }
    public Guid? AddedByUserId { get; private set; }

    protected PartyFeaturedDrink() { }

    public PartyFeaturedDrink(
        Guid partyId,
        Guid drinkId,
        short displayOrder,
        string? curatedNote = null,
        Guid? addedByUserId = null)
    {
        if (displayOrder is < 1 or > 6)
            throw new DomainException("Display order must be between 1 and 6.");

        PartyId = partyId;
        DrinkId = drinkId;
        DisplayOrder = displayOrder;
        CuratedNote = string.IsNullOrWhiteSpace(curatedNote) ? null : curatedNote.Trim();
        AddedByUserId = addedByUserId;
    }
}
