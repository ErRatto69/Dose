namespace Dose.Application.Features.BatchPlanner.Dtos;

public enum BatchMode
{
    Random,
    Friends
}

public record BatchRecommendRequestDto(
    BatchMode Mode,
    int Headcount,
    bool UseMyCabinetOnly = false,
    IReadOnlyList<Guid>? FriendUserIds = null);

public record BatchScaledIngredientDto(
    string Name,
    string Category,
    decimal SingleServingCl,
    decimal BatchTotalCl,
    string? DisplayUnitNote,
    bool IsOptional);

public record BatchDrinkRecommendationDto(
    Guid DrinkId,
    string Name,
    string? ImageUrl,
    string? GlassType,
    string PreparationStyle,
    decimal CachedAbv,
    int Servings,
    decimal PreDilutionVolumeCl,
    decimal DilutionWaterCl,
    decimal TotalBatchVolumeCl,
    double MatchScore,
    IReadOnlyList<string> MatchReasons,
    IReadOnlyList<BatchScaledIngredientDto> ScaledIngredients);

public record BatchRecommendResponseDto(
    BatchMode Mode,
    int Headcount,
    bool UsedCabinetFilter,
    int FriendsAnalyzedCount,
    IReadOnlyList<string> GroupTasteHighlights,
    IReadOnlyList<BatchDrinkRecommendationDto> Recommendations);
