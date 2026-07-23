using ChatApp.Application.Common.Auditing;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Infrastructure.Authentication;
using ChatApp.Infrastructure.Auditing;
using ChatApp.Infrastructure.Email;
using ChatApp.Infrastructure.Files;
using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Persistence.Database;
using ChatApp.Infrastructure.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChatApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Connection string 'Database' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));
        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IPasswordVerifier, AspNetCorePasswordVerifier>();
        services.AddScoped<IAuditTrailSession, EfCoreAuditTrailSession>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IDatabaseTableReader, DatabaseTableReader>();
        services.AddScoped<IDatabaseReader, DatabaseInfoReader>();
        services.AddOptions<MailOptions>()
            .Bind(configuration.GetSection(MailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var storageRoot = configuration["FileStorage:RootPath"] ?? "Storage/Uploads";
        services.AddSingleton<IFileStorage>(
            new LocalFileStorage(Path.GetFullPath(storageRoot)));
        services.AddSingleton<ICommandExecutor, CommandExecutor>();

        var exportTimeoutSeconds =
            configuration.GetValue<int?>("DatabaseExport:TimeoutSeconds")
            ?? 600;

        if (exportTimeoutSeconds is < 1 or > 86_400)
        {
            throw new InvalidOperationException(
                "DatabaseExport:TimeoutSeconds must be between 1 and 86400.");
        }

        services.AddSingleton<IDatabaseExporter>(provider =>
            new PostgresDatabaseExporter(
                provider.GetRequiredService<ICommandExecutor>(),
                provider.GetRequiredService<
                    Microsoft.Extensions.Logging.ILogger<PostgresDatabaseExporter>>(),
                connectionString,
                TimeSpan.FromSeconds(exportTimeoutSeconds)));

        return services;
    }
}
