using System.Text.Json;
using System.Text.Json.Serialization;
using ChatApp.Application.Common.Auditing;
using ChatApp.Domain.Common;
using ChatApp.Domain.Entities;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChatApp.Infrastructure.Auditing;

public sealed partial class EfCoreAuditTrailSession : IAuditTrailSession, IDisposable
{
    private static readonly TimeSpan AuditWriteTimeout = TimeSpan.FromSeconds(5);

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

    private readonly ApplicationDbContext _db;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EfCoreAuditTrailSession> _logger;
    private readonly List<AuditChange> _committedChanges = [];
    private IReadOnlyCollection<AuditChange> _pendingChanges = [];
    private bool _disposed;

    public EfCoreAuditTrailSession(
        ApplicationDbContext db,
        IServiceScopeFactory scopeFactory,
        ILogger<EfCoreAuditTrailSession> logger)
    {
        _db = db;
        _scopeFactory = scopeFactory;
        _logger = logger;

        _db.SavingChanges += OnSavingChanges;
        _db.SavedChanges += OnSavedChanges;
        _db.SaveChangesFailed += OnSaveChangesFailed;
    }

    public async Task PersistAsync(AuditRequestContext requestContext)
    {
        ArgumentNullException.ThrowIfNull(requestContext);

        if (_committedChanges.Count == 0)
        {
            return;
        }

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var auditDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var auditLogs = _committedChanges.Select(change => new AuditLog(
                requestContext.UserId,
                Truncate(requestContext.UserType, AuditLog.UserTypeMaxLength),
                Truncate(change.Event, AuditLog.EventMaxLength),
                Truncate(requestContext.Action, AuditLog.ActionMaxLength),
                Truncate(change.AuditableType, AuditLog.AuditableTypeMaxLength),
                change.AuditableId,
                Truncate(requestContext.TraceId, AuditLog.TraceIdMaxLength),
                change.OldValues,
                change.NewValues,
                Truncate(requestContext.Url, AuditLog.UrlMaxLength),
                Truncate(requestContext.IpAddress, AuditLog.IpAddressMaxLength),
                Truncate(requestContext.UserAgent, AuditLog.UserAgentMaxLength),
                Truncate(requestContext.GitSha1, AuditLog.GitSha1MaxLength)));

            auditDb.AuditLogs.AddRange(auditLogs);

            using var timeout = new CancellationTokenSource(AuditWriteTimeout);
            await auditDb.SaveChangesAsync(timeout.Token);
            _committedChanges.Clear();
        }
        catch (Exception exception)
        {
            LogAuditWriteFailure(
                _logger,
                exception,
                _committedChanges.Count,
                requestContext.TraceId);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _db.SavingChanges -= OnSavingChanges;
        _db.SavedChanges -= OnSavedChanges;
        _db.SaveChangesFailed -= OnSaveChangesFailed;
        _disposed = true;
    }

    private void OnSavingChanges(object? _, SavingChangesEventArgs __)
    {
        _db.ChangeTracker.DetectChanges();
        _pendingChanges = CaptureChanges(_db.ChangeTracker);
    }

    private void OnSavedChanges(object? _, SavedChangesEventArgs __)
    {
        _committedChanges.AddRange(_pendingChanges);
        _pendingChanges = [];
    }

    private void OnSaveChangesFailed(object? _, SaveChangesFailedEventArgs __)
    {
        _pendingChanges = [];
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
    private static partial void LogAuditWriteFailure(
        ILogger logger,
        Exception exception,
        int auditCount,
        string traceId);

    private sealed record AuditChange(
        string Event,
        string AuditableType,
        Guid? AuditableId,
        string OldValues,
        string NewValues);
}
