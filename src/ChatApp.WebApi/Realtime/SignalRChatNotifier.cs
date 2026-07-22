using ChatApp.Application.Messages;
using ChatApp.Application.Messages.Commands.EditMessage;
using ChatApp.Application.Messages.Realtime;
using ChatApp.WebApi.Endpoints.Messages;
using ChatApp.WebApi.Endpoints.Messages.EditMessage;
using ChatApp.WebApi.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ChatApp.WebApi.Realtime;

public sealed class SignalRChatNotifier(IHubContext<ChatHub, IChatClient> hubContext)
    : IChatNotifier
{
    public Task MessageSentAsync(
        MessageResult message,
        CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group(ChatGroupNames.ForConversation(message.ConversationId))
            .MessageReceived(MessageResponseMapper.Map(message));
    }

    public Task ReactionUpdatedAsync(
        ReactionUpdateResult update,
        CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group(ChatGroupNames.ForConversation(update.ConversationId))
            .ReactionUpdated(new ReactionUpdateResponse(
                update.MessageId,
                MessageResponseMapper.MapReactions(update.Reactions)));
    }

    public Task MessageUpdatedAsync(
        EditMessageResult update,
        CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group(ChatGroupNames.ForConversation(update.ConversationId))
            .MessageUpdated(new EditMessageResponse(
                update.ConversationId,
                update.MessageId,
                update.UserId,
                update.Content,
                update.UpdatedAt));
    }
}
