using ChatApp.Application.Authentication.Services;
using ChatApp.Application.Messages.Services;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Realtime;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatApp.WebApi.Hubs;

[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
public sealed class ChatHub(
    IConversationAccessService conversationAccess,
    IAuthSessionValidator sessionValidator,
    IChatConnectionRegistry connectionRegistry)
    : Hub<IChatClient>
{
    public override async Task OnConnectedAsync()
    {
        if (!Context.User.TryGetUserId(out var userId) ||
            !Context.User.TryGetSessionId(out var sessionId) ||
            !await sessionValidator.IsActiveAsync(
                sessionId,
                userId,
                Context.ConnectionAborted))
        {
            Context.Abort();
            return;
        }

        connectionRegistry.Add(sessionId, Context.ConnectionId, Context.Abort);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.User.TryGetSessionId(out var sessionId))
        {
            connectionRegistry.Remove(sessionId, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinConversation(Guid conversationId)
    {
        if (!Context.User.TryGetUserId(out var userId) ||
            !await conversationAccess.IsParticipantAsync(
                conversationId,
                userId,
                Context.ConnectionAborted))
        {
            throw new HubException("Conversation not found.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            ChatGroupNames.ForConversation(conversationId),
            Context.ConnectionAborted);
    }

    public Task LeaveConversation(Guid conversationId)
    {
        return Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            ChatGroupNames.ForConversation(conversationId),
            Context.ConnectionAborted);
    }
}
