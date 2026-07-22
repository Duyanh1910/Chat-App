using System.Globalization;
using System.Text.Json.Serialization;
using ChatApp.Application;
using ChatApp.Application.Conversations.Commands.CreateConversation;
using ChatApp.Application.Messages.Realtime;
using ChatApp.Infrastructure;
using ChatApp.Infrastructure.Persistence;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Diagnostic.HealthCheck;
using ChatApp.WebApi.Endpoints.Messages;
using ChatApp.WebApi.Hubs;
using ChatApp.WebApi.Middleware;
using ChatApp.WebApi.Realtime;
using FastEndpoints;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using System.Threading.RateLimiting;
using ChatApp.Application.Common.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(
        formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Services.AddSerilog((services, loggerConfiguration) =>
    {
        loggerConfiguration
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services);
    });

    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxRequestBodySize = MessageAttachmentPolicy.MaxRequestBodySizeBytes;
    });

    builder.Services.AddFastEndpoints(options =>
    {
        options.Assemblies =
        [
            typeof(Program).Assembly,
            typeof(CreateConversationCommand).Assembly
        ];
    });
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddChatAuthentication(builder.Configuration);
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";
        options.Cookie.Name = "ChatApp.Antiforgery";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
    builder.Services.Configure<FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = MessageAttachmentPolicy.MaxRequestBodySizeBytes;
        options.ValueLengthLimit = 1024 * 1024;
        options.MultipartHeadersLengthLimit = 16 * 1024;
    });
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<IChatConnectionRegistry, ChatConnectionRegistry>();
    builder.Services.AddSingleton<IChatNotifier, SignalRChatNotifier>();
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(
            "auth-login",
            context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    });
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddRazorPages();
    builder.Services.AddHealthChecks()
        .AddCheck<HealthCheckEndpoint>("database");
    builder.Services.AddOpenApi();
    builder.Services.AddOptions<MailOptions>()
        .Bind(builder.Configuration.GetSection(MailOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        await DevelopmentDataSeeder.SeedAsync(
            db,
            builder.Configuration["DemoData:Password"] ?? "ChatApp123!");
    }

    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    app.UseRateLimiter();
    app.UseHealthChecks("/health");
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseAntiforgeryFE();
    app.UseMiddleware<AuditLogMiddleware>();

    app.UseStaticFiles();

    var webDistPath = Path.GetFullPath(
        Path.Combine(app.Environment.ContentRootPath, "..", "..", "web", "dist"));
    if (Directory.Exists(webDistPath))
    {
        var webFiles = new PhysicalFileProvider(webDistPath);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = webFiles });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = webFiles });
    }

    app.UseFastEndpoints(options =>
    {
        options.Serializer.Options.Converters.Add(new JsonStringEnumConverter());
        options.Endpoints.ShortNames = true;
        options.Endpoints.Configurator = ep =>
        {
            ep.Throttle(hitLimit: 360, durationSeconds: 60);
        };
    });

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.MapHub<ChatHub>("/hubs/chat", options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    });
    app.MapRazorPages();

    if (Directory.Exists(webDistPath))
    {
        app.MapFallback(async context =>
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.SendFileAsync(Path.Combine(webDistPath, "index.html"));
        });
    }

    await app.RunAsync();
}
catch (HostAbortedException)
{
    // Expected when EF Core tooling builds the host to discover the DbContext.
}
catch (Exception exception)
{
    Log.Fatal(exception, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
