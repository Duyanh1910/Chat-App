using ChatApp.Infrastructure.Persistence;
using ChatApp.WebApi.Diagnostic.HealthCheck;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ChatApp.Api.IntegrationTests.Diagnostic;

public sealed class HealthCheckEndpointTests
{
    [Fact]
    public async Task CheckHealthAsyncReturnsHealthyWhenDatabaseIsReachable()
    {
        await using var subject = CreateSubject(_ => Task.FromResult(true));

        var result = await subject.Endpoint.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
        Assert.Equal("Database connection is available.", result.Description);
    }

    [Fact]
    public async Task CheckHealthAsyncReturnsUnhealthyWhenDatabaseIsUnreachable()
    {
        await using var subject = CreateSubject(_ => Task.FromResult(false));

        var result = await subject.Endpoint.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("Database connection is unavailable.", result.Description);
        Assert.Null(result.Exception);
    }

    [Fact]
    public async Task CheckHealthAsyncReturnsUnhealthyWhenDatabaseCheckThrows()
    {
        var exception = new InvalidOperationException("Database failure");
        await using var subject = CreateSubject(_ => Task.FromException<bool>(exception));

        var result = await subject.Endpoint.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("Database health check failed.", result.Description);
        Assert.Same(exception, result.Exception);
    }

    [Fact]
    public async Task CheckHealthAsyncPropagatesCancellation()
    {
        await using var subject = CreateSubject(cancellationToken =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(true);
        });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Endpoint.CheckHealthAsync(
                new HealthCheckContext(),
                cancellation.Token));
    }

    private static HealthCheckSubject CreateSubject(
        Func<CancellationToken, Task<bool>> canConnectAsync)
    {
        var services = new ServiceCollection();
        services.AddEntityFrameworkNpgsql();
        services.AddSingleton<IDatabaseCreator>(
            new StubDatabaseCreator(canConnectAsync));

        var serviceProvider = services.BuildServiceProvider();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=unused;Database=unused;Username=unused")
            .UseInternalServiceProvider(serviceProvider)
            .Options;
        var dbContext = new ApplicationDbContext(options);

        return new HealthCheckSubject(
            serviceProvider,
            dbContext,
            new HealthCheckEndpoint(dbContext));
    }

    private sealed class HealthCheckSubject(
        ServiceProvider serviceProvider,
        ApplicationDbContext dbContext,
        HealthCheckEndpoint endpoint) : IAsyncDisposable
    {
        public HealthCheckEndpoint Endpoint { get; } = endpoint;

        public async ValueTask DisposeAsync()
        {
            await dbContext.DisposeAsync();
            await serviceProvider.DisposeAsync();
        }
    }

    private sealed class StubDatabaseCreator(
        Func<CancellationToken, Task<bool>> canConnectAsync) : IDatabaseCreator
    {
        public bool EnsureDeleted() => throw new NotSupportedException();

        public Task<bool> EnsureDeletedAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public bool EnsureCreated() => throw new NotSupportedException();

        public Task<bool> EnsureCreatedAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public bool CanConnect() => throw new NotSupportedException();

        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            canConnectAsync(cancellationToken);
    }
}
