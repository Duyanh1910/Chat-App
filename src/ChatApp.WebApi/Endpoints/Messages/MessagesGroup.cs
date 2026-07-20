using ChatApp.WebApi.Endpoints.Conversations;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages;

public sealed class MessagesGroup : SubGroup<ConversationsGroup>
{
    public MessagesGroup()
    {
        Configure("{conversationId:guid}/messages", endpoint =>
        {
            endpoint.Description(builder => builder.WithTags("Messages"));
        });
    }
}
