using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("claims", table =>
        {
            table.HasCheckConstraint("ck_claims_version_nonnegative", "version >= 0");
            table.HasCheckConstraint(
                "ck_claims_status_valid",
                "status IN ('Reported', 'UnderReview', 'AwaitingInformation', 'Approved', 'Declined', 'Settled', 'Closed')"
            );
        });
        builder.HasKey(claim => claim.Id);
        builder
            .Property(claim => claim.Id)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id")
            .ValueGeneratedNever();
        builder
            .Property(claim => claim.Reference)
            .HasConversion(reference => reference.Value, value => new ClaimReference(value))
            .HasColumnName("claim_reference")
            .IsRequired();
        builder
            .Property(claim => claim.Type)
            .HasConversion(type => type.Value, value => new ClaimType(value))
            .HasColumnName("claim_type")
            .IsRequired();
        builder
            .Property(claim => claim.Market)
            .HasConversion(market => market.Value, value => new MarketCode(value))
            .HasColumnName("market_code")
            .IsRequired();
        builder
            .Property(claim => claim.LossDetails)
            .HasColumnName("loss_details")
            .HasColumnType("text")
            .IsRequired();
        builder
            .Property(claim => claim.ReportedAt)
            .HasColumnName("reported_at")
            .HasColumnType("timestamp with time zone");
        builder
            .Property(claim => claim.Status)
            .HasConversion<string>()
            .HasColumnName("status")
            .HasMaxLength(32)
            .IsRequired();
        builder
            .Property(claim => claim.Version)
            .HasColumnName("version")
            .IsConcurrencyToken()
            .HasDefaultValue(0);
        builder.Property(claim => claim.PolicyId).HasColumnName("policy_id");
        builder
            .Property(claim => claim.AssignedAdjuster)
            .HasConversion(
                adjuster => adjuster == null ? null : adjuster.Value,
                value => value == null ? null : new AdjusterId(value)
            )
            .HasColumnName("assigned_adjuster_id");
        builder
            .HasOne<Policy>()
            .WithMany()
            .HasForeignKey(claim => claim.PolicyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(claim => claim.Reference).HasDatabaseName("ix_claims_reference");
        builder.HasIndex(claim => claim.Status).HasDatabaseName("ix_claims_status");
        builder.HasIndex(claim => claim.Market).HasDatabaseName("ix_claims_market");
        builder.HasIndex(claim => claim.ReportedAt).HasDatabaseName("ix_claims_reported_at");
        builder
            .HasIndex(claim => claim.AssignedAdjuster)
            .HasDatabaseName("ix_claims_assigned_adjuster");
        builder.HasIndex(claim => claim.PolicyId).HasDatabaseName("ix_claims_policy_id");

        builder.Ignore(claim => claim.ClaimantIds);
        ConfigureChildren(builder);
    }

    private static void ConfigureChildren(EntityTypeBuilder<Claim> builder)
    {
        builder
            .HasMany(claim => claim.Events)
            .WithOne()
            .HasForeignKey(item => item.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(claim => claim.Events)
            .HasField("_events")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder
            .HasMany(claim => claim.Documents)
            .WithOne()
            .HasForeignKey(item => item.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(claim => claim.Documents)
            .HasField("_documents")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder
            .HasMany(claim => claim.Communications)
            .WithOne()
            .HasForeignKey(item => item.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(claim => claim.Communications)
            .HasField("_communications")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder
            .HasMany(claim => claim.ExposureSnapshots)
            .WithOne()
            .HasForeignKey(item => item.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(claim => claim.ExposureSnapshots)
            .HasField("_exposureSnapshots")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
