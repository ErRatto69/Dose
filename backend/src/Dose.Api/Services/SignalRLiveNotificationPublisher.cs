using Dose.Api.Hubs;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Application.Features.Parties.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace Dose.Api.Services;

public class SignalRLiveNotificationPublisher(
    IHubContext<LiveHub, ILiveHubClient> hubContext,
    IPartyConnectionTracker connectionTracker)
    : ILiveNotificationPublisher
{
    public Task PublishNotificationAsync(Guid recipientUserId, NotificationDto notification, CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(LiveHub.UserGroup(recipientUserId))
            .NotificationReceived(notification);
    }

    public Task PublishFriendshipUpdatedAsync(Guid userId, Guid friendshipId, string status, CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(LiveHub.UserGroup(userId))
            .FriendshipUpdated(friendshipId, status);
    }

    public Task PublishPartyUpdatedAsync(Guid partyId, string status, CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(LiveHub.PartyGroup(partyId))
            .PartyUpdated(partyId, status);
    }

    public Task PublishPartyClosedAsync(Guid partyId, string reason, CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(LiveHub.PartyGroup(partyId))
            .PartyClosed(partyId, reason);
    }

    public async Task PublishPartyOrderCreatedAsync(Guid partyId, Guid guestUserId, PartyOrderDto order, CancellationToken ct = default)
    {
        await hubContext.Clients
            .Group(LiveHub.PartyBartendersGroup(partyId))
            .PartyOrderCreated(order);

        await hubContext.Clients
            .Group(LiveHub.UserGroup(guestUserId))
            .PartyOrderCreated(order);
    }

    public async Task PublishPartyOrderUpdatedAsync(Guid partyId, Guid guestUserId, PartyOrderDto order, CancellationToken ct = default)
    {
        await hubContext.Clients
            .Group(LiveHub.PartyBartendersGroup(partyId))
            .PartyOrderUpdated(order);

        await hubContext.Clients
            .Group(LiveHub.UserGroup(guestUserId))
            .PartyOrderUpdated(order);
    }

    public Task PublishBacUpdatedAsync(Guid userId, BacStatusDto bacStatus, CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(LiveHub.UserGroup(userId))
            .BacUpdated(bacStatus);
    }

    public async Task EvictUserFromPartyGroupsAsync(Guid partyId, Guid userId, bool bartendersOnly, CancellationToken ct = default)
    {
        var connections = connectionTracker.GetConnections(userId);
        foreach (string connId in connections)
        {
            await hubContext.Groups.RemoveFromGroupAsync(connId, LiveHub.PartyBartendersGroup(partyId), ct);
            if (!bartendersOnly)
            {
                await hubContext.Groups.RemoveFromGroupAsync(connId, LiveHub.PartyGroup(partyId), ct);
            }
        }
    }
}
