using Dose.Domain.Entities;
using Dose.Domain.Enums;

namespace Dose.Application.Services;

public class RecipeMatcher : IRecipeMatcher
{
    private static readonly string[][] CompatibleFlavorFamilies =
    [
        ["citrus", "lemon", "lime", "yuzu", "bergamot"],
        ["orange", "blood orange", "mandarin", "tangerine"],
        ["herbal", "botanical", "sage", "rosemary", "thyme"],
        ["berry", "strawberry", "raspberry", "blackberry"]
    ];

    public IReadOnlyList<DrinkMatchResultDto> MatchDrinks(
        IEnumerable<Drink> drinks,
        IReadOnlyCollection<Ingredient> availableIngredients,
        int maxMissingAllowed = 2)
    {
        var results = new List<DrinkMatchResultDto>();

        if (availableIngredients.Count == 0)
            return results;

        foreach (var drink in drinks)
        {
            var essentialRecipeItems = drink.DrinkIngredients
                .Where(di => di.Ingredient.Category != IngredientCategory.Garnish && !di.IsOptional)
                .ToList();

            if (essentialRecipeItems.Count == 0) continue;

            var missingEssentialItems = essentialRecipeItems
                .Where(di => !availableIngredients.Any(userIng => userIng.MatchesRequirement(di.Ingredient)))
                .ToList();

            var missingEssential = missingEssentialItems
                .Select(di => new MissingIngredientDto(
                    di.IngredientId,
                    FormatRequirementName(di.Ingredient),
                    di.Ingredient.Category.ToString(),
                    string.IsNullOrWhiteSpace(di.Ingredient.SubCategory) ? di.Ingredient.Name : di.Ingredient.SubCategory,
                    di.Ingredient.Flavor))
                .ToList();

            int matchedCount = essentialRecipeItems.Count - missingEssential.Count;

            if (matchedCount <= 0 || missingEssential.Count > maxMissingAllowed)
                continue;

            int matchPercentage = (int)Math.Round((double)matchedCount / essentialRecipeItems.Count * 100.0);

            // Require at least 50% of essential ingredients to suggest the drink
            if (matchPercentage < 50)
                continue;

            var missingGarnishes = drink.DrinkIngredients
                .Where(di => (di.Ingredient.Category == IngredientCategory.Garnish || di.IsOptional)
                             && !availableIngredients.Any(userIng => userIng.MatchesRequirement(di.Ingredient)))
                .Select(di => di.Ingredient.Name)
                .ToList();

            var suggestedSubstitutes = missingEssentialItems.Count == 1
                ? FindCompatibleSubstitutes(missingEssentialItems[0].Ingredient, availableIngredients)
                : [];

            string matchType = missingEssential.Count switch
            {
                0 => "EXACT",
                1 => "MISSING_ONE",
                _ => "MISSING_TWO"
            };

            string badgeText = missingEssential.Count switch
            {
                0 => "Ready to mix (100%)",
                1 => $"Missing 1: {missingEssential[0].Name}",
                _ => $"Missing {missingEssential.Count}: {string.Join(", ", missingEssential.Select(m => m.Name))}"
            };

            results.Add(new DrinkMatchResultDto(
                DrinkId: drink.Id,
                Name: drink.Name,
                ImageUrl: drink.ImageUrl,
                CachedAbv: drink.CachedAbv,
                BottleScore1To10: drink.CachedBottleScore,
                MatchType: matchType,
                MatchPercentage: matchPercentage,
                MissingIngredients: missingEssential,
                OptionalMissingGarnishes: missingGarnishes,
                MatchSummaryBadge: badgeText,
                SuggestedSubstitutes: suggestedSubstitutes
            ));
        }

        return results
            .OrderBy(r => r.MissingIngredients.Count)
            .ThenByDescending(r => r.MatchPercentage)
            .ThenBy(r => r.Name)
            .ToList();
    }

    private static IReadOnlyList<IngredientSubstituteDto> FindCompatibleSubstitutes(
        Ingredient missing,
        IReadOnlyCollection<Ingredient> availableIngredients)
    {
        if (string.IsNullOrWhiteSpace(missing.SubCategory) ||
            missing.SubCategory.Equals("Generic", StringComparison.OrdinalIgnoreCase) ||
            missing.SubCategory.Equals("Spirit", StringComparison.OrdinalIgnoreCase) ||
            missing.SubCategory.Equals("Mixer", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var substitutes = new List<IngredientSubstituteDto>();
        string missingFlavor = missing.Flavor?.Trim() ?? string.Empty;

        foreach (var candidate in availableIngredients)
        {
            if (!string.Equals(candidate.SubCategory, missing.SubCategory, StringComparison.OrdinalIgnoreCase))
                continue;

            string candidateFlavor = candidate.Flavor?.Trim() ?? string.Empty;
            (bool isCompatible, string compatibility, string? note) = EvaluateFlavorCompatibility(
                missingFlavor,
                candidateFlavor,
                missing.Name,
                candidate.Name);

            if (!isCompatible)
                continue;

            substitutes.Add(new IngredientSubstituteDto(
                missing.Id,
                FormatRequirementName(missing),
                candidate.Id,
                candidate.Name,
                compatibility,
                note));
        }

        return substitutes.Take(3).ToList();
    }

    private static (bool IsCompatible, string Compatibility, string? Note) EvaluateFlavorCompatibility(
        string requiredFlavor,
        string candidateFlavor,
        string requiredName,
        string candidateName)
    {
        if (string.IsNullOrEmpty(requiredFlavor) && !string.IsNullOrEmpty(candidateFlavor))
        {
            return (true, "Medium", $"{candidateName} adds a {candidateFlavor.ToLowerInvariant()} twist.");
        }

        if (!string.IsNullOrEmpty(requiredFlavor) && string.IsNullOrEmpty(candidateFlavor))
        {
            return (true, "Medium", $"Neutral {candidateName} can stand in for {requiredName} (adjust garnish if needed).");
        }

        foreach (var family in CompatibleFlavorFamilies)
        {
            bool reqInFamily = family.Any(f => requiredFlavor.Contains(f, StringComparison.OrdinalIgnoreCase));
            bool candInFamily = family.Any(f => candidateFlavor.Contains(f, StringComparison.OrdinalIgnoreCase));
            if (reqInFamily && candInFamily)
            {
                return (true, "High", $"Similar {family[0]} profile to {requiredName}.");
            }
        }

        return (false, "Excluded", null);
    }

    private static string FormatRequirementName(Ingredient ing)
    {
        string baseType = !string.IsNullOrWhiteSpace(ing.SubCategory) &&
                          !ing.SubCategory.Equals("Generic", StringComparison.OrdinalIgnoreCase) &&
                          !ing.SubCategory.Equals("Spirit", StringComparison.OrdinalIgnoreCase) &&
                          !ing.SubCategory.Equals("Mixer", StringComparison.OrdinalIgnoreCase)
            ? ing.SubCategory
            : ing.Name;

        if (!string.IsNullOrWhiteSpace(ing.Flavor) &&
            !baseType.Contains(ing.Flavor, StringComparison.OrdinalIgnoreCase))
        {
            return $"{baseType} ({ing.Flavor})";
        }

        return baseType;
    }
}
