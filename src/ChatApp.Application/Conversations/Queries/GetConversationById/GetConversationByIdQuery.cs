using FastEndpoints;

namespace ChatApp.Application.Conversations.Queries.GetConversationById;

public sealed record GetConversationByIdQuery(Guid Id, Guid UserId)
    : ICommand<GetConversationByIdResult?>;
