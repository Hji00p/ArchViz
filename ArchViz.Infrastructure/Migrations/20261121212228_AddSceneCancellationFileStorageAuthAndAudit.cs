using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ArchViz.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSceneCancellationFileStorageAuthAndAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "Scenes",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CancelledAt",
                table: "Scenes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledById",
                table: "Scenes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ResolvedAt",
                table: "RevisionRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolvedByRenderVersionId",
                table: "RevisionRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<byte[]>(
                name: "Content",
                table: "RenderVersions",
                type: "bytea",
                nullable: true,
                oldClrType: typeof(byte[]),
                oldType: "bytea");

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "RenderVersions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "SizeBytes",
                table: "RenderVersions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                table: "RenderVersions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                table: "MLModelVersions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "ModelPath",
                table: "MLModelVersions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "MLModelVersions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<byte[]>(
                name: "Content",
                table: "Attachments",
                type: "bytea",
                nullable: true,
                oldClrType: typeof(byte[]),
                oldType: "bytea");

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "Attachments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "SizeBytes",
                table: "Attachments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                table: "Attachments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            // Files uploaded before this migration keep their bytes in the database.
            // Fill in their size and a content type based on the file extension.
            migrationBuilder.Sql("""
                UPDATE "Attachments"
                SET "SizeBytes" = octet_length("Content"), "ContentType" = 'application/octet-stream'
                WHERE "Content" IS NOT NULL;

                UPDATE "RenderVersions"
                SET "SizeBytes" = octet_length("Content"),
                    "ContentType" = CASE lower(substring("FileName" from '\.[^.]*$'))
                        WHEN '.png' THEN 'image/png'
                        WHEN '.jpg' THEN 'image/jpeg'
                        WHEN '.jpeg' THEN 'image/jpeg'
                        WHEN '.webp' THEN 'image/webp'
                        ELSE 'application/octet-stream'
                    END
                WHERE "Content" IS NOT NULL;
                """);

            // The newest registered model becomes the active one, matching the old behaviour.
            migrationBuilder.Sql("""
                UPDATE "MLModelVersions" SET "IsActive" = TRUE
                WHERE "Id" = (SELECT "Id" FROM "MLModelVersions" ORDER BY "TrainedAt" DESC, "Id" DESC LIMIT 1);
                """);

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Changes = table.Column<string>(type: "jsonb", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RevisionRequests_ResolvedByRenderVersionId",
                table: "RevisionRequests",
                column: "ResolvedByRenderVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_MLModelVersions_IsActive",
                table: "MLModelVersions",
                column: "IsActive",
                unique: true,
                filter: "\"IsActive\"");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_EntityType_EntityId",
                table: "AuditEntries",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_OccurredAt",
                table: "AuditEntries",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_RevisionRequests_RenderVersions_ResolvedByRenderVersionId",
                table: "RevisionRequests",
                column: "ResolvedByRenderVersionId",
                principalTable: "RenderVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RevisionRequests_RenderVersions_ResolvedByRenderVersionId",
                table: "RevisionRequests");

            migrationBuilder.DropTable(
                name: "AuditEntries");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_RevisionRequests_ResolvedByRenderVersionId",
                table: "RevisionRequests");

            migrationBuilder.DropIndex(
                name: "IX_MLModelVersions_IsActive",
                table: "MLModelVersions");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "Scenes");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Scenes");

            migrationBuilder.DropColumn(
                name: "CancelledById",
                table: "Scenes");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "RevisionRequests");

            migrationBuilder.DropColumn(
                name: "ResolvedByRenderVersionId",
                table: "RevisionRequests");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "RenderVersions");

            migrationBuilder.DropColumn(
                name: "SizeBytes",
                table: "RenderVersions");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                table: "RenderVersions");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "MLModelVersions");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "Attachments");

            migrationBuilder.DropColumn(
                name: "SizeBytes",
                table: "Attachments");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                table: "Attachments");

            migrationBuilder.AlterColumn<byte[]>(
                name: "Content",
                table: "RenderVersions",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0],
                oldClrType: typeof(byte[]),
                oldType: "bytea",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                table: "MLModelVersions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "ModelPath",
                table: "MLModelVersions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<byte[]>(
                name: "Content",
                table: "Attachments",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0],
                oldClrType: typeof(byte[]),
                oldType: "bytea",
                oldNullable: true);
        }
    }
}
