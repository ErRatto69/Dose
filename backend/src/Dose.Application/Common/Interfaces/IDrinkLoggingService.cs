using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Domain.Entities;
using Dose.Domain.Enums;

namespace Dose.Application.Common.Interfaces;

public record DrinkLogComponentInput(
    Guid? IngredientId,
    string IngredientName,
    IngredientCategory Category,
    decimal Abv,
    decimal AmountCl);

public record LoggedDrinkOutcome(
    DrinkLog DrinkLog,
    BacStatusDto BacStatus);

public interface IDrinkLoggingService
{
    Task<LoggedDrinkOutcome> LogDrinkForUserAsync(
        Guid userId,
        Guid? drinkId,
        string drinkNameSnapshot,
        bool isCustomized,
        DateTimeOffset consumedAt,
        IReadOnlyList<DrinkLogComponentInput> components,
        string? notes = null,
        StomachState stomachState = StomachState.LightSnack,
        string? glassType = null,
        CancellationToken ct = default);
}
