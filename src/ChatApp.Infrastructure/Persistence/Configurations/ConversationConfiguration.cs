using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations");

        builder.HasKey(conversation => conversation.Id);

        builder.Property(conversation => conversation.Id)
            .ValueGeneratedNever();

        builder.Property(conversation => conversation.CreatedAt)
            .IsRequired();

        builder.Property(conversation => conversation.UpdatedAt)
            .IsRequired();

        builder.Property(conversation => conversation.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(conversation => conversation.Name)
            .HasMaxLength(Conversation.NameMaxLength);

        builder.HasOne(conversation => conversation.Creator)
            .WithMany(user => user.CreatedConversations)
            .HasForeignKey(conversation => conversation.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(conversation => conversation.Participants)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
