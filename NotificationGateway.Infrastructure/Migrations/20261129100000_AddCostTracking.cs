using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NotificationGateway.Infrastructure.Migrations
{
    /// <summary>
    /// Cost tracking: a price snapshot on every accepted attempt (units, unit cost, cost, currency) and an optional
    /// negotiated price per provider configuration.
    /// </summary>
    public partial class AddCostTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BillableUnits",
                table: "NotificationDeliveryAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                table: "NotificationDeliveryAttempts",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostCurrency",
                table: "NotificationDeliveryAttempts",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "NotificationDeliveryAttempts",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostCurrency",
                table: "TenantProviderConfigurations",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostPerMessage",
                table: "TenantProviderConfigurations",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "BillableUnits", table: "NotificationDeliveryAttempts");
            migrationBuilder.DropColumn(name: "Cost", table: "NotificationDeliveryAttempts");
            migrationBuilder.DropColumn(name: "CostCurrency", table: "NotificationDeliveryAttempts");
            migrationBuilder.DropColumn(name: "UnitCost", table: "NotificationDeliveryAttempts");
            migrationBuilder.DropColumn(name: "CostCurrency", table: "TenantProviderConfigurations");
            migrationBuilder.DropColumn(name: "CostPerMessage", table: "TenantProviderConfigurations");
        }
    }
}
