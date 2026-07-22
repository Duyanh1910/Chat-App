using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChatApp.Domain.Common;
using ChatApp.Domain.Entities;
using ChatApp.Infrastructure.Persistence;
using ChatApp.WebApi.Authentication;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ChatApp.WebApi.Middleware;

public sealed partial class AuditLogMiddleware
{
    private const string UnknownGitSha1 = "Unknown";
    private static readonly TimeSpan AuditWriteTimeout = TimeSpan.FromSeconds(5);

    private static readonly string[] IgnoredPaths =
    [
        "/health"
    ];

    private static readonly HashSet<string> AuditedMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    private static readonly string[] SensitivePropertyFragments =
    [
        "Password",
        "Secret",
        "Token"
    ];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly RequestDelegate _next;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AuditLogMiddleware> _logger;
    private readonly string _gitSha1;

    public AuditLogMiddleware(
        RequestDelegate next,
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<AuditLogMiddleware> logger)
    {
        _next = next;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _gitSha1 = ResolveGitSha1(configuration);
    }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
    {
        if (!ShouldAudit(context.Request))
        {
            await _next(context);
            return;
        }

        var committedChanges = new List<AuditChange>();
        IReadOnlyCollection<AuditChange> pendingChanges = [];

        void OnSavingChanges(object? _, SavingChangesEventArgs __)
        {
            db.ChangeTracker.DetectChanges();
            pendingChanges = CaptureChanges(db.ChangeTracker);
        }

        void OnSavedChanges(object? _, SavedChangesEventArgs __)
        {
            committedChanges.AddRange(pendingChanges);
            pendingChanges = [];
        }

        void OnSaveChangesFailed(object? _, SaveChangesFailedEventArgs __)
        {
            pendingChanges = [];
        }

        db.SavingChanges += OnSavingChanges;
        db.SavedChanges += OnSavedChanges;
        db.SaveChangesFailed += OnSaveChangesFailed;

        try
        {
            await _next(context);
        }
        finally
        {
            db.SavingChanges -= OnSavingChanges;
            db.SavedChanges -= OnSavedChanges;
            db.SaveChangesFailed -= OnSaveChangesFailed;

            if (committedChanges.Count > 0)
            {
                await PersistAuditLogsAsync(context, committedChanges);
            }
        }
    }

    private static bool ShouldAudit(HttpRequest request)
    {
        return AuditedMethods.Contains(request.Method)
               && !IgnoredPaths.Any(path => request.Path.StartsWithSegments(path));
    }

    private static List<AuditChange> CaptureChanges(ChangeTracker changeTracker)
    {
        var changes = new List<AuditChange>();

        foreach (var entry in changeTracker.Entries())
        {
            if (entry.Entity is AuditLog
                || entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var (oldValues, newValues) = GetValues(entry);
            changes.Add(new AuditChange(
                GetEventName(entry.State),
                entry.Metadata.ClrType.Name,
                GetAuditableId(entry),
                JsonSerializer.Serialize(oldValues, JsonOptions),
                JsonSerializer.Serialize(newValues, JsonOptions)));
        }

        return changes;
    }

    private async Task PersistAuditLogsAsync(
        HttpContext context,
        IReadOnlyCollection<AuditChange> changes)
    {
        var traceId = Truncate(
            Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            AuditLog.TraceIdMaxLength);
        var userId = context.User.TryGetUserId(out var parsedUserId)
            ? parsedUserId
            : (Guid?)null;
        var userType = Truncate(
            context.User.Identity?.IsAuthenticated == true ? typeof(User).FullName : "Anonymous",
            AuditLog.UserTypeMaxLength);
        var action = GetActionName(context);
        var url = Truncate(GetRequestUrl(context), AuditLog.UrlMaxLength);
        var ipAddress = GetIpAddress(context);
        var userAgent = Truncate(
            context.Request.Headers.UserAgent.ToString(),
            AuditLog.UserAgentMaxLength);

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var auditDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var auditLogs = changes.Select(change => new AuditLog(
                userId,
                userType,
                Truncate(change.Event, AuditLog.EventMaxLength),
                action,
                Truncate(change.AuditableType, AuditLog.AuditableTypeMaxLength),
                change.AuditableId,
                traceId,
                change.OldValues,
                change.NewValues,
                url,
                ipAddress,
                userAgent,
                _gitSha1));

            auditDb.AuditLogs.AddRange(auditLogs);

            using var timeout = new CancellationTokenSource(AuditWriteTimeout);
            await auditDb.SaveChangesAsync(timeout.Token);
        }
        catch (Exception exception)
        {
            LogAuditWriteFailure(exception, changes.Count, traceId);
        }
    }

