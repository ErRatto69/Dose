using Dose.Application.Services;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Dose.Domain.ValueObjects;
using FluentAssertions;

namespace Dose.UnitTests.Services;

public class BatchPlannerServiceTests
{
    [Fact]
    public void ScaleDrinkForBatch_ScalesIngredientsAndComputesDilutionByStyle()
    {
        var service = new BatchPlannerService();
        var gin = new Ingredient("London Dry Gin", IngredientCategory.Spirit, "Gin", 40m);
        var lemon = new Ingredient("Lemon Juice", IngredientCategory.Mixer, "Juice", 0m, flavor: "Citrus");

        var drink = new Drink("Gin Sour", "Crisp and tart", "[\"Shake with ice\"]");
        drink.SetPreparationStyle(PreparationStyle.Shaken);
        drink.DrinkIngredients.Add(new DrinkIngredient(drink.Id, gin.Id, 5m) { Ingredient = gin });
        drink.DrinkIngredients.Add(new DrinkIngredient(drink.Id, lemon.Id, 3m) { Ingredient = lemon });

        var scaled = service.ScaleDrinkForBatch(drink, servings: 10, score: 1.0, reasons: ["Test"]);

        scaled.PreDilutionVolumeCl.Should().Be(80m);
        scaled.DilutionWaterCl.Should().Be(20m); // 25% for Shaken
        scaled.TotalBatchVolumeCl.Should().Be(100m);
        scaled.ScaledIngredients.Should().Contain(i => i.Name == "London Dry Gin" && i.BatchTotalCl == 50m);
    }

    [Fact]
    public void RecommendForFriendsGroup_RanksMatchingSpiritsAndTasteHighest()
    {
        var service = new BatchPlannerService();
        var gin = new Ingredient("Gin", IngredientCategory.Spirit, "Gin", 40m);
        var tequila = new Ingredient("Tequila", IngredientCategory.Spirit, "Tequila", 40m);
        var lime = new Ingredient("Lime", IngredientCategory.Mixer, "Juice", 0m, flavor: "Citrus");

        var ginGimlet = new Drink("Gimlet", "Gin & lime", "[\"Shake\"]");
        ginGimlet.SetPreparationStyle(PreparationStyle.Shaken);
        ginGimlet.UpdateTasteProfile(new TasteProfile(30, 80, 10, 55, 70), 0);
        ginGimlet.DrinkIngredients.Add(new DrinkIngredient(ginGimlet.Id, gin.Id, 6m) { Ingredient = gin });
        ginGimlet.DrinkIngredients.Add(new DrinkIngredient(ginGimlet.Id, lime.Id, 3m) { Ingredient = lime });

        var margarita = new Drink("Margarita", "Tequila & lime", "[\"Shake\"]");
        margarita.SetPreparationStyle(PreparationStyle.Shaken);
        margarita.UpdateTasteProfile(new TasteProfile(30, 80, 10, 55, 70), 0);
        margarita.DrinkIngredients.Add(new DrinkIngredient(margarita.Id, tequila.Id, 5m) { Ingredient = tequila });
        margarita.DrinkIngredients.Add(new DrinkIngredient(margarita.Id, lime.Id, 3m) { Ingredient = lime });

        var samples = new List<FriendHistorySample>
        {
            new(22m, new TasteProfile(30, 80, 10, 55, 70), [("Gin", null), ("Juice", "Citrus")]),
            new(20m, new TasteProfile(35, 75, 10, 50, 75), [("Gin", null), ("Juice", "Citrus")])
        };

        var (recs, highlights) = service.RecommendForFriendsGroup([margarita, ginGimlet], samples, headcount: 6);

        recs.Should().HaveCount(2);
        recs[0].Name.Should().Be("Gimlet");
        highlights.Should().Contain(h => h.Contains("Gin"));
    }
}
