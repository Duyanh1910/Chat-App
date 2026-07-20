using FastEndpoints;

namespace ChatApp.Application.Conversations.Queries.GetConversations;

public sealed record GetConversationsQuery(Guid UserId)
    : ICommand<IReadOnlyCollection<GetConversationsResult>>;
