using FastEndpoints;

namespace ChatApp.Application.Database.Queries.GetDatabaseInfo;

public sealed record GetDatabaseInfoQuery(Guid UserId)
    : ICommand<GetDatabaseInfoResult>;
