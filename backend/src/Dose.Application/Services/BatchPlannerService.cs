using Dose.Application.Features.BatchPlanner.Dtos;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Dose.Domain.ValueObjects;

namespace Dose.Application.Services;

public record FriendHistorySample(
    decimal EffectiveAbv,
    TasteProfile? DrinkTasteProfile,
    IReadOnlyList<(string SubCategory, string? Flavor)> Ingredients);

public interface IBatchPlannerService
{
    decimal GetDilutionRatio(PreparationStyle style);
    BatchDrinkRecommendationDto ScaleDrinkForBatch(Drink drink, int servings, double score, IReadOnlyList<string> reasons);
    IReadOnlyList<BatchDrinkRecommendationDto> RecommendForRandomGroup(
        IReadOnlyList<Drink> candidates,
        int headcount,
        int maxResults = 5);
    (IReadOnlyList<BatchDrinkRecommendationDto> Recommendations, IReadOnlyList<string> GroupHighlights) RecommendForFriendsGroup(
        IReadOnlyList<Drink> candidates,
        IReadOnlyList<FriendHistorySample> groupSamples,
        int headcount,
        int maxResults = 5);
}

public class BatchPlannerService : IBatchPlannerService
{
    public decimal GetDilutionRatio(PreparationStyle style) => style switch
    {
        PreparationStyle.Shaken => 0.25m,
        PreparationStyle.Stirred => 0.20m,
        PreparationStyle.Blended => 0.30m,
        PreparationStyle.Built => 0.10m,
        PreparationStyle.Layered => 0.00m,
        _ => 0.10m
    };

    public BatchDrinkRecommendationDto ScaleDrinkForBatch(
        Drink drink,
        int servings,
        double score,
        IReadOnlyList<string> reasons)
    {
        var scaledIngredients = drink.DrinkIngredients
            .OrderBy(di => di.SortOrder)
            .Select(di => new BatchScaledIngredientDto(
                di.Ingredient.Name,
                di.Ingredient.Category.ToString(),
                di.AmountCl,
                Math.Round(di.AmountCl * servings, 2),
                di.DisplayUnitNote,
                di.IsOptional))
            .ToList();

        decimal preDilutionCl = Math.Round(
            scaledIngredients.Where(i => i.SingleServingCl > 0).Sum(i => i.BatchTotalCl),
            2);
        if (preDilutionCl <= 0)
        {
            preDilutionCl = Math.Round(drink.CachedTotalVolumeCl * servings, 2);
        }

        decimal dilutionRatio = GetDilutionRatio(drink.PreparationStyle);
        decimal dilutionWaterCl = Math.Round(preDilutionCl * dilutionRatio, 2);
        decimal totalBatchCl = Math.Round(preDilutionCl + dilutionWaterCl, 2);

        return new BatchDrinkRecommendationDto(
            drink.Id,
            drink.Name,
            drink.ImageUrl,
            drink.GlassType,
            drink.PreparationStyle.ToString(),
            drink.CachedAbv,
            servings,
            preDilutionCl,
            dilutionWaterCl,
            totalBatchCl,
            Math.Round(score, 2),
            reasons,
            scaledIngredients);
    }

    public IReadOnlyList<BatchDrinkRecommendationDto> RecommendForRandomGroup(
        IReadOnlyList<Drink> candidates,
        int headcount,
        int maxResults = 5)
    {
        if (candidates.Count == 0)
            return [];

        var batchFriendly = candidates
            .Where(d => d.PreparationStyle != PreparationStyle.Layered)
            .OrderBy(_ => Random.Shared.Next())
            .Take(maxResults)
            .ToList();

        if (batchFriendly.Count == 0)
            batchFriendly = candidates.Take(maxResults).ToList();

        return batchFriendly
            .Select(d => ScaleDrinkForBatch(
                d,
                headcount,
                score: 1.0,
                reasons: [$"{d.PreparationStyle} batch with {Math.Round(GetDilutionRatio(d.PreparationStyle) * 100)}% ice dilution"]))
            .ToList();
    }

    public (IReadOnlyList<BatchDrinkRecommendationDto> Recommendations, IReadOnlyList<string> GroupHighlights) RecommendForFriendsGroup(
        IReadOnlyList<Drink> candidates,
        IReadOnlyList<FriendHistorySample> groupSamples,
        int headcount,
        int maxResults = 5)
    {
        if (candidates.Count == 0)
            return ([], []);

        if (groupSamples.Count == 0)
        {
            return (RecommendForRandomGroup(candidates, headcount, maxResults), ["No recent group history — showing balanced crowd-pleasers"]);
        }

        var spiritCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var flavorCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var sample in groupSamples)
        {
            foreach (var (subCat, flavor) in sample.Ingredients)
            {
                if (!string.IsNullOrWhiteSpace(subCat)
                    && !subCat.Equals("Mixer", StringComparison.OrdinalIgnoreCase)
                    && !subCat.Equals("Garnish", StringComparison.OrdinalIgnoreCase)
                    && !subCat.Equals("Generic", StringComparison.OrdinalIgnoreCase))
                {
                    spiritCounts[subCat] = spiritCounts.GetValueOrDefault(subCat) + 1;
                }

                if (!string.IsNullOrWhiteSpace(flavor))
                {
                    flavorCounts[flavor] = flavorCounts.GetValueOrDefault(flavor) + 1;
                }
            }
        }

