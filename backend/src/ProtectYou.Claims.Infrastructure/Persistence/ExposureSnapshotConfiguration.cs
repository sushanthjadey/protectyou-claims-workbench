using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ExposureSnapshotConfiguration : IEntityTypeConfiguration<ExposureSnapshot>
{
    private static readonly ValueConverter<CurrencyCode, string> CurrencyConverter = new(
        currency => currency.Value,
        value => new CurrencyCode(value)
    );

    public void Configure(EntityTypeBuilder<ExposureSnapshot> builder)
    {
        builder.ToTable("exposure_snapshots", table =>
            table.HasCheckConstraint(
                "ck_exposure_snapshots_same_currency",
                "reserve_currency = paid_currency AND reserve_currency = recovery_currency"
            )
        );
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("snapshot_id").ValueGeneratedNever();
        builder
            .Property(item => item.ClaimId)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id");
        builder
            .Property(item => item.AsOf)
            .HasColumnName("as_of")
            .HasColumnType("timestamp with time zone");
        builder
            .HasIndex(item => new { item.ClaimId, item.AsOf })
            .HasDatabaseName("ix_exposure_snapshots_claim_as_of");

        builder.ComplexProperty(
            item => item.Amounts,
            amounts =>
            {
                ConfigureMoney(amounts.ComplexProperty(value => value.Reserve), "reserve");
                ConfigureMoney(amounts.ComplexProperty(value => value.Paid), "paid");
                ConfigureMoney(amounts.ComplexProperty(value => value.Recovery), "recovery");
            }
        );
    }

    private static void ConfigureMoney(ComplexPropertyBuilder<Money> builder, string prefix)
    {
        builder
            .Property(value => value.Amount)
            .HasColumnName($"{prefix}_amount")
            .HasPrecision(28, 8);
        builder
            .Property(value => value.Currency)
            .HasConversion(CurrencyConverter)
            .HasColumnName($"{prefix}_currency")
            .HasColumnType("text");
    }
}
