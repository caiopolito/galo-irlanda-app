using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipPlansAndKitOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "billing_interval",
                table: "subscriptions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                // Só existia a mensal; o padrão também cobre a versão anterior da API durante o deploy.
                defaultValue: "month");

            migrationBuilder.AddColumn<string>(
                name: "kit_contents",
                table: "site_settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kit_delivery_info",
                table: "site_settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "kit_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stripe_checkout_session_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    purchased_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kit_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_kit_orders_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_kit_orders_users_delivered_by",
                        column: x => x.delivered_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_kit_orders_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_kit_orders_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_subscriptions_billing_interval",
                table: "subscriptions",
                sql: "billing_interval IN ('month', 'year')");

            migrationBuilder.CreateIndex(
                name: "ix_kit_orders_created_by",
                table: "kit_orders",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_kit_orders_delivered_by",
                table: "kit_orders",
                column: "delivered_by");

            migrationBuilder.CreateIndex(
                name: "ix_kit_orders_stripe_checkout_session_id",
                table: "kit_orders",
                column: "stripe_checkout_session_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_kit_orders_updated_by",
                table: "kit_orders",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_kit_orders_user_id",
                table: "kit_orders",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kit_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_subscriptions_billing_interval",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "billing_interval",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "kit_contents",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "kit_delivery_info",
                table: "site_settings");
        }
    }
}
