using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDataFoundationFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FeedSessionItems_FeedSessionId_Position",
                table: "FeedSessionItems");

            migrationBuilder.AddColumn<int>(
                name: "ToleranceUsedSeconds",
                table: "VideoViews",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Source",
                table: "VideoPlaybackSessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ClickedAt",
                table: "FeedImpressions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                """
                WITH duplicates AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (PARTITION BY "FeedSessionId" ORDER BY "Position", "Id") AS rn,
                           MAX("Position") OVER (PARTITION BY "FeedSessionId") AS max_position
                    FROM "FeedSessionItems"
                    WHERE ("FeedSessionId", "Position") IN (
                        SELECT "FeedSessionId", "Position"
                        FROM "FeedSessionItems"
                        GROUP BY "FeedSessionId", "Position"
                        HAVING COUNT(*) > 1)
                )
                UPDATE "FeedSessionItems" AS item
                SET "Position" = duplicates.max_position + duplicates.rn
                FROM duplicates
                WHERE item."Id" = duplicates."Id";
                """);
            migrationBuilder.Sql(
                """
                UPDATE "FeedSessions" AS session
                SET "NextPosition" = GREATEST(
                    session."NextPosition",
                    COALESCE((
                        SELECT MAX(item."Position") + 1
                        FROM "FeedSessionItems" AS item
                        WHERE item."FeedSessionId" = session."Id"), 0));
                """);

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessionItems_FeedSessionId_Position",
                table: "FeedSessionItems",
                columns: new[] { "FeedSessionId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FeedSessionItems_FeedSessionId_Position",
                table: "FeedSessionItems");

            migrationBuilder.DropColumn(
                name: "ToleranceUsedSeconds",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "VideoPlaybackSessions");

            migrationBuilder.DropColumn(
                name: "ClickedAt",
                table: "FeedImpressions");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessionItems_FeedSessionId_Position",
                table: "FeedSessionItems",
                columns: new[] { "FeedSessionId", "Position" });
        }
    }
}
