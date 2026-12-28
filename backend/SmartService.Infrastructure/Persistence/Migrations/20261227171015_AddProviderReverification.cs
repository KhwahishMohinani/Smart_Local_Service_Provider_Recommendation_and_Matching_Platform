using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderReverification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResubmission",
                table: "ProviderProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ProfileVersion",
                table: "ProviderProfiles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "ProviderProfiles",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAtUtc",
                table: "ProviderProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProviderProfileRevisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProviderId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    BusinessName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    RateCardAcceptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdentityDocumentType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IdentityDocumentNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IdentityDocumentFileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdentityDocumentContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdentityDocumentStoredName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderProfileRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderProfileRevisions_ProviderProfiles_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "ProviderProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProviderVerificationEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProviderId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsRevision = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderVerificationEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderVerificationEvents_ProviderProfiles_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "ProviderProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProviderRevisionCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RevisionId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    ExperienceYears = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderRevisionCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderRevisionCategories_ProviderProfileRevisions_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "ProviderProfileRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProviderRevisionCategories_ServiceCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "ServiceCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProviderRevisionServices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RevisionId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    IndicativePrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderRevisionServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderRevisionServices_ProviderProfileRevisions_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "ProviderProfileRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProviderRevisionServices_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderProfileRevisions_ProviderId",
                table: "ProviderProfileRevisions",
                column: "ProviderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderRevisionCategories_CategoryId",
                table: "ProviderRevisionCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderRevisionCategories_RevisionId_CategoryId",
                table: "ProviderRevisionCategories",
                columns: new[] { "RevisionId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderRevisionServices_RevisionId_ServiceId",
                table: "ProviderRevisionServices",
                columns: new[] { "RevisionId", "ServiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderRevisionServices_ServiceId",
                table: "ProviderRevisionServices",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderVerificationEvents_ProviderId",
                table: "ProviderVerificationEvents",
                column: "ProviderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProviderRevisionCategories");

            migrationBuilder.DropTable(
                name: "ProviderRevisionServices");

            migrationBuilder.DropTable(
                name: "ProviderVerificationEvents");

            migrationBuilder.DropTable(
                name: "ProviderProfileRevisions");

            migrationBuilder.DropColumn(
                name: "IsResubmission",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "ProfileVersion",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "ProviderProfiles");

            migrationBuilder.DropColumn(
                name: "SubmittedAtUtc",
                table: "ProviderProfiles");
        }
    }
}
