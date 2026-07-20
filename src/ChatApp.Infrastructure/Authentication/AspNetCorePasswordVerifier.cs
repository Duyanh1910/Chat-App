using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ChatApp.Infrastructure.Authentication;

public sealed class AspNetCorePasswordVerifier : IPasswordVerifier
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public bool Verify(User user, string password)
    {
        try
        {
            return _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) is not
                PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
