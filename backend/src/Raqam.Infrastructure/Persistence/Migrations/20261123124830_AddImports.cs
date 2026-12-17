using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Raqam.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddImports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ImportBatchId",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountImportMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SettingsJson = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountImportMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountImportMappings_Accounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountImportMappings_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FileHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MappingJson = table.Column<string>(type: "jsonb", nullable: true),
                    TotalRows = table.Column<int>(type: "integer", nullable: false),
                    ImportedRows = table.Column<int>(type: "integer", nullable: false),
                    DuplicateRows = table.Column<int>(type: "integer", nullable: false),
                    InvalidRows = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.UniqueConstraint("AK_ImportBatches_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_ImportBatches_Counts_NotNegative", "\"TotalRows\" >= 0 AND \"ImportedRows\" >= 0 AND \"DuplicateRows\" >= 0 AND \"InvalidRows\" >= 0");
                    table.CheckConstraint("CK_ImportBatches_Status_Valid", "\"Status\" IN ('Uploaded', 'Previewed', 'Confirmed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_ImportBatches_Accounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportBatches_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportRows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    RawCells = table.Column<string[]>(type: "text[]", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ParsedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ParsedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ParsedType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ParsedDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ParsedReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DuplicateFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Included = table.Column<bool>(type: "boolean", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedTransactionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportRows", x => x.Id);
                    table.CheckConstraint("CK_ImportRows_Included_Importable", "\"Included\" = FALSE OR \"Status\" IN ('Valid', 'PossibleDuplicate')");
                    table.CheckConstraint("CK_ImportRows_ParsedAmount_Positive", "\"ParsedAmount\" IS NULL OR \"ParsedAmount\" > 0");
                    table.CheckConstraint("CK_ImportRows_ParsedType_Valid", "\"ParsedType\" IS NULL OR \"ParsedType\" IN ('Income', 'Expense')");
                    table.CheckConstraint("CK_ImportRows_RowNumber_Positive", "\"RowNumber\" >= 1");
                    table.CheckConstraint("CK_ImportRows_Status_Valid", "\"Status\" IN ('Pending', 'Skipped', 'Valid', 'Invalid', 'PossibleDuplicate')");
                    table.ForeignKey(
                        name: "FK_ImportRows_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportRows_Categories_UserId_CategoryId",
                        columns: x => new { x.UserId, x.CategoryId },
                        principalTable: "Categories",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportRows_ImportBatches_UserId_ImportBatchId",
                        columns: x => new { x.UserId, x.ImportBatchId },
                        principalTable: "ImportBatches",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_ImportBatchId",
                table: "Transactions",
                columns: new[] { "UserId", "ImportBatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountImportMappings_UserId_AccountId",
                table: "AccountImportMappings",
                columns: new[] { "UserId", "AccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_UserId_AccountId_FileHash",
                table: "ImportBatches",
                columns: new[] { "UserId", "AccountId", "FileHash" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_UserId_CreatedAtUtc",
                table: "ImportBatches",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportRows_UserId_CategoryId",
                table: "ImportRows",
                columns: new[] { "UserId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportRows_UserId_ImportBatchId_RowNumber",
                table: "ImportRows",
                columns: new[] { "UserId", "ImportBatchId", "RowNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_ImportBatches_UserId_ImportBatchId",
                table: "Transactions",
                columns: new[] { "UserId", "ImportBatchId" },
                principalTable: "ImportBatches",
                principalColumns: new[] { "UserId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_ImportBatches_UserId_ImportBatchId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "AccountImportMappings");

            migrationBuilder.DropTable(
                name: "ImportRows");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_ImportBatchId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ImportBatchId",
                table: "Transactions");
        }
    }
}
