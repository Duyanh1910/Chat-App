using FastEndpoints;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Endpoints.Authentication;

public sealed class AuthenticationGroup : Group
{
    public AuthenticationGroup()
    {
        Configure("api/auth", endpoint =>
        {
            endpoint.AuthSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
            endpoint.Description(builder => builder.WithTags("Authentication"));
        });
    }
}
