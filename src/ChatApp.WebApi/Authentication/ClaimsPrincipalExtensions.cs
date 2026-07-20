using System.Security.Claims;

namespace ChatApp.WebApi.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal? principal, out Guid userId)
    {
        return Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }

    public static bool TryGetSessionId(this ClaimsPrincipal? principal, out Guid sessionId)
    {
        return Guid.TryParse(principal?.FindFirstValue(ChatClaimTypes.SessionId), out sessionId);
    }
}
