namespace Dose.Application.Features.Reviews.Dtos;

public record ReviewDto(
    Guid Id,
    Guid DrinkId,
    string DrinkName,
    Guid UserId,
    string Username,
    short Rating,
    string? Comment,
    DateTimeOffset CreatedAt,
    short? TasteSweet = null,
    short? TasteSour = null,
    short? TasteBitter = null,
    short? TasteBoozy = null,
    short? TasteRefreshing = null
);