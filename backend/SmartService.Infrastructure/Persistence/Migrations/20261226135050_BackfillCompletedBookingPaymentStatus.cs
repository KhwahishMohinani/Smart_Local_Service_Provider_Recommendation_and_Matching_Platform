using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillCompletedBookingPaymentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Jobs completed before payment tracking existed should not suddenly block customers.
            migrationBuilder.Sql(
                """
                UPDATE Bookings
                SET PaymentStatus = N'Paid',
                    PaidAtUtc = COALESCE(PaidAtUtc, UpdatedAtUtc)
                WHERE Status = N'Completed' AND PaymentStatus IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
