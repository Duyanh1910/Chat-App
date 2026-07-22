using ChatApp.Application.Messages.Commands.EditMessage;

namespace ChatApp.Application.Messages.Realtime;

public interface IChatNotifier
{
    Task MessageSentAsync(
        MessageResult message,
        CancellationToken cancellationToken = default);

    Task ReactionUpdatedAsync(
        ReactionUpdateResult update,
        CancellationToken cancellationToken = default);

    Task MessageUpdatedAsync(
        EditMessageResult update,
        CancellationToken cancellationToken = default);
}
