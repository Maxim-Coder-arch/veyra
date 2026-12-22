using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHourlyTotalViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TotalViewsCount",
                table: "VideoStatsHourly",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "VideoStatsCollection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    TotalViewsStartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoStatsCollection", x => x.Id);
                    table.CheckConstraint("CK_VideoStatsCollection_Singleton", "\"Id\" = 1");
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_ViewedAt",
                table: "VideoViews",
                column: "ViewedAt");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VideoStatsHourly_TotalViewsCount",
                table: "VideoStatsHourly",
                sql: "\"TotalViewsCount\" >= 0");

            migrationBuilder.Sql("""
                INSERT INTO "VideoStatsCollection" ("Id", "TotalViewsStartedAt")
                VALUES (1, clock_timestamp());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VideoStatsCollection");

            migrationBuilder.DropIndex(
                name: "IX_VideoViews_ViewedAt",
                table: "VideoViews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_VideoStatsHourly_TotalViewsCount",
                table: "VideoStatsHourly");

            migrationBuilder.DropColumn(
                name: "TotalViewsCount",
                table: "VideoStatsHourly");
        }
    }
}
