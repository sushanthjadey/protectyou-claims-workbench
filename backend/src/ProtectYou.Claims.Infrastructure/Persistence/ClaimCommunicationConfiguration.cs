using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ClaimCommunicationConfiguration : IEntityTypeConfiguration<ClaimCommunication>
{
    public void Configure(EntityTypeBuilder<ClaimCommunication> builder)
    {
        builder.ToTable("claim_communications", table =>
            table.HasCheckConstraint(
                "ck_claim_communications_direction_valid",
                "direction IN ('Inbound', 'Outbound')"
            )
        );
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("communication_id").ValueGeneratedNever();
        builder
            .Property(item => item.ClaimId)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id");
        builder
            .Property(item => item.Direction)
            .HasConversion<string>()
            .HasColumnName("direction")
            .HasMaxLength(16);
        builder.Property(item => item.Channel).HasColumnType("text");
        builder
            .Property(item => item.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(item => item.RepairerId).HasColumnName("repairer_id");
        builder
            .HasOne<Repairer>()
            .WithMany()
            .HasForeignKey(item => item.RepairerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(item => new { item.ClaimId, item.OccurredAt })
            .HasDatabaseName("ix_claim_communications_claim_occurred_at");
        builder
            .HasIndex(item => item.RepairerId)
            .HasDatabaseName("ix_claim_communications_repairer_id");
    }
}
