using System.Text.Json;
using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Common.Options;
using Dose.Application.Features.Drinks.Commands;
using Dose.Application.Features.Drinks.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Application.Features.Parties.Dtos;
using Dose.Application.Services;
using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ValidationException = Dose.Application.Common.Exceptions.ValidationException;

namespace Dose.Api.Endpoints;

public class PartiesEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parties")
            .WithTags("Parties")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        // 1. List user's parties (active, scheduled, recent closed within 7 days)
        group.MapGet("/", ListPartiesAsync);

        // 2. Create active or scheduled party
        group.MapPost("/", async (
            CreatePartyRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IValidator<CreatePartyRequestDto> validator,
            IOptions<PartyLimitsOptions> limits,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            DateTimeOffset now = dateTimeProvider.UtcNow;
            var opts = limits.Value;

            if (request.ScheduledStartUtc.HasValue)
            {
                if (request.ScheduledStartUtc.Value <= now.AddMinutes(1))
                    throw new DomainException("Scheduled start time must be in the future.");
                if (request.ScheduledStartUtc.Value > now.AddDays(opts.MaxScheduleHorizonDays))
                    throw new DomainException($"Parties can only be scheduled up to {opts.MaxScheduleHorizonDays} days ahead.");

                int scheduledCount = await context.Parties
                    .AsNoTracking()
                    .CountAsync(p => p.HostUserId == userId && p.Status == PartyStatus.Scheduled, ct);
                if (scheduledCount >= opts.MaxScheduledPartiesPerUser)
                    throw new DomainException($"You can have at most {opts.MaxScheduledPartiesPerUser} scheduled parties.");
            }
            else
            {
                int activeCount = await context.Parties
                    .AsNoTracking()
                    .CountAsync(p => p.HostUserId == userId && p.Status == PartyStatus.Active, ct);
                if (activeCount >= opts.MaxActivePartiesPerUser)
                    throw new DomainException($"You can host at most {opts.MaxActivePartiesPerUser} active parties at once.");
            }

            int maxParticipants = Math.Clamp(request.MaxParticipants ?? opts.MaxParticipantsPerParty, 2, opts.MaxParticipantsPerParty);
            string inviteCode = await GenerateUniqueInviteCodeAsync(context, ct);

            var party = new Party(
                request.Name,
                userId,
                maxParticipants,
                now,
                request.ScheduledStartUtc,
                request.Description,
                inviteCode);

            var hostParticipant = new PartyParticipant(
                party.Id,
                userId,
                PartyRole.Host,
                PartyParticipantStatus.Joined,
                shareSafetyStatusWithBartender: true,
                now);

            await context.Parties.AddAsync(party, ct);
            await context.PartyParticipants.AddAsync(hostParticipant, ct);
            await context.SaveChangesAsync(ct);

            var hostUsername = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync(ct) ?? "Host";

            return Results.Created($"/api/parties/{party.Id}", new PartySummaryDto(
                party.Id,
                party.Name,
                party.Description,
                party.Status,
                party.HostUserId,
                hostUsername,
                PartyRole.Host,
                PartyParticipantStatus.Joined,
                1,
                party.MaxParticipants,
                party.ScheduledStartUtc,
                party.StartedAtUtc,
                party.ClosedAtUtc,
                party.LastActivityAtUtc));
        });

        // 3. Get party detail
        group.MapGet("/{partyId:guid}", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();

            var myParticipation = await context.PartyParticipants
                .AsNoTracking()
                .Where(pp => pp.PartyId == partyId && pp.UserId == userId)
                .Select(pp => new { pp.Role, pp.Status, pp.ShareSafetyStatusWithBartender })
                .FirstOrDefaultAsync(ct);

            if (myParticipation is null || myParticipation.Status is PartyParticipantStatus.Left or PartyParticipantStatus.Removed)
                throw new ForbiddenException("You do not have access to this party.");

            var party = await context.Parties
                .AsNoTracking()
                .Where(p => p.Id == partyId)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Status,
                    p.InviteCode,
                    p.HostUserId,
                    HostUsername = p.HostUser.Username,
                    p.MaxParticipants,
                    p.ScheduledStartUtc,
                    p.StartedAtUtc,
                    p.ClosedAtUtc,
                    p.LastActivityAtUtc
                })
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            var participants = await context.PartyParticipants
                .AsNoTracking()
                .Where(pp => pp.PartyId == partyId && (pp.Status == PartyParticipantStatus.Joined || pp.Status == PartyParticipantStatus.Invited))
                .OrderByDescending(pp => pp.Role == PartyRole.Host)
                .ThenByDescending(pp => pp.Role == PartyRole.Bartender)
                .ThenBy(pp => pp.User.Username)
                .Select(pp => new PartyParticipantDto(
                    pp.UserId,
                    pp.User.Username,
                    pp.Role,
                    pp.Status,
                    pp.ShareSafetyStatusWithBartender,
                    pp.JoinedAtUtc))
                .ToListAsync(ct);

            var featuredMenu = await context.PartyFeaturedDrinks
                .AsNoTracking()
                .Where(f => f.PartyId == partyId)
                .OrderBy(f => f.DisplayOrder)
                .Select(f => new PartyFeaturedDrinkDto(
                    f.DrinkId,
                    f.Drink.Name,
                    f.Drink.Description,
                    f.Drink.GlassType,
                    f.Drink.ImageUrl,
                    f.Drink.CachedTotalVolumeCl,
                    f.Drink.CachedAbv,
                    f.Drink.CachedBottleScore,
                    f.Drink.CachedKcal,
                    f.Drink.PartyId != null,
                    f.DisplayOrder,
                    f.CuratedNote))
                .ToListAsync(ct);

            bool canManagePartyDrinks = myParticipation.Role is PartyRole.Host or PartyRole.Bartender;
            var partyDrinks = await context.Drinks
                .AsNoTracking()
                .Where(d => d.PartyId == partyId)
                .OrderBy(d => d.Name)
                .Select(d => new DrinkCatalogItemDto(
                    d.Id,
                    d.Name,
                    d.Description,
                    d.GlassType,
                    d.ImageUrl,
                    d.CachedTotalVolumeCl,
                    d.CachedAbv,
                    d.CachedBottleScore,
                    0,
                    0,
                    false,
                    d.CreatedByUserId,
                    d.IsLockedByCreator,
                    canManagePartyDrinks,
                    canManagePartyDrinks,
                    d.CachedKcal))
                .ToListAsync(ct);

            string? visibleInviteCode = party.Status != PartyStatus.Closed && myParticipation.Status == PartyParticipantStatus.Joined
                ? party.InviteCode
                : null;

            return Results.Ok(new PartyDetailDto(
                party.Id,
                party.Name,
                party.Description,
                party.Status,
                visibleInviteCode,
                party.HostUserId,
                party.HostUsername,
                myParticipation.Role,
                myParticipation.Status,
                myParticipation.ShareSafetyStatusWithBartender,
                party.MaxParticipants,
                party.ScheduledStartUtc,
                party.StartedAtUtc,
                party.ClosedAtUtc,
                party.LastActivityAtUtc,
                participants,
                featuredMenu,
                partyDrinks));
        });

        // 3b. Get party drinks leaderboard
        group.MapGet("/{partyId:guid}/leaderboard", GetPartyLeaderboardAsync);

        // 4. Host updates party name/description
        group.MapPut("/{partyId:guid}", async (
            Guid partyId,
            UpdatePartyRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IValidator<UpdatePartyRequestDto> validator,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.HostUserId != userId)
                throw new ForbiddenException("Only the party host can rename or edit this party.");

            party.UpdateDetails(request.Name, request.Description, dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 4b. Host activates a scheduled party early
        group.MapPost("/{partyId:guid}/activate", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.HostUserId != userId)
                throw new ForbiddenException("Only the party host can activate this party.");

            party.Activate(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 5. Host closes party (deletes ephemeral drinks & disk images)
        group.MapPost("/{partyId:guid}/close", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IPartyCleanupService cleanupService,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var hostId = await context.Parties
                .AsNoTracking()
                .Where(p => p.Id == partyId)
                .Select(p => (Guid?)p.HostUserId)
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (hostId != userId)
                throw new ForbiddenException("Only the party host can close this party.");

            await cleanupService.ClosePartyAsync(partyId, "ManualHostClose", ct);
            return Results.NoContent();
        });

        // 6. Host invites accepted friends
        group.MapPost("/{partyId:guid}/invite", async (
            Guid partyId,
            InviteFriendsToPartyRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.HostUserId != userId)
                throw new ForbiddenException("Only the party host can invite friends.");
            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot invite guests to a closed party.");

            var distinctFriendIds = request.FriendUserIds.Where(id => id != userId).Distinct().ToList();
            if (distinctFriendIds.Count == 0)
                return Results.NoContent();

            var acceptedFriendships = await context.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted
                            && ((f.UserLowId == userId && distinctFriendIds.Contains(f.UserHighId))
                                || (f.UserHighId == userId && distinctFriendIds.Contains(f.UserLowId))))
                .Select(f => f.UserLowId == userId ? f.UserHighId : f.UserLowId)
                .ToListAsync(ct);

            var validFriendSet = acceptedFriendships.ToHashSet();
            if (validFriendSet.Count != distinctFriendIds.Count)
                throw new ForbiddenException("You can only invite accepted friends.");

            var existingParticipants = await context.PartyParticipants
                .Where(pp => pp.PartyId == partyId && validFriendSet.Contains(pp.UserId))
                .ToDictionaryAsync(pp => pp.UserId, ct);

            var hostUsername = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync(ct) ?? "Host";

            DateTimeOffset now = dateTimeProvider.UtcNow;
            var notifications = new List<Notification>();
            string payloadJson = JsonSerializer.Serialize(new { partyId });

            foreach (Guid friendId in distinctFriendIds)
            {
                if (existingParticipants.TryGetValue(friendId, out var existing))
                {
                    if (existing.Status == PartyParticipantStatus.Joined)
                        continue;
                    existing.ReInvite();
                }
                else
                {
                    await context.PartyParticipants.AddAsync(new PartyParticipant(
                        partyId,
                        friendId,
                        PartyRole.Guest,
                        PartyParticipantStatus.Invited,
                        shareSafetyStatusWithBartender: true,
                        now), ct);
                }

                var notification = new Notification(
                    recipientUserId: friendId,
                    type: NotificationType.PartyInviteReceived,
                    title: "Party Invitation",
                    body: $"{hostUsername} invited you to {party.Name}.",
                    actorUserId: userId,
                    payloadJson: payloadJson);
                notifications.Add(notification);
                await context.Notifications.AddAsync(notification, ct);
            }

            await context.SaveChangesAsync(ct);

            foreach (var n in notifications)
            {
                await livePublisher.PublishNotificationAsync(
                    n.RecipientUserId,
                    new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.PayloadJson, n.IsRead, n.CreatedAt, n.ReadAtUtc),
                    ct);
            }
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 7. Join party by invite code
        group.MapPost("/join-by-code", async (
            JoinPartyByCodeRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IValidator<JoinPartyByCodeRequestDto> validator,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            string normalizedCode = FriendCodeGenerator.NormalizeAndFormat(request.InviteCode)!;

            var party = await context.Parties
                .FirstOrDefaultAsync(p => p.InviteCode == normalizedCode && p.Status != PartyStatus.Closed, ct)
                ?? throw new NotFoundException("Invalid or expired party invite code.");

            var existing = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == party.Id && pp.UserId == userId, ct);

            DateTimeOffset now = dateTimeProvider.UtcNow;

            if (existing is null || existing.Status != PartyParticipantStatus.Joined)
            {
                int joinedCount = await context.PartyParticipants
                    .AsNoTracking()
                    .CountAsync(pp => pp.PartyId == party.Id && pp.Status == PartyParticipantStatus.Joined, ct);

                if (joinedCount >= party.MaxParticipants)
                    throw new DomainException("This party has reached its maximum participant limit.");
            }

            if (existing is not null)
            {
                existing.Join(request.ShareSafetyStatusWithBartender, now);
            }
            else
            {
                await context.PartyParticipants.AddAsync(new PartyParticipant(
                    party.Id,
                    userId,
                    PartyRole.Guest,
                    PartyParticipantStatus.Joined,
                    request.ShareSafetyStatusWithBartender,
                    now), ct);
            }

            party.RecordActivity(now);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(party.Id, party.Status.ToString(), ct);

            return Results.Ok(new { partyId = party.Id, name = party.Name, status = party.Status });
        })
        .RequireRateLimiting("code-lookup-policy");

        // 8. Respond to party invite
        group.MapPost("/{partyId:guid}/respond", async (
            Guid partyId,
            RespondPartyInviteRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status == PartyStatus.Closed)
                throw new DomainException("This party has already closed.");

            var participant = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == partyId && pp.UserId == userId, ct)
                ?? throw new NotFoundException("Party invitation not found.");

            DateTimeOffset now = dateTimeProvider.UtcNow;
            if (request.Accept)
            {
                int joinedCount = await context.PartyParticipants
                    .AsNoTracking()
                    .CountAsync(pp => pp.PartyId == partyId && pp.Status == PartyParticipantStatus.Joined, ct);
                if (participant.Status != PartyParticipantStatus.Joined && joinedCount >= party.MaxParticipants)
                    throw new DomainException("This party has reached its maximum participant limit.");

                participant.Join(request.ShareSafetyStatusWithBartender, now);
                party.RecordActivity(now);
            }
            else
            {
                participant.Leave(now);
            }

            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 9. Update safety sharing preference
        group.MapPut("/{partyId:guid}/privacy", async (
            Guid partyId,
            UpdatePartyPrivacyRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var participant = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == partyId && pp.UserId == userId && pp.Status == PartyParticipantStatus.Joined, ct)
                ?? throw new ForbiddenException("You are not an active participant in this party.");

            participant.SetSafetySharing(request.ShareSafetyStatusWithBartender);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, "PrivacyUpdated", ct);

            return Results.NoContent();
        });

        // 10. Leave party
        group.MapPost("/{partyId:guid}/leave", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var participant = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == partyId && pp.UserId == userId && pp.Status == PartyParticipantStatus.Joined, ct)
                ?? throw new NotFoundException("You are not in this party.");

            participant.Leave(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, "ParticipantLeft", ct);

            return Results.NoContent();
        });

        // 11. Host assigns or revokes Bartender role
        group.MapPut("/{partyId:guid}/participants/{targetUserId:guid}/role", async (
            Guid partyId,
            Guid targetUserId,
            AssignPartyRoleRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties
                .AsNoTracking()
                .Where(p => p.Id == partyId)
                .Select(p => new { p.Id, p.Name, p.HostUserId, p.Status })
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.HostUserId != userId)
                throw new ForbiddenException("Only the party host can manage bartender roles.");
            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot modify roles in a closed party.");

            var participant = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == partyId && pp.UserId == targetUserId, ct)
                ?? throw new NotFoundException("Participant not found.");

            participant.SetRole(request.Role);

            var notifType = request.Role == PartyRole.Bartender
                ? NotificationType.PartyBartenderAssigned
                : NotificationType.PartyBartenderRevoked;
            string notifBody = request.Role == PartyRole.Bartender
                ? $"You have been assigned as Party Bartender for {party.Name}."
                : $"Your Party Bartender role for {party.Name} was updated to Guest.";

            var notification = new Notification(
                recipientUserId: targetUserId,
                type: notifType,
                title: "Party Role Updated",
                body: notifBody,
                actorUserId: userId,
                payloadJson: JsonSerializer.Serialize(new { partyId, role = request.Role.ToString() }));

            await context.Notifications.AddAsync(notification, ct);
            await context.SaveChangesAsync(ct);

            await livePublisher.PublishNotificationAsync(
                targetUserId,
                new NotificationDto(notification.Id, notification.Type, notification.Title, notification.Body, notification.PayloadJson, notification.IsRead, notification.CreatedAt, notification.ReadAtUtc),
                ct);
            if (request.Role != PartyRole.Bartender)
            {
                await livePublisher.EvictUserFromPartyGroupsAsync(partyId, targetUserId, bartendersOnly: true, ct);
            }
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 12. Host removes participant
        group.MapDelete("/{partyId:guid}/participants/{targetUserId:guid}", async (
            Guid partyId,
            Guid targetUserId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var hostId = await context.Parties
                .AsNoTracking()
                .Where(p => p.Id == partyId)
                .Select(p => (Guid?)p.HostUserId)
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (hostId != userId)
                throw new ForbiddenException("Only the party host can remove participants.");

            var participant = await context.PartyParticipants
                .FirstOrDefaultAsync(pp => pp.PartyId == partyId && pp.UserId == targetUserId, ct)
                ?? throw new NotFoundException("Participant not found.");

            participant.Remove(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);
            await livePublisher.EvictUserFromPartyGroupsAsync(partyId, targetUserId, bartendersOnly: false, ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, "ParticipantRemoved", ct);

            return Results.NoContent();
        });

        // 13. Host regenerates invite code
        group.MapPost("/{partyId:guid}/invite-code/regenerate", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.HostUserId != userId)
                throw new ForbiddenException("Only the party host can regenerate the invite code.");
            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot regenerate code for a closed party.");

            string newCode = await GenerateUniqueInviteCodeAsync(context, ct);
            party.RegenerateInviteCode(newCode, dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);

            return Results.Ok(new { inviteCode = party.InviteCode });
        });

        // 14. Curate Tonight's Menu (up to 6 cocktails)
        group.MapPut("/{partyId:guid}/featured-menu", async (
            Guid partyId,
            UpdateFeaturedMenuRequestDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IOptions<PartyLimitsOptions> limits,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot update menu for a closed party.");

            await EnsurePartyManagerAsync(context, partyId, userId, ct);

            var items = request.Items ?? [];
            if (items.Count > limits.Value.MaxFeaturedMenuItems)
                throw new DomainException($"Tonight's Menu can feature at most {limits.Value.MaxFeaturedMenuItems} drinks.");

            var distinctDrinkIds = items.Select(i => i.DrinkId).Distinct().ToList();
            if (distinctDrinkIds.Count != items.Count)
                throw new DomainException("Duplicate drinks are not allowed in Tonight's Menu.");

            if (distinctDrinkIds.Count > 0)
            {
                int validDrinksCount = await context.Drinks
                    .AsNoTracking()
                    .CountAsync(d => distinctDrinkIds.Contains(d.Id)
                                     && ((d.IsPublished && d.PartyId == null) || d.PartyId == partyId), ct);
                if (validDrinksCount != distinctDrinkIds.Count)
                    throw new DomainException("One or more selected drinks are invalid for this party.");
            }

            var existingFeatured = await context.PartyFeaturedDrinks
                .Where(f => f.PartyId == partyId)
                .ToListAsync(ct);
            context.PartyFeaturedDrinks.RemoveRange(existingFeatured);

            for (int i = 0; i < items.Count; i++)
            {
                await context.PartyFeaturedDrinks.AddAsync(new PartyFeaturedDrink(
                    partyId,
                    items[i].DrinkId,
                    (short)(i + 1),
                    items[i].CuratedNote,
                    userId), ct);
            }

            party.RecordActivity(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 15. Auto-suggest 6 cocktails for Tonight's Menu from Host's Cabinet
        group.MapPost("/{partyId:guid}/featured-menu/auto-suggest", async (
            Guid partyId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IRecipeMatcher recipeMatcher,
            IOptions<PartyLimitsOptions> limits,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties
                .AsNoTracking()
                .Where(p => p.Id == partyId)
                .Select(p => new { p.Id, p.HostUserId, p.Status })
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot suggest menu for a closed party.");

            await EnsurePartyManagerAsync(context, partyId, userId, ct);

            var hostCabinetIngredients = await context.CabinetItems
                .AsNoTracking()
                .Where(c => c.UserId == party.HostUserId)
                .Select(c => c.Ingredient)
                .ToListAsync(ct);

            var publishedDrinks = await context.Drinks
                .AsNoTracking()
                .Where(d => d.IsPublished && d.PartyId == null)
                .Include(d => d.DrinkIngredients)
                    .ThenInclude(di => di.Ingredient)
                .ToListAsync(ct);

            int maxItems = limits.Value.MaxFeaturedMenuItems;
            var matched = hostCabinetIngredients.Count > 0
                ? recipeMatcher.MatchDrinks(publishedDrinks, hostCabinetIngredients, maxMissingAllowed: 0)
                    .Take(maxItems)
                    .ToList()
                : [];

            if (matched.Count > 0)
            {
                var ids = matched.Select(m => m.DrinkId).ToList();
                var suggestions = publishedDrinks
                    .Where(d => ids.Contains(d.Id))
                    .Select(d => new FeaturedMenuItemInputDto(d.Id, "Makeable from host's cabinet"))
                    .ToList();
                return Results.Ok(suggestions);
            }

            var fallback = publishedDrinks
                .OrderByDescending(d => d.Reviews.Count)
                .ThenBy(d => d.Name)
                .Take(maxItems)
                .Select(d => new FeaturedMenuItemInputDto(d.Id, null))
                .ToList();

            return Results.Ok(fallback);
        });

        // 15b. Upload image for a party drink (Host or Bartender)
        group.MapPost("/{partyId:guid}/drinks/upload-image", async (
            Guid partyId,
            IFormFile? file,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDrinkImageStorageService imageStorageService,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            await EnsurePartyManagerAsync(context, partyId, userId, ct);

            if (file == null || file.Length == 0)
                return Results.BadRequest(new { error = "No file was uploaded." });
            if (file.Length > 5 * 1024 * 1024)
                return Results.BadRequest(new { error = "Image exceeds maximum allowed size of 5MB." });

            await using var stream = file.OpenReadStream();
            string? savedPath = await imageStorageService.SaveAndSanitizeUploadedImageAsync(stream, file.Length, ct);
            if (string.IsNullOrWhiteSpace(savedPath))
                return Results.BadRequest(new { error = "Uploaded file is not a valid JPEG, PNG, or WebP image." });

            return Results.Ok(new { imageUrl = savedPath });
        })
        .DisableAntiforgery()
        .RequireRateLimiting("upload-policy");

        // 16. Create ephemeral party-scoped drink
        group.MapPost("/{partyId:guid}/drinks", async (
            Guid partyId,
            CreateDrinkCommand command,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IValidator<CreateDrinkCommand> validator,
            IDrinkStrengthCalculator strengthCalculator,
            IOptions<PartyLimitsOptions> limits,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(command, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot add drinks to a closed party.");

            await EnsurePartyManagerAsync(context, partyId, userId, ct);

            int currentPartyDrinkCount = await context.Drinks
                .AsNoTracking()
                .CountAsync(d => d.PartyId == partyId, ct);

            if (currentPartyDrinkCount >= limits.Value.MaxPartyDrinksPerParty)
                throw new DomainException($"A party can have at most {limits.Value.MaxPartyDrinksPerParty} custom party drinks.");

            var ingredientIds = command.Ingredients.Select(i => i.IngredientId).Distinct().ToList();
            var dbIngredients = await context.Ingredients
                .AsNoTracking()
                .Where(i => ingredientIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, ct);

            if (dbIngredients.Count != ingredientIds.Count)
                throw new NotFoundException("One or more specified ingredients do not exist.");

            string stepsJson = JsonSerializer.Serialize(command.PreparationSteps);
            var drink = new Drink(
                command.Name,
                command.Description,
                stepsJson,
                command.GlassType,
                command.ImageUrl,
                userId,
                isLockedByCreator: true,
                partyId: partyId);

            var strengthInputs = new List<RecipeComponentInput>();
            foreach (var ingInput in command.Ingredients)
            {
                var ing = dbIngredients[ingInput.IngredientId];
                drink.DrinkIngredients.Add(new DrinkIngredient(
                    drink.Id,
                    ing.Id,
                    ingInput.AmountCl,
                    ingInput.DisplayUnitNote,
                    ingInput.IsOptional,
                    ingInput.SortOrder));

                strengthInputs.Add(new RecipeComponentInput(ing.Category, ingInput.AmountCl, ing.Abv, ing.Name));
            }

            drink.UpdateCachedMetrics(strengthCalculator.CalculateMetrics(strengthInputs));
            party.RecordActivity(dateTimeProvider.UtcNow);

            await context.Drinks.AddAsync(drink, ct);
            await context.SaveChangesAsync(ct);
            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);

            return Results.Created($"/api/drinks/{drink.Id}", new DrinkCatalogItemDto(
                drink.Id,
                drink.Name,
                drink.Description,
                drink.GlassType,
                drink.ImageUrl,
                drink.CachedTotalVolumeCl,
                drink.CachedAbv,
                drink.CachedBottleScore,
                0,
                0,
                false,
                drink.CreatedByUserId,
                drink.IsLockedByCreator,
                true,
                true,
                drink.CachedKcal));
        });

        // 17. Delete ephemeral party-scoped drink
        group.MapDelete("/{partyId:guid}/drinks/{drinkId:guid}", async (
            Guid partyId,
            Guid drinkId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDrinkImageStorageService imageStorageService,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var party = await context.Parties.FirstOrDefaultAsync(p => p.Id == partyId, ct)
                ?? throw new NotFoundException(nameof(Party), partyId);

            if (party.Status == PartyStatus.Closed)
                throw new DomainException("Cannot modify drinks in a closed party.");

            await EnsurePartyManagerAsync(context, partyId, userId, ct);

            var drink = await context.Drinks
                .FirstOrDefaultAsync(d => d.Id == drinkId && d.PartyId == partyId, ct)
                ?? throw new NotFoundException(nameof(Drink), drinkId);

            string? imageUrl = drink.ImageUrl;
            context.Drinks.Remove(drink);
            party.RecordActivity(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);

            if (!string.IsNullOrWhiteSpace(imageUrl))
            {
                imageStorageService.DeleteImage(imageUrl);
            }

            await livePublisher.PublishPartyUpdatedAsync(partyId, party.Status.ToString(), ct);
            return Results.NoContent();
        });
    }

    public static async Task<IResult> ListPartiesAsync(
        ICurrentUserService currentUserService,
        IApplicationDbContext context,
        IDateTimeProvider dateTimeProvider,
        CancellationToken ct)
    {
        var userId = currentUserService.UserId ?? throw new UnauthorizedException();
        var pastCutoffUtc = dateTimeProvider.UtcNow.AddDays(-7);

        var parties = await context.PartyParticipants
            .AsNoTracking()
            .Where(pp => pp.UserId == userId
                         && (((pp.Status == PartyParticipantStatus.Joined || pp.Status == PartyParticipantStatus.Invited)
                              && (pp.Party.Status == PartyStatus.Active || pp.Party.Status == PartyStatus.Scheduled))
                             || (pp.Party.Status == PartyStatus.Closed
                                 && pp.Status == PartyParticipantStatus.Joined
                                 && (pp.Party.ClosedAtUtc ?? pp.Party.LastActivityAtUtc) >= pastCutoffUtc)))
            .OrderBy(pp => pp.Party.Status == PartyStatus.Active
                ? 0
                : pp.Party.Status == PartyStatus.Scheduled
                    ? 1
                    : 2)
            .ThenBy(pp => pp.Party.Status == PartyStatus.Scheduled
                ? pp.Party.ScheduledStartUtc
                : (DateTimeOffset?)null)
            .ThenByDescending(pp => pp.Party.Status == PartyStatus.Closed
                ? (pp.Party.ClosedAtUtc ?? pp.Party.LastActivityAtUtc)
                : pp.Party.LastActivityAtUtc)
            .Take(50)
            .Select(pp => new PartySummaryDto(
                pp.PartyId,
                pp.Party.Name,
                pp.Party.Description,
                pp.Party.Status,
                pp.Party.HostUserId,
                pp.Party.HostUser.Username,
                pp.Role,
                pp.Status,
                pp.Party.Participants.Count(x => x.Status == PartyParticipantStatus.Joined),
                pp.Party.MaxParticipants,
                pp.Party.ScheduledStartUtc,
                pp.Party.StartedAtUtc,
                pp.Party.ClosedAtUtc,
                pp.Party.LastActivityAtUtc))
            .ToListAsync(ct);

        return Results.Ok(parties);
    }

    public static async Task<IResult> GetPartyLeaderboardAsync(
        Guid partyId,
        ICurrentUserService currentUserService,
        IApplicationDbContext context,
        IDateTimeProvider dateTimeProvider,
        CancellationToken ct)
    {
        var userId = currentUserService.UserId ?? throw new UnauthorizedException();

        var party = await context.Parties
            .AsNoTracking()
            .Where(p => p.Id == partyId)
            .Select(p => new
            {
                p.Id,
                p.Status,
                p.StartedAtUtc,
                p.ClosedAtUtc,
                p.CreatedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Party), partyId);

        bool hasAccess = await context.PartyParticipants
            .AsNoTracking()
            .AnyAsync(pp => pp.PartyId == partyId
                            && pp.UserId == userId
                            && (pp.Status == PartyParticipantStatus.Joined
                                || pp.Status == PartyParticipantStatus.Invited), ct);

        if (!hasAccess)
            throw new ForbiddenException("You do not have access to this party.");

        if (party.Status == PartyStatus.Scheduled)
        {
            return Results.Ok(new PartyLeaderboardResponseDto(
                partyId,
                null,
                null,
                0,
                0m,
                []));
        }

        var windowStart = party.StartedAtUtc ?? party.CreatedAt;
        var windowEnd = party.ClosedAtUtc ?? dateTimeProvider.UtcNow;

        var participants = await context.PartyParticipants
            .AsNoTracking()
            .Where(pp => pp.PartyId == partyId
                         && (pp.Status == PartyParticipantStatus.Joined
                             || (pp.JoinedAtUtc != null && pp.Status != PartyParticipantStatus.Removed)))
            .Select(pp => new
            {
                pp.UserId,
                Username = pp.User.Username,
                pp.Role
            })
            .ToDictionaryAsync(pp => pp.UserId, ct);

        if (participants.Count == 0)
        {
            return Results.Ok(new PartyLeaderboardResponseDto(
                partyId,
                windowStart,
                windowEnd,
                0,
                0m,
                []));
        }

        var participantIds = participants.Keys.ToList();

        var logsByUser = (await context.DrinkLogs
            .AsNoTracking()
            .Where(l => participantIds.Contains(l.UserId)
                        && l.ConsumedAt >= windowStart
                        && l.ConsumedAt <= windowEnd)
            .GroupBy(l => l.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                DrinksCount = g.Count(),
                TotalVolumeCl = g.Sum(x => x.TotalVolumeCl),
                TotalPureAlcoholGrams = g.Sum(x => x.TotalPureAlcoholGrams),
                LastDrinkAtUtc = g.Max(x => x.ConsumedAt)
            })
            .ToListAsync(ct))
            .ToDictionary(x => x.UserId);

        var sorted = participants.Values
            .Select(p =>
            {
                logsByUser.TryGetValue(p.UserId, out var agg);
                return new
                {
                    p.UserId,
                    p.Username,
                    p.Role,
                    DrinksCount = agg?.DrinksCount ?? 0,
                    TotalVolumeCl = agg?.TotalVolumeCl ?? 0m,
                    TotalPureAlcoholGrams = agg?.TotalPureAlcoholGrams ?? 0m,
                    LastDrinkAtUtc = agg is not null ? (DateTimeOffset?)agg.LastDrinkAtUtc : null
                };
            })
            .OrderByDescending(x => x.DrinksCount)
            .ThenByDescending(x => x.TotalPureAlcoholGrams)
            .ThenBy(x => x.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var entries = new List<PartyLeaderboardEntryDto>(sorted.Count);
        int totalPartyDrinks = 0;
        decimal totalPartyVolumeCl = 0m;

        for (int i = 0; i < sorted.Count; i++)
        {
            var item = sorted[i];
            totalPartyDrinks += item.DrinksCount;
            totalPartyVolumeCl += item.TotalVolumeCl;

            entries.Add(new PartyLeaderboardEntryDto(
                i + 1,
                item.UserId,
                item.Username,
                item.Role,
                item.DrinksCount,
                item.TotalVolumeCl,
                item.TotalPureAlcoholGrams,
                item.LastDrinkAtUtc));
        }

        return Results.Ok(new PartyLeaderboardResponseDto(
            partyId,
            windowStart,
            windowEnd,
            totalPartyDrinks,
            totalPartyVolumeCl,
            entries));
    }

    private static async Task EnsurePartyManagerAsync(
        IApplicationDbContext context,
        Guid partyId,
        Guid userId,
        CancellationToken ct)
    {
        bool isManager = await context.PartyParticipants
            .AsNoTracking()
            .AnyAsync(pp => pp.PartyId == partyId
                            && pp.UserId == userId
                            && pp.Status == PartyParticipantStatus.Joined
                            && (pp.Role == PartyRole.Host || pp.Role == PartyRole.Bartender), ct);

        if (!isManager)
            throw new ForbiddenException("Only the party host or a party bartender can perform this action.");
    }

    private static async Task<string> GenerateUniqueInviteCodeAsync(IApplicationDbContext context, CancellationToken ct)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            string candidate = FriendCodeGenerator.Generate();
            bool exists = await context.Parties.AsNoTracking().AnyAsync(p => p.InviteCode == candidate, ct);
            if (!exists)
                return candidate;
        }

        throw new DomainException("Unable to generate a unique party invite code. Please try again.");
    }
}
