using FastEndpoints;

namespace ChatApp.Application.Messages.Queries.GetAttachment;

public sealed record GetAttachmentQuery(
    Guid ConversationId,
    Guid MessageId,
    Guid AttachmentId,
    Guid UserId)
    : ICommand<GetAttachmentResult?>;
