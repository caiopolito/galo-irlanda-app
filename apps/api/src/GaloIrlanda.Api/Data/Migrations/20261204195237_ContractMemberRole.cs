using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ContractMemberRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles");

            // Quem tiver os dois nomes fica com um só (a chave é usuário + papel).
            migrationBuilder.Sql("""
                DELETE FROM user_roles AS old
                WHERE old.role = 'socio'
                  AND EXISTS (SELECT 1 FROM user_roles AS new WHERE new.user_id = old.user_id AND new.role = 'member');
                UPDATE user_roles SET role = 'member' WHERE role = 'socio';
                """);

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles",
                sql: "role IN ('admin', 'editor', 'member')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_roles_role",
                table: "user_roles",
                sql: "role IN ('admin', 'editor', 'member', 'socio')");
        }
    }
}
