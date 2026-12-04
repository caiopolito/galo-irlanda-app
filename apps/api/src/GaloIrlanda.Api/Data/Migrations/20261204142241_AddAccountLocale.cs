using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountLocale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "locale",
                table: "users",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "locale",
                table: "signup_requests",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_locale",
                table: "users",
                sql: "locale IN ('pt-BR', 'en')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_signup_requests_locale",
                table: "signup_requests",
                sql: "locale IN ('pt-BR', 'en')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_locale",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_signup_requests_locale",
                table: "signup_requests");

            migrationBuilder.DropColumn(
                name: "locale",
                table: "users");

            migrationBuilder.DropColumn(
                name: "locale",
                table: "signup_requests");
        }
    }
}
