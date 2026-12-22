using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnonymousViewerIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AnonymousViewerId",
                table: "VideoViews",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AnonymousViewerId",
                table: "VideoPlaybackSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_AnonymousViewer",
                table: "VideoViews",
                columns: new[] { "VideoId", "AnonymousViewerId", "ViewedAt" },
                filter: "\"AnonymousViewerId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VideoViews_AnonymousIdentity",
                table: "VideoViews",
                sql: "\"UserId\" IS NULL OR \"AnonymousViewerId\" IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VideoPlaybackSessions_AnonymousIdentity",
                table: "VideoPlaybackSessions",
                sql: "\"UserId\" IS NULL OR \"AnonymousViewerId\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VideoViews_AnonymousViewer",
                table: "VideoViews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_VideoViews_AnonymousIdentity",
                table: "VideoViews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_VideoPlaybackSessions_AnonymousIdentity",
                table: "VideoPlaybackSessions");

            migrationBuilder.DropColumn(
                name: "AnonymousViewerId",
                table: "VideoViews");

            migrationBuilder.DropColumn(
                name: "AnonymousViewerId",
                table: "VideoPlaybackSessions");
        }
    }
}
