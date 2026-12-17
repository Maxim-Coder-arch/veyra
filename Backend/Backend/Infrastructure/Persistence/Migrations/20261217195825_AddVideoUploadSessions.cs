using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoUploadSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VideoUploadSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageUploadId = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    PartSize = table.Column<long>(type: "bigint", nullable: false),
                    TotalParts = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoUploadSessions", x => x.Id);
                    table.CheckConstraint("CK_VideoUploadSessions_FileSize", "\"FileSize\" > 0 AND \"FileSize\" <= 2147483648");
                    table.CheckConstraint("CK_VideoUploadSessions_PartSize", "\"PartSize\" > 0");
                    table.CheckConstraint("CK_VideoUploadSessions_Status", "\"Status\" >= 0 AND \"Status\" <= 6");
                    table.CheckConstraint("CK_VideoUploadSessions_TotalParts", "\"TotalParts\" > 0");
                    table.ForeignKey(
                        name: "FK_VideoUploadSessions_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VideoUploadSessions_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoUploadSessions_Status",
                table: "VideoUploadSessions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_VideoUploadSessions_UserId",
                table: "VideoUploadSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_VideoUploadSessions_ActiveVideo",
                table: "VideoUploadSessions",
                column: "VideoId",
                unique: true,
                filter: "\"Status\" IN (0, 1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VideoUploadSessions");
        }
    }
}
