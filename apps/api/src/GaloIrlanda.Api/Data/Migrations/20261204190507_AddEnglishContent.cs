using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "kit_contents_en",
                table: "site_settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kit_delivery_info_en",
                table: "site_settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_en",
                table: "polls",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "hand_note_en",
                table: "polls",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_en",
                table: "polls",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "label_en",
                table: "poll_options",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "text_en",
                table: "milestones",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "home_trip_en",
                table: "events",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_en",
                table: "events",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "venue_note_en",
                table: "events",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "blurb_en",
                table: "cities",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_en",
                table: "benefits",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "headline_en",
                table: "benefits",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_en",
                table: "benefits",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "kit_contents_en",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "kit_delivery_info_en",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "description_en",
                table: "polls");

            migrationBuilder.DropColumn(
                name: "hand_note_en",
                table: "polls");

            migrationBuilder.DropColumn(
                name: "title_en",
                table: "polls");

            migrationBuilder.DropColumn(
                name: "label_en",
                table: "poll_options");

            migrationBuilder.DropColumn(
                name: "text_en",
                table: "milestones");

            migrationBuilder.DropColumn(
                name: "home_trip_en",
                table: "events");

            migrationBuilder.DropColumn(
                name: "title_en",
                table: "events");

            migrationBuilder.DropColumn(
                name: "venue_note_en",
                table: "events");

            migrationBuilder.DropColumn(
                name: "blurb_en",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "description_en",
                table: "benefits");

            migrationBuilder.DropColumn(
                name: "headline_en",
                table: "benefits");

            migrationBuilder.DropColumn(
                name: "title_en",
                table: "benefits");
        }
    }
}
