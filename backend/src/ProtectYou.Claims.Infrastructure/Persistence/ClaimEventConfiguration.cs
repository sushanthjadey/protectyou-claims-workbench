using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ClaimEventConfiguration : IEntityTypeConfiguration<ClaimEvent>
{
    public void Configure(EntityTypeBuilder<ClaimEvent> builder)
    {
        builder.ToTable("claim_events", table =>
            table.HasCheckConstraint(
                "ck_claim_events_status_valid",
                "previous_status IN ('Reported', 'UnderReview', 'AwaitingInformation', 'Approved', 'Declined', 'Settled', 'Closed') AND new_status IN ('Reported', 'UnderReview', 'AwaitingInformation', 'Approved', 'Declined', 'Settled', 'Closed')"
            )
        );
        builder.HasKey(item => item.EventId);
        builder.Property(item => item.EventId).HasColumnName("event_id").ValueGeneratedNever();
        builder
            .Property(item => item.ClaimId)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id");
        builder
            .Property(item => item.PreviousStatus)
            .HasConversion<string>()
            .HasColumnName("previous_status")
            .HasMaxLength(32);
        builder
            .Property(item => item.NewStatus)
            .HasConversion<string>()
            .HasColumnName("new_status")
            .HasMaxLength(32);
        builder.Property(item => item.ActorId).HasColumnName("actor_id").HasColumnType("text");
        builder
            .Property(item => item.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(item => item.Reason).HasColumnType("text");
        builder
            .Property(item => item.CorrelationId)
            .HasColumnName("correlation_id")
            .HasColumnType("text");
        builder
            .HasIndex(item => new { item.ClaimId, item.OccurredAt })
            .HasDatabaseName("ix_claim_events_claim_occurred_at");
    }
}