        int maxSpirit = Math.Max(1, spiritCounts.Values.DefaultIfEmpty(1).Max());
        int maxFlavor = Math.Max(1, flavorCounts.Values.DefaultIfEmpty(1).Max());

        var tasteProfiles = groupSamples
            .Where(s => s.DrinkTasteProfile is not null)
            .Select(s => s.DrinkTasteProfile!)
            .ToList();

        double[] groupTaste = tasteProfiles.Count > 0
            ? [
                tasteProfiles.Average(t => t.Sweet),
                tasteProfiles.Average(t => t.Sour),
                tasteProfiles.Average(t => t.Bitter),
                tasteProfiles.Average(t => t.Boozy),
                tasteProfiles.Average(t => t.Refreshing)
              ]
            : [35, 35, 25, 45, 45];

        double avgAbv = (double)groupSamples.Average(s => s.EffectiveAbv);

        var topSpirits = spiritCounts
            .OrderByDescending(kv => kv.Value)
            .Take(2)
            .Select(kv => kv.Key)
            .ToList();

        var topFlavors = flavorCounts
            .OrderByDescending(kv => kv.Value)
            .Take(2)
            .Select(kv => kv.Key)
            .ToList();

        var highlights = new List<string>();
        if (topSpirits.Count > 0)
            highlights.Add($"Group leans toward {string.Join(" & ", topSpirits)}");
        if (topFlavors.Count > 0)
            highlights.Add($"Top flavor notes: {string.Join(", ", topFlavors)}");
        highlights.Add($"Target strength ~{avgAbv:0.0}% ABV");

        var scored = new List<(Drink Drink, double Score, List<string> Reasons)>(candidates.Count);

        foreach (var drink in candidates)
        {
            var drinkSubs = drink.DrinkIngredients
                .Select(di => di.Ingredient.SubCategory)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var drinkFlavors = drink.DrinkIngredients
                .Select(di => di.Ingredient.Flavor)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(f => f!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            double spiritAffinity = drinkSubs.Count > 0
                ? drinkSubs.Max(s => spiritCounts.GetValueOrDefault(s) / (double)maxSpirit)
                : 0.0;

            double flavorAffinity = drinkFlavors.Count > 0
                ? drinkFlavors.Max(f => flavorCounts.GetValueOrDefault(f) / (double)maxFlavor)
                : 0.0;

            double[] drinkTaste =
            [
                drink.TasteProfile.Sweet,
                drink.TasteProfile.Sour,
                drink.TasteProfile.Bitter,
                drink.TasteProfile.Boozy,
                drink.TasteProfile.Refreshing
            ];
            double tasteSim = CosineSimilarity(groupTaste, drinkTaste);

            double abvDiff = Math.Abs((double)drink.CachedAbv - avgAbv);
            double abvAlignment = Math.Max(0.0, 1.0 - (abvDiff / 25.0));

            double totalScore =
                (0.40 * spiritAffinity) +
                (0.30 * tasteSim) +
                (0.20 * flavorAffinity) +
                (0.10 * abvAlignment);

            var reasons = new List<string>();
            var matchedSpirits = drinkSubs.Where(s => topSpirits.Contains(s, StringComparer.OrdinalIgnoreCase)).ToList();
            if (matchedSpirits.Count > 0)
                reasons.Add($"Matches group's {string.Join(" & ", matchedSpirits)} preference");
            if (tasteSim >= 0.85)
                reasons.Add("Strong 5-axis taste profile fit");
            if (reasons.Count == 0)
                reasons.Add($"Balanced {drink.PreparationStyle.ToString().ToLowerInvariant()} batch option");

            scored.Add((drink, totalScore, reasons));
        }

        var recommendations = scored
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Drink.Name)
            .Take(maxResults)
            .Select(x => ScaleDrinkForBatch(x.Drink, headcount, x.Score, x.Reasons))
            .ToList();

        return (recommendations, highlights);
    }

    private static double CosineSimilarity(double[] a, double[] b)
    {
        double dot = 0, normA = 0, normB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        double denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom > 0 ? dot / denom : 0.0;
    }
}
