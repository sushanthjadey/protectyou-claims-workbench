using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal sealed class ClaimDocumentConfiguration : IEntityTypeConfiguration<ClaimDocument>
{
    public void Configure(EntityTypeBuilder<ClaimDocument> builder)
    {
        builder.ToTable("claim_documents", table =>
            table.HasCheckConstraint("ck_claim_documents_size_nonnegative", "size_bytes >= 0")
        );
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("document_id").ValueGeneratedNever();
        builder
            .Property(item => item.ClaimId)
            .HasConversion<ClaimIdConverter>()
            .HasColumnName("claim_id");
        builder
            .Property(item => item.StorageKey)
            .HasColumnName("storage_key")
            .HasColumnType("text");
        builder
            .Property(item => item.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasColumnType("text");
        builder.Property(item => item.MediaType).HasColumnName("media_type").HasColumnType("text");
        builder.Property(item => item.SizeBytes).HasColumnName("size_bytes");
        builder
            .HasIndex(item => item.StorageKey)
            .IsUnique()
            .HasDatabaseName("ux_claim_documents_storage_key");
        builder
            .HasIndex(item => new { item.ClaimId, item.Id })
            .HasDatabaseName("ix_claim_documents_claim_id_id");
    }
}
