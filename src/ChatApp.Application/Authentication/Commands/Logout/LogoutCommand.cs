using FastEndpoints;

namespace ChatApp.Application.Authentication.Commands.Logout;

public sealed record LogoutCommand(Guid SessionId) : ICommand<bool>;
