using Dose.Domain.Entities;
using Dose.Domain.ValueObjects;

namespace Dose.Application.Services;

public interface ITasteProfileCalculator
{
    TasteProfile Compute(
        decimal cachedAbv,
        IEnumerable<(Ingredient Ingredient, decimal AmountCl)> ingredients,
        IEnumerable<(short Sweet, short Sour, short Bitter, short Boozy, short Refreshing)> reviewRatings);
}

public class TasteProfileCalculator : ITasteProfileCalculator
{
    private const decimal PriorWeight = 5m;

    public TasteProfile Compute(
        decimal cachedAbv,
        IEnumerable<(Ingredient Ingredient, decimal AmountCl)> ingredients,
        IEnumerable<(short Sweet, short Sour, short Bitter, short Boozy, short Refreshing)> reviewRatings)
    {
        decimal totalVolume = 0m;
        decimal sumSweet = 0m;
        decimal sumSour = 0m;
        decimal sumBitter = 0m;
        decimal sumFresh = 0m;

        foreach (var (ing, amountCl) in ingredients)
        {
            if (amountCl <= 0) continue;
            totalVolume += amountCl;
            sumSweet += ing.TasteSweetness * amountCl;
            sumSour += ing.TasteSourness * amountCl;
            sumBitter += ing.TasteBitterness * amountCl;
            sumFresh += ing.TasteFreshness * amountCl;
        }

        decimal baseSweet = totalVolume > 0 ? sumSweet / totalVolume : 20m;
        decimal baseSour = totalVolume > 0 ? sumSour / totalVolume : 20m;
        decimal baseBitter = totalVolume > 0 ? sumBitter / totalVolume : 15m;
        decimal baseFresh = totalVolume > 0 ? sumFresh / totalVolume : 30m;
        decimal baseBoozy = Math.Clamp(cachedAbv / 35m * 100m, 0m, 100m);

        var ratings = reviewRatings.ToList();
        if (ratings.Count == 0)
        {
            return TasteProfile.Clamp(
                (int)Math.Round(baseSweet),
                (int)Math.Round(baseSour),
                (int)Math.Round(baseBitter),
                (int)Math.Round(baseBoozy),
                (int)Math.Round(baseFresh));
        }

        decimal revSweet = ratings.Sum(r => (r.Sweet - 1) * 25m);
        decimal revSour = ratings.Sum(r => (r.Sour - 1) * 25m);
        decimal revBitter = ratings.Sum(r => (r.Bitter - 1) * 25m);
        decimal revBoozy = ratings.Sum(r => (r.Boozy - 1) * 25m);
        decimal revFresh = ratings.Sum(r => (r.Refreshing - 1) * 25m);
        decimal denom = PriorWeight + ratings.Count;

        return TasteProfile.Clamp(
            (int)Math.Round((PriorWeight * baseSweet + revSweet) / denom),
            (int)Math.Round((PriorWeight * baseSour + revSour) / denom),
            (int)Math.Round((PriorWeight * baseBitter + revBitter) / denom),
            (int)Math.Round((PriorWeight * baseBoozy + revBoozy) / denom),
            (int)Math.Round((PriorWeight * baseFresh + revFresh) / denom));
    }
}
