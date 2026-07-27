using ChatApp.Application.AuditLogs.Queries;
using ChatApp.Application.Authentication.Services;
using ChatApp.Application.Authorization;
using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.Application.Database.Commands.ImportDatabase;
using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.Application.Database.Queries.GetDatabaseTables;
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
        services.AddScoped<GetAuditLogQueryHandler>();
        services.AddScoped<GetAuditLogByIdQueryHandler>();
        services.AddScoped<GetDatabaseInfoQueryHandler>();
        services.AddScoped<GetDatabaseTablesQueryHandler>();
        services.AddScoped<ExportDatabaseCommandHandler>();
        services.AddScoped<ImportDatabaseCommandHandler>();

        return services;
    }
}
