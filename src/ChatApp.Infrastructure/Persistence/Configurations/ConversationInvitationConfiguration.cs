using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class ConversationInvitationConfiguration : IEntityTypeConfiguration<ConversationInvitation>
{
    public void Configure(EntityTypeBuilder<ConversationInvitation> builder)
    {
        builder.ToTable("ConversationInvitations");

        builder.HasKey(invitation => invitation.Id);

        builder.Property(invitation => invitation.Id)
            .ValueGeneratedNever();

        builder.Property(invitation => invitation.CreatedAt)
            .IsRequired();

        builder.Property(invitation => invitation.UpdatedAt)
            .IsRequired();

        builder.Property(invitation => invitation.ConversationId)
            .IsRequired();

        builder.Property(invitation => invitation.InvitedByUserId)
            .IsRequired();

        builder.Property(invitation => invitation.Token)
            .HasMaxLength(ConversationInvitation.TokenMaxLength)
            .IsRequired();

        builder.Property(invitation => invitation.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(invitation => invitation.ExpiresAt)
            .IsRequired();

        builder.Property(invitation => invitation.MaxUses);

        builder.Property(invitation => invitation.UsesCount)
            .IsRequired();

        builder.HasOne(invitation => invitation.Conversation)
            .WithMany()
            .HasForeignKey(invitation => invitation.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(invitation => invitation.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(invitation => invitation.Token)
            .IsUnique();

        builder.HasIndex(invitation => invitation.ConversationId);
        builder.HasIndex(invitation => invitation.InvitedByUserId);
        builder.HasIndex(invitation => invitation.Status);
        builder.HasIndex(invitation => invitation.ExpiresAt);
        builder.HasIndex(invitation => new
        {
            invitation.ConversationId,
            invitation.Status
        });
    }
}
