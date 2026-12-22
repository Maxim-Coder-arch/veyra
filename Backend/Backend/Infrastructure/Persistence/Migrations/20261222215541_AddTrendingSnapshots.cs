using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrendingSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TrendingSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AsOfUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ViewsAvailableSinceUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SubscriptionsAvailableSinceUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrendingSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TrendingEntries",
                columns: table => new
                {
                    SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodHours = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Score = table.Column<double>(type: "double precision", nullable: false),
                    CurrentViews = table.Column<long>(type: "bigint", nullable: false),
                    PreviousViews = table.Column<long>(type: "bigint", nullable: false),
                    Commenters = table.Column<long>(type: "bigint", nullable: true),
                    RepeatSignal = table.Column<double>(type: "double precision", nullable: true),
                    NetSubscribers = table.Column<long>(type: "bigint", nullable: true),
                    StartingSubscribers = table.Column<long>(type: "bigint", nullable: true),
                    ActivePublications = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrendingEntries", x => new { x.SnapshotId, x.PeriodHours, x.Type, x.Position });
                    table.ForeignKey(
                        name: "FK_TrendingEntries_TrendingSnapshots_SnapshotId",
                        column: x => x.SnapshotId,
                        principalTable: "TrendingSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_TrendingQualifiedAt",
                table: "VideoViews",
                column: "QualifiedAt",
                filter: "\"IsQualified\" AND \"QualifiedAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_TrendingCreatedAt",
                table: "Comments",
                column: "CreatedAt",
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_TrendingSnapshots_AsOfUtc",
                table: "TrendingSnapshots",
                column: "AsOfUtc",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TrendingEntries");

            migrationBuilder.DropTable(
                name: "TrendingSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_VideoViews_TrendingQualifiedAt",
                table: "VideoViews");

            migrationBuilder.DropIndex(
                name: "IX_Comments_TrendingCreatedAt",
                table: "Comments");
        }
    }
}
