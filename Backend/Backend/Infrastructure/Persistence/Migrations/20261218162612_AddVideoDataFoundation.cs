using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoDataFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE \"Videos\" SET \"PublishedAt\" = \"CreatedAt\" WHERE \"PublishedAt\" IS NULL;");
            migrationBuilder.Sql(
                "CREATE INDEX \"IX_Videos_Feed\" ON \"Videos\" (\"Status\", \"Visibility\", COALESCE(\"PublishedAt\", \"CreatedAt\") DESC, \"Id\" DESC);");

            migrationBuilder.AddColumn<bool>(
                name: "IsQualified",
                table: "VideoViews",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastProgressAt",
                table: "VideoViews",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "QualifiedAt",
                table: "VideoViews",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SessionId",
                table: "VideoViews",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FeedSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    NextPosition = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedSessions_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoStatsHourly",
                columns: table => new
                {
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    HourStart = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ViewsCount = table.Column<int>(type: "integer", nullable: false),
                    CompletedViewsCount = table.Column<int>(type: "integer", nullable: false),
                    WatchSecondsTotal = table.Column<long>(type: "bigint", nullable: false),
                    ImpressionsCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoStatsHourly", x => new { x.VideoId, x.HourStart });
                    table.CheckConstraint("CK_VideoStatsHourly_ImpressionsCount", "\"ImpressionsCount\" >= 0");
                    table.CheckConstraint("CK_VideoStatsHourly_ViewsCount", "\"ViewsCount\" >= 0 AND \"CompletedViewsCount\" >= 0 AND \"CompletedViewsCount\" <= \"ViewsCount\"");
                    table.CheckConstraint("CK_VideoStatsHourly_WatchSecondsTotal", "\"WatchSecondsTotal\" >= 0");
                    table.ForeignKey(
                        name: "FK_VideoStatsHourly_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedImpressions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FeedSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Source = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedImpressions", x => x.Id);
                    table.CheckConstraint("CK_FeedImpressions_Position", "\"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_FeedImpressions_FeedSessions_FeedSessionId",
                        column: x => x.FeedSessionId,
                        principalTable: "FeedSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeedImpressions_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeedImpressions_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedSessionItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FeedSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedSessionItems", x => x.Id);
                    table.CheckConstraint("CK_FeedSessionItems_Position", "\"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_FeedSessionItems_FeedSessions_FeedSessionId",
                        column: x => x.FeedSessionId,
                        principalTable: "FeedSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeedSessionItems_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_VideoId_QualifiedAt",
                table: "VideoViews",
                columns: new[] { "VideoId", "QualifiedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_VideoViews_SessionId",
                table: "VideoViews",
                column: "SessionId",
                unique: true,
                filter: "\"SessionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FeedImpressions_FeedSessionId_VideoId",
                table: "FeedImpressions",
                columns: new[] { "FeedSessionId", "VideoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeedImpressions_UserId_CreatedAt",
                table: "FeedImpressions",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedImpressions_VideoId_CreatedAt",
                table: "FeedImpressions",
                columns: new[] { "VideoId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessionItems_FeedSessionId_Position",
                table: "FeedSessionItems",
                columns: new[] { "FeedSessionId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessionItems_FeedSessionId_VideoId",
                table: "FeedSessionItems",
                columns: new[] { "FeedSessionId", "VideoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessionItems_VideoId",
                table: "FeedSessionItems",
                column: "VideoId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessions_ExpiresAt",
                table: "FeedSessions",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSessions_UserId",
                table: "FeedSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoStatsHourly_HourStart",
                table: "VideoStatsHourly",
                column: "HourStart");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Videos_Feed\";");

            migrationBuilder.DropTable(
                name: "FeedImpressions");

            migrationBuilder.DropTable(
                name: "FeedSessionItems");

            migrationBuilder.DropTable(
                name: "VideoStatsHourly");

            migrationBuilder.DropTable(
                name: "FeedSessions");

            migrationBuilder.DropIndex(
                name: "IX_VideoViews_VideoId_QualifiedAt",
                table: "VideoViews");

            migrationBuilder.DropIndex(
                name: "UX_VideoViews_SessionId",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "IsQualified",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "LastProgressAt",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "QualifiedAt",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "SessionId",
                table: "VideoViews");
        }
    }
}
