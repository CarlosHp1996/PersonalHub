using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssistantAPI.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPolymarketTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "polymarket_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    market_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    asset_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    outcome = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    original_size = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    size_matched = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                    order_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    expiration = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_polymarket_orders", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "polymarket_positions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    market_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    market_question = table.Column<string>(type: "text", nullable: false),
                    asset_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    outcome = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    size = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    avg_price = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                    current_price = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: true),
                    unrealized_pnl = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    snapshotted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_polymarket_positions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "polymarket_trades",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trade_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    market_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    asset_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    size = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                    fee_rate_bps = table.Column<int>(type: "integer", nullable: false),
                    outcome = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    trader_side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    transaction_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    matched_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_polymarket_trades", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_polymarket_orders_order_id",
                table: "polymarket_orders",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_polymarket_orders_status",
                table: "polymarket_orders",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_polymarket_positions_status_snapshotted_at",
                table: "polymarket_positions",
                columns: new[] { "status", "snapshotted_at" });

            migrationBuilder.CreateIndex(
                name: "IX_polymarket_trades_matched_at",
                table: "polymarket_trades",
                column: "matched_at");

            migrationBuilder.CreateIndex(
                name: "IX_polymarket_trades_trade_id",
                table: "polymarket_trades",
                column: "trade_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "polymarket_orders");

            migrationBuilder.DropTable(
                name: "polymarket_positions");

            migrationBuilder.DropTable(
                name: "polymarket_trades");
        }
    }
}
