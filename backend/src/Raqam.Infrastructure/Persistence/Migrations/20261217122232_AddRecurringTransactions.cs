using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Raqam.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "RecurringOccurrenceDate",
                table: "Transactions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecurringTransactionId",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecurringTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Frequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    NextOccurrenceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    LastResolvedOccurrence = table.Column<DateOnly>(type: "date", nullable: true),
                    LastGeneratedOccurrence = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringTransactions", x => x.Id);
                    table.UniqueConstraint("AK_RecurringTransactions_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_RecurringTransactions_Amount_Positive", "\"Amount\" > 0");
                    table.CheckConstraint("CK_RecurringTransactions_DateRange", "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
                    table.CheckConstraint("CK_RecurringTransactions_Frequency_Valid", "\"Frequency\" IN ('Daily', 'Weekly', 'Monthly')");
                    table.CheckConstraint("CK_RecurringTransactions_NextDate", "(\"Status\" IN ('Active', 'Paused') AND \"NextOccurrenceDate\" IS NOT NULL AND \"NextOccurrenceDate\" >= \"StartDate\" AND (\"EndDate\" IS NULL OR \"NextOccurrenceDate\" <= \"EndDate\") AND (\"LastResolvedOccurrence\" IS NULL OR \"NextOccurrenceDate\" > \"LastResolvedOccurrence\")) OR (\"Status\" IN ('Completed', 'Cancelled') AND \"NextOccurrenceDate\" IS NULL)");
                    table.CheckConstraint("CK_RecurringTransactions_ResolvedDate", "\"LastGeneratedOccurrence\" IS NULL OR (\"LastResolvedOccurrence\" IS NOT NULL AND \"LastGeneratedOccurrence\" <= \"LastResolvedOccurrence\")");
                    table.CheckConstraint("CK_RecurringTransactions_Status_Valid", "\"Status\" IN ('Active', 'Paused', 'Completed', 'Cancelled')");
                    table.CheckConstraint("CK_RecurringTransactions_Type_Valid", "\"Type\" IN ('Income', 'Expense')");
                    table.ForeignKey(
                        name: "FK_RecurringTransactions_Accounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecurringTransactions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecurringTransactions_Categories_UserId_CategoryId",
                        columns: x => new { x.UserId, x.CategoryId },
                        principalTable: "Categories",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_RecurringTransactionId_RecurringOccurre~",
                table: "Transactions",
                columns: new[] { "UserId", "RecurringTransactionId", "RecurringOccurrenceDate" },
                unique: true,
                filter: "\"RecurringTransactionId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_RecurringSource",
                table: "Transactions",
                sql: "(\"RecurringTransactionId\" IS NULL AND \"RecurringOccurrenceDate\" IS NULL) OR (\"RecurringTransactionId\" IS NOT NULL AND \"RecurringOccurrenceDate\" IS NOT NULL AND \"ImportBatchId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_Status_NextOccurrenceDate",
                table: "RecurringTransactions",
                columns: new[] { "Status", "NextOccurrenceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_UserId_AccountId",
                table: "RecurringTransactions",
                columns: new[] { "UserId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_UserId_CategoryId",
                table: "RecurringTransactions",
                columns: new[] { "UserId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_UserId_Status_NextOccurrenceDate",
                table: "RecurringTransactions",
                columns: new[] { "UserId", "Status", "NextOccurrenceDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_RecurringTransactions_UserId_RecurringTransact~",
                table: "Transactions",
                columns: new[] { "UserId", "RecurringTransactionId" },
                principalTable: "RecurringTransactions",
                principalColumns: new[] { "UserId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_RecurringTransactions_UserId_RecurringTransact~",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "RecurringTransactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_RecurringTransactionId_RecurringOccurre~",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_RecurringSource",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RecurringOccurrenceDate",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RecurringTransactionId",
                table: "Transactions");
        }
    }
}
