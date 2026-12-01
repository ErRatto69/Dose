using Dose.Domain.Entities;

namespace Dose.Application.Services;

public record MissingIngredientDto(
    Guid Id,
    string Name,
    string Category,
    string SubCategory,
    string? Flavor
);

public record IngredientSubstituteDto(
    Guid MissingIngredientId,
    string MissingIngredientName,
    Guid SubstituteIngredientId,
    string SubstituteIngredientName,
    string Compatibility,
    string? Note
);

public record DrinkMatchResultDto(
    Guid DrinkId,
    string Name,
    string? ImageUrl,
    decimal CachedAbv,
    int BottleScore1To10,
    string MatchType, // "EXACT", "MISSING_ONE", "MISSING_TWO"
    int MatchPercentage,
    IReadOnlyList<MissingIngredientDto> MissingIngredients,
    IReadOnlyList<string> OptionalMissingGarnishes,
    string MatchSummaryBadge,
    IReadOnlyList<IngredientSubstituteDto>? SuggestedSubstitutes = null
);

public interface IRecipeMatcher
{
    IReadOnlyList<DrinkMatchResultDto> MatchDrinks(
        IEnumerable<Drink> drinks,
        IReadOnlyCollection<Ingredient> availableIngredients,
        int maxMissingAllowed = 2);
}
