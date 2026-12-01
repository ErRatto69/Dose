using Dose.Domain.Enums;

namespace Dose.Application.Features.Notifications.Dtos;

public record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    string? PayloadJson,
    bool IsRead,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAtUtc);

public record NotificationsPageDto(
    IReadOnlyList<NotificationDto> Items,
    int TotalCount,
    int UnreadCount,
    int PageNumber,
    int PageSize);
