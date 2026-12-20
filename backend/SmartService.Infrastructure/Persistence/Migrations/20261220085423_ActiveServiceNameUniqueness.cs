using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ActiveServiceNameUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Services_CategoryId_Name",
                table: "Services");

            migrationBuilder.CreateIndex(
                name: "IX_Services_CategoryId_Name",
                table: "Services",
                columns: new[] { "CategoryId", "Name" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Services_CategoryId_Name",
                table: "Services");

            migrationBuilder.CreateIndex(
                name: "IX_Services_CategoryId_Name",
                table: "Services",
                columns: new[] { "CategoryId", "Name" },
                unique: true);
        }
    }
}
