using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFixtures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "fixture_id",
                table: "events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "fixtures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_id = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    opponent = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    is_home = table.Column<bool>(type: "boolean", nullable: false),
                    competition = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    round = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fixtures", x => x.id);
                    table.CheckConstraint("ck_fixtures_status", "status IN ('scheduled', 'postponed', 'cancelled', 'finished')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_events_fixture_id",
                table: "events",
                column: "fixture_id",
                unique: true,
                filter: "fixture_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_fixtures_external_id",
                table: "fixtures",
                column: "external_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fixtures_starts_at",
                table: "fixtures",
                column: "starts_at");

            migrationBuilder.AddForeignKey(
                name: "fk_events_fixtures_fixture_id",
                table: "events",
                column: "fixture_id",
                principalTable: "fixtures",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_events_fixtures_fixture_id",
                table: "events");

            migrationBuilder.DropTable(
                name: "fixtures");

            migrationBuilder.DropIndex(
                name: "ix_events_fixture_id",
                table: "events");

            migrationBuilder.DropColumn(
                name: "fixture_id",
                table: "events");
        }
    }
}
