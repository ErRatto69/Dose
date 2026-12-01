using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dose.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPartyModeCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_drinks_Name",
                table: "drinks");

            migrationBuilder.AddColumn<Guid>(
                name: "PartyId",
                table: "drinks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "parties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    HostUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    InviteCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ScheduledStartUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastActivityAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    MaxParticipants = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parties_users_HostUserId",
                        column: x => x.HostUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "party_featured_drinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DrinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayOrder = table.Column<short>(type: "smallint", nullable: false),
                    CuratedNote = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: true),
                    AddedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_featured_drinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_featured_drinks_drinks_DrinkId",
                        column: x => x.DrinkId,
                        principalTable: "drinks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_party_featured_drinks_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "party_participants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ShareSafetyStatusWithBartender = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    JoinedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LeftAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_participants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_participants_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_party_participants_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_drinks_Name",
                table: "drinks",
                column: "Name",
                unique: true,
                filter: "\"PartyId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_drinks_PartyId",
                table: "drinks",
                column: "PartyId",
                filter: "\"PartyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_drinks_PartyId_Name",
                table: "drinks",
                columns: new[] { "PartyId", "Name" },
                unique: true,
                filter: "\"PartyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_parties_HostUserId_Status",
                table: "parties",
                columns: new[] { "HostUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_parties_InviteCode",
                table: "parties",
                column: "InviteCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parties_Status_LastActivityAtUtc",
                table: "parties",
                columns: new[] { "Status", "LastActivityAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_parties_Status_ScheduledStartUtc",
                table: "parties",
                columns: new[] { "Status", "ScheduledStartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_party_featured_drinks_DrinkId",
                table: "party_featured_drinks",
                column: "DrinkId");

            migrationBuilder.CreateIndex(
                name: "IX_party_featured_drinks_PartyId_DisplayOrder",
                table: "party_featured_drinks",
                columns: new[] { "PartyId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_party_featured_drinks_PartyId_DrinkId",
                table: "party_featured_drinks",
                columns: new[] { "PartyId", "DrinkId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_party_participants_PartyId_UserId",
                table: "party_participants",
                columns: new[] { "PartyId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_party_participants_UserId_Status",
                table: "party_participants",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_drinks_parties_PartyId",
                table: "drinks",
                column: "PartyId",
                principalTable: "parties",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_drinks_parties_PartyId",
                table: "drinks");

            migrationBuilder.DropTable(
                name: "party_featured_drinks");

            migrationBuilder.DropTable(
                name: "party_participants");

            migrationBuilder.DropTable(
                name: "parties");

            migrationBuilder.DropIndex(
                name: "IX_drinks_Name",
                table: "drinks");

            migrationBuilder.DropIndex(
                name: "IX_drinks_PartyId",
                table: "drinks");

            migrationBuilder.DropIndex(
                name: "IX_drinks_PartyId_Name",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "PartyId",
                table: "drinks");

            migrationBuilder.CreateIndex(
                name: "IX_drinks_Name",
                table: "drinks",
                column: "Name",
                unique: true);
        }
    }
}
