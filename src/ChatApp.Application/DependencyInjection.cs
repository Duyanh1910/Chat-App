using ChatApp.Application.Authentication.Services;
using ChatApp.Application.Messages.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ChatApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthSessionValidator, AuthSessionValidator>();
        services.AddScoped<IConversationAccessService, ConversationAccessService>();

        return services;
    }
}
