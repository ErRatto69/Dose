using Dose.Application.Features.Gamification.Dtos;

namespace Dose.Application.Features.Friends.Dtos;

public record FriendCodeDto(string FriendCode, DateTimeOffset UpdatedAtUtc);

public record SendFriendRequestByCodeDto(string FriendCode);

public record FriendSummaryDto(
    Guid FriendshipId,
    Guid UserId,
    string Username,
    DateTimeOffset FriendsSinceUtc);

public record PendingFriendRequestDto(
    Guid FriendshipId,
    Guid UserId,
    string Username,
    DateTimeOffset RequestedAtUtc,
    bool IsIncoming);

public record FriendsOverviewDto(
    IReadOnlyList<FriendSummaryDto> Friends,
    IReadOnlyList<PendingFriendRequestDto> IncomingRequests,
    IReadOnlyList<PendingFriendRequestDto> OutgoingRequests);

public record FriendPublicReviewDto(
    Guid ReviewId,
    Guid DrinkId,
    string DrinkName,
    string? DrinkImageUrl,
    short Rating,
    string? Comment,
    DateTimeOffset CreatedAt);

public record FriendProfileDto(
    Guid UserId,
    string Username,
    DateTimeOffset MemberSinceUtc,
    DateTimeOffset FriendsSinceUtc,
    AchievementPassportResponseDto Passport,
    IReadOnlyList<MonthlyBadgeDto> EarnedMonthlyBadges,
    int TotalReviewsCount,
    IReadOnlyList<FriendPublicReviewDto> RecentReviews);
