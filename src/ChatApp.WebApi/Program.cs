using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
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
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(
        formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Services.AddSerilog(
        (services, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services);
        },
        writeToProviders: true);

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
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    });

    if (!builder.Environment.IsEnvironment("Testing"))
    {
        builder.Services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options =>
                options.UseNpgsqlConnection(
                    builder.Configuration.GetConnectionString("Database"))));

        builder.Services.AddHangfireServer();
    }
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddRazorPages();
    builder.Services.AddHealthChecks()
        .AddCheck<HealthCheckEndpoint>("database");
    builder.Services.AddOpenApi();

    var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

    if (!string.IsNullOrWhiteSpace(otlpEndpoint))
    {
        if (!Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var endpoint) ||
            (!endpoint.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !endpoint.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "OTEL_EXPORTER_OTLP_ENDPOINT must be an absolute HTTP or HTTPS URI.");
        }

        var serviceName = builder.Configuration["OTEL_SERVICE_NAME"];
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            serviceName = builder.Environment.ApplicationName;
        }

        var configuredProtocol = builder.Configuration["OTEL_EXPORTER_OTLP_PROTOCOL"]
            ?.Trim()
            .ToLowerInvariant();
        var otlpProtocol = configuredProtocol switch
        {
            null or "" or "grpc" => OtlpExportProtocol.Grpc,
            "http/protobuf" => OtlpExportProtocol.HttpProtobuf,
            _ => throw new InvalidOperationException(
                "OTEL_EXPORTER_OTLP_PROTOCOL must be 'grpc' or 'http/protobuf'.")
        };

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeScopes = true;
            logging.IncludeFormattedMessage = true;
            logging.SetResourceBuilder(
                ResourceBuilder.CreateDefault().AddService(serviceName));
            logging.AddOtlpExporter(options =>
            {
                options.Endpoint = endpoint;
                options.Protocol = otlpProtocol;
            });
        });

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                {
                    options.Filter = context =>
                        !context.Request.Path.StartsWithSegments("/health");
                })
                .AddHttpClientInstrumentation(options => options.RecordException = true)
                .AddNpgsql()
                .AddOtlpExporter(options =>
                {
                    options.Endpoint = endpoint;
                    options.Protocol = otlpProtocol;
                }))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddNpgsqlInstrumentation()
                .AddOtlpExporter(options =>
                {
                    options.Endpoint = endpoint;
                    options.Protocol = otlpProtocol;
                }));
    }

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
        if (!app.Environment.IsEnvironment("Testing"))
        {
            options.Endpoints.Configurator = ep =>
            {
                ep.Throttle(hitLimit: 360, durationSeconds: 60);
            };
        }
    });

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    if (!app.Environment.IsEnvironment("Testing"))
    {
        var backgroundJobClient = app.Services.GetRequiredService<IBackgroundJobClient>();
        backgroundJobClient.Schedule(
            () => Console.WriteLine("Hello"),
            TimeSpan.FromSeconds(10));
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
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
