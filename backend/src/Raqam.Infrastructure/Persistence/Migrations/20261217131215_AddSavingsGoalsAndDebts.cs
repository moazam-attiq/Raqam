using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Raqam.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSavingsGoalsAndDebts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_Shape",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_Type_Valid",
                table: "Transactions");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "Transactions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<Guid>(
                name: "DebtId",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DebtRepaymentId",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Debts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationMetadataFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Direction = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PersonName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OriginalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Debts", x => x.Id);
                    table.UniqueConstraint("AK_Debts_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Debts_Amount_Positive", "\"OriginalAmount\" > 0");
                    table.CheckConstraint("CK_Debts_Direction_Valid", "\"Direction\" IN ('Lent', 'Borrowed')");
                    table.CheckConstraint("CK_Debts_DueDate", "\"DueDate\" IS NULL OR \"DueDate\" >= \"TransactionDate\"");
                    table.CheckConstraint("CK_Debts_Request", "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_Debts_Revision", "\"Revision\" >= 0");
                    table.ForeignKey(
                        name: "FK_Debts_Accounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Debts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SavingsGoals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TargetDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavingsGoals", x => x.Id);
                    table.UniqueConstraint("AK_SavingsGoals_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_SavingsGoals_Revision", "\"Revision\" >= 0");
                    table.CheckConstraint("CK_SavingsGoals_Target_Positive", "\"TargetAmount\" > 0");
                    table.ForeignKey(
                        name: "FK_SavingsGoals_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DebtRepayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DebtId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RepaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DebtRepayments", x => x.Id);
                    table.UniqueConstraint("AK_DebtRepayments_UserId_DebtId_Id", x => new { x.UserId, x.DebtId, x.Id });
                    table.CheckConstraint("CK_DebtRepayments_Amount_Positive", "\"Amount\" > 0");
                    table.CheckConstraint("CK_DebtRepayments_Request", "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.ForeignKey(
                        name: "FK_DebtRepayments_Accounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DebtRepayments_Debts_UserId_DebtId",
                        columns: x => new { x.UserId, x.DebtId },
                        principalTable: "Debts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SavingsContributions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SavingsGoalId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ContributionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReversesContributionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavingsContributions", x => x.Id);
                    table.UniqueConstraint("AK_SavingsContributions_UserId_SavingsGoalId_Id", x => new { x.UserId, x.SavingsGoalId, x.Id });
                    table.CheckConstraint("CK_SavingsContributions_Amount_Positive", "\"Amount\" > 0");
                    table.CheckConstraint("CK_SavingsContributions_Kind_Shape", "(\"Kind\" = 'Contribution' AND \"ReversesContributionId\" IS NULL)\nOR (\"Kind\" = 'Reversal' AND \"ReversesContributionId\" IS NOT NULL AND \"ReversesContributionId\" <> \"Id\")");
                    table.CheckConstraint("CK_SavingsContributions_Request", "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.ForeignKey(
                        name: "FK_SavingsContributions_SavingsContributions_UserId_SavingsGoa~",
                        columns: x => new { x.UserId, x.SavingsGoalId, x.ReversesContributionId },
                        principalTable: "SavingsContributions",
                        principalColumns: new[] { "UserId", "SavingsGoalId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SavingsContributions_SavingsGoals_UserId_SavingsGoalId",
                        columns: x => new { x.UserId, x.SavingsGoalId },
                        principalTable: "SavingsGoals",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_DebtId",
                table: "Transactions",
                columns: new[] { "UserId", "DebtId" },
                unique: true,
                filter: "\"DebtId\" IS NOT NULL AND \"DebtRepaymentId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_DebtId_DebtRepaymentId",
                table: "Transactions",
                columns: new[] { "UserId", "DebtId", "DebtRepaymentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_DebtRepaymentId",
                table: "Transactions",
                columns: new[] { "UserId", "DebtRepaymentId" },
                unique: true,
                filter: "\"DebtRepaymentId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_DebtSource",
                table: "Transactions",
                sql: "(\"Type\" IN ('Income', 'Expense', 'Transfer') AND \"DebtId\" IS NULL AND \"DebtRepaymentId\" IS NULL)\nOR (\"Type\" IN ('DebtLent', 'DebtBorrowed') AND \"DebtId\" IS NOT NULL AND \"DebtRepaymentId\" IS NULL\n    AND \"ImportBatchId\" IS NULL AND \"RecurringTransactionId\" IS NULL AND \"RecurringOccurrenceDate\" IS NULL)\nOR (\"Type\" IN ('DebtRepaymentReceived', 'DebtRepaymentPaid') AND \"DebtId\" IS NOT NULL AND \"DebtRepaymentId\" IS NOT NULL\n    AND \"ImportBatchId\" IS NULL AND \"RecurringTransactionId\" IS NULL AND \"RecurringOccurrenceDate\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_Shape",
                table: "Transactions",
                sql: "(\"Type\" = 'Transfer' AND \"DestinationAccountId\" IS NOT NULL AND \"CategoryId\" IS NULL\n    AND \"DestinationAccountId\" <> \"SourceAccountId\")\nOR (\"Type\" IN ('Income', 'Expense') AND \"DestinationAccountId\" IS NULL AND \"CategoryId\" IS NOT NULL)\nOR (\"Type\" IN ('DebtLent', 'DebtBorrowed', 'DebtRepaymentReceived', 'DebtRepaymentPaid')\n    AND \"DestinationAccountId\" IS NULL AND \"CategoryId\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_Type_Valid",
                table: "Transactions",
                sql: "\"Type\" IN ('Income', 'Expense', 'Transfer', 'DebtLent', 'DebtBorrowed', 'DebtRepaymentReceived', 'DebtRepaymentPaid')");

            migrationBuilder.CreateIndex(
                name: "IX_DebtRepayments_UserId_AccountId",
                table: "DebtRepayments",
                columns: new[] { "UserId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_DebtRepayments_UserId_DebtId_RepaymentDate",
                table: "DebtRepayments",
                columns: new[] { "UserId", "DebtId", "RepaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DebtRepayments_UserId_DebtId_RequestId",
                table: "DebtRepayments",
                columns: new[] { "UserId", "DebtId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Debts_UserId_AccountId",
                table: "Debts",
                columns: new[] { "UserId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Debts_UserId_Direction_DueDate",
                table: "Debts",
                columns: new[] { "UserId", "Direction", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Debts_UserId_RequestId",
                table: "Debts",
                columns: new[] { "UserId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SavingsContributions_UserId_SavingsGoalId_ContributionDate",
                table: "SavingsContributions",
                columns: new[] { "UserId", "SavingsGoalId", "ContributionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SavingsContributions_UserId_SavingsGoalId_RequestId",
                table: "SavingsContributions",
                columns: new[] { "UserId", "SavingsGoalId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SavingsContributions_UserId_SavingsGoalId_ReversesContribut~",
                table: "SavingsContributions",
                columns: new[] { "UserId", "SavingsGoalId", "ReversesContributionId" },
                unique: true,
                filter: "\"ReversesContributionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SavingsGoals_UserId_IsArchived_TargetDate",
                table: "SavingsGoals",
                columns: new[] { "UserId", "IsArchived", "TargetDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_DebtRepayments_UserId_DebtId_DebtRepaymentId",
                table: "Transactions",
                columns: new[] { "UserId", "DebtId", "DebtRepaymentId" },
                principalTable: "DebtRepayments",
                principalColumns: new[] { "UserId", "DebtId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Debts_UserId_DebtId",
                table: "Transactions",
                columns: new[] { "UserId", "DebtId" },
                principalTable: "Debts",
                principalColumns: new[] { "UserId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Downgrading must never silently discard debt or savings history.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "Debts") OR EXISTS (SELECT 1 FROM "SavingsGoals")
                       OR EXISTS (SELECT 1 FROM "Transactions" WHERE "DebtId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot downgrade while savings goals or debts exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_DebtRepayments_UserId_DebtId_DebtRepaymentId",
                table: "Transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Debts_UserId_DebtId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "DebtRepayments");

            migrationBuilder.DropTable(
                name: "SavingsContributions");

            migrationBuilder.DropTable(
                name: "Debts");

            migrationBuilder.DropTable(
                name: "SavingsGoals");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_DebtId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_DebtId_DebtRepaymentId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_DebtRepaymentId",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_DebtSource",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_Shape",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_Type_Valid",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DebtId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DebtRepaymentId",
                table: "Transactions");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "Transactions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_Shape",
                table: "Transactions",
                sql: "(\"Type\" = 'Transfer' AND \"DestinationAccountId\" IS NOT NULL AND \"CategoryId\" IS NULL AND \"DestinationAccountId\" <> \"SourceAccountId\") OR (\"Type\" <> 'Transfer' AND \"DestinationAccountId\" IS NULL AND \"CategoryId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_Type_Valid",
                table: "Transactions",
                sql: "\"Type\" IN ('Income', 'Expense', 'Transfer')");
        }
    }
}
