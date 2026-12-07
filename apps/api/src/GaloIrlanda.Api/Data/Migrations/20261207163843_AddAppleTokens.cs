using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppleTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "apple_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_id = table.Column<string>(type: "character varying(155)", maxLength: 155, nullable: false),
                    refresh_token = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_apple_tokens", x => new { x.user_id, x.client_id });
                    table.ForeignKey(
                        name: "fk_apple_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "apple_tokens");
        }
    }
}
