using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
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
using AuditLogEntity = ChatApp.Domain.Entities.AuditLog;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.AuditLogs;

[Collection(WebApplicationFactoryTestGroup.Name)]
public sealed class AuditLogRazorPageTests
{
    [Fact]
    public async Task AuditPages_RequireAuthenticatedSystemAdmin()
    {
        using var factory = new AuditWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await factory.SeedAsync();

        using var anonymousResponse = await anonymousClient.GetAsync("/admin/audit-logs");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var memberClient = factory.CreateClient();
        memberClient.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserIdHeader, factory.MemberId.ToString());

        using var memberResponse = await memberClient.GetAsync("/admin/audit-logs");

        Assert.Equal(HttpStatusCode.Forbidden, memberResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanFilterAuditLogs_AndOpenDetailPage()
    {
        using var factory = new AuditWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.SeedAsync();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserIdHeader, factory.AdminId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, Role.AdminName);

        using var listResponse = await client.GetAsync(
            "/admin/audit-logs?username=razoractor&eventType=Modified&auditableType=User&page=1&per_page=20");
        var listHtml = await listResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains("RazorActor", listHtml, StringComparison.Ordinal);
        Assert.Contains(factory.MatchingAuditLogId.ToString(), listHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(factory.OtherAuditLogId.ToString(), listHtml, StringComparison.Ordinal);
        Assert.Contains("trong tổng số\n                    <strong>1</strong>", listHtml, StringComparison.Ordinal);

        using var detailResponse = await client.GetAsync(
            $"/admin/audit-logs/{factory.MatchingAuditLogId}");
        var detailHtml = await detailResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Contains("Chi tiết thay đổi", detailHtml, StringComparison.Ordinal);
        Assert.Contains("RazorActor", detailHtml, StringComparison.Ordinal);
        Assert.Contains("DisplayName", detailHtml, StringComparison.Ordinal);

        using var missingResponse = await client.GetAsync($"/admin/audit-logs/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    private sealed class AuditWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"audit-razor-{Guid.NewGuid()}";

        public Guid AdminId { get; private set; }

        public Guid MemberId { get; private set; }

        public Guid MatchingAuditLogId { get; private set; }

        public Guid OtherAuditLogId { get; private set; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting(
                "ConnectionStrings:Database",
                "Host=localhost;Database=chatapp_tests;Username=postgres;Password=postgres");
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
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<IApplicationDbContext>();
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
                services.AddScoped<IApplicationDbContext>(provider =>
                    provider.GetRequiredService<ApplicationDbContext>());

                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                        TestAuthenticationHandler.SchemeName,
                        _ => { });
            });
        }

        public async Task SeedAsync()
        {
            await using var scope = Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (MatchingAuditLogId != Guid.Empty)
            {
                return;
            }

            var admin = new User("razor-admin", "razor-admin@example.com", "hash");
            var member = new User("razor-member", "razor-member@example.com", "hash");
            var actor = new User("RazorActor", "razor-actor@example.com", "hash");
            var otherActor = new User("OtherActor", "other-actor@example.com", "hash");
            var adminRole = new Role(Role.AdminName);
            var matchingAuditLog = new AuditLogEntity(
                actor.Id,
                typeof(User).FullName!,
                EventType.Modified.ToString(),
                "UpdateUserEndpoint",
                nameof(User),
                actor.Id,
                "11111111111111111111111111111111",
                "{\"DisplayName\":\"Before\"}",
                "{\"DisplayName\":\"After\"}",
                "https://localhost/api/users/{userId}",
                "127.0.0.1",
                "integration-test",
                "abcdef1");
            var otherAuditLog = new AuditLogEntity(
                otherActor.Id,
                typeof(User).FullName!,
                EventType.Added.ToString(),
                "CreateUserEndpoint",
                nameof(User),
                otherActor.Id,
                "22222222222222222222222222222222",
                "{}",
                "{}",
                "https://localhost/api/users",
                "127.0.0.1",
                "integration-test",
                "abcdef1");

            db.Users.AddRange(admin, member, actor, otherActor);
            db.Roles.Add(adminRole);
            db.UserRoles.Add(new UserRole(admin.Id, adminRole.Id));
            db.AuditLogs.AddRange(matchingAuditLog, otherAuditLog);
            await db.SaveChangesAsync();

            AdminId = admin.Id;
            MemberId = member.Id;
            MatchingAuditLogId = matchingAuditLog.Id;
            OtherAuditLogId = otherAuditLog.Id;
        }
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "AuditPageTest";
        public const string UserIdHeader = "X-Test-User-Id";
        public const string RoleHeader = "X-Test-Role";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(UserIdHeader, out var userIdHeader) ||
                !Guid.TryParse(userIdHeader, out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, "Razor test user")
            };
            if (Request.Headers.TryGetValue(RoleHeader, out var roleHeader) &&
                !string.IsNullOrWhiteSpace(roleHeader))
            {
                claims.Add(new Claim(ClaimTypes.Role, roleHeader.ToString()));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
