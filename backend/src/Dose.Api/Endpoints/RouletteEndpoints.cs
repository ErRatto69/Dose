using System.Security.Cryptography;
using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Drinks.Dtos;
using Dose.Application.Services;
using Dose.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dose.Api.Endpoints;

public record RouletteResponseDto(
    DrinkCatalogItemDto? Winner,
    IReadOnlyList<DrinkCatalogItemDto> ReelCandidates,
    int TotalMatchingCount);

public class RouletteEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/drinks")
            .WithTags("Speakeasy Roulette")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        group.MapGet("/roulette", async (
            bool? cabinetOnly,
            string? strengthTier,
            string? excludeIds,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IRecipeMatcher recipeMatcher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();

            var query = context.Drinks
                .AsNoTracking()
                .Where(d => d.IsPublished && d.PartyId == null);

            if (!string.IsNullOrWhiteSpace(strengthTier))
            {
                query = strengthTier.Trim().ToLowerInvariant() switch
                {
                    "light" => query.Where(d => d.CachedBottleScore <= 3 || d.CachedAbv < 12m),
                    "medium" => query.Where(d => (d.CachedBottleScore >= 4 && d.CachedBottleScore <= 6) || (d.CachedAbv >= 12m && d.CachedAbv <= 22m)),
                    "strong" => query.Where(d => d.CachedBottleScore >= 7 || d.CachedAbv > 22m),
                    _ => query
                };
            }

            List<Drink> candidates;
            if (cabinetOnly == true)
            {
                var availableIngredients = await context.CabinetItems
                    .AsNoTracking()
                    .Where(c => c.UserId == userId)
                    .Select(c => c.Ingredient)
                    .ToListAsync(ct);

                if (availableIngredients.Count == 0)
                {
                    return Results.Ok(new RouletteResponseDto(null, [], 0));
                }

                var drinksWithIngredients = await query
                    .Include(d => d.DrinkIngredients)
                        .ThenInclude(di => di.Ingredient)
                    .Include(d => d.Reviews)
                    .ToListAsync(ct);

                var exactIds = recipeMatcher
                    .MatchDrinks(drinksWithIngredients, availableIngredients, maxMissingAllowed: 0)
                    .Select(m => m.DrinkId)
                    .ToHashSet();

                candidates = drinksWithIngredients.Where(d => exactIds.Contains(d.Id)).ToList();
            }
            else
            {
                candidates = await query
                    .Include(d => d.Reviews)
                    .ToListAsync(ct);
            }

            if (candidates.Count == 0)
            {
                return Results.Ok(new RouletteResponseDto(null, [], 0));
            }

            var excludedSet = new HashSet<Guid>();
            if (!string.IsNullOrWhiteSpace(excludeIds))
            {
                foreach (string token in excludeIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Guid.TryParse(token, out Guid parsed))
                        excludedSet.Add(parsed);
                }
            }

            var pool = candidates.Where(d => !excludedSet.Contains(d.Id)).ToList();
            if (pool.Count == 0)
            {
                pool = candidates;
            }

            int totalMatching = pool.Count;
            int winnerIdx = RandomNumberGenerator.GetInt32(pool.Count);
            var winnerEntity = pool[winnerIdx];

            // Build up to 12 reel candidates including winner
            var reelEntities = pool
                .OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue))
                .Take(12)
                .ToList();

            if (!reelEntities.Any(d => d.Id == winnerEntity.Id))
            {
                reelEntities[0] = winnerEntity;
            }

            static DrinkCatalogItemDto ToDto(Drink d) => new(
                d.Id,
                d.Name,
                d.Description,
                d.GlassType,
                d.ImageUrl,
                d.CachedTotalVolumeCl,
                d.CachedAbv,
                d.CachedBottleScore,
                d.Reviews.Count > 0 ? Math.Round(d.Reviews.Average(r => (double)r.Rating), 1) : 0,
                d.Reviews.Count,
                d.IsPublished,
                d.CreatedByUserId,
                d.IsLockedByCreator,
                CanEdit: false,
                CanDelete: false,
                EstimatedKcal: d.CachedKcal,
                TasteProfile: new TasteProfileDto(
                    d.TasteProfile.Sweet,
                    d.TasteProfile.Sour,
                    d.TasteProfile.Bitter,
                    d.TasteProfile.Boozy,
                    d.TasteProfile.Refreshing));

            return Results.Ok(new RouletteResponseDto(
                ToDto(winnerEntity),
                reelEntities.Select(ToDto).ToList(),
                totalMatching));
        });
    }
}
