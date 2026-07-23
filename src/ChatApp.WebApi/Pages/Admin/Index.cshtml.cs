using System.Runtime.InteropServices;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ChatApp.WebApi.Pages.Admin;

[Authorize(Roles = Role.AdminName)]
public sealed class IndexModel(
    HealthCheckService healthCheckService,
    IWebHostEnvironment environment) : PageModel
{
    public HealthReport? HealthReport { get; private set; }

    public DateTimeOffset CheckedAt { get; private set; }

    public string EnvironmentName { get; private set; } = string.Empty;

    public string FrameworkDescription { get; } =
        RuntimeInformation.FrameworkDescription;

    public async Task<IActionResult> OnGetAsync(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out _))
        {
            return Unauthorized();
        }

        HealthReport = await healthCheckService.CheckHealthAsync(
            cancellationToken);
        CheckedAt = DateTimeOffset.UtcNow;
        EnvironmentName = environment.EnvironmentName;

        return Page();
    }
}
