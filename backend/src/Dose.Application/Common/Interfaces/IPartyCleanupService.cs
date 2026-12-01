namespace Dose.Application.Common.Interfaces;

public interface IPartyCleanupService
{
    Task ClosePartyAsync(Guid partyId, string reason, CancellationToken ct = default);
}
