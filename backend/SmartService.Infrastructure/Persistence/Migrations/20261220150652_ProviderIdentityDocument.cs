using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProviderIdentityDocument : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentityDocumentContentType",
                table: "ProviderProfiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityDocumentFileName",
                table: "ProviderProfiles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityDocumentNumber",
                table: "ProviderProfiles",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityDocumentStoredName",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityDocumentType",
                table: "ProviderProfiles",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdentityDocumentContentType",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityDocumentFileName",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityDocumentNumber",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityDocumentStoredName",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityDocumentType",
                table: "ProviderProfiles");
        }
    }
}
