using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations;

public sealed class AuditConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(audit => audit.Id);

        builder.Property(audit => audit.Id)
            .ValueGeneratedNever();

        builder.Property(audit => audit.CreatedAt)
            .IsRequired();

        builder.Property(audit => audit.UpdatedAt)
            .IsRequired();

        builder.Property(audit => audit.UserType)
            .HasMaxLength(AuditLog.UserTypeMaxLength)
            .IsRequired();

        builder.Property(audit => audit.Event)
            .HasMaxLength(AuditLog.EventMaxLength)
            .IsRequired();

        builder.Property(audit => audit.Action)
            .HasMaxLength(AuditLog.ActionMaxLength)
            .IsRequired();

        builder.Property(audit => audit.AuditableType)
            .HasMaxLength(AuditLog.AuditableTypeMaxLength)
            .IsRequired();

        builder.Property(audit => audit.TraceId)
            .HasMaxLength(AuditLog.TraceIdMaxLength)
            .IsRequired();

        builder.Property(audit => audit.OldValues)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(audit => audit.NewValues)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(audit => audit.Url)
            .HasMaxLength(AuditLog.UrlMaxLength)
            .IsRequired();

        builder.Property(audit => audit.IpAddress)
            .HasMaxLength(AuditLog.IpAddressMaxLength)
            .IsRequired();

        builder.Property(audit => audit.UserAgent)
            .HasMaxLength(AuditLog.UserAgentMaxLength)
            .IsRequired();

        builder.Property(audit => audit.GitSha1)
            .HasMaxLength(AuditLog.GitSha1MaxLength)
            .IsRequired();

        builder.HasIndex(audit => audit.UserId);

        builder.HasIndex(audit => new
        {
            audit.AuditableType,
            audit.AuditableId
        });

        builder.HasIndex(audit => audit.CreatedAt);
    }
}
