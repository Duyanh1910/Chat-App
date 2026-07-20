using ChatApp.WebApi.Endpoints.Authentication.Login;

namespace ChatApp.Api.IntegrationTests.Endpoints.Authentication;

public sealed class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidCredentials_IsValid()
    {
        var request = new LoginRequest
        {
            Email = "user@example.com",
            Password = "correct horse battery staple"
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_InvalidEmail_IsInvalid()
    {
        var request = new LoginRequest
        {
            Email = "not-an-email",
            Password = "password"
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(LoginRequest.Email));
    }

    [Fact]
    public void Validate_EmptyPassword_IsInvalid()
    {
        var request = new LoginRequest
        {
            Email = "user@example.com"
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(LoginRequest.Password));
    }
}
