using System.Text.Json;
using ChatApp.Application.Common.Pagination;
using ChatApp.WebApi.Common.Pagination;
using ChatApp.WebApi.Endpoints.Conversations.Index;

namespace ChatApp.Api.IntegrationTests.Common.Pagination;

public sealed class PaginationContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(1, 20, 21, true)]
    [InlineData(2, 20, 40, false)]
    [InlineData(10, 20, 1, false)]
    [InlineData(1, 20, 0, false)]
    public void PaginatedResult_ComputesHasNext(
        int page,
        int perPage,
        int total,
        bool expected)
    {
        var result = new PaginatedResult<string>([], page, perPage, total);

        Assert.Equal(expected, result.HasNext);
    }

    [Fact]
    public void PaginatedResponse_UsesThePublicJsonFieldNames()
    {
        var response = new PaginatedResponse<string>([], 1, 20, 0, false);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(
            response,
            JsonOptions));
        var properties = document.RootElement
            .EnumerateObject()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(5, properties.Count);
        Assert.Contains("items", properties);
        Assert.Contains("page", properties);
        Assert.Contains("per_page", properties);
        Assert.Contains("total", properties);
        Assert.Contains("has_next", properties);
    }

    [Fact]
    public void IndexRequest_DefaultsAreValid()
    {
        var request = new IndexConversationsRequest();
        var result = new IndexConversationsRequestValidator().Validate(request);

        Assert.True(result.IsValid);
        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PerPage);
    }
}
