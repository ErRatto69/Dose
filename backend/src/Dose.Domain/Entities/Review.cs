using Dose.Domain.Common;

namespace Dose.Domain.Entities;

public class Review : BaseEntity
{
    public Guid DrinkId { get; private set; }
    public virtual Drink Drink { get; private set; } = null!;

    public Guid UserId { get; private set; }
    public virtual User User { get; private set; } = null!;

    public short Rating { get; private set; }
    public string? Comment { get; private set; }
    public short? TasteSweet { get; private set; }
    public short? TasteSour { get; private set; }
    public short? TasteBitter { get; private set; }
    public short? TasteBoozy { get; private set; }
    public short? TasteRefreshing { get; private set; }

    protected Review() { }

    public Review(Guid drinkId, Guid userId, short rating, string? comment = null)
    {
        DrinkId = drinkId;
        UserId = userId;
        SetRating(rating, comment);
    }

    public void SetRating(short rating, string? comment)
    {
        if (rating is < 1 or > 5)
            throw new DomainException("The rating must be between 1 and 5 stars.");

        Rating = rating;
        Comment = comment?.Trim();
        UpdateTimestamp();
    }

    public void SetTasteRatings(short? sweet, short? sour, short? bitter, short? boozy, short? refreshing)
    {
        TasteSweet = ValidateAxis(sweet);
        TasteSour = ValidateAxis(sour);
        TasteBitter = ValidateAxis(bitter);
        TasteBoozy = ValidateAxis(boozy);
        TasteRefreshing = ValidateAxis(refreshing);
        UpdateTimestamp();
    }

    public bool HasTasteRatings =>
        TasteSweet.HasValue && TasteSour.HasValue && TasteBitter.HasValue && TasteBoozy.HasValue && TasteRefreshing.HasValue;

    private static short? ValidateAxis(short? value)
    {
        if (!value.HasValue) return null;
        if (value.Value is < 1 or > 5)
            throw new DomainException("Taste axis ratings must be between 1 and 5.");
        return value.Value;
    }
}