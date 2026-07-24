using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.Application.Database.Queries.GetDatabaseTables;
using ChatApp.Domain.Entities;
using ChatApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.Database;

[Collection(WebApplicationFactoryTestGroup.Name)]
public sealed class DatabaseManagementTests
{
    private static readonly byte[] ExpectedExportContent = [4, 5, 6];

    private static readonly string[] ExpectedExportTables =
        ["users", "messages"];

    private static readonly string[] ExpectedExcludedDataTables =
        ["messages"];

    [Fact]
    public async Task Admin_CanOpenDatabasePage()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);

        using var response = await client.GetAsync("/admin/database");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("chatapp_integration", html, StringComparison.Ordinal);
        Assert.Contains("users", html, StringComparison.Ordinal);
        Assert.Contains("messages", html, StringComparison.Ordinal);
        Assert.Contains("Không xuất dữ liệu", html, StringComparison.Ordinal);
        Assert.Contains("name=\"SelectedTables\"", html, StringComparison.Ordinal);
        Assert.Contains(
            "name=\"ExcludeDataTables\"",
            html,
            StringComparison.Ordinal);
        Assert.Contains("href=\"/admin\"", html, StringComparison.Ordinal);
        Assert.Contains(
            "PostgreSQL custom archive",
            html,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Admin_CanOpenManualImportTab()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);

        using var response = await client.GetAsync(
            "/admin/database?tab=import");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Manual Import", html, StringComparison.Ordinal);
        Assert.Contains("name=\"ImportFile\"", html, StringComparison.Ordinal);
        Assert.Contains(
            "name=\"WipeBeforeImport\"",
            html,
            StringComparison.Ordinal);
        Assert.Contains(
            "name=\"IgnoreImportErrors\"",
            html,
            StringComparison.Ordinal);
        Assert.Contains(
            "name=\"RunMigrationAfterImport\"",
            html,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Admin_CanOpenDashboard_WithHealthAndDatabaseLink()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);

        using var response = await client.GetAsync("/admin");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Health checks", html, StringComparison.Ordinal);
        Assert.Contains("database", html, StringComparison.Ordinal);
        Assert.Contains(
            "href=\"/admin/database\"",
            html,
            StringComparison.Ordinal);
        Assert.Contains(
            "PostgreSQL Database Manager",
            html,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Dashboard_RequiresSystemAdmin()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        await factory.SeedAsync();

        using var anonymousResponse = await anonymousClient.GetAsync("/admin");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            anonymousResponse.StatusCode);

        using var memberClient = factory.CreateClient();
        memberClient.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            factory.MemberId.ToString());

        using var memberResponse = await memberClient.GetAsync("/admin");

        Assert.Equal(HttpStatusCode.Forbidden, memberResponse.StatusCode);
    }

    [Fact]
    public async Task DatabasePage_RequiresSystemAdmin()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        await factory.SeedAsync();

        using var anonymousResponse = await anonymousClient.GetAsync(
            "/admin/database");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            anonymousResponse.StatusCode);

        using var memberClient = factory.CreateClient();
        memberClient.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            factory.MemberId.ToString());

        using var memberResponse = await memberClient.GetAsync(
            "/admin/database");

        Assert.Equal(HttpStatusCode.Forbidden, memberResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanExportSelectedTables_WithExcludedData()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);
        var csrfToken = await GetCsrfTokenAsync(client);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/database/export");
        request.Headers.Add("X-CSRF-TOKEN", csrfToken);
        request.Content = JsonContent.Create(new
        {
            exportEntireDatabase = false,
            outputFileName = "../Integration Backup.sql",
            tables = ExpectedExportTables,
            excludeDataTables = ExpectedExcludedDataTables
        });

        using var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsByteArrayAsync();

        Assert.True(
            response.IsSuccessStatusCode,
            $"Export returned {(int)response.StatusCode}: " +
            $"{System.Text.Encoding.UTF8.GetString(content)}");
        Assert.Equal(ExpectedExportContent, content);
        Assert.Equal(
            "application/octet-stream",
            response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(
            "Integration-Backup.dump",
            response.Content.Headers.ContentDisposition?.ToString(),
            StringComparison.Ordinal);
        Assert.Equal(
            ExpectedExportTables,
            factory.Exporter.Definition?.Tables);
        Assert.Equal(
            ExpectedExcludedDataTables,
            factory.Exporter.Definition?.ExcludeDataTables);
    }

    [Fact]
    public async Task Admin_CanImportDump_AndSeeSuccessDialog()
    {
        using var factory = new DatabaseWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);
        var csrfToken = await GetCsrfTokenAsync(
            client,
            "/admin/database?tab=import");
        using var content = CreateImportContent(
            csrfToken,
            wipeBeforeImport: true,
            ignoreImportErrors: true);

        using var response = await client.PostAsync(
            "/admin/database?handler=Import",
            content);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Import thành công", html, StringComparison.Ordinal);
        Assert.Contains(
            "data-import-result-dialog",
            html,
            StringComparison.Ordinal);
        Assert.Equal("backup.dump", factory.Importer.Definition?.FileName);
        Assert.True(factory.Importer.Definition?.WipeBeforeImport);
        Assert.True(factory.Importer.Definition?.IgnoreErrors);
    }

    [Fact]
    public async Task FailedImport_ShowsDiagnosticDialog()
    {
        using var factory = new DatabaseWebApplicationFactory();
        factory.Importer.Failure = new DatabaseImportException(
            "The database import process failed.",
            diagnosticDetails:
                "pg_restore exited with code 1.\nrelation <messages> failed");
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        AuthenticateAsAdmin(client, factory.AdminId);
        var csrfToken = await GetCsrfTokenAsync(
            client,
            "/admin/database?tab=import");
        using var content = CreateImportContent(csrfToken);

        using var response = await client.PostAsync(
            "/admin/database?handler=Import",
            content);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            response.StatusCode);
        Assert.Contains("Import thất bại", html, StringComparison.Ordinal);
        Assert.Contains(
            "The database import process failed.",
            html,
            StringComparison.Ordinal);
        Assert.Contains(
            "relation &lt;messages&gt; failed",
            html,
            StringComparison.Ordinal);
    }

    private static void AuthenticateAsAdmin(HttpClient client, Guid userId)
    {
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            userId.ToString());
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.RoleHeader,
            Role.AdminName);
    }

    private static async Task<string> GetCsrfTokenAsync(
        HttpClient client,
        string path = "/admin/database")
    {
        using var pageResponse = await client.GetAsync(path);
        var html = await pageResponse.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.CultureInvariant);

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.True(match.Success, "The Razor anti-forgery token was not found.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static MultipartFormDataContent CreateImportContent(
        string csrfToken,
        bool wipeBeforeImport = false,
        bool ignoreImportErrors = false)
    {
        var content = new MultipartFormDataContent();
        content.Add(
            new StringContent(csrfToken),
            "__RequestVerificationToken");
        content.Add(
            new ByteArrayContent([1, 2, 3]),
            "ImportFile",
            "backup.dump");
        content.Add(
            new StringContent(wipeBeforeImport.ToString()),
            "WipeBeforeImport");
        content.Add(
            new StringContent(ignoreImportErrors.ToString()),
            "IgnoreImportErrors");
        content.Add(
            new StringContent(bool.FalseString),
            "RunMigrationAfterImport");
        return content;
    }

    private sealed class DatabaseWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private const string AdminEmail = "database-admin@example.com";
        private const string MemberEmail = "database-member@example.com";

        private readonly string _databaseName =
            $"database-management-{Guid.NewGuid()}";

        public Guid AdminId { get; private set; }

        public Guid MemberId { get; private set; }

        public StubDatabaseExporter Exporter { get; } = new();

        public StubDatabaseImporter Importer { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting(
                "ConnectionStrings:Database",
                "Host=localhost;Database=chatapp_tests;" +
                "Username=postgres;Password=postgres");
            builder.UseSetting("Mail:Host", "smtp.example.test");
            builder.UseSetting("Mail:Port", "2525");
            builder.UseSetting("Mail:Username", "test-user");
            builder.UseSetting("Mail:Password", "test-password");
            builder.UseSetting("Mail:FromEmail", "chatapp@example.test");
            builder.UseSetting("Mail:FromName", "ChatApp Tests");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ApplicationDbContext>();
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<
                    IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<IApplicationDbContext>();
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
                services.AddScoped<IApplicationDbContext>(provider =>
                    provider.GetRequiredService<ApplicationDbContext>());

                services.RemoveAll<IDatabaseReader>();
                services.RemoveAll<IDatabaseTableReader>();
                services.RemoveAll<IDatabaseExporter>();
                services.RemoveAll<IDatabaseImporter>();
                services.AddSingleton<IDatabaseReader>(
                    new StubDatabaseReader());
                services.AddSingleton<IDatabaseTableReader>(
                    new StubDatabaseTableReader());
                services.AddSingleton<IDatabaseExporter>(Exporter);
                services.AddSingleton<IDatabaseImporter>(Importer);

                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme =
                            TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme =
                            TestAuthenticationHandler.SchemeName;
                        options.DefaultForbidScheme =
                            TestAuthenticationHandler.SchemeName;
                    })
                    .AddScheme<
                        AuthenticationSchemeOptions,
                        TestAuthenticationHandler>(
                        TestAuthenticationHandler.SchemeName,
                        _ => { });
            });
        }

        public async Task SeedAsync()
        {
            await using var scope = Services.CreateAsyncScope();
            var db =
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (await db.Users.AnyAsync(user => user.Email == AdminEmail))
            {
                return;
            }

            var admin = new User("database-admin", AdminEmail, "hash");
            var member = new User("database-member", MemberEmail, "hash");
            var adminRole = new Role(Role.AdminName);

            db.Users.AddRange(admin, member);
            db.Roles.Add(adminRole);
            db.UserRoles.Add(new UserRole(admin.Id, adminRole.Id));
            await db.SaveChangesAsync();
            AdminId = admin.Id;
            MemberId = member.Id;
        }
    }

    private sealed class StubDatabaseReader : IDatabaseReader
    {
        public Task<GetDatabaseInfoResult> GetAsync(
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(
                new GetDatabaseInfoResult(
                    "chatapp_integration",
                    "42 MB",
                    2,
                    "PostgreSQL 18"));
        }
    }

    private sealed class StubDatabaseTableReader : IDatabaseTableReader
    {
        public Task<List<DatabaseTableItemResult>> GetTablesAsync(
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<List<DatabaseTableItemResult>>(
            [
                new("users", "16 kB", 8, 2),
                new("messages", "32 kB", 10, 3)
            ]);
        }
    }

    private sealed class StubDatabaseExporter : IDatabaseExporter
    {
        public DatabaseExportDefinition? Definition { get; private set; }

        public Task<DatabaseExportFile> ExportAsync(
            DatabaseExportDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Definition = definition;
            return Task.FromResult(
                new DatabaseExportFile(
                    new MemoryStream([4, 5, 6]),
                    3));
        }
    }

    private sealed class StubDatabaseImporter : IDatabaseImporter
    {
        public DatabaseImportDefinition? Definition { get; private set; }

        public DatabaseImportException? Failure { get; set; }

        public Task<DatabaseImportOutcome> ImportAsync(
            DatabaseImportDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Definition = definition;
            if (Failure is not null)
            {
                throw Failure;
            }

            return Task.FromResult(
                new DatabaseImportOutcome(
                    "chatapp_integration",
                    3,
                    TimeSpan.FromMilliseconds(25)));
        }
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(
            options,
            logger,
            encoder)
    {
        public const string SchemeName = "DatabaseManagementTest";
        public const string UserIdHeader = "X-Test-User-Id";
        public const string RoleHeader = "X-Test-Role";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(
                    UserIdHeader,
                    out var userIdHeader) ||
                !Guid.TryParse(userIdHeader, out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, "Database management test user")
            };
            if (Request.Headers.TryGetValue(
                    RoleHeader,
                    out var roleHeader) &&
                !string.IsNullOrWhiteSpace(roleHeader))
            {
                claims.Add(
                    new Claim(ClaimTypes.Role, roleHeader.ToString()));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(
                AuthenticateResult.Success(ticket));
        }
    }
}
