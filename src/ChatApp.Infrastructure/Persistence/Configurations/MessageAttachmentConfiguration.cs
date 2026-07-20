using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class MessageAttachmentConfiguration : IEntityTypeConfiguration<MessageAttachment>
{
    public void Configure(EntityTypeBuilder<MessageAttachment> builder)
    {
        builder.ToTable("MessageAttachments");

        builder.HasKey(attachment => attachment.Id);

        builder.Property(attachment => attachment.Id)
            .ValueGeneratedNever();

        builder.Property(attachment => attachment.CreatedAt)
            .IsRequired();

        builder.Property(attachment => attachment.UpdatedAt)
            .IsRequired();

        builder.Property(attachment => attachment.StorageKey)
            .HasMaxLength(MessageAttachment.StorageKeyMaxLength)
            .IsRequired();

        builder.Property(attachment => attachment.FileName)
            .HasMaxLength(MessageAttachment.FileNameMaxLength)
            .IsRequired();

        builder.Property(attachment => attachment.ContentType)
            .HasMaxLength(MessageAttachment.ContentTypeMaxLength)
            .IsRequired();

        builder.Property(attachment => attachment.FileSize)
            .IsRequired();

        builder.HasOne(attachment => attachment.Message)
            .WithMany(message => message.Attachments)
            .HasForeignKey(attachment => attachment.MessageId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
