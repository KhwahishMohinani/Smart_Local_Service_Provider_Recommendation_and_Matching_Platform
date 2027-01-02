using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStructuredAddresses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ServiceRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "ServiceRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Building",
                table: "ServiceRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "ServiceRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "ServiceRequests",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "India");

            migrationBuilder.AddColumn<string>(
                name: "Landmark",
                table: "ServiceRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PinCode",
                table: "ServiceRequests",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Road",
                table: "ServiceRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "ServiceRequests",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ProviderProfiles",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Building",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "ProviderProfiles",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "India");

            migrationBuilder.AddColumn<string>(
                name: "Landmark",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PinCode",
                table: "ProviderProfiles",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Road",
                table: "ProviderProfiles",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "ProviderProfiles",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ProviderProfileRevisions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "ProviderProfileRevisions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Building",
                table: "ProviderProfileRevisions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "ProviderProfileRevisions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "ProviderProfileRevisions",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "India");

            migrationBuilder.AddColumn<string>(
                name: "Landmark",
                table: "ProviderProfileRevisions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PinCode",
                table: "ProviderProfileRevisions",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Road",
                table: "ProviderProfileRevisions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "ProviderProfileRevisions",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Area",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "Building",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "City",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "Landmark",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PinCode",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "Road",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "State",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "Building",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "City",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "Landmark",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "PinCode",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "Road",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "State",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "Building",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "City",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "Landmark",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "PinCode",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "Road",
                table: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "State",
                table: "ProviderProfileRevisions");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ServiceRequests",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ProviderProfiles",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "ProviderProfileRevisions",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);
        }
    }
}
