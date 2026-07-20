using FastEndpoints;

namespace ChatApp.Application.Authentication.Queries.GetCurrentSession;

public sealed record GetCurrentSessionQuery(
    Guid SessionId,
    Guid UserId)
    : ICommand<GetCurrentSessionResult?>;
