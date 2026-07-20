using ChatApp.WebApi.Realtime;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class ChatConnectionRegistryTests
{
    [Fact]
    public void AbortSession_AbortsEveryConnectionInSession()
    {
        var registry = new ChatConnectionRegistry();
        var sessionId = Guid.NewGuid();
        var abortedConnections = 0;
        registry.Add(sessionId, "connection-1", () => abortedConnections++);
        registry.Add(sessionId, "connection-2", () => abortedConnections++);

        registry.AbortSession(sessionId);

        Assert.Equal(2, abortedConnections);
    }
}
