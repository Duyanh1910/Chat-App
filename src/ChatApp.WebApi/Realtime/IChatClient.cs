using ChatApp.WebApi.Endpoints.Messages;
using ChatApp.WebApi.Endpoints.Messages.EditMessage;

namespace ChatApp.WebApi.Realtime;

public interface IChatClient
{
    Task MessageReceived(MessageResponse message);

    Task ReactionUpdated(ReactionUpdateResponse update);

    Task MessageUpdated(EditMessageResponse update);
}
