using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

public sealed class AuditLogsGroup : Group
{
    public AuditLogsGroup()
    {
        Configure("api/audit-logs", endpoint =>
        {
            endpoint.AuthSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
            endpoint.Roles(Role.AdminName);
            endpoint.Description(builder => builder.WithTags("Audit logs"));
        });
    }
}
