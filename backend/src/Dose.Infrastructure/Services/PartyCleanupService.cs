using System.Text.Json;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dose.Infrastructure.Services;

public class PartyCleanupService(
    IApplicationDbContext context,
    IDrinkImageStorageService imageStorageService,
    IDateTimeProvider dateTimeProvider,
    ILiveNotificationPublisher livePublisher,
    ILogger<PartyCleanupService> logger) : IPartyCleanupService
{
    public async Task ClosePartyAsync(Guid partyId, string reason, CancellationToken ct = default)
    {
        var party = await context.Parties
            .FirstOrDefaultAsync(p => p.Id == partyId, ct)
            ?? throw new NotFoundException(nameof(Party), partyId);

        if (party.Status == PartyStatus.Closed)
            return;

        DateTimeOffset now = dateTimeProvider.UtcNow;

        var partyDrinks = await context.Drinks
            .Where(d => d.PartyId == partyId)
            .ToListAsync(ct);

        List<string> imageUrlsToDelete = partyDrinks
            .Where(d => !string.IsNullOrWhiteSpace(d.ImageUrl))
            .Select(d => d.ImageUrl!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var featuredItems = await context.PartyFeaturedDrinks
            .Where(f => f.PartyId == partyId)
            .ToListAsync(ct);

        if (featuredItems.Count > 0)
        {
            context.PartyFeaturedDrinks.RemoveRange(featuredItems);
        }

        if (partyDrinks.Count > 0)
        {
            // DrinkLog.DrinkId becomes NULL via OnDelete(SetNull), preserving immutable snapshots.
            context.Drinks.RemoveRange(partyDrinks);
        }

        party.Close(now);

        var joinedParticipantIds = await context.PartyParticipants
            .AsNoTracking()
            .Where(pp => pp.PartyId == partyId && pp.Status == PartyParticipantStatus.Joined)
            .Select(pp => pp.UserId)
            .ToListAsync(ct);

        string payloadJson = JsonSerializer.Serialize(new { partyId, reason });
        string notificationBody = reason == "InactivityTimeout"
            ? $"{party.Name} closed automatically after 3 hours of inactivity."
            : $"{party.Name} has been closed by the host.";

        var notifications = new List<Notification>(joinedParticipantIds.Count);
        foreach (Guid participantId in joinedParticipantIds)
        {
            var notification = new Notification(
                recipientUserId: participantId,
                type: NotificationType.PartyClosed,
                title: "Party Closed",
                body: notificationBody,
                actorUserId: party.HostUserId,
                payloadJson: payloadJson);
            notifications.Add(notification);
            await context.Notifications.AddAsync(notification, ct);
        }

        await context.SaveChangesAsync(ct);

        foreach (string imageUrl in imageUrlsToDelete)
        {
            imageStorageService.DeleteImage(imageUrl);
        }

        logger.LogInformation(
            "Closed party {PartyId} ({PartyName}) for reason {Reason}. Deleted {DrinkCount} ephemeral drinks and {ImageCount} images.",
            partyId, party.Name, reason, partyDrinks.Count, imageUrlsToDelete.Count);

        await livePublisher.PublishPartyClosedAsync(partyId, reason, ct);
        foreach (var n in notifications)
        {
            await livePublisher.PublishNotificationAsync(
                n.RecipientUserId,
                new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.PayloadJson, n.IsRead, n.CreatedAt, n.ReadAtUtc),
                ct);
        }
    }
}
