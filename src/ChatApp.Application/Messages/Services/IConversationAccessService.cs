namespace ChatApp.Application.Messages.Services;

public interface IConversationAccessService
{
    Task<bool> IsParticipantAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
