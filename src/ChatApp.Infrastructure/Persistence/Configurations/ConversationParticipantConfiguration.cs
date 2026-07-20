using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.ToTable("ConversationParticipants");

        builder.HasKey(participant => new
        {
            participant.ConversationId,
            participant.UserId
        });

        builder.Property(participant => participant.JoinedAt)
            .IsRequired();

        builder.HasOne(participant => participant.Conversation)
            .WithMany(conversation => conversation.Participants)
            .HasForeignKey(participant => participant.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(participant => participant.User)
            .WithMany(user => user.ConversationParticipants)
            .HasForeignKey(participant => participant.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(participant => participant.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasOne(participant => participant.LastReadMessage)
            .WithMany()
            .HasForeignKey(participant => new
            {
                participant.ConversationId,
                participant.LastReadMessageId
            })
            .HasPrincipalKey(message => new
            {
                message.ConversationId,
                message.Id
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(participant => participant.UserId);
        builder.HasIndex(participant => participant.LastReadMessageId);
        builder.HasIndex(participant => participant.Role);
    }
}
