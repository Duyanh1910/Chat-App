using FastEndpoints;
using Microsoft.AspNetCore.Antiforgery;

namespace ChatApp.WebApi.Endpoints.Authentication.CsrfToken;

public sealed class GetCsrfTokenEndpoint(IAntiforgery antiforgery)
    : EndpointWithoutRequest<CsrfTokenResponse>
{
    public override void Configure()
    {
        Get("csrf-token");
        Group<AuthenticationGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get an anti-forgery token";
            summary.Description = "Returns the request token required when sending multipart messages.";
            summary.Response<CsrfTokenResponse>(StatusCodes.Status200OK, "Token returned.");
        });
    }

    public override Task<CsrfTokenResponse> ExecuteAsync(CancellationToken cancellationToken)
    {
        var tokenSet = antiforgery.GetAndStoreTokens(HttpContext);
        var requestToken = tokenSet.RequestToken
            ?? throw new InvalidOperationException("The anti-forgery request token could not be created.");

        return Task.FromResult(new CsrfTokenResponse(requestToken));
    }
}
