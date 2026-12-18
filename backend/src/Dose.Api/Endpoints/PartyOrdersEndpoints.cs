using System.Text.Json;
using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Common.Options;
using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Application.Features.Parties.Dtos;
using Dose.Application.Services;
using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dose.Api.Endpoints;

public class PartyOrdersEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parties/{partyId:guid}/orders")
            .WithTags("Party Live Bar Orders")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        // 1. Get orders (KDS queue for Host/Bartender, own orders for Guest)
        group.MapGet("/", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IBacCalculator bacCalculator,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();

            var myParticipant = await context.PartyParticipants
                .AsNoTracking()
                .Where(pp => pp.PartyId == partyId && pp.UserId == userId && pp.Status == PartyParticipantStatus.Joined)
                .Select(pp => new { pp.Role })
                .FirstOrDefaultAsync(ct)
                ?? throw new ForbiddenException("You are not an active participant in this party.");

            bool isBartenderOrHost = myParticipant.Role is PartyRole.Host or PartyRole.Bartender;

            var baseQuery = context.PartyOrders
                .AsNoTracking()
                .Where(o => o.PartyId == partyId);

            if (!isBartenderOrHost)
            {
                baseQuery = baseQuery.Where(o => o.GuestUserId == userId);
            }

            var rawOrders = await baseQuery
                .OrderBy(o => o.Status == PartyOrderStatus.Served || o.Status == PartyOrderStatus.Cancelled)
                .ThenBy(o => o.CreatedAt)
                .Take(isBartenderOrHost ? 60 : 30)
                .Select(o => new
                {
                    o.Id,
                    o.PartyId,
                    o.GuestUserId,
                    GuestUsername = o.GuestUser.Username,
                    o.DrinkId,
                    o.DrinkNameSnapshot,
                    o.DrinkImageUrlSnapshot,
                    GlassType = o.Drink != null ? o.Drink.GlassType : null,
                    PreparationStepsJson = o.Drink != null ? o.Drink.PreparationStepsJson : "[]",
                    Ingredients = o.Drink != null
                        ? o.Drink.DrinkIngredients
                            .OrderBy(di => di.SortOrder)
                            .Select(di => new PartyOrderIngredientDto(
                                di.Ingredient.Name,
                                di.AmountCl,
                                di.DisplayUnitNote,
                                di.IsOptional))
                            .ToList()
                        : new List<PartyOrderIngredientDto>(),
                    o.Notes,
                    o.Status,
                    o.AutoLoggedDrinkLogId,
                    o.CreatedAt,
                    o.ServedAtUtc
                })
                .ToListAsync(ct);

            var safetyByGuest = new Dictionary<Guid, (BacSafetyLevel? Level, bool IsHidden)>();
            if (isBartenderOrHost && rawOrders.Count > 0)
            {
                var guestIds = rawOrders
                    .Where(o => o.Status is PartyOrderStatus.Pending or PartyOrderStatus.Preparing or PartyOrderStatus.Ready)
                    .Select(o => o.GuestUserId)
                    .Distinct()
                    .ToList();

                if (guestIds.Count > 0)
                {
                    safetyByGuest = await ComputeGuestSafetyIndicatorsAsync(
                        partyId,
                        guestIds,
                        context,
                        bacCalculator,
                        dateTimeProvider.UtcNow,
                        ct);
                }
            }

            var result = rawOrders.Select(o =>
            {
                (BacSafetyLevel? level, bool isHidden) = safetyByGuest.TryGetValue(o.GuestUserId, out var s)
                    ? s
                    : (null, false);

                return new PartyOrderDto(
                    o.Id,
                    o.PartyId,
                    o.GuestUserId,
                    o.GuestUsername,
                    o.DrinkId,
                    o.DrinkNameSnapshot,
                    o.DrinkImageUrlSnapshot,
                    o.GlassType,
                    ParseSteps(o.PreparationStepsJson),
                    o.Ingredients,
                    o.Notes,
                    o.Status,
                    level,
                    isHidden,
                    o.AutoLoggedDrinkLogId,
                    o.CreatedAt,
                    o.ServedAtUtc);
            }).ToList();

            return Results.Ok(result);
        });

        // 2. Guest places an order at the Live Bar
        group.MapPost("/", async (
            Guid partyId,
            PlacePartyOrderRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IBacCalculator bacCalculator,
            IOptions<PartyLimitsOptions> limits,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status != PartyStatus.Active)
                throw new DomainException("Orders can only be placed when the party is active.");

            var participant = await context.PartyParticipants
                .AsNoTracking()
                .Where(pp => pp.PartyId == partyId && pp.UserId == userId && pp.Status == PartyParticipantStatus.Joined)
                .Select(pp => new { pp.ShareSafetyStatusWithBartender, Username = pp.User.Username })
                .FirstOrDefaultAsync(ct)
                ?? throw new ForbiddenException("You must join the party to place orders.");

            int openOrdersCount = await context.PartyOrders
                .AsNoTracking()
                .CountAsync(o => o.PartyId == partyId
                                 && o.GuestUserId == userId
                                 && (o.Status == PartyOrderStatus.Pending
                                     || o.Status == PartyOrderStatus.Preparing
                                     || o.Status == PartyOrderStatus.Ready), ct);

            if (openOrdersCount >= limits.Value.MaxOpenOrdersPerGuest)
                throw new DomainException($"You can have at most {limits.Value.MaxOpenOrdersPerGuest} active orders at a time.");

            var drink = await context.Drinks
                .AsNoTracking()
                .Include(d => d.DrinkIngredients.OrderBy(di => di.SortOrder))
                    .ThenInclude(di => di.Ingredient)
                .FirstOrDefaultAsync(d => d.Id == request.DrinkId
                                          && ((d.IsPublished && d.PartyId == null) || d.PartyId == partyId), ct)
                ?? throw new NotFoundException(nameof(Drink), request.DrinkId);

            DateTimeOffset now = dateTimeProvider.UtcNow;
            var order = new PartyOrder(
                partyId,
                userId,
                drink.Id,
                drink.Name,
                drink.ImageUrl,
                request.Notes);

            party.RecordActivity(now);
            await context.PartyOrders.AddAsync(order, ct);
            await context.SaveChangesAsync(ct);

            var safetyMap = await ComputeGuestSafetyIndicatorsAsync(
                partyId,
                [userId],
                context,
                bacCalculator,
                now,
                ct);
            (BacSafetyLevel? level, bool isHidden) = safetyMap.GetValueOrDefault(userId, (null, !participant.ShareSafetyStatusWithBartender));

            var orderDto = new PartyOrderDto(
                order.Id,
                order.PartyId,
                order.GuestUserId,
                participant.Username,
                order.DrinkId,
                order.DrinkNameSnapshot,
                order.DrinkImageUrlSnapshot,
                drink.GlassType,
                ParseSteps(drink.PreparationStepsJson),
                drink.DrinkIngredients
                    .OrderBy(di => di.SortOrder)
                    .Select(di => new PartyOrderIngredientDto(di.Ingredient.Name, di.AmountCl, di.DisplayUnitNote, di.IsOptional))
                    .ToList(),
                order.Notes,
                order.Status,
                level,
                isHidden,
                order.AutoLoggedDrinkLogId,
                order.CreatedAt,
                order.ServedAtUtc);

            await livePublisher.PublishPartyOrderCreatedAsync(partyId, userId, orderDto, ct);
            return Results.Created($"/api/parties/{partyId}/orders/{order.Id}", orderDto);
        })
        .RequireRateLimiting("party-order-policy");

        // 3. Update order status (KDS progression + idempotent auto-logging on Served)
        group.MapPatch("/{orderId:guid}/status", async (
            Guid partyId,
            Guid orderId,
            UpdatePartyOrderStatusRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDrinkLoggingService drinkLoggingService,
            IBacCalculator bacCalculator,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status != PartyStatus.Active)
                throw new DomainException("Orders can only be updated while the party is active.");

            var actor = await context.PartyParticipants
                .AsNoTracking()
                .Where(pp => pp.PartyId == partyId && pp.UserId == userId && pp.Status == PartyParticipantStatus.Joined)
                .Select(pp => new { pp.Role })
                .FirstOrDefaultAsync(ct)
                ?? throw new ForbiddenException("You are not an active participant in this party.");

            bool isBartenderOrHost = actor.Role is PartyRole.Host or PartyRole.Bartender;

            var order = await context.PartyOrders
                .Include(o => o.GuestUser)
                .Include(o => o.Drink)
                    .ThenInclude(d => d!.DrinkIngredients.OrderBy(di => di.SortOrder))
                        .ThenInclude(di => di.Ingredient)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.PartyId == partyId, ct)
                ?? throw new NotFoundException(nameof(PartyOrder), orderId);

            if (request.Status == PartyOrderStatus.Cancelled)
            {
                if (!isBartenderOrHost && (order.GuestUserId != userId || order.Status != PartyOrderStatus.Pending))
                    throw new ForbiddenException("Only bartenders or guests with a pending order can cancel it.");

                order.Cancel();
            }
            else
            {
                if (!isBartenderOrHost)
                    throw new ForbiddenException("Only the party host or a party bartender can update order status.");

                DateTimeOffset now = dateTimeProvider.UtcNow;

                switch (request.Status)
                {
                    case PartyOrderStatus.Preparing:
                        order.StartPreparing(userId);
                        break;
                    case PartyOrderStatus.Ready:
                        order.MarkReady(userId);
                        break;
                    case PartyOrderStatus.Served:
                        if (order.Status == PartyOrderStatus.Served || order.AutoLoggedDrinkLogId.HasValue)
                            throw new DomainException("This order has already been served and logged.");

                        var components = order.Drink?.DrinkIngredients
                            .Select(di => new DrinkLogComponentInput(
                                di.IngredientId,
                                di.Ingredient.Name,
                                di.Ingredient.Category,
                                di.Ingredient.Abv,
                                di.AmountCl))
                            .ToList() ?? [];

                        var outcome = await drinkLoggingService.LogDrinkForUserAsync(
                            order.GuestUserId,
                            order.DrinkId,
                            order.DrinkNameSnapshot,
                            isCustomized: false,
                            now,
                            components,
                            notes: $"Served at {party.Name}",
                            stomachState: StomachState.LightSnack,
                            glassType: order.Drink?.GlassType,
                            ct: ct);

                        order.MarkServed(userId, outcome.DrinkLog.Id, now);
                        party.RecordActivity(now);

                        var servedNotif = new Notification(
                            recipientUserId: order.GuestUserId,
                            type: NotificationType.PartyOrderServed,
                            title: "Drink Served & Logged",
                            body: $"Your {order.DrinkNameSnapshot} was served at {party.Name} and added to your BAC log.",
                            actorUserId: userId,
                            payloadJson: JsonSerializer.Serialize(new { partyId, orderId = order.Id }));

                        await context.Notifications.AddAsync(servedNotif, ct);
                        await context.SaveChangesAsync(ct);

                        await livePublisher.PublishBacUpdatedAsync(order.GuestUserId, outcome.BacStatus, ct);
                        await livePublisher.PublishNotificationAsync(
                            order.GuestUserId,
                            new NotificationDto(servedNotif.Id, servedNotif.Type, servedNotif.Title, servedNotif.Body, servedNotif.PayloadJson, servedNotif.IsRead, servedNotif.CreatedAt, servedNotif.ReadAtUtc),
                            ct);

                        var servedOrderDto = BuildOrderDto(order, level: null, isHidden: false);
                        await livePublisher.PublishPartyOrderUpdatedAsync(partyId, order.GuestUserId, servedOrderDto, ct);
                        await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);
                        return Results.Ok(servedOrderDto);

                    default:
                        throw new DomainException("Unsupported order status transition.");
                }
            }

            party.RecordActivity(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);

            var safetyMap = await ComputeGuestSafetyIndicatorsAsync(
                partyId,
                [order.GuestUserId],
                context,
                bacCalculator,
                dateTimeProvider.UtcNow,
                ct);
            (BacSafetyLevel? lvl, bool hidden) = safetyMap.GetValueOrDefault(order.GuestUserId, (null, false));

            var updatedDto = BuildOrderDto(order, lvl, hidden);
            await livePublisher.PublishPartyOrderUpdatedAsync(partyId, order.GuestUserId, updatedDto, ct);

            return Results.Ok(updatedDto);
        });
    }

    private static PartyOrderDto BuildOrderDto(PartyOrder order, BacSafetyLevel? level, bool isHidden)
    {
        return new PartyOrderDto(
            order.Id,
            order.PartyId,
            order.GuestUserId,
            order.GuestUser.Username,
            order.DrinkId,
            order.DrinkNameSnapshot,
            order.DrinkImageUrlSnapshot,
            order.Drink?.GlassType,
            ParseSteps(order.Drink?.PreparationStepsJson),
            order.Drink?.DrinkIngredients
                .OrderBy(di => di.SortOrder)
                .Select(di => new PartyOrderIngredientDto(di.Ingredient.Name, di.AmountCl, di.DisplayUnitNote, di.IsOptional))
                .ToList() ?? [],
            order.Notes,
            order.Status,
            level,
            isHidden,
            order.AutoLoggedDrinkLogId,
            order.CreatedAt,
            order.ServedAtUtc);
    }

    private static IReadOnlyList<string> ParseSteps(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static async Task<Dictionary<Guid, (BacSafetyLevel? Level, bool IsHidden)>> ComputeGuestSafetyIndicatorsAsync(
        Guid partyId,
        IReadOnlyCollection<Guid> guestIds,
        IApplicationDbContext context,
        IBacCalculator bacCalculator,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var result = new Dictionary<Guid, (BacSafetyLevel? Level, bool IsHidden)>();
        if (guestIds.Count == 0)
            return result;

        var participants = await context.PartyParticipants
            .AsNoTracking()
            .Where(pp => pp.PartyId == partyId && guestIds.Contains(pp.UserId))
            .Select(pp => new
            {
                pp.UserId,
                pp.ShareSafetyStatusWithBartender,
                pp.User.WeightKg,
                pp.User.HeightCm,
                pp.User.Sex,
                pp.User.BirthYear
            })
            .ToListAsync(ct);

        var consentedIds = participants
            .Where(p => p.ShareSafetyStatusWithBartender)
            .Select(p => p.UserId)
            .ToList();

        DateTimeOffset twelveHoursAgo = now.AddHours(-12);

        var drinkLogsByUser = consentedIds.Count == 0
            ? new Dictionary<Guid, List<DrinkEventInput>>()
            : (await context.DrinkLogs
                .AsNoTracking()
                .Where(l => consentedIds.Contains(l.UserId) && l.ConsumedAt >= twelveHoursAgo && l.ConsumedAt <= now)
                .Select(l => new
                {
                    l.UserId,
                    Event = new DrinkEventInput(
                        l.Id,
                        l.DrinkNameSnapshot,
                        l.ConsumedAt,
                        l.TotalPureAlcoholGrams,
                        l.TotalVolumeCl,
                        l.EffectiveAbv,
                        l.Notes,
                        null,
                        l.StomachState,
                        l.TotalKcal)
                })
                .ToListAsync(ct))
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Event).ToList());

        var waterLogsByUser = consentedIds.Count == 0
            ? new Dictionary<Guid, List<WaterEventInput>>()
            : (await context.WaterLogs
                .AsNoTracking()
                .Where(w => consentedIds.Contains(w.UserId) && w.ConsumedAt >= twelveHoursAgo && w.ConsumedAt <= now)
                .Select(w => new
                {
                    w.UserId,
                    Event = new WaterEventInput(w.Id, w.AmountCl, w.ConsumedAt)
                })
                .ToListAsync(ct))
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Event).ToList());

        foreach (var p in participants)
        {
            if (!p.ShareSafetyStatusWithBartender)
            {
                result[p.UserId] = (null, true);
                continue;
            }

            var drinks = drinkLogsByUser.GetValueOrDefault(p.UserId, []);
            var waters = waterLogsByUser.GetValueOrDefault(p.UserId, []);
            var bac = bacCalculator.ComputeRollingBac(
                p.WeightKg,
                p.HeightCm,
                p.Sex,
                p.BirthYear,
                drinks,
                waters,
                now);

            result[p.UserId] = (bac.SafetyLevel, false);
        }

        return result;
    }
}
