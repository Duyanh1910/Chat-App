using ChatApp.Application.AuditLog.Queries;
using ChatApp.Application.Authentication.Services;
using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Services;
using ChatApp.Application.Messages.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ChatApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthSessionValidator, AuthSessionValidator>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        services.AddScoped<IConversationAccessService, ConversationAccessService>();
        services.AddScoped<IEmailSender, EmailSenderService>();
        services.AddScoped<GetAuditLogQueryHandler>();
        services.AddScoped<GetAuditLogByIdQueryHandler>();

        return services;
    }
}
