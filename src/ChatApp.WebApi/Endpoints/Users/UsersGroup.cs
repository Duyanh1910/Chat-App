using FastEndpoints;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Endpoints.Users;

public sealed class UsersGroup : Group
{
    public UsersGroup()
    {
        Configure("api/users", endpoint =>
        {
            endpoint.AuthSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
            endpoint.Description(builder => builder.WithTags("Users"));
        });
    }
}
