using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountProfilesAndNewsletter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "city_code",
                table: "users",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "full_name",
                table: "users",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "newsletter_consented_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "users",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "city_code",
                table: "members",
                type: "char(3)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "char(3)");

            migrationBuilder.CreateTable(
                name: "newsletter_subscribers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "citext", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    consented_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_newsletter_subscribers", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_city_code",
                table: "users",
                column: "city_code");

            migrationBuilder.CreateIndex(
                name: "ix_newsletter_subscribers_email",
                table: "newsletter_subscribers",
                column: "email",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_users_cities_city_code",
                table: "users",
                column: "city_code",
                principalTable: "cities",
                principalColumn: "code",
                onDelete: ReferentialAction.Restrict);

            // Primeira etapa da mudança do perfil para o usuário (ADR 0026): copia o que os sócios já informaram.
            migrationBuilder.Sql("""
                UPDATE users u
                SET full_name = m.full_name, phone = m.phone, city_code = m.city_code
                FROM members m
                WHERE m.user_id = u.id AND u.status <> 'erased';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_cities_city_code",
                table: "users");

            migrationBuilder.DropTable(
                name: "newsletter_subscribers");

            migrationBuilder.DropIndex(
                name: "ix_users_city_code",
                table: "users");

            migrationBuilder.DropColumn(
                name: "city_code",
                table: "users");

            migrationBuilder.DropColumn(
                name: "full_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "newsletter_consented_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "users");

            migrationBuilder.AlterColumn<string>(
                name: "city_code",
                table: "members",
                type: "char(3)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "char(3)",
                oldNullable: true);
        }
    }
}
