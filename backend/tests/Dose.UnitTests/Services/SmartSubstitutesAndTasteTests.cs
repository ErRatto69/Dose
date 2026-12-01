using Dose.Application.Services;
using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentAssertions;

namespace Dose.UnitTests.Services;

public class SmartSubstitutesAndTasteTests
{
    [Fact]
    public void RecipeMatcher_SuggestsCompatibleSubstitute_AndExcludesClashingFlavors()
    {
        var gin = new Ingredient("London Dry Gin", IngredientCategory.Spirit, "Gin", 40m);
        var citrusVodka = new Ingredient("Citrus Vodka", IngredientCategory.Spirit, "Vodka", 40m, flavor: "Citrus");
        var plainVodka = new Ingredient("Plain Vodka", IngredientCategory.Spirit, "Vodka", 40m);
        var spicedRum = new Ingredient("Spiced Rum", IngredientCategory.Spirit, "Rum", 40m, flavor: "Spiced");
        var coconutRum = new Ingredient("Coconut Rum", IngredientCategory.Spirit, "Rum", 21m, flavor: "Coconut");

        var drinkWithCitrusVodka = new Drink("Lemon Drop", "Tart vodka cocktail", "[\"Shake\"]");
        drinkWithCitrusVodka.DrinkIngredients.Add(new DrinkIngredient(drinkWithCitrusVodka.Id, gin.Id, 3m) { Ingredient = gin });
        drinkWithCitrusVodka.DrinkIngredients.Add(new DrinkIngredient(drinkWithCitrusVodka.Id, citrusVodka.Id, 3m) { Ingredient = citrusVodka });

        var drinkWithSpicedRum = new Drink("Spiced Grog", "Warm rum cocktail", "[\"Build\"]");
        drinkWithSpicedRum.DrinkIngredients.Add(new DrinkIngredient(drinkWithSpicedRum.Id, gin.Id, 3m) { Ingredient = gin });
        drinkWithSpicedRum.DrinkIngredients.Add(new DrinkIngredient(drinkWithSpicedRum.Id, spicedRum.Id, 3m) { Ingredient = spicedRum });

        var matcher = new RecipeMatcher();
        var results = matcher.MatchDrinks(
            [drinkWithCitrusVodka, drinkWithSpicedRum],
            [gin, plainVodka, coconutRum],
            maxMissingAllowed: 2);

        var vodkaMatch = results.Single(r => r.Name == "Lemon Drop");
        vodkaMatch.MatchType.Should().Be("MISSING_ONE");
        vodkaMatch.SuggestedSubstitutes.Should().NotBeNull();
        vodkaMatch.SuggestedSubstitutes!.Should().ContainSingle(s => s.SubstituteIngredientName == "Plain Vodka" && s.Compatibility == "Medium");

        var rumMatch = results.Single(r => r.Name == "Spiced Grog");
        rumMatch.MatchType.Should().Be("MISSING_ONE");
        rumMatch.SuggestedSubstitutes.Should().BeEmpty();
    }

    [Fact]
    public void TasteProfileCalculator_BlendsIngredientsAndBayesianReviews()
    {
        var calc = new TasteProfileCalculator();
        var spirit = new Ingredient("Gin", IngredientCategory.Spirit, "Gin", 40m);
        spirit.SetTasteNotes(10, 0, 20, 30);

        var lime = new Ingredient("Lime Juice", IngredientCategory.Mixer, "Juice", 0m, flavor: "Lime");
        lime.SetTasteNotes(10, 90, 10, 80);

        var baseProfile = calc.Compute(20m, [(spirit, 5m), (lime, 5m)], []);
        baseProfile.Sour.Should().Be(45);
        baseProfile.Boozy.Should().Be(57);

        // One max-sweet review (5 -> 100) pulls Sweet from 10 toward (5*10 + 100)/6 = 25
        var enrichedProfile = calc.Compute(20m, [(spirit, 5m), (lime, 5m)], [(5, 3, 1, 3, 4)]);
        enrichedProfile.Sweet.Should().Be(25);
    }

    [Fact]
    public void Review_SetTasteRatings_RejectsOutOfRangeValues()
    {
        var review = new Review(Guid.NewGuid(), Guid.NewGuid(), 4, "Nice");
        var act = () => review.SetTasteRatings(6, 3, 3, 3, 3);
        act.Should().Throw<DomainException>();
    }
}
