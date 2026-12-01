using Dose.Api.Hubs;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Notifications.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace Dose.Api.Services;

public class SignalRLiveNotificationPublisher(IHubContext<LiveHub, ILiveHubClient> hubContext)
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
}
