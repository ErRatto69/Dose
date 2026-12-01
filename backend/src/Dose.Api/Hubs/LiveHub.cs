using Dose.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Dose.Api.Hubs;

[Authorize(Policy = "RequireAuthenticatedDrinker")]
public class LiveHub(ICurrentUserService currentUserService) : Hub<ILiveHubClient>
{
    public static string UserGroup(Guid userId) => $"user:{userId}";

    public override async Task OnConnectedAsync()
    {
        if (currentUserService.UserId is { } userId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }

        await base.OnConnectedAsync();
    }
}
