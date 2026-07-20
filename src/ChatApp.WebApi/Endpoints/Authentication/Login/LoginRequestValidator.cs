using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Authentication.Login;

public sealed class LoginRequestValidator : Validator<LoginRequest>
{
    private const int PasswordMaxLength = 256;

    public LoginRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Email)
            .NotEmpty()
            .MaximumLength(User.EmailMaxLength)
            .EmailAddress();

        RuleFor(request => request.Password)
            .NotEmpty()
            .MaximumLength(PasswordMaxLength);
    }
}
