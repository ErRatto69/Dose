using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.BatchPlanner.Dtos;
using Dose.Application.Services;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ValidationException = Dose.Application.Common.Exceptions.ValidationException;

namespace Dose.Api.Endpoints;

public class BatchPlannerEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/batch-planner")
            .WithTags("Batch Planner")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        group.MapPost("/recommend", async (
            BatchRecommendRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IRecipeMatcher recipeMatcher,
            IBatchPlannerService batchPlannerService,
            IValidator<BatchRecommendRequestDto> validator,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();

            var publishedDrinks = await context.Drinks
                .AsNoTracking()
                .Where(d => d.IsPublished && d.PartyId == null)
                .Include(d => d.DrinkIngredients)
                    .ThenInclude(di => di.Ingredient)
                .ToListAsync(ct);

            IReadOnlyList<Drink> candidates = publishedDrinks;

            if (request.UseMyCabinetOnly)
            {
                var myCabinetIngredients = await context.CabinetItems
                    .AsNoTracking()
                    .Where(c => c.UserId == userId)
                    .Select(c => c.Ingredient)
                    .ToListAsync(ct);

                var exactDrinkIds = recipeMatcher
                    .MatchDrinks(publishedDrinks, myCabinetIngredients, maxMissingAllowed: 0)
                    .Select(m => m.DrinkId)
                    .ToHashSet();

                candidates = publishedDrinks.Where(d => exactDrinkIds.Contains(d.Id)).ToList();
            }

            if (request.Mode == BatchMode.Random)
            {
                var randomRecs = batchPlannerService.RecommendForRandomGroup(candidates, request.Headcount);
                return Results.Ok(new BatchRecommendResponseDto(
                    BatchMode.Random,
                    request.Headcount,
                    request.UseMyCabinetOnly,
                    FriendsAnalyzedCount: 0,
                    GroupTasteHighlights: ["Balanced batch selection scaled with ice dilution"],
                    Recommendations: randomRecs));
            }

            // Friends mode: strictly verify every friendUserId is an Accepted friend
            var distinctFriendIds = (request.FriendUserIds ?? [])
                .Where(id => id != userId)
                .Distinct()
                .ToList();

            if (distinctFriendIds.Count == 0)
                throw new ForbiddenException("Select at least one accepted friend.");

            var acceptedFriendIds = await context.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted
                            && ((f.UserLowId == userId && distinctFriendIds.Contains(f.UserHighId))
                                || (f.UserHighId == userId && distinctFriendIds.Contains(f.UserLowId))))
                .Select(f => f.UserLowId == userId ? f.UserHighId : f.UserLowId)
                .ToListAsync(ct);

            if (acceptedFriendIds.Count != distinctFriendIds.Count)
                throw new ForbiddenException("You can only include accepted friends in group batch planning.");

            // Fetch last 30 drink logs per friend anonymously (no raw logs returned to caller)
            var allSamples = new List<FriendHistorySample>();
            var ingredientLookup = await context.Ingredients
                .AsNoTracking()
                .Select(i => new { i.Id, i.SubCategory, i.Flavor })
                .ToDictionaryAsync(i => i.Id, ct);

            foreach (Guid friendId in distinctFriendIds)
            {
                var friendLogs = await context.DrinkLogs
                    .AsNoTracking()
                    .Where(l => l.UserId == friendId)
                    .OrderByDescending(l => l.ConsumedAt)
                    .Take(30)
                    .Select(l => new
                    {
                        l.EffectiveAbv,
                        TasteProfile = l.Drink != null ? l.Drink.TasteProfile : null,
                        IngredientIds = l.Items
                            .Where(i => i.IngredientId != null)
                            .Select(i => i.IngredientId!.Value)
                            .ToList()
                    })
                    .ToListAsync(ct);

                foreach (var log in friendLogs)
                {
                    var ings = log.IngredientIds
                        .Where(id => ingredientLookup.ContainsKey(id))
                        .Select(id => (ingredientLookup[id].SubCategory, ingredientLookup[id].Flavor))
                        .ToList();

                    allSamples.Add(new FriendHistorySample(log.EffectiveAbv, log.TasteProfile, ings));
                }
            }

            var (recommendations, highlights) = batchPlannerService.RecommendForFriendsGroup(
                candidates,
                allSamples,
                request.Headcount);

            return Results.Ok(new BatchRecommendResponseDto(
                BatchMode.Friends,
                request.Headcount,
                request.UseMyCabinetOnly,
                FriendsAnalyzedCount: distinctFriendIds.Count,
                GroupTasteHighlights: highlights,
                Recommendations: recommendations));
        });
    }
}
