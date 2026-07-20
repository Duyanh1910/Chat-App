using System.Collections.Concurrent;

namespace ChatApp.WebApi.Realtime;

public sealed class ChatConnectionRegistry : IChatConnectionRegistry
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, Action>> _connections = new();

    public void Add(Guid sessionId, string connectionId, Action abortConnection)
    {
        var sessionConnections = _connections.GetOrAdd(
            sessionId,
            static _ => new ConcurrentDictionary<string, Action>());
        sessionConnections[connectionId] = abortConnection;
    }

    public void Remove(Guid sessionId, string connectionId)
    {
        if (!_connections.TryGetValue(sessionId, out var sessionConnections))
        {
            return;
        }

        sessionConnections.TryRemove(connectionId, out _);
        if (sessionConnections.IsEmpty)
        {
            _connections.TryRemove(sessionId, out _);
        }
    }

    public void AbortSession(Guid sessionId)
    {
        if (!_connections.TryRemove(sessionId, out var sessionConnections))
        {
            return;
        }

        foreach (var abortConnection in sessionConnections.Values)
        {
            abortConnection();
        }
    }
}
