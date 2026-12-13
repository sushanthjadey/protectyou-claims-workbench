using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProtectYou.Claims.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class BE08RepairerCommunications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "recorded_at",
            schema: "claims",
            table: "claim_communications",
            type: "timestamp with time zone",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "recorded_by",
            schema: "claims",
            table: "claim_communications",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "repairer_reference",
            schema: "claims",
            table: "claim_communications",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "subject",
            schema: "claims",
            table: "claim_communications",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "summary",
            schema: "claims",
            table: "claim_communications",
            type: "character varying(5000)",
            maxLength: 5000,
            nullable: true
        );

        migrationBuilder.Sql(
            "UPDATE claims.claim_communications SET recorded_at = occurred_at, "
                + "recorded_by = 'unknown', summary = 'Previously recorded interaction (summary not captured)';"
        );

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "recorded_at",
            schema: "claims",
            table: "claim_communications",
            type: "timestamp with time zone",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "timestamp with time zone",
            oldNullable: true
        );

        migrationBuilder.AlterColumn<string>(
            name: "recorded_by",
            schema: "claims",
            table: "claim_communications",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true
        );

        migrationBuilder.AlterColumn<string>(
            name: "summary",
            schema: "claims",
            table: "claim_communications",
            type: "character varying(5000)",
            maxLength: 5000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(5000)",
            oldMaxLength: 5000,
            oldNullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "recorded_at",
            schema: "claims",
            table: "claim_communications"
        );

        migrationBuilder.DropColumn(
            name: "recorded_by",
            schema: "claims",
            table: "claim_communications"
        );

        migrationBuilder.DropColumn(
            name: "repairer_reference",
            schema: "claims",
            table: "claim_communications"
        );

        migrationBuilder.DropColumn(
            name: "subject",
            schema: "claims",
            table: "claim_communications"
        );

        migrationBuilder.DropColumn(
            name: "summary",
            schema: "claims",
            table: "claim_communications"
        );
    }
}
