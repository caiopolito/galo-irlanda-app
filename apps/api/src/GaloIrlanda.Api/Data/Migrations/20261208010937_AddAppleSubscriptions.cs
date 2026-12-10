using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppleSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "stripe_subscription_id",
                table: "subscriptions",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "stripe_customer_id",
                table: "subscriptions",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "apple_original_transaction_id",
                table: "subscriptions",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store",
                table: "subscriptions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "stripe");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_apple_original_transaction_id",
                table: "subscriptions",
                column: "apple_original_transaction_id",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_subscriptions_store",
                table: "subscriptions",
                sql: "store IN ('stripe', 'apple')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_subscriptions_store_ids",
                table: "subscriptions",
                sql: "(store = 'stripe' AND stripe_customer_id IS NOT NULL AND stripe_subscription_id IS NOT NULL) OR (store = 'apple' AND apple_original_transaction_id IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_subscriptions_apple_original_transaction_id",
                table: "subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_subscriptions_store",
                table: "subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_subscriptions_store_ids",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "apple_original_transaction_id",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "store",
                table: "subscriptions");

            migrationBuilder.AlterColumn<string>(
                name: "stripe_subscription_id",
                table: "subscriptions",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "stripe_customer_id",
                table: "subscriptions",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
