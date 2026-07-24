using ChatApp.WebApi.Endpoints.Admin.Database.Import;
using Microsoft.AspNetCore.Http;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.Database;

public sealed class ImportDatabaseRequestValidatorTests
{
    private readonly ImportDatabaseRequestValidator _validator = new();

    [Theory]
    [InlineData("backup.dump")]
    [InlineData("BACKUP.DUMP")]
    public async Task ValidateAsync_AcceptsNonEmptyDump(string fileName)
    {
        var result = await _validator.ValidateAsync(
            new ImportDatabaseRequest
            {
                File = CreateFile(fileName, [1])
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_RejectsEmptyFile()
    {
        var result = await _validator.ValidateAsync(
            new ImportDatabaseRequest
            {
                File = CreateFile("backup.dump", [])
            });

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            failure => failure.ErrorMessage == "File cannot be empty.");
    }

    [Fact]
    public async Task ValidateAsync_RejectsMissingFile()
    {
        var result = await _validator.ValidateAsync(
            new ImportDatabaseRequest
            {
                File = null!
            });

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            failure => failure.ErrorMessage == "File is required.");
    }

    [Fact]
    public async Task ValidateAsync_RejectsNonDumpFile()
    {
        var result = await _validator.ValidateAsync(
            new ImportDatabaseRequest
            {
                File = CreateFile("backup.sql", [1])
            });

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            failure => failure.ErrorMessage == "Only .dump file is accepted.");
    }

    private static FormFile CreateFile(string fileName, byte[] content)
    {
        return new FormFile(
            new MemoryStream(content),
            0,
            content.Length,
            "File",
            fileName);
    }
}
