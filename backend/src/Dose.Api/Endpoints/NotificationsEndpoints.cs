using Dose.Api.Common;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Notifications.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Dose.Api.Endpoints;

public class NotificationsEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications")
            .WithTags("Notifications")
            .RequireAuthorization("RequireAuthenticatedDrinker");

        group.MapGet("/", async (
            int? pageNumber,
            int? pageSize,
            bool? unreadOnly,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            int page = Math.Max(1, pageNumber ?? 1);
            int size = Math.Clamp(pageSize ?? 20, 1, 50);

            var baseQuery = context.Notifications
                .AsNoTracking()
                .Where(n => n.RecipientUserId == userId);

            int unreadCount = await baseQuery.CountAsync(n => !n.IsRead, ct);

            var filteredQuery = unreadOnly == true
                ? baseQuery.Where(n => !n.IsRead)
                : baseQuery;

            int totalCount = await filteredQuery.CountAsync(ct);

            var items = await filteredQuery
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(n => new NotificationDto(
                    n.Id,
                    n.Type,
                    n.Title,
                    n.Body,
                    n.PayloadJson,
                    n.IsRead,
                    n.CreatedAt,
                    n.ReadAtUtc))
                .ToListAsync(ct);

            return Results.Ok(new NotificationsPageDto(items, totalCount, unreadCount, page, size));
        });

        group.MapPost("/{id:guid}/read", async (
            Guid id,
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            var notification = await context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.RecipientUserId == userId, ct)
                ?? throw new NotFoundException(nameof(Domain.Entities.Notification), id);

            notification.MarkAsRead(dateTimeProvider.UtcNow);
            await context.SaveChangesAsync(ct);

            return Results.NoContent();
        });

        group.MapPost("/read-all", async (
            ICurrentUserService currentUserService,
            IApplicationDbContext context,
            IDateTimeProvider dateTimeProvider,
            CancellationToken ct) =>
        {
            var userId = currentUserService.UserId ?? throw new UnauthorizedException();
            DateTimeOffset now = dateTimeProvider.UtcNow;

            await context.Notifications
                .Where(n => n.RecipientUserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAtUtc, now)
                    .SetProperty(n => n.UpdatedAt, now), ct);

            return Results.NoContent();
        });
    }
}
