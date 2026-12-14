using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecurringExpenseId",
                schema: "finance",
                table: "expenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "RecurringOccurrenceOn",
                schema: "finance",
                table: "expenses",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "recurring_expenses",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByMemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", unicode: false, maxLength: 3, nullable: false),
                    Frequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AnchorDayOfMonth = table.Column<int>(type: "integer", nullable: false),
                    NextOccurrenceOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Merchant = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recurring_expenses", x => x.Id);
                    table.UniqueConstraint("AK_recurring_expenses_HouseholdId_Id", x => new { x.HouseholdId, x.Id });
                    table.CheckConstraint("ck_recurring_expenses_amount_positive", "\"amount_amount\" > 0");
                    table.CheckConstraint("ck_recurring_expenses_anchor_day", "\"AnchorDayOfMonth\" BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_recurring_expenses_dates", "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
                    table.ForeignKey(
                        name: "FK_recurring_expenses_categories_HouseholdId_CategoryId",
                        columns: x => new { x.HouseholdId, x.CategoryId },
                        principalSchema: "finance",
                        principalTable: "categories",
                        principalColumns: new[] { "HouseholdId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recurring_expenses_household_members_HouseholdId_CreatedByM~",
                        columns: x => new { x.HouseholdId, x.CreatedByMemberId },
                        principalSchema: "finance",
                        principalTable: "household_members",
                        principalColumns: new[] { "HouseholdId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recurring_expenses_households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalSchema: "finance",
                        principalTable: "households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_expenses_HouseholdId_RecurringExpenseId",
                schema: "finance",
                table: "expenses",
                columns: new[] { "HouseholdId", "RecurringExpenseId" });

            migrationBuilder.CreateIndex(
                name: "ux_expenses_recurring_schedule_occurrence",
                schema: "finance",
                table: "expenses",
                columns: new[] { "RecurringExpenseId", "RecurringOccurrenceOn" },
                unique: true,
                filter: "\"RecurringExpenseId\" IS NOT NULL AND \"RecurringOccurrenceOn\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_expenses_recurring_link_pair",
                schema: "finance",
                table: "expenses",
                sql: "(\"RecurringExpenseId\" IS NULL AND \"RecurringOccurrenceOn\" IS NULL) OR (\"RecurringExpenseId\" IS NOT NULL AND \"RecurringOccurrenceOn\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_recurring_expenses_HouseholdId_CategoryId",
                schema: "finance",
                table: "recurring_expenses",
                columns: new[] { "HouseholdId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_recurring_expenses_HouseholdId_CreatedByMemberId",
                schema: "finance",
                table: "recurring_expenses",
                columns: new[] { "HouseholdId", "CreatedByMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_recurring_expenses_HouseholdId_Status_NextOccurrenceOn",
                schema: "finance",
                table: "recurring_expenses",
                columns: new[] { "HouseholdId", "Status", "NextOccurrenceOn" });

            migrationBuilder.AddForeignKey(
                name: "FK_expenses_recurring_expenses_HouseholdId_RecurringExpenseId",
                schema: "finance",
                table: "expenses",
                columns: new[] { "HouseholdId", "RecurringExpenseId" },
                principalSchema: "finance",
                principalTable: "recurring_expenses",
                principalColumns: new[] { "HouseholdId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_expenses_recurring_expenses_HouseholdId_RecurringExpenseId",
                schema: "finance",
                table: "expenses");

            migrationBuilder.DropTable(
                name: "recurring_expenses",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "IX_expenses_HouseholdId_RecurringExpenseId",
                schema: "finance",
                table: "expenses");

            migrationBuilder.DropIndex(
                name: "ux_expenses_recurring_schedule_occurrence",
                schema: "finance",
                table: "expenses");

            migrationBuilder.DropCheckConstraint(
                name: "ck_expenses_recurring_link_pair",
                schema: "finance",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "RecurringExpenseId",
                schema: "finance",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "RecurringOccurrenceOn",
                schema: "finance",
                table: "expenses");
        }
    }
}
