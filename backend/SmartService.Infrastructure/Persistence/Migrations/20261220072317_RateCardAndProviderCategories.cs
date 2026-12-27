using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RateCardAndProviderCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CustomerPrice",
                table: "Services",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "KitDeduction",
                table: "Services",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "RateCardAcceptedAtUtc",
                table: "ProviderProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProviderCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProviderId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    ExperienceYears = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderCategories_ProviderProfiles_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "ProviderProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProviderCategories_ServiceCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "ServiceCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderCategories_CategoryId",
                table: "ProviderCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderCategories_ProviderId_CategoryId",
                table: "ProviderCategories",
                columns: new[] { "ProviderId", "CategoryId" },
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO ProviderCategories (ProviderId, CategoryId, ExperienceYears)
                SELECT DISTINCT offered.ProviderId, service.CategoryId, profile.ExperienceYears
                FROM ProviderServices AS offered
                INNER JOIN Services AS service ON service.Id = offered.ServiceId
                INNER JOIN ProviderProfiles AS profile ON profile.Id = offered.ProviderId
                WHERE offered.IsActive = 1;
                """);

            migrationBuilder.Sql(
                """
                UPDATE ProviderProfiles
                SET RateCardAcceptedAtUtc = SYSUTCDATETIME()
                WHERE RateCardAcceptedAtUtc IS NULL
                  AND EXISTS (
                      SELECT 1
                      FROM ProviderServices
                      WHERE ProviderServices.ProviderId = ProviderProfiles.Id
                        AND ProviderServices.IsActive = 1);
                """);

            migrationBuilder.DropColumn(
                name: "ExperienceYears",
                table: "ProviderProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExperienceYears",
                table: "ProviderProfiles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE profile
                SET ExperienceYears = ISNULL((
                    SELECT MAX(experience.ExperienceYears)
                    FROM ProviderCategories AS experience
                    WHERE experience.ProviderId = profile.Id), 0)
                FROM ProviderProfiles AS profile;
                """);

            migrationBuilder.DropTable(
                name: "ProviderCategories");

            migrationBuilder.DropColumn(
                name: "CustomerPrice",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "KitDeduction",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "RateCardAcceptedAtUtc",
                table: "ProviderProfiles");
        }
    }
}
