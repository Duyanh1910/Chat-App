using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class MessageReactionConfiguration : IEntityTypeConfiguration<MessageReaction>
{
    public void Configure(EntityTypeBuilder<MessageReaction> builder)
    {
        builder.ToTable("MessageReactions");

        builder.HasKey(reaction => reaction.Id);

        builder.Property(reaction => reaction.Id)
            .ValueGeneratedNever();

        builder.Property(reaction => reaction.Emoji)
            .HasMaxLength(MessageReaction.EmojiMaxLength)
            .IsRequired();

        builder.Property(reaction => reaction.CreatedAt)
            .IsRequired();

        builder.Property(reaction => reaction.UpdatedAt)
            .IsRequired();

        builder.HasOne(reaction => reaction.Message)
            .WithMany(message => message.Reactions)
            .HasForeignKey(reaction => reaction.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(reaction => reaction.User)
            .WithMany(user => user.MessageReactions)
            .HasForeignKey(reaction => reaction.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(reaction => new
            {
                reaction.MessageId,
                reaction.UserId,
                reaction.Emoji
            })
            .IsUnique();

        builder.HasIndex(reaction => new
        {
            reaction.MessageId,
            reaction.Emoji
        });
    }
}
