using System.Text.Json;
using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Friends.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ValidationException = Dose.Application.Common.Exceptions.ValidationException;

namespace Dose.Api.Endpoints;

public class FriendsEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/friends")
            .WithTags("Friends")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        // 1. Get friends and pending requests
        group.MapGet("/", async (
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();

            var rows = await context.Friendships
                .AsNoTracking()
                .Where(f => (f.UserLowId == userId || f.UserHighId == userId)
                            && (f.Status == FriendshipStatus.Accepted || f.Status == FriendshipStatus.Pending))
                .Select(f => new
                {
                    f.Id,
                    f.Status,
                    f.RequesterId,
                    f.AddresseeId,
                    f.CreatedAt,
                    f.RespondedAtUtc,
                    OtherUserId = f.UserLowId == userId ? f.UserHighId : f.UserLowId,
                    OtherUsername = f.UserLowId == userId ? f.UserHigh.Username : f.UserLow.Username,
                    OtherIsActive = f.UserLowId == userId ? f.UserHigh.IsActive : f.UserLow.IsActive
                })
                .Where(f => f.OtherIsActive)
                .ToListAsync(ct);

            var friends = rows
                .Where(r => r.Status == FriendshipStatus.Accepted)
                .OrderBy(r => r.OtherUsername)
                .Select(r => new FriendSummaryDto(
                    r.Id,
                    r.OtherUserId,
                    r.OtherUsername,
                    r.RespondedAtUtc ?? r.CreatedAt))
                .ToList();

            var incoming = rows
                .Where(r => r.Status == FriendshipStatus.Pending && r.AddresseeId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new PendingFriendRequestDto(
                    r.Id,
                    r.OtherUserId,
                    r.OtherUsername,
                    r.CreatedAt,
                    IsIncoming: true))
                .ToList();

            var outgoing = rows
                .Where(r => r.Status == FriendshipStatus.Pending && r.RequesterId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new PendingFriendRequestDto(
                    r.Id,
                    r.OtherUserId,
                    r.OtherUsername,
                    r.CreatedAt,
                    IsIncoming: false))
                .ToList();

            return Results.Ok(new FriendsOverviewDto(friends, incoming, outgoing));
        });

        // 2. Get my friend code
        group.MapGet("/my-code", async (
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var codeInfo = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new FriendCodeDto(u.FriendCode, u.FriendCodeUpdatedAtUtc))
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(User), userId);

            return Results.Ok(codeInfo);
        });

        // 3. Regenerate my friend code
        group.MapPost("/my-code/regenerate", async (
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new NotFoundException(nameof(User), userId);

            string newCode = await GenerateUniqueFriendCodeAsync(context, ct);
            DateTimeOffset now = dateTimeProvider.UtcNow;
            user.RegenerateFriendCode(newCode, now);
            await context.SaveChangesAsync(ct);

            return Results.Ok(new FriendCodeDto(user.FriendCode, user.FriendCodeUpdatedAtUtc));
        });

        // 4. Send friend request by code
        group.MapPost("/requests/by-code", async (
            SendFriendRequestByCodeDto request,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IValidator<SendFriendRequestByCodeDto> validator,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            string normalizedCode = FriendCodeGenerator.NormalizeAndFormat(request.FriendCode)!;

            var targetUser = await context.Users
                .AsNoTracking()
                .Where(u => u.FriendCode == normalizedCode && u.IsActive)
                .Select(u => new { u.Id, u.Username })
                .FirstOrDefaultAsync(ct);

            if (targetUser is null || targetUser.Id == userId)
                throw new NotFoundException("Invalid or unavailable friend code.");

            var requesterUsername = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync(ct) ?? "A user";

            (Guid lowId, Guid highId) = Friendship.GetCanonicalPair(userId, targetUser.Id);
            var existing = await context.Friendships
                .FirstOrDefaultAsync(f => f.UserLowId == lowId && f.UserHighId == highId, ct);

            DateTimeOffset now = dateTimeProvider.UtcNow;
            Friendship friendship;

            if (existing is not null)
            {
                if (existing.Status == FriendshipStatus.Blocked)
                    throw new NotFoundException("Invalid or unavailable friend code.");

                existing.ResendRequest(userId, now);
                friendship = existing;
            }
            else
            {
                friendship = new Friendship(userId, targetUser.Id);
                await context.Friendships.AddAsync(friendship, ct);
            }

            var payloadJson = JsonSerializer.Serialize(new { friendshipId = friendship.Id, requesterUserId = userId });
            var notification = new Notification(
                recipientUserId: targetUser.Id,
                type: NotificationType.FriendRequestReceived,
                title: "New Friend Request",
                body: $"{requesterUsername} wants to connect with you on Dose.",
                actorUserId: userId,
                payloadJson: payloadJson);

            await context.Notifications.AddAsync(notification, ct);
            await context.SaveChangesAsync(ct);

            await livePublisher.PublishNotificationAsync(targetUser.Id, ToNotificationDto(notification), ct);
            await livePublisher.PublishFriendshipUpdatedAsync(targetUser.Id, friendship.Id, friendship.Status.ToString(), ct);

            return Results.Created($"/api/friends/{friendship.Id}", new PendingFriendRequestDto(
                friendship.Id,
                targetUser.Id,
                targetUser.Username,
                friendship.CreatedAt,
                IsIncoming: false));
        })
        .RequireRateLimiting("code-lookup-policy");

        // 5. Accept friend request
        group.MapPost("/{friendshipId:guid}/accept", async (
            Guid friendshipId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var friendship = await context.Friendships
                .FirstOrDefaultAsync(f => f.Id == friendshipId && (f.UserLowId == userId || f.UserHighId == userId), ct)
                ?? throw new NotFoundException(nameof(Friendship), friendshipId);

            DateTimeOffset now = dateTimeProvider.UtcNow;
            friendship.Accept(userId, now);

            var accepterUsername = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync(ct) ?? "Your friend";

            var payloadJson = JsonSerializer.Serialize(new { friendshipId = friendship.Id, friendUserId = userId });
            var notification = new Notification(
                recipientUserId: friendship.RequesterId,
                type: NotificationType.FriendRequestAccepted,
                title: "Friend Request Accepted",
                body: $"{accepterUsername} accepted your friend request.",
                actorUserId: userId,
                payloadJson: payloadJson);

            await context.Notifications.AddAsync(notification, ct);
            await context.SaveChangesAsync(ct);

            await livePublisher.PublishNotificationAsync(friendship.RequesterId, ToNotificationDto(notification), ct);
            await livePublisher.PublishFriendshipUpdatedAsync(friendship.RequesterId, friendship.Id, friendship.Status.ToString(), ct);
            await livePublisher.PublishFriendshipUpdatedAsync(userId, friendship.Id, friendship.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 6. Decline friend request
        group.MapPost("/{friendshipId:guid}/decline", async (
            Guid friendshipId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var friendship = await context.Friendships
                .FirstOrDefaultAsync(f => f.Id == friendshipId && (f.UserLowId == userId || f.UserHighId == userId), ct)
                ?? throw new NotFoundException(nameof(Friendship), friendshipId);

            friendship.Decline(userId, dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);

            await livePublisher.PublishFriendshipUpdatedAsync(friendship.RequesterId, friendship.Id, friendship.Status.ToString(), ct);
            await livePublisher.PublishFriendshipUpdatedAsync(userId, friendship.Id, friendship.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 7. Block user
        group.MapPost("/{targetUserId:guid}/block", async (
            Guid targetUserId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            if (targetUserId == userId)
                throw new DomainException("You cannot block yourself.");

            bool targetExists = await context.Users.AsNoTracking().AnyAsync(u => u.Id == targetUserId, ct);
            if (!targetExists)
                throw new NotFoundException(nameof(User), targetUserId);

            (Guid lowId, Guid highId) = Friendship.GetCanonicalPair(userId, targetUserId);
            var friendship = await context.Friendships
                .FirstOrDefaultAsync(f => f.UserLowId == lowId && f.UserHighId == highId, ct);

            DateTimeOffset now = dateTimeProvider.UtcNow;
            if (friendship is null)
            {
                friendship = new Friendship(userId, targetUserId);
                friendship.Block(userId, now);
                await context.Friendships.AddAsync(friendship, ct);
            }
            else
            {
                friendship.Block(userId, now);
            }

            await context.SaveChangesAsync(ct);
            await livePublisher.PublishFriendshipUpdatedAsync(targetUserId, friendship.Id, friendship.Status.ToString(), ct);
            await livePublisher.PublishFriendshipUpdatedAsync(userId, friendship.Id, friendship.Status.ToString(), ct);

            return Results.NoContent();
        });

        // 8. Cancel outgoing request, unfriend, or unblock (only blocker can remove a Blocked row)
        group.MapDelete("/{friendshipId:guid}", async (
            Guid friendshipId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            ILiveNotificationPublisher livePublisher,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var friendship = await context.Friendships
                .FirstOrDefaultAsync(f => f.Id == friendshipId && (f.UserLowId == userId || f.UserHighId == userId), ct)
                ?? throw new NotFoundException(nameof(Friendship), friendshipId);

            if (friendship.Status == FriendshipStatus.Blocked && friendship.BlockedByUserId != userId)
                throw new ForbiddenException("You cannot remove this relationship.");

            Guid otherUserId = friendship.GetOtherUserId(userId);
            context.Friendships.Remove(friendship);
            await context.SaveChangesAsync(ct);

            await livePublisher.PublishFriendshipUpdatedAsync(otherUserId, friendshipId, "Removed", ct);
            await livePublisher.PublishFriendshipUpdatedAsync(userId, friendshipId, "Removed", ct);

            return Results.NoContent();
        });

        // 9. Friend Profile (Achievements, Monthly Badges & Recent Public Reviews — NO BAC/biometrics/logs)
        group.MapGet("/{friendUserId:guid}/profile", async (
            Guid friendUserId,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IGamificationService gamificationService,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            if (friendUserId == userId)
                throw new DomainException("Use your own profile endpoint to view your profile.");

            (Guid lowId, Guid highId) = Friendship.GetCanonicalPair(userId, friendUserId);
            var friendship = await context.Friendships
                .AsNoTracking()
                .Where(f => f.UserLowId == lowId && f.UserHighId == highId && f.Status == FriendshipStatus.Accepted)
                .Select(f => new { f.RespondedAtUtc, f.CreatedAt })
                .FirstOrDefaultAsync(ct)
                ?? throw new ForbiddenException("You can only view profiles of accepted friends.");

            var friendUser = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == friendUserId && u.IsActive)
                .Select(u => new { u.Id, u.Username, u.CreatedAt })
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(nameof(User), friendUserId);

            var passport = await gamificationService.GetPassportAsync(friendUserId, ct);

            DateTimeOffset utcNow = dateTimeProvider.UtcNow;
            var monthlyMap = await gamificationService.GetEarnedMonthlyBadgesForUsersAsync(
                [friendUserId],
                utcNow.Year,
                utcNow.Month,
                ct);
            var earnedMonthlyBadges = monthlyMap.GetValueOrDefault(friendUserId, []);

            var reviewsQuery = context.Reviews
                .AsNoTracking()
                .Where(r => r.UserId == friendUserId && r.Drink.IsPublished);

            int totalReviewsCount = await reviewsQuery.CountAsync(ct);
            var recentReviews = await reviewsQuery
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .Select(r => new FriendPublicReviewDto(
                    r.Id,
                    r.DrinkId,
                    r.Drink.Name,
                    r.Drink.ImageUrl,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt))
                .ToListAsync(ct);

            return Results.Ok(new FriendProfileDto(
                UserId: friendUser.Id,
                Username: friendUser.Username,
                MemberSinceUtc: friendUser.CreatedAt,
                FriendsSinceUtc: friendship.RespondedAtUtc ?? friendship.CreatedAt,
                Passport: passport,
                EarnedMonthlyBadges: earnedMonthlyBadges,
                TotalReviewsCount: totalReviewsCount,
                RecentReviews: recentReviews));
        });
    }

    private static async Task<string> GenerateUniqueFriendCodeAsync(IApplicationDbContext context, CancellationToken ct)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            string candidate = FriendCodeGenerator.Generate();
            bool exists = await context.Users.AsNoTracking().AnyAsync(u => u.FriendCode == candidate, ct);
            if (!exists)
                return candidate;
        }

        throw new DomainException("Unable to generate a unique friend code. Please try again.");
    }

    private static NotificationDto ToNotificationDto(Notification n) =>
        new(n.Id, n.Type, n.Title, n.Body, n.PayloadJson, n.IsRead, n.CreatedAt, n.ReadAtUtc);
}
