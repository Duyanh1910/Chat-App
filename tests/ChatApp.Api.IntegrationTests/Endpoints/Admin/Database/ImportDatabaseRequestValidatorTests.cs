using ChatApp.WebApi.Endpoints.Admin.Database.Export;

namespace ChatApp.Api.IntegrationTests.Endpoints.Admin.Database;

public sealed class ImportDatabaseRequestValidatorTests
{
    private readonly ExportDatabaseRequestValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_AcceptsEntireDatabaseWithExcludedData()
    {
        var result = await _validator.ValidateAsync(
            new ExportDatabaseRequest
            {
                ExportEntireDatabase = true,
                OutputFileName = "nightly-backup.dump",
                ExcludeDataTables = ["audit_logs"]
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_AcceptsSelectedTablesWithSubsetExcluded()
    {
        var result = await _validator.ValidateAsync(
            new ExportDatabaseRequest
            {
                ExportEntireDatabase = false,
                Tables = ["users", "messages"],
                ExcludeDataTables = ["messages"]
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_RejectsExcludedDataOutsideSelection()
    {
        var result = await _validator.ValidateAsync(
            new ExportDatabaseRequest
            {
                ExportEntireDatabase = false,
                Tables = ["users"],
                ExcludeDataTables = ["messages"]
            });

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            failure => failure.ErrorMessage.Contains(
                "must also be selected",
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task ValidateAsync_RejectsTablesInEntireDatabaseMode()
    {
        var result = await _validator.ValidateAsync(
            new ExportDatabaseRequest
            {
                ExportEntireDatabase = true,
                Tables = ["users"]
            });

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_RejectsEmptySelectedTableList()
    {
        var result = await _validator.ValidateAsync(
            new ExportDatabaseRequest
            {
                ExportEntireDatabase = false
            });

        Assert.False(result.IsValid);
    }
}