    private static (Dictionary<string, object?> OldValues, Dictionary<string, object?> NewValues)
        GetValues(EntityEntry entry)
    {
        var oldValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var newValues = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var property in entry.Properties)
        {
            if (entry.State == EntityState.Modified && !property.IsModified)
            {
                continue;
            }

            var propertyName = property.Metadata.Name;
            var isSensitive = SensitivePropertyFragments.Any(fragment =>
                propertyName.Contains(fragment, StringComparison.OrdinalIgnoreCase));

            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                oldValues[propertyName] = isSensitive ? "[REDACTED]" : property.OriginalValue;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                newValues[propertyName] = isSensitive ? "[REDACTED]" : property.CurrentValue;
            }
        }

        return (oldValues, newValues);
    }

    private static Guid? GetAuditableId(EntityEntry entry)
    {
        if (entry.Entity is BaseEntity entity)
        {
            return entity.Id;
        }

        var primaryKey = entry.Metadata.FindPrimaryKey();
        if (primaryKey?.Properties.Count != 1)
        {
            return null;
        }

        var property = entry.Property(primaryKey.Properties[0].Name);
        var value = entry.State == EntityState.Deleted
            ? property.OriginalValue
            : property.CurrentValue;

        return value is Guid id ? id : null;
    }

    private static string GetEventName(EntityState state)
    {
        return state switch
        {
            EntityState.Added => "Added",
            EntityState.Modified => "Modified",
            EntityState.Deleted => "Deleted",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unsupported audit state.")
        };
    }

    private static string GetActionName(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var displayName = endpoint?.Metadata.GetMetadata<EndpointNameMetadata>()?.EndpointName;
        return Truncate(displayName, AuditLog.ActionMaxLength);
    }
    private static string GetRequestUrl(HttpContext context)
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        var path = string.IsNullOrWhiteSpace(route)
            ? $"{context.Request.PathBase}{context.Request.Path}"
            : $"{context.Request.PathBase}/{route.TrimStart('/')}";

        return $"{context.Request.Scheme}://{context.Request.Host}{path}";
    }

    private static string ResolveGitSha1(IConfiguration configuration)
    {
        var configuredSha = configuration["Build:GitSha1"];
        if (IsGitSha1(configuredSha))
        {
            return configuredSha!;
        }

        var informationalVersion = Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        var separatorIndex = informationalVersion?.LastIndexOf('+') ?? -1;
        var versionSha = separatorIndex >= 0
            ? informationalVersion![(separatorIndex + 1)..]
            : null;

        return IsGitSha1(versionSha) ? versionSha! : UnknownGitSha1;
    }

    private static bool IsGitSha1(string? value)
    {
        return value is { Length: >= 7 and <= AuditLog.GitSha1MaxLength }
               && value.All(Uri.IsHexDigit);
    }

    private static string GetIpAddress(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;

        if (ip is null)
        {
            return string.Empty;
        }

        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip))
        {
            ip = IPAddress.Loopback;
        }

        return Truncate(ip.ToString(), AuditLog.IpAddressMaxLength);
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    [LoggerMessage(
        EventId = 1200,
        Level = LogLevel.Error,
        Message = "Failed to persist {AuditCount} audit log entries for trace {TraceId}.")]
    private partial void LogAuditWriteFailure(Exception exception, int auditCount, string traceId);

    private sealed record AuditChange(
        string Event,
        string AuditableType,
        Guid? AuditableId,
        string OldValues,
        string NewValues);
}
