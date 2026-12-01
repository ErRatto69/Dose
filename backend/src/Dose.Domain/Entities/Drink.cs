using Dose.Domain.Common;
using Dose.Domain.Enums;
using Dose.Domain.ValueObjects;

namespace Dose.Domain.Entities;

public class Drink : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string PreparationStepsJson { get; private set; } = "[]";
    public string? GlassType { get; private set; }
    public string? ImageUrl { get; private set; }
    public bool IsPublished { get; private set; } = true;
    public bool IsLockedByCreator { get; private set; } = false;
    public PreparationStyle PreparationStyle { get; private set; } = PreparationStyle.Built;
    public TasteProfile TasteProfile { get; private set; } = TasteProfile.Default;
    public int TasteRatingCount { get; private set; }

    // Metriche calcolate e cachate
    public decimal CachedTotalVolumeCl { get; private set; }
    public decimal CachedAbv { get; private set; }
    public decimal CachedPureAlcoholGrams { get; private set; }
    public int CachedBottleScore { get; private set; } = 1;
    public int CachedKcal { get; private set; } = 0;
    
    public Guid? CreatedByUserId { get; private set; }
    public virtual User? CreatedByUser { get; private set; }

    public Guid? PartyId { get; private set; }
    public virtual Party? Party { get; private set; }

    public virtual ICollection<DrinkIngredient> DrinkIngredients { get; private set; } = new List<DrinkIngredient>();
    public virtual ICollection<Review> Reviews { get; private set; } = new List<Review>();
    public virtual ICollection<DrinkLog> DrinkLogs { get; private set; } = new List<DrinkLog>();

    public bool CanBeManagedBy(Guid? userId, UserRole? role) =>
        CanManage(CreatedByUserId, IsLockedByCreator, userId, role);

    
    protected Drink() { }

    public Drink(
        string name,
        string description,
        string preparationStepsJson,
        string? glassType = null,
        string? imageUrl = null,
        Guid? createdByUserId = null,
        bool isLockedByCreator = false,
        Guid? partyId = null)
    {
        UpdateDetails(name, description, preparationStepsJson, glassType, imageUrl, isLockedByCreator);
        CreatedByUserId = createdByUserId;
        PartyId = partyId;
        if (partyId.HasValue)
        {
            IsPublished = false;
        }
    }

    public void UpdateDetails(
        string name,
        string description,
        string preparationStepsJson,
        string? glassType,
        string? imageUrl,
        bool isLockedByCreator = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("The name of the drink cannot be null or empty.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("The drink description cannot be null or empty.");

        Name = name.Trim();
        Description = description.Trim();
        PreparationStepsJson = string.IsNullOrWhiteSpace(preparationStepsJson) ? "[]" : preparationStepsJson.Trim();
        GlassType = glassType?.Trim();
        ImageUrl = imageUrl?.Trim();
        IsLockedByCreator = isLockedByCreator;
        UpdateTimestamp();
    }

    public void UpdateCachedMetrics(DrinkMetrics metrics)
    {
        CachedTotalVolumeCl = metrics.TotalLiquidVolumeCl;
        CachedAbv = metrics.FinalAbvPercent;
        CachedPureAlcoholGrams = metrics.PureAlcohol.Grams;
        CachedBottleScore = metrics.BottleScore1To10;
        CachedKcal = metrics.EstimatedKcal;
        UpdateTimestamp();
    }

    public void SetPublished(bool isPublished)
    {
        IsPublished = isPublished;
        UpdateTimestamp();
    }

    public void SetPreparationStyle(PreparationStyle style)
    {
        PreparationStyle = style;
        UpdateTimestamp();
    }

    public void UpdateTasteProfile(TasteProfile profile, int ratingCount)
    {
        TasteProfile = profile;
        TasteRatingCount = Math.Max(0, ratingCount);
        UpdateTimestamp();
    }
    
    public static bool CanManage(Guid? createdByUserId, bool isLockedByCreator, Guid? userId, UserRole? role)
    {
        if (createdByUserId == null) return false;
        if (role == UserRole.Admin) return true;
        if (role == UserRole.Bartender)
        {
            return !isLockedByCreator || createdByUserId == userId;
        }
        return false;
    }
}