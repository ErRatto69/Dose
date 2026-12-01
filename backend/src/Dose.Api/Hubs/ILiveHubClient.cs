using Dose.Application.Features.Notifications.Dtos;

namespace Dose.Api.Hubs;

public interface ILiveHubClient
{
    Task NotificationReceived(NotificationDto notification);
    Task FriendshipUpdated(Guid friendshipId, string status);
    Task PartyUpdated(Guid partyId, string status);
    Task PartyClosed(Guid partyId, string reason);
}
