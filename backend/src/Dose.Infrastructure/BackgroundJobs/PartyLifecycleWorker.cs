using Dose.Application.Common.Interfaces;
using Dose.Application.Common.Options;
using Dose.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dose.Infrastructure.BackgroundJobs;

public class PartyLifecycleWorker(
    IServiceScopeFactory scopeFactory,
    IHostApplicationLifetime appLifetime,
    IOptions<PartyLimitsOptions> options,
    ILogger<PartyLifecycleWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, appLifetime.ApplicationStopping);
        CancellationToken ct = linkedCts.Token;

        logger.LogInformation("Party lifecycle worker started.");

        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                await ProcessPartiesTickAsync(ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            logger.LogInformation("Party lifecycle worker stopping gracefully.");
        }
    }

    private async Task ProcessPartiesTickAsync(CancellationToken ct)
    {
        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
            var cleanupService = scope.ServiceProvider.GetRequiredService<IPartyCleanupService>();
            var livePublisher = scope.ServiceProvider.GetRequiredService<ILiveNotificationPublisher>();

            DateTimeOffset now = dateTimeProvider.UtcNow;

            // 1. Activate scheduled parties whose start time has arrived
            var dueScheduledParties = await context.Parties
                .Where(p => p.Status == PartyStatus.Scheduled
                            && p.ScheduledStartUtc != null
                            && p.ScheduledStartUtc <= now)
                .ToListAsync(ct);

            if (dueScheduledParties.Count > 0)
            {
                foreach (var party in dueScheduledParties)
                {
                    party.Activate(now);
                }

                await context.SaveChangesAsync(ct);

                foreach (var party in dueScheduledParties)
                {
                    await livePublisher.PublishPartyUpdatedAsync(party.Id, party.Status.ToString(), ct);
                }
            }

            // 2. Auto-close active parties after configured inactivity window (default 180 minutes / 3 hours)
            int inactivityMinutes = Math.Max(15, options.Value.InactivityTimeoutMinutes);
            DateTimeOffset inactivityCutoff = now.AddMinutes(-inactivityMinutes);

            var inactivePartyIds = await context.Parties
                .AsNoTracking()
                .Where(p => p.Status == PartyStatus.Active && p.LastActivityAtUtc <= inactivityCutoff)
                .Select(p => p.Id)
                .ToListAsync(ct);

            foreach (Guid partyId in inactivePartyIds)
            {
                if (ct.IsCancellationRequested)
                    break;

                await cleanupService.ClosePartyAsync(partyId, "InactivityTimeout", ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during party lifecycle background tick.");
        }
    }
}
