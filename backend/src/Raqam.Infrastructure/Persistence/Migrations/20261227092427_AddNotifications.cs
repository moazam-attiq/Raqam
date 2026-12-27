using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Raqam.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotificationPreferences",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BudgetWarningEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    BudgetWarningPercent = table.Column<int>(type: "integer", nullable: false),
                    BudgetLimitEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    RecurringUpcomingEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    RecurringLeadDays = table.Column<int>(type: "integer", nullable: false),
                    DebtDueEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    DebtLeadDays = table.Column<int>(type: "integer", nullable: false),
                    DebtOverdueEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    SavingsMilestoneEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    SavingsMilestonePercent = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationPreferences", x => x.UserId);
                    table.CheckConstraint("CK_NotificationPreferences_BudgetPercent", "\"BudgetWarningPercent\" BETWEEN 1 AND 99");
                    table.CheckConstraint("CK_NotificationPreferences_DebtDays", "\"DebtLeadDays\" BETWEEN 0 AND 30");
                    table.CheckConstraint("CK_NotificationPreferences_RecurringDays", "\"RecurringLeadDays\" BETWEEN 0 AND 30");
                    table.CheckConstraint("CK_NotificationPreferences_SavingsPercent", "\"SavingsMilestonePercent\" BETWEEN 1 AND 99");
                    table.CheckConstraint("CK_NotificationPreferences_Time", "\"UpdatedAtUtc\" >= \"CreatedAtUtc\"");
                    table.ForeignKey(
                        name: "FK_NotificationPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Message = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: false),
                    RelatedEntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeduplicationKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReadAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.CheckConstraint("CK_Notifications_ReadTime", "\"ReadAtUtc\" IS NULL OR \"ReadAtUtc\" >= \"CreatedAtUtc\"");
                    table.CheckConstraint("CK_Notifications_RelatedEntity", "\"RelatedEntityId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_Notifications_Type", "\"Type\" IN ('BudgetWarning', 'BudgetLimit', 'RecurringUpcoming', 'DebtDue', 'DebtOverdue', 'SavingsMilestone')");
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_CreatedAtUtc_Id",
                table: "Notifications",
                columns: new[] { "UserId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_DeduplicationKey",
                table: "Notifications",
                columns: new[] { "UserId", "DeduplicationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_ReadAtUtc_CreatedAtUtc",
                table: "Notifications",
                columns: new[] { "UserId", "ReadAtUtc", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationPreferences");

            migrationBuilder.DropTable(
                name: "Notifications");
        }
    }
}
