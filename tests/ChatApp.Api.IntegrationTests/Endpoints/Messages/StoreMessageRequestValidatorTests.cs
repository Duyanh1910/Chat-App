using System.IO.Compression;
using ChatApp.WebApi.Endpoints.Messages;
using ChatApp.WebApi.Endpoints.Messages.Store;
using Microsoft.AspNetCore.Http;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class StoreMessageRequestValidatorTests
{
    private readonly StoreMessageRequestValidator _validator = new();

    [Fact]
    public void Validate_TextMessage_IsValid()
    {
        var request = new StoreMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            Content = "Hello"
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_MessageWithoutTextOrAttachment_IsInvalid()
    {
        var request = new StoreMessageRequest
        {
            ConversationId = Guid.NewGuid()
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_WithEmptyReplyId_IsInvalid()
    {
        var request = new StoreMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            Content = "Reply",
            ReplyToMessageId = Guid.Empty
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_ValidJpegAttachment_IsValid()
    {
        var file = CreateFile(
            [0xFF, 0xD8, 0xFF, 0xE0, 0x00],
            "photo.jpg",
            "image/jpeg");
        var request = CreateAttachmentRequest(file);

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_SpoofedJpegAttachment_IsInvalid()
    {
        var file = CreateFile(
            "not a jpeg"u8.ToArray(),
            "photo.jpg",
            "image/jpeg");
        var request = CreateAttachmentRequest(file);

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_FileAtTenMebibytes_IsInvalid()
    {
        var file = new FormFile(
            Stream.Null,
            0,
            MessageAttachmentPolicy.MaxFileSizeBytes,
            "attachments",
            "large.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };
        var request = CreateAttachmentRequest(file);

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_DocxWithOpenXmlSignature_IsValid()
    {
        using var content = new MemoryStream();
        using (var archive = new ZipArchive(content, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("word/document.xml");
        }

        var file = CreateFile(
            content.ToArray(),
            "document.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        var request = CreateAttachmentRequest(file);

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    private static StoreMessageRequest CreateAttachmentRequest(IFormFile file)
    {
        return new StoreMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            Attachments = new FormFileCollection { file }
        };
    }

    private static FormFile CreateFile(
        byte[] content,
        string fileName,
        string contentType)
    {
        return new FormFile(
            new MemoryStream(content),
            0,
            content.Length,
            "attachments",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}
