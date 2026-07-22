using System.Diagnostics;
using System.Net;
using System.Reflection;
using ChatApp.Application.Common.Auditing;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Authentication;
using Microsoft.AspNetCore.Routing;

namespace ChatApp.WebApi.Middleware;

public sealed class AuditLogMiddleware
{
    private const string UnknownGitSha1 = "Unknown";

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

    private readonly RequestDelegate _next;
    private readonly string _gitSha1;

    public AuditLogMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _gitSha1 = ResolveGitSha1(configuration);
    }

    public async Task InvokeAsync(HttpContext context, IAuditTrailSession auditTrailSession)
    {
        if (!ShouldAudit(context.Request))
        {
            await _next(context);
            return;
        }

        try
        {
            await _next(context);
        }
        finally
        {
            await auditTrailSession.PersistAsync(CreateAuditRequestContext(context));
        }
    }

    private AuditRequestContext CreateAuditRequestContext(HttpContext context)
    {
        var userId = context.User.TryGetUserId(out var parsedUserId)
            ? parsedUserId
            : (Guid?)null;
        var userType = context.User.Identity?.IsAuthenticated == true
            ? typeof(User).FullName ?? nameof(User)
            : "Anonymous";

        return new AuditRequestContext(
            userId,
            userType,
            GetActionName(context),
            Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            GetRequestUrl(context),
            GetIpAddress(context),
            context.Request.Headers.UserAgent.ToString(),
            _gitSha1);
    }

    private static bool ShouldAudit(HttpRequest request)
    {
        return AuditedMethods.Contains(request.Method)
               && !IgnoredPaths.Any(path => request.Path.StartsWithSegments(path));
    }

    private static string GetActionName(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        return endpoint?.Metadata.GetMetadata<EndpointNameMetadata>()?.EndpointName
               ?? string.Empty;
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

        return ip.ToString();
    }
}
