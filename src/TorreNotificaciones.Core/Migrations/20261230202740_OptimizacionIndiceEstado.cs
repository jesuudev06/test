using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TorreNotificaciones.Core.Migrations
{
    /// <inheritdoc />
    public partial class OptimizacionIndiceEstado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ColaMensajes_Estado",
                table: "ColaMensajes",
                column: "Estado");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ColaMensajes_Estado",
                table: "ColaMensajes");
        }
    }
}
