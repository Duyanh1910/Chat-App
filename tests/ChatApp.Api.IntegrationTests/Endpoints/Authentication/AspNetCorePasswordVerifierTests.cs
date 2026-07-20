using ChatApp.Domain.Entities;
using ChatApp.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;

namespace ChatApp.Api.IntegrationTests.Endpoints.Authentication;

public sealed class AspNetCorePasswordVerifierTests
{
    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        const string password = "correct horse battery staple";
        var user = new User("alice", "alice@example.com", string.Empty);
        var hasher = new PasswordHasher<User>();
        user.ChangePasswordHash(hasher.HashPassword(user, password));
        var verifier = new AspNetCorePasswordVerifier();

        var result = verifier.Verify(user, password);

        Assert.True(result);
    }

    [Fact]
    public void Verify_IncorrectPassword_ReturnsFalse()
    {
        var user = new User("alice", "alice@example.com", string.Empty);
        var hasher = new PasswordHasher<User>();
        user.ChangePasswordHash(hasher.HashPassword(user, "correct password"));
        var verifier = new AspNetCorePasswordVerifier();

        var result = verifier.Verify(user, "wrong password");

        Assert.False(result);
    }
}
