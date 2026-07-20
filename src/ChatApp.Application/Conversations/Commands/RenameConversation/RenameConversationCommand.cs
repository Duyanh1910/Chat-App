using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.RenameConversation;

public sealed record RenameConversationCommand(
    Guid ConversationId,
    Guid RequestedByUserId,
    string Name)
    : ICommand<RenameConversationResult>;
