using ChatApp.WebApi.Diagnostic.AuditLog;

namespace ChatApp.Api.IntegrationTests.Diagnostic.AuditLog;

public sealed class GetAuditLogByIdRequestValidatorTests
{
    private readonly GetAuditLogByIdRequestValidator _validator = new();

    [Fact]
    public void Validate_NonEmptyId_IsValid()
    {
        var result = _validator.Validate(new GetAuditLogByIdRequest
        {
            AuditLogId = Guid.NewGuid()
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyId_IsInvalid()
    {
        var result = _validator.Validate(new GetAuditLogByIdRequest());

        Assert.False(result.IsValid);
    }
}
