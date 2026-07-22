using ChatApp.Domain.Entities;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class AuditLogTests
{
    [Fact]
    public void Constructor_WithRequestAndEntityMetadata_CreatesAuditLog()
    {
        var userId = Guid.NewGuid();
        var auditableId = Guid.NewGuid();

        var auditLog = new AuditLog(
            userId,
            nameof(User),
            "Updated",
            "PATCH",
            nameof(Message),
            auditableId,
            "abc1234",
            "{\"content\":\"before\"}",
            "{\"content\":\"after\"}",
            "https://localhost/api/messages/{id}",
            "127.0.0.1",
            "test-agent",
            "abcdef1234567890");

        Assert.Equal(userId, auditLog.UserId);
        Assert.Equal(nameof(User), auditLog.UserType);
        Assert.Equal("Updated", auditLog.Event);
        Assert.Equal("PATCH", auditLog.Action);
        Assert.Equal(nameof(Message), auditLog.AuditableType);
        Assert.Equal(auditableId, auditLog.AuditableId);
        Assert.Equal("abc1234", auditLog.TraceId);
        Assert.Equal("{\"content\":\"before\"}", auditLog.OldValues);
        Assert.Equal("{\"content\":\"after\"}", auditLog.NewValues);
        Assert.Equal("https://localhost/api/messages/{id}", auditLog.Url);
        Assert.Equal("127.0.0.1", auditLog.IpAddress);
        Assert.Equal("test-agent", auditLog.UserAgent);
        Assert.Equal("abcdef1234567890", auditLog.GitSha1);
    }
}
