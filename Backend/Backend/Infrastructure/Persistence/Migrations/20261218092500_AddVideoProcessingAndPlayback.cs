using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoProcessingAndPlayback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VideoPlaybackSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoPlaybackSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoPlaybackSessions_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VideoPlaybackSessions_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoProcessingJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoProcessingJobs", x => x.Id);
                    table.CheckConstraint("CK_VideoProcessingJobs_Attempts", "\"Attempts\" >= 0");
                    table.CheckConstraint("CK_VideoProcessingJobs_Status", "\"Status\" >= 0 AND \"Status\" <= 3");
                    table.ForeignKey(
                        name: "FK_VideoProcessingJobs_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoPlaybackSessions_ExpiresAt",
                table: "VideoPlaybackSessions",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_VideoPlaybackSessions_UserId",
                table: "VideoPlaybackSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoPlaybackSessions_VideoId",
                table: "VideoPlaybackSessions",
                column: "VideoId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoProcessingJobs_Status_CreatedAt",
                table: "VideoProcessingJobs",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_VideoProcessingJobs_VideoId",
                table: "VideoProcessingJobs",
                column: "VideoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VideoPlaybackSessions");

            migrationBuilder.DropTable(
                name: "VideoProcessingJobs");
        }
    }
}
