using ChatApp.Domain.Enums;
using ChatApp.WebApi.Endpoints.Admin.AuditLogs.Index;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.AuditLogs;

public sealed class IndexAuditLogsRequestValidatorTests
{
    private readonly IndexAuditLogsRequestValidator _validator = new();

    [Fact]
    public void Validate_DefaultRequest_IsValid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AllFilters_IsValid()
    {
        var request = new IndexAuditLogsRequest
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
            Page = 1,
            PerPage = 100
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_PerPageOutsideAllowedRange_IsInvalid(int perPage)
    {
        var result = _validator.Validate(new IndexAuditLogsRequest { PerPage = perPage });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_PageBelowOne_IsInvalid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest { Page = 0 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_AuditableIdWithoutType_IsInvalid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest
        {
            AuditableId = Guid.NewGuid()
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_ReversedDateRange_IsInvalid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest
        {
            From = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero),
            To = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero)
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_UnknownEventType_IsInvalid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest
        {
            EventType = (EventType)999
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyUserId_IsInvalid()
    {
        var result = _validator.Validate(new IndexAuditLogsRequest { UserId = Guid.Empty });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankUsername_IsInvalid(string username)
    {
        var result = _validator.Validate(new IndexAuditLogsRequest { Username = username });

        Assert.False(result.IsValid);
    }
}
