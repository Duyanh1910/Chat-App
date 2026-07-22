using ChatApp.WebApi.Diagnostic.AuditLog.Show;

namespace ChatApp.Api.IntegrationTests.Diagnostic.AuditLog;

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
