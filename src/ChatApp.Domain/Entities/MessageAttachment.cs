using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class MessageAttachment : BaseEntity
{
    public const int StorageKeyMaxLength = 512;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 255;

    private MessageAttachment()
    {
    }

    public MessageAttachment(
        Guid messageId,
        string storageKey,
        string fileName,
        string contentType,
        long fileSize)
    {
        MessageId = messageId;
        StorageKey = storageKey;
        FileName = fileName;
        ContentType = contentType;
        FileSize = fileSize;
    }

    public Guid MessageId { get; private set; }

    public string StorageKey { get; private set; } = string.Empty;

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long FileSize { get; private set; }

    public Message Message { get; private set; } = null!;
}
