using Dose.Api.Services;
using Dose.Application.Common.Interfaces;
using Dose.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Dose.Api.Hubs;

[Authorize(Policy = "RequireAuthenticatedDrinker")]
public class LiveHub(
    ICurrentUserService currentUserService,
    IApplicationDbContext context,
    IPartyConnectionTracker connectionTracker) : Hub<ILiveHubClient>
{
    public static string UserGroup(Guid userId) => $"user:{userId}";
    public static string PartyGroup(Guid partyId) => $"party:{partyId}";
    public static string PartyBartendersGroup(Guid partyId) => $"party:{partyId}:bartenders";

    public override async Task OnConnectedAsync()
    {
        if (currentUserService.UserId is { } userId)
        {
            connectionTracker.RegisterConnection(userId, Context.ConnectionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (currentUserService.UserId is { } userId)
        {
            connectionTracker.UnregisterConnection(userId, Context.ConnectionId);
        }

        return base.OnDisconnectedAsync(exception);
    }

    public async Task JoinPartyGroup(Guid partyId)
    {
        var userId = currentUserService.UserId
            ?? throw new HubException("Unauthorized");

        var participant = await context.PartyParticipants
            .AsNoTracking()
            .Where(pp => pp.PartyId == partyId
                         && pp.UserId == userId
                         && pp.Status == PartyParticipantStatus.Joined
                         && pp.Party.Status != PartyStatus.Closed)
            .Select(pp => new { pp.Role })
            .FirstOrDefaultAsync();

        if (participant is null)
            throw new HubException("Forbidden");

        await Groups.AddToGroupAsync(Context.ConnectionId, PartyGroup(partyId));

        if (participant.Role is PartyRole.Host or PartyRole.Bartender)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, PartyBartendersGroup(partyId));
        }
    }

    public async Task LeavePartyGroup(Guid partyId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, PartyGroup(partyId));
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, PartyBartendersGroup(partyId));
    }
}
