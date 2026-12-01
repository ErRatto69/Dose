using Dose.Domain.Enums;

namespace Dose.Application.Features.Parties.Dtos;

public record PartyOrderIngredientDto(
    string Name,
    decimal AmountCl,
    string? DisplayUnitNote,
    bool IsOptional);

public record PartyOrderDto(
    Guid Id,
    Guid PartyId,
    Guid GuestUserId,
    string GuestUsername,
    Guid? DrinkId,
    string DrinkName,
    string? DrinkImageUrl,
    string? GlassType,
    IReadOnlyList<string> PreparationSteps,
    IReadOnlyList<PartyOrderIngredientDto> Ingredients,
    string? Notes,
    PartyOrderStatus Status,
    BacSafetyLevel? GuestSafetyLevel,
    bool IsSafetyHidden,
    Guid? AutoLoggedDrinkLogId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ServedAtUtc);

public record PlacePartyOrderRequestDto(
    Guid DrinkId,
    string? Notes);

public record UpdatePartyOrderStatusRequestDto(
    PartyOrderStatus Status);
