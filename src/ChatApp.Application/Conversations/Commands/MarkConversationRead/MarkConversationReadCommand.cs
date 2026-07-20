using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.MarkConversationRead;

public sealed record MarkConversationReadCommand(
    Guid ConversationId,
    Guid UserId)
    : ICommand<MarkConversationReadResult>;
