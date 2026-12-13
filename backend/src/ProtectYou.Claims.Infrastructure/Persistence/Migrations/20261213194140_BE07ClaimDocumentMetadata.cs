using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProtectYou.Claims.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class BE07ClaimDocumentMetadata : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "uploaded_at",
            schema: "claims",
            table: "claim_documents",
            type: "timestamp with time zone",
            nullable: false,
            defaultValue: DateTimeOffset.UnixEpoch
        );

        migrationBuilder.AddColumn<string>(
            name: "uploaded_by",
            schema: "claims",
            table: "claim_documents",
            type: "text",
            nullable: false,
            defaultValue: "legacy"
        );

        migrationBuilder.AddColumn<string>(
            name: "description",
            schema: "claims",
            table: "claim_documents",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "uploaded_at",
            schema: "claims",
            table: "claim_documents"
        );
        migrationBuilder.DropColumn(
            name: "uploaded_by",
            schema: "claims",
            table: "claim_documents"
        );
        migrationBuilder.DropColumn(
            name: "description",
            schema: "claims",
            table: "claim_documents"
        );
    }
}
