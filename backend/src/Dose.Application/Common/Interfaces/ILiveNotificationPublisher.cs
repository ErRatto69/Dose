using Dose.Application.Features.Notifications.Dtos;

namespace Dose.Application.Common.Interfaces;

public interface ILiveNotificationPublisher
{
    Task PublishNotificationAsync(Guid recipientUserId, NotificationDto notification, CancellationToken ct = default);
    Task PublishFriendshipUpdatedAsync(Guid userId, Guid friendshipId, string status, CancellationToken ct = default);
}
