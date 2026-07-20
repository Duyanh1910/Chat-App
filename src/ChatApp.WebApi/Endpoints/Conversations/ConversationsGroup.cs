using FastEndpoints;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Endpoints.Conversations;

public sealed class ConversationsGroup : Group
{
    public ConversationsGroup()
    {
        Configure("api/conversations", endpoint =>
        {
            endpoint.AuthSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
            endpoint.Description(builder => builder.WithTags("Conversations"));
        });
    }
}
