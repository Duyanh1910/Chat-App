using System.Security.Claims;
using ChatApp.Application.Authentication.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddChatAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(ChatAuthenticationOptions.SectionName);
        var settings = section.Get<ChatAuthenticationOptions>() ?? new ChatAuthenticationOptions();

        services.AddOptions<ChatAuthenticationOptions>()
            .Bind(section)
            .Validate(
                options => options.SessionLifetimeHours is > 0 and <= 24,
                "SessionLifetimeHours must be between 1 and 24.")
            .Validate(
                options => options.PersistentSessionLifetimeDays is > 0 and <= 90,
                "PersistentSessionLifetimeDays must be between 1 and 90.")
            .ValidateOnStart();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "ChatApp.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromHours(settings.SessionLifetimeHours);
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = ValidateSessionAsync;
            });

        services.AddAuthorization();

        return services;
    }

    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (principal is null ||
            !principal.TryGetSessionId(out var sessionId) ||
            !principal.TryGetUserId(out var userId))
        {
            await RejectPrincipalAsync(context);
            return;
        }

        var validator = context.HttpContext.RequestServices
            .GetRequiredService<IAuthSessionValidator>();
        var isActive = await validator.IsActiveAsync(
            sessionId,
            userId,
            context.HttpContext.RequestAborted);

        if (!isActive)
        {
            await RejectPrincipalAsync(context);
        }
    }

    private static async Task RejectPrincipalAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
