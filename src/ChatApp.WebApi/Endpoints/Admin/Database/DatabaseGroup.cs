using ChatApp.Domain.Entities;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.Database;

public sealed class DatabaseGroup : Group
{
    public DatabaseGroup()
    {
        Configure("api/database", endpoint =>
        {
            endpoint.Roles(Role.AdminName);
            endpoint.Description(builder => builder.WithTags("Database"));
        });
    }
}
