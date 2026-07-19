using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceMarketplace.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingNoteAndApprovalWindow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "request_approval_window_hours",
                table: "platform_settings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "customer_note",
                table: "bookings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            // Backfill the existing settings singleton — the C# default (24) only applies to new
            // rows, and a 0-hour approval window would expire requests instantly.
            migrationBuilder.Sql(
                "UPDATE platform_settings SET request_approval_window_hours = 24 WHERE request_approval_window_hours = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "request_approval_window_hours",
                table: "platform_settings");

            migrationBuilder.DropColumn(
                name: "customer_note",
                table: "bookings");
        }
    }
}
