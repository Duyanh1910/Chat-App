using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id)
            .ValueGeneratedNever();

        builder.Property(message => message.CreatedAt)
            .IsRequired();

        builder.Property(message => message.UpdatedAt)
            .IsRequired();

        builder.Property(message => message.Content)
            .HasMaxLength(Message.ContentMaxLength)
            .IsRequired();

        builder.Property(message => message.MessageType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(message => message.Conversation)
            .WithMany(conversation => conversation.Messages)
            .HasForeignKey(message => message.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(message => message.Sender)
            .WithMany(user => user.SentMessages)
            .HasForeignKey(message => message.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(message => message.ReplyToMessage)
            .WithMany(message => message.Replies)
            .HasForeignKey(message => new
            {
                message.ConversationId,
                message.ReplyToMessageId
            })
            .HasPrincipalKey(message => new
            {
                message.ConversationId,
                message.Id
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasAlternateKey(message => new
        {
            message.ConversationId,
            message.Id
        });

        builder.HasIndex(message => new
        {
            message.ConversationId,
            message.CreatedAt,
            message.Id
        });

        builder.HasIndex(message => message.SenderId);
    }
}
