using ChatApp.Application.Common.Auditing;
using ChatApp.Domain.Entities;
using ChatApp.Infrastructure.Auditing;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatApp.Infrastructure.UnitTests.Auditing;

public sealed class EfCoreAuditTrailSessionTests
{
    [Fact]
    public async Task PersistAsync_AfterCommittedChange_WritesRedactedAuditLog()
    {
        var databaseName = $"audit-{Guid.NewGuid():N}";
        var services = new ServiceCollection()
            .AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(databaseName))
            .BuildServiceProvider();

        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            using var session = new EfCoreAuditTrailSession(
                db,
                services.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<EfCoreAuditTrailSession>.Instance);
            db.Users.Add(new User("alice", "alice@example.com", "plain-text-secret"));

            await db.SaveChangesAsync();
            await session.PersistAsync(new AuditRequestContext(
                null,
                "Anonymous",
                "CreateUser",
                "trace-1",
                "https://localhost/api/users",
                "127.0.0.1",
                "test-agent",
                "Unknown"));
        }

        await using var verificationScope = services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var auditLog = await verificationDb.AuditLogs.SingleAsync();

        Assert.Equal("Added", auditLog.Event);
        Assert.Equal(nameof(User), auditLog.AuditableType);
        Assert.Equal("CreateUser", auditLog.Action);
        Assert.Contains("[REDACTED]", auditLog.NewValues, StringComparison.Ordinal);
        Assert.DoesNotContain("plain-text-secret", auditLog.NewValues, StringComparison.Ordinal);
    }
}
