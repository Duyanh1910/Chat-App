using ChatApp.WebApi.Endpoints.Messages;

namespace ChatApp.WebApi.Realtime;

public interface IChatClient
{
    Task MessageReceived(MessageResponse message);

    Task ReactionUpdated(ReactionUpdateResponse update);
}
