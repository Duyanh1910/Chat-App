using System.Text.RegularExpressions;
using ChatApp.Application.Common.Services;

namespace ChatApp.Application.UnitTests;

public sealed partial class InviteTokenServiceTests
{
    [Fact]
    public void Generate_ReturnsUrlSafeTokenWithExpectedEntropyLength()
    {
        var token = InviteTokenService.Generate();

        Assert.Equal(43, token.Length);
        Assert.Matches(UrlSafeTokenPattern(), token);
    }

    [Fact]
    public void Hash_SameToken_ReturnsSameSha256HexWithoutRawToken()
    {
        const string token = "invitation-token";

        var first = InviteTokenService.Hash(token);
        var second = InviteTokenService.Hash(token);

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
        Assert.NotEqual(token, first);
        Assert.Matches(HexPattern(), first);
    }

    [GeneratedRegex("^[A-Za-z0-9_-]+$")]
    private static partial Regex UrlSafeTokenPattern();

    [GeneratedRegex("^[0-9A-F]{64}$")]
    private static partial Regex HexPattern();
}
