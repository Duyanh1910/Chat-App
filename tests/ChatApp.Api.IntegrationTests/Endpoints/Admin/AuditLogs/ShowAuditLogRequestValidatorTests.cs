using ChatApp.WebApi.Endpoints.Admin.AuditLogs.Show;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.AuditLogs;

public sealed class ShowAuditLogRequestValidatorTests
{
    private readonly ShowAuditLogRequestValidator _validator = new();

    [Fact]
    public void Validate_NonEmptyId_IsValid()
    {
        var result = _validator.Validate(new ShowAuditLogRequest
        {
            AuditLogId = Guid.NewGuid()
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyId_IsInvalid()
    {
        var result = _validator.Validate(new ShowAuditLogRequest());

        Assert.False(result.IsValid);
    }
}
