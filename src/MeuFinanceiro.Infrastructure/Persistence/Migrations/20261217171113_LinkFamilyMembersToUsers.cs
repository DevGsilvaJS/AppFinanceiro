using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeuFinanceiro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkFamilyMembersToUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM \"FamilyMembers\";");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_UserId_NameKey",
                table: "FamilyMembers");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "FamilyMembers");

            migrationBuilder.DropColumn(
                name: "NameKey",
                table: "FamilyMembers");

            migrationBuilder.AddColumn<Guid>(
                name: "PrincipalUserId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MemberUserId",
                table: "FamilyMembers",
                type: "uuid",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_Users_PrincipalUserId",
                table: "Users",
                column: "PrincipalUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_PrincipalIsAnotherUser",
                table: "Users",
                sql: "\"PrincipalUserId\" IS NULL OR \"PrincipalUserId\" <> \"Id\"");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_MemberUserId",
                table: "FamilyMembers",
                column: "MemberUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_UserId",
                table: "FamilyMembers",
                column: "UserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FamilyMembers_DistinctUsers",
                table: "FamilyMembers",
                sql: "\"UserId\" <> \"MemberUserId\"");

            migrationBuilder.AddForeignKey(
                name: "FK_FamilyMembers_Users_MemberUserId",
                table: "FamilyMembers",
                column: "MemberUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Users_PrincipalUserId",
                table: "Users",
                column: "PrincipalUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FamilyMembers_Users_MemberUserId",
                table: "FamilyMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Users_PrincipalUserId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_PrincipalUserId",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_PrincipalIsAnotherUser",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_MemberUserId",
                table: "FamilyMembers");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_UserId",
                table: "FamilyMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FamilyMembers_DistinctUsers",
                table: "FamilyMembers");

            migrationBuilder.DropColumn(
                name: "PrincipalUserId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MemberUserId",
                table: "FamilyMembers");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "FamilyMembers",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameKey",
                table: "FamilyMembers",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_UserId_NameKey",
                table: "FamilyMembers",
                columns: new[] { "UserId", "NameKey" },
                unique: true);
        }
    }
}
