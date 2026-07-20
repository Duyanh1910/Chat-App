using ChatApp.Domain.Entities;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class MessageAttachmentTests
{
    [Fact]
    public void Constructor_SetsStoredFileMetadata()
    {
        var messageId = Guid.NewGuid();

        var attachment = new MessageAttachment(
            messageId,
            "2026/07/17/file.pdf",
            "report.pdf",
            "application/pdf",
            1024);

        Assert.Equal(messageId, attachment.MessageId);
        Assert.Equal("2026/07/17/file.pdf", attachment.StorageKey);
        Assert.Equal("report.pdf", attachment.FileName);
        Assert.Equal("application/pdf", attachment.ContentType);
        Assert.Equal(1024, attachment.FileSize);
    }
}
