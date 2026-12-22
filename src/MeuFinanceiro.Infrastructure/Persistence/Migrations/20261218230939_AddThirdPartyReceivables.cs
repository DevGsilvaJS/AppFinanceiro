using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeuFinanceiro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddThirdPartyReceivables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DefaultReceivingAccountId",
                table: "ThirdParties",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ThirdPartyReceivables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ThirdPartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AmountDue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountReceived = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThirdPartyReceivables", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivables_ThirdParties_ThirdPartyId",
                        column: x => x.ThirdPartyId,
                        principalTable: "ThirdParties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivables_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivables_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThirdPartyReceivablePayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivableId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IncomeTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThirdPartyReceivablePayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivablePayments_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivablePayments_ThirdPartyReceivables_Receivab~",
                        column: x => x.ReceivableId,
                        principalTable: "ThirdPartyReceivables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivablePayments_Transactions_IncomeTransaction~",
                        column: x => x.IncomeTransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThirdPartyReceivablePayments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThirdParties_DefaultReceivingAccountId",
                table: "ThirdParties",
                column: "DefaultReceivingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivablePayments_AccountId",
                table: "ThirdPartyReceivablePayments",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivablePayments_IncomeTransactionId",
                table: "ThirdPartyReceivablePayments",
                column: "IncomeTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivablePayments_ReceivableId",
                table: "ThirdPartyReceivablePayments",
                column: "ReceivableId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivablePayments_UserId",
                table: "ThirdPartyReceivablePayments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivables_ThirdPartyId",
                table: "ThirdPartyReceivables",
                column: "ThirdPartyId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivables_TransactionId",
                table: "ThirdPartyReceivables",
                column: "TransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyReceivables_UserId",
                table: "ThirdPartyReceivables",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThirdParties_Accounts_DefaultReceivingAccountId",
                table: "ThirdParties",
                column: "DefaultReceivingAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.Sql(
                """
                INSERT INTO "ThirdPartyReceivables" ("Id", "UserId", "TransactionId", "ThirdPartyId", "AmountDue", "AmountReceived", "Status", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), t."UserId", t."Id", t."ThirdPartyId", t."Amount", 0, 'Pending', NOW() AT TIME ZONE 'UTC', NOW() AT TIME ZONE 'UTC'
                FROM "Transactions" t
                WHERE t."ThirdPartyId" IS NOT NULL
                  AND t."CreditCardId" IS NOT NULL
                  AND t."Status" <> 'Cancelled';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThirdParties_Accounts_DefaultReceivingAccountId",
                table: "ThirdParties");

            migrationBuilder.DropTable(
                name: "ThirdPartyReceivablePayments");

            migrationBuilder.DropTable(
                name: "ThirdPartyReceivables");

            migrationBuilder.DropIndex(
                name: "IX_ThirdParties_DefaultReceivingAccountId",
                table: "ThirdParties");

            migrationBuilder.DropColumn(
                name: "DefaultReceivingAccountId",
                table: "ThirdParties");
        }
    }
}
