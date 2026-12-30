using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SearchHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Query = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    NormalizedQuery = table.Column<string>(type: "text", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SearchHistory_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SearchQueryStatistics",
                columns: table => new
                {
                    QueryKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Bucket = table.Column<int>(type: "integer", nullable: false),
                    PublicQuery = table.Column<string>(type: "text", nullable: true),
                    Executions = table.Column<long>(type: "bigint", nullable: false),
                    Score = table.Column<double>(type: "double precision", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchQueryStatistics", x => x.QueryKey);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistory_UserId_LastUsedAt",
                table: "SearchHistory",
                columns: new[] { "UserId", "LastUsedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistory_UserId_NormalizedQuery",
                table: "SearchHistory",
                columns: new[] { "UserId", "NormalizedQuery" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SearchQueryStatistics_Bucket_LastUsedAt",
                table: "SearchQueryStatistics",
                columns: new[] { "Bucket", "LastUsedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SearchQueryStatistics_LastUsedAt",
                table: "SearchQueryStatistics",
                column: "LastUsedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SearchHistory");

            migrationBuilder.DropTable(
                name: "SearchQueryStatistics");
        }
    }
}
