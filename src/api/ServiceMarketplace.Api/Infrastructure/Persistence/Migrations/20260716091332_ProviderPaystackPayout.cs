using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceMarketplace.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProviderPaystackPayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "charges_enabled",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "payouts_enabled",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "stripe_connected_account_id",
                table: "provider_profiles");

            migrationBuilder.AddColumn<string>(
                name: "account_name",
                table: "provider_profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "account_number_last4",
                table: "provider_profiles",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_code",
                table: "provider_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_name",
                table: "provider_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "paystack_recipient_code",
                table: "provider_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "account_name",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "account_number_last4",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "bank_code",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "bank_name",
                table: "provider_profiles");

            migrationBuilder.DropColumn(
                name: "paystack_recipient_code",
                table: "provider_profiles");

            migrationBuilder.AddColumn<bool>(
                name: "charges_enabled",
                table: "provider_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "payouts_enabled",
                table: "provider_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "stripe_connected_account_id",
                table: "provider_profiles",
                type: "text",
                nullable: true);
        }
    }
}
