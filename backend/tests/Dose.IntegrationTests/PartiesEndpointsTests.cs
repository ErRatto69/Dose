using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Dose.Api.Endpoints;
using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.Parties.Dtos;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Dose.Domain.ValueObjects;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;

namespace Dose.IntegrationTests;

public class PartiesEndpointsTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 16, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ListPartiesAsyncAppliesSevenDayClosedFilterAndExcludesNonJoinedClosedParties()
    {
        var context = new FakeApplicationDbContext();
        var currentUser = CreateUser("current-user");
        var hostUser = CreateUser("host-user");
        context.UsersSet.AddRange(currentUser, hostUser);

        var activeJoined = CreateParty("Active Joined", hostUser, BaseNow.AddHours(-2));
        AddParticipant(context, activeJoined, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-2));
        AddParticipant(context, activeJoined, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddHours(-1));

        var activeInvited = CreateParty("Active Invited", hostUser, BaseNow.AddHours(-3));
        AddParticipant(context, activeInvited, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-3));
        AddParticipant(context, activeInvited, currentUser, PartyRole.Guest, PartyParticipantStatus.Invited, BaseNow.AddHours(-1));

        var scheduledJoined = CreateParty("Scheduled Joined", hostUser, BaseNow.AddHours(-4), scheduledStartUtc: BaseNow.AddDays(1));
        AddParticipant(context, scheduledJoined, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-4));
        AddParticipant(context, scheduledJoined, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddHours(-3));

        var scheduledInvited = CreateParty("Scheduled Invited", hostUser, BaseNow.AddHours(-4), scheduledStartUtc: BaseNow.AddDays(2));
        AddParticipant(context, scheduledInvited, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-4));
        AddParticipant(context, scheduledInvited, currentUser, PartyRole.Guest, PartyParticipantStatus.Invited, BaseNow.AddHours(-3));

        var closedSixDaysAgo = CreateParty("Closed 6d Ago", hostUser, BaseNow.AddDays(-7));
        closedSixDaysAgo.Close(BaseNow.AddDays(-6));
        AddParticipant(context, closedSixDaysAgo, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-7));
        AddParticipant(context, closedSixDaysAgo, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddDays(-7));

        var closedEightDaysAgo = CreateParty("Closed 8d Ago", hostUser, BaseNow.AddDays(-9));
        closedEightDaysAgo.Close(BaseNow.AddDays(-8));
        AddParticipant(context, closedEightDaysAgo, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-9));
        AddParticipant(context, closedEightDaysAgo, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddDays(-9));

        var closedNullClosedAtSixDaysActivity = CreateParty("Closed Null Date 6d Activity", hostUser, BaseNow.AddDays(-10));
        SetPrivateProperty(closedNullClosedAtSixDaysActivity, nameof(Party.Status), PartyStatus.Closed);
        SetPrivateProperty(closedNullClosedAtSixDaysActivity, nameof(Party.ClosedAtUtc), null);
        SetPrivateProperty(closedNullClosedAtSixDaysActivity, nameof(Party.LastActivityAtUtc), BaseNow.AddDays(-6));
        AddParticipant(context, closedNullClosedAtSixDaysActivity, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-10));
        AddParticipant(context, closedNullClosedAtSixDaysActivity, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddDays(-10));

        var closedNullClosedAtEightDaysActivity = CreateParty("Closed Null Date 8d Activity", hostUser, BaseNow.AddDays(-10));
        SetPrivateProperty(closedNullClosedAtEightDaysActivity, nameof(Party.Status), PartyStatus.Closed);
        SetPrivateProperty(closedNullClosedAtEightDaysActivity, nameof(Party.ClosedAtUtc), null);
        SetPrivateProperty(closedNullClosedAtEightDaysActivity, nameof(Party.LastActivityAtUtc), BaseNow.AddDays(-8));
        AddParticipant(context, closedNullClosedAtEightDaysActivity, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-10));
        AddParticipant(context, closedNullClosedAtEightDaysActivity, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddDays(-10));

        var closedInvitedOnly = CreateParty("Closed Invited Only", hostUser, BaseNow.AddDays(-2));
        closedInvitedOnly.Close(BaseNow.AddDays(-1));
        AddParticipant(context, closedInvitedOnly, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-2));
        AddParticipant(context, closedInvitedOnly, currentUser, PartyRole.Guest, PartyParticipantStatus.Invited, BaseNow.AddDays(-2));

        var activeLeft = CreateParty("Active Left", hostUser, BaseNow.AddHours(-5));
        AddParticipant(context, activeLeft, hostUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-5));
        var leftParticipant = AddParticipant(context, activeLeft, currentUser, PartyRole.Guest, PartyParticipantStatus.Joined, BaseNow.AddHours(-5));
        leftParticipant.Leave(BaseNow.AddHours(-1));

        context.PartiesSet.AddRange(
            activeJoined,
            activeInvited,
            scheduledJoined,
            scheduledInvited,
            closedSixDaysAgo,
            closedEightDaysAgo,
            closedNullClosedAtSixDaysActivity,
            closedNullClosedAtEightDaysActivity,
            closedInvitedOnly,
            activeLeft);

        var result = await PartiesEndpoints.ListPartiesAsync(
            new FakeCurrentUserService(currentUser.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        var summaries = UnwrapOkResult<List<PartySummaryDto>>(result);
        summaries.Select(x => x.Id).Should().BeEquivalentTo([
            activeJoined.Id,
            activeInvited.Id,
            scheduledJoined.Id,
            scheduledInvited.Id,
            closedSixDaysAgo.Id,
            closedNullClosedAtSixDaysActivity.Id
        ]);

        var activeSummary = summaries.Single(x => x.Id == activeJoined.Id);
        activeSummary.HostUsername.Should().Be("host-user");
        activeSummary.JoinedParticipantsCount.Should().Be(2);

        var activeInvitedSummary = summaries.Single(x => x.Id == activeInvited.Id);
        activeInvitedSummary.MyStatus.Should().Be(PartyParticipantStatus.Invited);
        activeInvitedSummary.JoinedParticipantsCount.Should().Be(1);
    }

    [Fact]
    public async Task ListPartiesAsyncSortsByActiveThenScheduledStartAscThenClosedEffectiveDateDesc()
    {
        var context = new FakeApplicationDbContext();
        var currentUser = CreateUser("drinker");
        context.UsersSet.AddRange(currentUser);

        var activeOlder = CreateParty("Active Older Activity", currentUser, BaseNow.AddHours(-5));
        var activeNewer = CreateParty("Active Newer Activity", currentUser, BaseNow.AddHours(-1));

        var scheduledLater = CreateParty("Scheduled Later", currentUser, BaseNow.AddHours(-4), scheduledStartUtc: BaseNow.AddDays(3));
        var scheduledSooner = CreateParty("Scheduled Sooner", currentUser, BaseNow.AddHours(-3), scheduledStartUtc: BaseNow.AddDays(1));

        var closedTwoDaysAgo = CreateParty("Closed 2d Ago", currentUser, BaseNow.AddDays(-3));
        closedTwoDaysAgo.Close(BaseNow.AddDays(-2));

        var closedFiveDaysAgo = CreateParty("Closed 5d Ago", currentUser, BaseNow.AddDays(-6));
        closedFiveDaysAgo.Close(BaseNow.AddDays(-5));

        var closedNullClosedOneDayAgo = CreateParty("Closed Null Date 1d Activity", currentUser, BaseNow.AddDays(-4));
        SetPrivateProperty(closedNullClosedOneDayAgo, nameof(Party.Status), PartyStatus.Closed);
        SetPrivateProperty(closedNullClosedOneDayAgo, nameof(Party.ClosedAtUtc), null);
        SetPrivateProperty(closedNullClosedOneDayAgo, nameof(Party.LastActivityAtUtc), BaseNow.AddDays(-1));

        foreach (var party in new[]
        {
            closedFiveDaysAgo,
            scheduledLater,
            activeOlder,
            closedNullClosedOneDayAgo,
            scheduledSooner,
            closedTwoDaysAgo,
            activeNewer
        })
        {
            AddParticipant(context, party, currentUser, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddDays(-6));
            context.PartiesSet.AddRange(party);
        }

        var result = await PartiesEndpoints.ListPartiesAsync(
            new FakeCurrentUserService(currentUser.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        var summaries = UnwrapOkResult<List<PartySummaryDto>>(result);
        summaries.Select(x => x.Id).Should().Equal(
            activeNewer.Id,
            activeOlder.Id,
            scheduledSooner.Id,
            scheduledLater.Id,
            closedNullClosedOneDayAgo.Id,
            closedTwoDaysAgo.Id,
            closedFiveDaysAgo.Id);
    }

    [Fact]
    public async Task GetPartyLeaderboardAsyncOrdersByDrinksDescThenPureAlcoholDescThenUsernameAsc()
    {
        var context = new FakeApplicationDbContext();
        var host = CreateUser("host");
        var topDrinker = CreateUser("top");
        var tieHighAlcohol = CreateUser("zack-strong");
        var tieLowAlcoholAlice = CreateUser("alice");
        var tieLowAlcoholZoe = CreateUser("Zoe");
        var zeroDrinksGuest = CreateUser("sober-sam");
        var invitedOnlyGuest = CreateUser("never-joined");
        var removedGuest = CreateUser("removed-bob");

        context.UsersSet.AddRange(
            host,
            topDrinker,
            tieHighAlcohol,
            tieLowAlcoholAlice,
            tieLowAlcoholZoe,
            zeroDrinksGuest,
            invitedOnlyGuest,
            removedGuest);

        var partyStart = BaseNow.AddHours(-4);
        var party = CreateParty("Saturday Tasting", host, partyStart);
        context.PartiesSet.AddRange(party);

        AddParticipant(context, party, host, PartyRole.Host, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, topDrinker, PartyRole.Bartender, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, tieHighAlcohol, PartyRole.Guest, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, tieLowAlcoholAlice, PartyRole.Guest, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, tieLowAlcoholZoe, PartyRole.Guest, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, zeroDrinksGuest, PartyRole.Guest, PartyParticipantStatus.Joined, partyStart);
        AddParticipant(context, party, invitedOnlyGuest, PartyRole.Guest, PartyParticipantStatus.Invited, partyStart);

        var removedParticipant = AddParticipant(context, party, removedGuest, PartyRole.Guest, PartyParticipantStatus.Joined, partyStart);
        removedParticipant.Remove(partyStart.AddMinutes(30));

        context.DrinkLogsSet.AddRange(
            // host: 1 drink (10g, 25cl)
            CreateDrinkLog(host.Id, partyStart.AddMinutes(20), volumeCl: 25m, pureAlcoholGrams: 10m),
            // topDrinker: 3 drinks (30g total, 45cl total)
            CreateDrinkLog(topDrinker.Id, partyStart.AddMinutes(10), volumeCl: 15m, pureAlcoholGrams: 10m),
            CreateDrinkLog(topDrinker.Id, partyStart.AddMinutes(40), volumeCl: 15m, pureAlcoholGrams: 10m),
            CreateDrinkLog(topDrinker.Id, partyStart.AddMinutes(90), volumeCl: 15m, pureAlcoholGrams: 10m),
            // tieHighAlcohol: 2 drinks (40g total, 40cl total)
            CreateDrinkLog(tieHighAlcohol.Id, partyStart.AddMinutes(15), volumeCl: 20m, pureAlcoholGrams: 20m),
            CreateDrinkLog(tieHighAlcohol.Id, partyStart.AddMinutes(50), volumeCl: 20m, pureAlcoholGrams: 20m),
            // tieLowAlcoholZoe: 2 drinks (24g total, 30cl total)
            CreateDrinkLog(tieLowAlcoholZoe.Id, partyStart.AddMinutes(25), volumeCl: 15m, pureAlcoholGrams: 12m),
            CreateDrinkLog(tieLowAlcoholZoe.Id, partyStart.AddMinutes(65), volumeCl: 15m, pureAlcoholGrams: 12m),
            // tieLowAlcoholAlice: 2 drinks (24g total, 30cl total) -> beats Zoe alphabetically
            CreateDrinkLog(tieLowAlcoholAlice.Id, partyStart.AddMinutes(30), volumeCl: 15m, pureAlcoholGrams: 12m),
            CreateDrinkLog(tieLowAlcoholAlice.Id, partyStart.AddMinutes(75), volumeCl: 15m, pureAlcoholGrams: 12m),
            // removedGuest: drank while in party, must still be excluded because Removed
            CreateDrinkLog(removedGuest.Id, partyStart.AddMinutes(10), volumeCl: 50m, pureAlcoholGrams: 40m));

        var result = await PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(host.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        var response = UnwrapOkResult<PartyLeaderboardResponseDto>(result);
        response.PartyId.Should().Be(party.Id);
        response.WindowStartUtc.Should().Be(partyStart);
        response.WindowEndUtc.Should().Be(BaseNow);
        response.TotalPartyDrinks.Should().Be(10);
        response.TotalPartyVolumeCl.Should().Be(170m);

        response.Entries.Select(e => (e.Rank, e.UserId, e.DrinksCount, e.TotalPureAlcoholGrams)).Should().Equal(
            (1, topDrinker.Id, 3, 30m),
            (2, tieHighAlcohol.Id, 2, 40m),
            (3, tieLowAlcoholAlice.Id, 2, 24m),
            (4, tieLowAlcoholZoe.Id, 2, 24m),
            (5, host.Id, 1, 10m),
            (6, zeroDrinksGuest.Id, 0, 0m));

        response.Entries.Single(e => e.UserId == topDrinker.Id).LastDrinkAtUtc.Should().Be(partyStart.AddMinutes(90));
        response.Entries.Single(e => e.UserId == zeroDrinksGuest.Id).LastDrinkAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task GetPartyLeaderboardAsyncFreezesWindowForClosedPartyAndExcludesDrinksOutsideBounds()
    {
        var context = new FakeApplicationDbContext();
        var host = CreateUser("host");
        var guest = CreateUser("guest");
        context.UsersSet.AddRange(host, guest);

        var startedAt = BaseNow.AddHours(-6);
        var closedAt = BaseNow.AddHours(-2);
        var party = CreateParty("Closed Rooftop", host, startedAt);
        party.Close(closedAt);
        context.PartiesSet.AddRange(party);

        AddParticipant(context, party, host, PartyRole.Host, PartyParticipantStatus.Joined, startedAt);
        AddParticipant(context, party, guest, PartyRole.Guest, PartyParticipantStatus.Joined, startedAt);

        context.DrinkLogsSet.AddRange(
            // Before StartedAtUtc -> excluded
            CreateDrinkLog(guest.Id, startedAt.AddMinutes(-1), volumeCl: 33m, pureAlcoholGrams: 13m),
            // Exactly at StartedAtUtc -> included
            CreateDrinkLog(guest.Id, startedAt, volumeCl: 10m, pureAlcoholGrams: 8m),
            // Inside window -> included
            CreateDrinkLog(host.Id, startedAt.AddHours(1), volumeCl: 20m, pureAlcoholGrams: 15m),
            // Exactly at ClosedAtUtc -> included
            CreateDrinkLog(guest.Id, closedAt, volumeCl: 12m, pureAlcoholGrams: 9m),
            // After ClosedAtUtc (but before BaseNow) -> excluded
            CreateDrinkLog(guest.Id, closedAt.AddMinutes(1), volumeCl: 50m, pureAlcoholGrams: 40m));

        var result = await PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(guest.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        var response = UnwrapOkResult<PartyLeaderboardResponseDto>(result);
        response.WindowStartUtc.Should().Be(startedAt);
        response.WindowEndUtc.Should().Be(closedAt);
        response.TotalPartyDrinks.Should().Be(3);
        response.TotalPartyVolumeCl.Should().Be(42m);
        response.Entries.Select(e => (e.Rank, e.UserId, e.DrinksCount, e.TotalVolumeCl, e.TotalPureAlcoholGrams)).Should().Equal(
            (1, guest.Id, 2, 22m, 17m),
            (2, host.Id, 1, 20m, 15m));
    }

    [Fact]
    public async Task GetPartyLeaderboardAsyncThrowsForbiddenForNonParticipantLeftAndRemovedUsers()
    {
        var context = new FakeApplicationDbContext();
        var host = CreateUser("host");
        var outsider = CreateUser("outsider");
        var leftUser = CreateUser("left-user");
        var removedUser = CreateUser("removed-user");
        context.UsersSet.AddRange(host, outsider, leftUser, removedUser);

        var startedAt = BaseNow.AddHours(-2);
        var party = CreateParty("Private Lounge", host, startedAt);
        context.PartiesSet.AddRange(party);

        AddParticipant(context, party, host, PartyRole.Host, PartyParticipantStatus.Joined, startedAt);

        var leftParticipant = AddParticipant(context, party, leftUser, PartyRole.Guest, PartyParticipantStatus.Joined, startedAt);
        leftParticipant.Leave(startedAt.AddMinutes(15));

        var removedParticipant = AddParticipant(context, party, removedUser, PartyRole.Guest, PartyParticipantStatus.Joined, startedAt);
        removedParticipant.Remove(startedAt.AddMinutes(20));

        var dateTimeProvider = new FakeDateTimeProvider(BaseNow);

        var actOutsider = () => PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(outsider.Id),
            context,
            dateTimeProvider,
            CancellationToken.None);

        var actLeft = () => PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(leftUser.Id),
            context,
            dateTimeProvider,
            CancellationToken.None);

        var actRemoved = () => PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(removedUser.Id),
            context,
            dateTimeProvider,
            CancellationToken.None);

        await actOutsider.Should().ThrowAsync<ForbiddenException>();
        await actLeft.Should().ThrowAsync<ForbiddenException>();
        await actRemoved.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GetPartyLeaderboardAsyncThrowsNotFoundWhenPartyDoesNotExist()
    {
        var context = new FakeApplicationDbContext();
        var user = CreateUser("drinker");
        context.UsersSet.AddRange(user);

        var act = () => PartiesEndpoints.GetPartyLeaderboardAsync(
            Guid.NewGuid(),
            new FakeCurrentUserService(user.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetPartyLeaderboardAsyncReturnsEmptyStateForScheduledParty()
    {
        var context = new FakeApplicationDbContext();
        var host = CreateUser("host");
        var invitedGuest = CreateUser("invited-guest");
        context.UsersSet.AddRange(host, invitedGuest);

        var party = CreateParty("Future Gala", host, BaseNow.AddHours(-1), scheduledStartUtc: BaseNow.AddDays(1));
        context.PartiesSet.AddRange(party);

        AddParticipant(context, party, host, PartyRole.Host, PartyParticipantStatus.Joined, BaseNow.AddHours(-1));
        AddParticipant(context, party, invitedGuest, PartyRole.Guest, PartyParticipantStatus.Invited, BaseNow.AddHours(-1));
        context.DrinkLogsSet.AddRange(CreateDrinkLog(host.Id, BaseNow.AddMinutes(-30), volumeCl: 33m, pureAlcoholGrams: 13m));

        var result = await PartiesEndpoints.GetPartyLeaderboardAsync(
            party.Id,
            new FakeCurrentUserService(invitedGuest.Id),
            context,
            new FakeDateTimeProvider(BaseNow),
            CancellationToken.None);

        var response = UnwrapOkResult<PartyLeaderboardResponseDto>(result);
        response.PartyId.Should().Be(party.Id);
        response.WindowStartUtc.Should().BeNull();
        response.WindowEndUtc.Should().BeNull();
        response.TotalPartyDrinks.Should().Be(0);
        response.TotalPartyVolumeCl.Should().Be(0m);
        response.Entries.Should().BeEmpty();
    }

    private static User CreateUser(string username) =>
        new(
            username: username,
            email: $"{username}@dose.test",
            passwordHash: "hashed-password",
            role: UserRole.Drinker,
            weightKg: 70m,
            heightCm: 175m,
            sex: BiologicalSex.Male);

    private static Party CreateParty(
        string name,
        User host,
        DateTimeOffset now,
        DateTimeOffset? scheduledStartUtc = null)
    {
        var party = new Party(name, host.Id, maxParticipants: 20, now: now, scheduledStartUtc: scheduledStartUtc);
        SetPrivateProperty(party, nameof(Party.HostUser), host);
        return party;
    }

    private static PartyParticipant AddParticipant(
        FakeApplicationDbContext context,
        Party party,
        User user,
        PartyRole role,
        PartyParticipantStatus status,
        DateTimeOffset now)
    {
        var participant = new PartyParticipant(
            party.Id,
            user.Id,
            role,
            status,
            shareSafetyStatusWithBartender: true,
            now: now);

        SetPrivateProperty(participant, nameof(PartyParticipant.Party), party);
        SetPrivateProperty(participant, nameof(PartyParticipant.User), user);
        party.Participants.Add(participant);
        context.PartyParticipantsSet.AddRange(participant);
        return participant;
    }

    private static DrinkLog CreateDrinkLog(
        Guid userId,
        DateTimeOffset consumedAt,
        decimal volumeCl,
        decimal pureAlcoholGrams) =>
        new(
            userId: userId,
            drinkId: null,
            drinkNameSnapshot: "House Cocktail",
            isCustomized: false,
            consumedAt: consumedAt,
            totalVolumeCl: volumeCl,
            effectiveAbv: 15m,
            pureAlcohol: PureAlcohol.FromGrams(pureAlcoholGrams));

    private static void SetPrivateProperty<TTarget>(TTarget target, string propertyName, object? value)
        where TTarget : class
    {
        Type? current = typeof(TTarget);
        while (current is not null)
        {
            var prop = current.GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            if (prop?.SetMethod is not null)
            {
                prop.SetValue(target, value);
                return;
            }

            current = current.BaseType;
        }

        throw new InvalidOperationException($"Writable property '{propertyName}' not found on '{typeof(TTarget).Name}'.");
    }

    private static T UnwrapOkResult<T>(IResult result)
    {
        var statusResult = result.Should().BeAssignableTo<IStatusCodeHttpResult>().Subject;
        statusResult.StatusCode.Should().Be(StatusCodes.Status200OK);

        var valueResult = result.Should().BeAssignableTo<IValueHttpResult>().Subject;
        return valueResult.Value.Should().BeAssignableTo<T>().Subject;
    }

    private sealed class FakeCurrentUserService(Guid? userId, UserRole? role = UserRole.Drinker) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public UserRole? Role { get; } = role;
        public bool IsAuthenticated => UserId.HasValue;
    }

    private sealed class FakeDateTimeProvider(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class FakeApplicationDbContext : IApplicationDbContext
    {
        public TestAsyncDbSet<User> UsersSet { get; } = new();
        public TestAsyncDbSet<RegistrationRequest> RegistrationRequestsSet { get; } = new();
        public TestAsyncDbSet<Ingredient> IngredientsSet { get; } = new();
        public TestAsyncDbSet<Drink> DrinksSet { get; } = new();
        public TestAsyncDbSet<DrinkIngredient> DrinkIngredientsSet { get; } = new();
        public TestAsyncDbSet<CabinetItem> CabinetItemsSet { get; } = new();
        public TestAsyncDbSet<Review> ReviewsSet { get; } = new();
        public TestAsyncDbSet<DrinkLog> DrinkLogsSet { get; } = new();
        public TestAsyncDbSet<DrinkLogItem> DrinkLogItemsSet { get; } = new();
        public TestAsyncDbSet<WaterLog> WaterLogsSet { get; } = new();
        public TestAsyncDbSet<RankingTier> RankingTiersSet { get; } = new();
        public TestAsyncDbSet<UserAchievement> UserAchievementsSet { get; } = new();
        public TestAsyncDbSet<Friendship> FriendshipsSet { get; } = new();
        public TestAsyncDbSet<Notification> NotificationsSet { get; } = new();
        public TestAsyncDbSet<Party> PartiesSet { get; } = new();
        public TestAsyncDbSet<PartyParticipant> PartyParticipantsSet { get; } = new();
        public TestAsyncDbSet<PartyFeaturedDrink> PartyFeaturedDrinksSet { get; } = new();
        public TestAsyncDbSet<PartyOrder> PartyOrdersSet { get; } = new();

        public DbSet<User> Users => UsersSet;
        public DbSet<RegistrationRequest> RegistrationRequests => RegistrationRequestsSet;
        public DbSet<Ingredient> Ingredients => IngredientsSet;
        public DbSet<Drink> Drinks => DrinksSet;
        public DbSet<DrinkIngredient> DrinkIngredients => DrinkIngredientsSet;
        public DbSet<CabinetItem> CabinetItems => CabinetItemsSet;
        public DbSet<Review> Reviews => ReviewsSet;
        public DbSet<DrinkLog> DrinkLogs => DrinkLogsSet;
        public DbSet<DrinkLogItem> DrinkLogItems => DrinkLogItemsSet;
        public DbSet<WaterLog> WaterLogs => WaterLogsSet;
        public DbSet<RankingTier> RankingTiers => RankingTiersSet;
        public DbSet<UserAchievement> UserAchievements => UserAchievementsSet;
        public DbSet<Friendship> Friendships => FriendshipsSet;
        public DbSet<Notification> Notifications => NotificationsSet;
        public DbSet<Party> Parties => PartiesSet;
        public DbSet<PartyParticipant> PartyParticipants => PartyParticipantsSet;
        public DbSet<PartyFeaturedDrink> PartyFeaturedDrinks => PartyFeaturedDrinksSet;
        public DbSet<PartyOrder> PartyOrders => PartyOrdersSet;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class TestAsyncDbSet<T> : DbSet<T>, IQueryable<T>, IAsyncEnumerable<T>, IAsyncQueryProvider
        where T : class
    {
        private readonly List<T> _data = [];
        private readonly IQueryable<T> _queryable;
        private readonly IQueryProvider _innerProvider;

        public TestAsyncDbSet()
        {
            _queryable = _data.AsQueryable();
            _innerProvider = _queryable.Provider;
        }

        public override IEntityType EntityType => throw new NotSupportedException("EntityType is not supported in TestAsyncDbSet.");

        public override void AddRange(params T[] entities) => _data.AddRange(entities);
        public override void AddRange(IEnumerable<T> entities) => _data.AddRange(entities);

        Type IQueryable.ElementType => _queryable.ElementType;
        Expression IQueryable.Expression => _queryable.Expression;
        IQueryProvider IQueryable.Provider => this;

        public IEnumerator<T> GetEnumerator() => _data.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _data.GetEnumerator();

        public override IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            new TestAsyncEnumerator<T>(_data.GetEnumerator(), cancellationToken);

        public IQueryable CreateQuery(Expression expression)
        {
            var cleaned = StripEfCoreNoOps(expression);
            var elementType = cleaned.Type.GetGenericArguments().FirstOrDefault()
                ?? throw new InvalidOperationException($"Cannot determine element type for expression {cleaned.Type}.");
            var enumerableType = typeof(TestAsyncEnumerable<>).MakeGenericType(elementType);
            return (IQueryable)Activator.CreateInstance(enumerableType, cleaned, this, _innerProvider)!;
        }

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
            new TestAsyncEnumerable<TElement>(StripEfCoreNoOps(expression), this, _innerProvider);

        public object? Execute(Expression expression) =>
            _innerProvider.Execute(StripEfCoreNoOps(expression));

        public TResult Execute<TResult>(Expression expression) =>
            _innerProvider.Execute<TResult>(StripEfCoreNoOps(expression));

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var cleaned = StripEfCoreNoOps(expression);

            if (typeof(TResult).IsGenericType && typeof(TResult).GetGenericTypeDefinition() == typeof(Task<>))
            {
                var expectedResultType = typeof(TResult).GetGenericArguments()[0];
                var executionResult = typeof(IQueryProvider)
                    .GetMethod(
                        name: nameof(IQueryProvider.Execute),
                        genericParameterCount: 1,
                        types: [typeof(Expression)])!
                    .MakeGenericMethod(expectedResultType)
                    .Invoke(_innerProvider, [cleaned]);

                return (TResult)typeof(Task)
                    .GetMethod(nameof(Task.FromResult))!
                    .MakeGenericMethod(expectedResultType)
                    .Invoke(null, [executionResult])!;
            }

            return _innerProvider.Execute<TResult>(cleaned);
        }

        private static Expression StripEfCoreNoOps(Expression expression) =>
            NoOpMethodCallStripper.Instance.Visit(expression);
    }

    private sealed class TestAsyncEnumerable<TElement>(
        Expression expression,
        IAsyncQueryProvider provider,
        IQueryProvider innerProvider)
        : IOrderedQueryable<TElement>, IAsyncEnumerable<TElement>
    {
        public Type ElementType => typeof(TElement);
        public Expression Expression => expression;
        public IQueryProvider Provider => provider;

        public IEnumerator<TElement> GetEnumerator() =>
            innerProvider.CreateQuery<TElement>(expression).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public IAsyncEnumerator<TElement> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            new TestAsyncEnumerator<TElement>(GetEnumerator(), cancellationToken);
    }

    private sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner, CancellationToken cancellationToken) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;

        public ValueTask DisposeAsync()
        {
            inner.Dispose();
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> MoveNextAsync()
        {
            if (cancellationToken.IsCancellationRequested)
                return ValueTask.FromCanceled<bool>(cancellationToken);

            return new ValueTask<bool>(inner.MoveNext());
        }
    }

    private sealed class NoOpMethodCallStripper : ExpressionVisitor
    {
        public static readonly NoOpMethodCallStripper Instance = new();

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(EntityFrameworkQueryableExtensions)
                && (node.Method.Name == nameof(EntityFrameworkQueryableExtensions.AsNoTracking)
                    || node.Method.Name == nameof(EntityFrameworkQueryableExtensions.AsNoTrackingWithIdentityResolution))
                && node.Arguments.Count == 1)
            {
                return Visit(node.Arguments[0]);
            }

            return base.VisitMethodCall(node);
        }
    }
}
