using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandMemberRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles",
                sql: "role IN ('admin', 'editor', 'member', 'socio')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles");

            // A regra antiga não conhece 'member': devolve o nome anterior antes de restaurá-la.
            migrationBuilder.Sql("UPDATE user_roles SET role = 'socio' WHERE role = 'member';");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles",
                sql: "role IN ('admin', 'editor', 'socio')");
        }
    }
}
