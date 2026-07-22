using ChatApp.Domain.Enums;
using ChatApp.WebApi.Diagnostic.AuditLog;

namespace ChatApp.Api.IntegrationTests.Diagnostic.AuditLog;

public sealed class ListAuditLogRequestValidatorTests
{
    private readonly ListAuditLogRequestValidator _validator = new();

    [Fact]
    public void Validate_DefaultRequest_IsValid()
    {
        var result = _validator.Validate(new ListAuditLogRequest());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AllFilters_IsValid()
    {
        var request = new ListAuditLogRequest
        {
            UserId = Guid.NewGuid(),
            Username = "an",
            EventType = EventType.Modified,
            AuditableType = "Message",
            AuditableId = Guid.NewGuid(),
            Action = "EditMessageEndpoint",
            TraceId = "86f66a95c10f4c8a96a2cbf15bfc4860",
            From = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero),
            To = new DateTimeOffset(2026, 7, 31, 23, 59, 59, TimeSpan.Zero),
            Limit = 100,
            Offset = 0
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_LimitOutsideAllowedRange_IsInvalid(int limit)
    {
        var result = _validator.Validate(new ListAuditLogRequest { Limit = limit });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_NegativeOffset_IsInvalid()
    {
        var result = _validator.Validate(new ListAuditLogRequest { Offset = -1 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_AuditableIdWithoutType_IsInvalid()
    {
        var result = _validator.Validate(new ListAuditLogRequest
        {
            AuditableId = Guid.NewGuid()
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_ReversedDateRange_IsInvalid()
    {
        var result = _validator.Validate(new ListAuditLogRequest
        {
            From = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero),
            To = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero)
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_UnknownEventType_IsInvalid()
    {
        var result = _validator.Validate(new ListAuditLogRequest
        {
            EventType = (EventType)999
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyUserId_IsInvalid()
    {
        var result = _validator.Validate(new ListAuditLogRequest { UserId = Guid.Empty });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankUsername_IsInvalid(string username)
    {
        var result = _validator.Validate(new ListAuditLogRequest { Username = username });

        Assert.False(result.IsValid);
    }
}
