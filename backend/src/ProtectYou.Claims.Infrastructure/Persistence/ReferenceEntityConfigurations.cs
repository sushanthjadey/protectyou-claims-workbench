using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ClaimantConfiguration : IEntityTypeConfiguration<Claimant>
{
    public void Configure(EntityTypeBuilder<Claimant> builder)
    {
        builder.ToTable("claimants");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("claimant_id").ValueGeneratedNever();
        builder
            .Property(item => item.DisplayName)
            .HasColumnName("display_name")
            .HasColumnType("text");
    }
}

internal sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("policies");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("policy_id").ValueGeneratedNever();
        builder
            .Property(item => item.PolicyNumber)
            .HasColumnName("policy_number")
            .HasColumnType("text");
        builder.HasIndex(item => item.PolicyNumber).HasDatabaseName("ix_policies_policy_number");
    }
}

internal sealed class RepairerConfiguration : IEntityTypeConfiguration<Repairer>
{
    public void Configure(EntityTypeBuilder<Repairer> builder)
    {
        builder.ToTable("repairers");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("repairer_id").ValueGeneratedNever();
        builder
            .Property(item => item.DisplayName)
            .HasColumnName("display_name")
            .HasColumnType("text");
    }
}

internal sealed class ClaimantClaimConfiguration : IEntityTypeConfiguration<ClaimantClaim>
{
    public void Configure(EntityTypeBuilder<ClaimantClaim> builder)
    {
        builder.ToTable("claimant_claims");
        builder.HasKey(item => new { item.ClaimId, item.ClaimantId });
        builder
            .Property(item => item.ClaimId)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id");
        builder.Property(item => item.ClaimantId).HasColumnName("claimant_id");
        builder
            .HasOne<Claim>()
            .WithMany()
            .HasForeignKey(item => item.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Claimant>()
            .WithMany()
            .HasForeignKey(item => item.ClaimantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => item.ClaimantId).HasDatabaseName("ix_claimant_claims_claimant_id");
    }
}
