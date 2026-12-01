using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Application.Features.Notifications.Dtos;
using Dose.Application.Features.Parties.Dtos;

namespace Dose.Application.Common.Interfaces;

public interface ILiveNotificationPublisher
{
    Task PublishNotificationAsync(Guid recipientUserId, NotificationDto notification, CancellationToken ct = default);
    Task PublishFriendshipUpdatedAsync(Guid userId, Guid friendshipId, string status, CancellationToken ct = default);
    Task PublishPartyUpdatedAsync(Guid partyId, string status, CancellationToken ct = default);
    Task PublishPartyClosedAsync(Guid partyId, string reason, CancellationToken ct = default);
    Task PublishPartyOrderCreatedAsync(Guid partyId, Guid guestUserId, PartyOrderDto order, CancellationToken ct = default);
    Task PublishPartyOrderUpdatedAsync(Guid partyId, Guid guestUserId, PartyOrderDto order, CancellationToken ct = default);
    Task PublishBacUpdatedAsync(Guid userId, BacStatusDto bacStatus, CancellationToken ct = default);
    Task EvictUserFromPartyGroupsAsync(Guid partyId, Guid userId, bool bartendersOnly, CancellationToken ct = default);
}
