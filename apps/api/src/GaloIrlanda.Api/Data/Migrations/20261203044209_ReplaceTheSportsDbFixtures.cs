using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GaloIrlanda.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceTheSportsDbFixtures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Os jogos agora vêm da ESPN (ids "espn:..."). Os do TheSportsDB que nenhum evento usa são
            // refeitos pelo próximo sync; os ligados a um evento ficam até o admin soltar e ligar de novo.
            migrationBuilder.Sql("""
                DELETE FROM fixtures f
                WHERE f.external_id LIKE 'tsdb:%'
                  AND NOT EXISTS (SELECT 1 FROM events e WHERE e.fixture_id = f.id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Só apagou cópia de uma fonte externa; nada a desfazer.
        }
    }
}
