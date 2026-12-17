using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeuFinanceiro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddThirdParties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ThirdPartyId",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ThirdParties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NameKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThirdParties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThirdParties_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ThirdPartyId",
                table: "Transactions",
                column: "ThirdPartyId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_ThirdParty",
                table: "Transactions",
                sql: "\"ThirdPartyId\" IS NULL OR \"CreditCardId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdParties_UserId_NameKey",
                table: "ThirdParties",
                columns: new[] { "UserId", "NameKey" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_ThirdParties_ThirdPartyId",
                table: "Transactions",
                column: "ThirdPartyId",
                principalTable: "ThirdParties",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_ThirdParties_ThirdPartyId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "ThirdParties");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_ThirdPartyId",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_ThirdParty",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ThirdPartyId",
                table: "Transactions");
        }
    }
}
