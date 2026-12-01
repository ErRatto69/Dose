using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dose.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPartyOrdersKds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "party_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DrinkId = table.Column<Guid>(type: "uuid", nullable: true),
                    DrinkNameSnapshot = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    DrinkImageUrlSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AssignedBartenderUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AutoLoggedDrinkLogId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_orders_drink_logs_AutoLoggedDrinkLogId",
                        column: x => x.AutoLoggedDrinkLogId,
                        principalTable: "drink_logs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_party_orders_drinks_DrinkId",
                        column: x => x.DrinkId,
                        principalTable: "drinks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_party_orders_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_party_orders_users_GuestUserId",
                        column: x => x.GuestUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_party_orders_AutoLoggedDrinkLogId",
                table: "party_orders",
                column: "AutoLoggedDrinkLogId",
                unique: true,
                filter: "\"AutoLoggedDrinkLogId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_party_orders_DrinkId",
                table: "party_orders",
                column: "DrinkId");

            migrationBuilder.CreateIndex(
                name: "IX_party_orders_GuestUserId_PartyId",
                table: "party_orders",
                columns: new[] { "GuestUserId", "PartyId" });

            migrationBuilder.CreateIndex(
                name: "IX_party_orders_PartyId_Status_CreatedAt",
                table: "party_orders",
                columns: new[] { "PartyId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "party_orders");
        }
    }
}
