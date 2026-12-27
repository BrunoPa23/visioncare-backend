using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisionCareCore.Shared.Infrastructure.Persistence.EFC.Migrations
{
    /// <inheritdoc />
    public partial class RelacionRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuthUsersRefreshTokens_AuthUsers_AuthUserId",
                table: "AuthUsersRefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_AuthUsersRefreshTokens_AuthUserId",
                table: "AuthUsersRefreshTokens");

            migrationBuilder.DropColumn(
                name: "AuthUserId",
                table: "AuthUsersRefreshTokens");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AuthUserId",
                table: "AuthUsersRefreshTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsersRefreshTokens_AuthUserId",
                table: "AuthUsersRefreshTokens",
                column: "AuthUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuthUsersRefreshTokens_AuthUsers_AuthUserId",
                table: "AuthUsersRefreshTokens",
                column: "AuthUserId",
                principalTable: "AuthUsers",
                principalColumn: "Id");
        }
    }
}
