using System.Collections.Concurrent;

namespace Dose.Api.Services;

public interface IPartyConnectionTracker
{
    void RegisterConnection(Guid userId, string connectionId);
    void UnregisterConnection(Guid userId, string connectionId);
    IReadOnlyList<string> GetConnections(Guid userId);
}

public class PartyConnectionTracker : IPartyConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _userConnections = new();
    private readonly Lock _sync = new();

    public void RegisterConnection(Guid userId, string connectionId)
    {
        lock (_sync)
        {
            var set = _userConnections.GetOrAdd(userId, _ => new HashSet<string>(StringComparer.Ordinal));
            set.Add(connectionId);
        }
    }

    public void UnregisterConnection(Guid userId, string connectionId)
    {
        lock (_sync)
        {
            if (_userConnections.TryGetValue(userId, out var set))
            {
                set.Remove(connectionId);
                if (set.Count == 0)
                {
                    _userConnections.TryRemove(userId, out _);
                }
            }
        }
    }

    public IReadOnlyList<string> GetConnections(Guid userId)
    {
        lock (_sync)
        {
            return _userConnections.TryGetValue(userId, out var set)
                ? set.ToList()
                : [];
        }
    }
}
