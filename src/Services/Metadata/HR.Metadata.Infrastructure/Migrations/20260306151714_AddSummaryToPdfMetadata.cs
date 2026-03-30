using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HR.Metadata.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSummaryToPdfMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PdfMetadataRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileId = table.Column<Guid>(type: "uuid", nullable: false),
                    UniqueId = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Author = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Subject = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Creator = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    PageCount = table.Column<int>(type: "integer", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    PdfCreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PdfModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FileHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BlockchainStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pending"),
                    BlockchainTxId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    BlockchainConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MinioObjectUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Tags = table.Column<List<string>>(type: "text[]", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PdfMetadataRecords", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PdfMetadataRecords_BlockchainStatus",
                table: "PdfMetadataRecords",
                column: "BlockchainStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PdfMetadataRecords_FileId",
                table: "PdfMetadataRecords",
                column: "FileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PdfMetadataRecords_UniqueId",
                table: "PdfMetadataRecords",
                column: "UniqueId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PdfMetadataRecords_UserId",
                table: "PdfMetadataRecords",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PdfMetadataRecords");
        }
    }
}
