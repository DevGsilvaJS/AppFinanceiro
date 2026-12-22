using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeuFinanceiro.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCreditCardBillingSchedule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int?>(
            name: "PriorClosingDay",
            table: "CreditCards",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int?>(
            name: "PriorDueDay",
            table: "CreditCards",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int?>(
            name: "ScheduleEffectiveMonth",
            table: "CreditCards",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int?>(
            name: "ScheduleEffectiveYear",
            table: "CreditCards",
            type: "integer",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PriorClosingDay", table: "CreditCards");
        migrationBuilder.DropColumn(name: "PriorDueDay", table: "CreditCards");
        migrationBuilder.DropColumn(name: "ScheduleEffectiveMonth", table: "CreditCards");
        migrationBuilder.DropColumn(name: "ScheduleEffectiveYear", table: "CreditCards");
    }
}