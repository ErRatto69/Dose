using Dose.Application.Features.Drinks.Dtos;
using Dose.Domain.Enums;

namespace Dose.Application.Features.Parties.Dtos;

public record PartySummaryDto(
    Guid Id,
    string Name,
    string? Description,
    PartyStatus Status,
    Guid HostUserId,
    string HostUsername,
    PartyRole MyRole,
    PartyParticipantStatus MyStatus,
    int JoinedParticipantsCount,
    int MaxParticipants,
    DateTimeOffset? ScheduledStartUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    DateTimeOffset LastActivityAtUtc);

public record PartyParticipantDto(
    Guid UserId,
    string Username,
    PartyRole Role,
    PartyParticipantStatus Status,
    bool ShareSafetyStatusWithBartender,
    DateTimeOffset? JoinedAtUtc);

public record PartyFeaturedDrinkDto(
    Guid DrinkId,
    string Name,
    string Description,
    string? GlassType,
    string? ImageUrl,
    decimal CachedTotalVolumeCl,
    decimal CachedAbv,
    int CachedBottleScore,
    int EstimatedKcal,
    bool IsPartyExclusive,
    short DisplayOrder,
    string? CuratedNote);

public record PartyDetailDto(
    Guid Id,
    string Name,
    string? Description,
    PartyStatus Status,
    string? InviteCode,
    Guid HostUserId,
    string HostUsername,
    PartyRole MyRole,
    PartyParticipantStatus MyStatus,
    bool ShareSafetyStatusWithBartender,
    int MaxParticipants,
    DateTimeOffset? ScheduledStartUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    IReadOnlyList<PartyParticipantDto> Participants,
    IReadOnlyList<PartyFeaturedDrinkDto> FeaturedMenu,
    IReadOnlyList<DrinkCatalogItemDto> PartyDrinks);

public record CreatePartyRequestDto(
    string Name,
    string? Description,
    DateTimeOffset? ScheduledStartUtc,
    int? MaxParticipants);

public record UpdatePartyRequestDto(
    string Name,
    string? Description);

public record JoinPartyByCodeRequestDto(
    string InviteCode,
    bool ShareSafetyStatusWithBartender = true);

public record RespondPartyInviteRequestDto(
    bool Accept,
    bool ShareSafetyStatusWithBartender = true);

public record InviteFriendsToPartyRequestDto(
    IReadOnlyList<Guid> FriendUserIds);

public record UpdatePartyPrivacyRequestDto(
    bool ShareSafetyStatusWithBartender);

public record AssignPartyRoleRequestDto(
    PartyRole Role);

public record FeaturedMenuItemInputDto(
    Guid DrinkId,
    string? CuratedNote);

public record UpdateFeaturedMenuRequestDto(
    IReadOnlyList<FeaturedMenuItemInputDto> Items);

public record PartyLeaderboardEntryDto(
    int Rank,
    Guid UserId,
    string Username,
    PartyRole Role,
    int DrinksCount,
    decimal TotalVolumeCl,
    decimal TotalPureAlcoholGrams,
    DateTimeOffset? LastDrinkAtUtc);

public record PartyLeaderboardResponseDto(
    Guid PartyId,
    DateTimeOffset? WindowStartUtc,
    DateTimeOffset? WindowEndUtc,
    int TotalPartyDrinks,
    decimal TotalPartyVolumeCl,
    IReadOnlyList<PartyLeaderboardEntryDto> Entries);
