using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Application.Features.Parties.Dtos;

namespace Dose.Api.Hubs;

public interface ILiveHubClient
{
    Task NotificationReceived(NotificationDto notification);
    Task FriendshipUpdated(Guid friendshipId, string status);
    Task PartyUpdated(Guid partyId, string status);
    Task PartyClosed(Guid partyId, string reason);
    Task PartyOrderCreated(PartyOrderDto order);
    Task PartyOrderUpdated(PartyOrderDto order);
    Task BacUpdated(BacStatusDto bacStatus);
}
