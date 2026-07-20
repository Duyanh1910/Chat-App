using FastEndpoints;

namespace ChatApp.Application.Authentication.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Password,
    DateTimeOffset SessionExpiresAt)
    : ICommand<LoginResult?>;
