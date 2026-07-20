namespace ChatApp.WebApi.Realtime;

public interface IChatConnectionRegistry
{
    void Add(Guid sessionId, string connectionId, Action abortConnection);

    void Remove(Guid sessionId, string connectionId);

    void AbortSession(Guid sessionId);
}
